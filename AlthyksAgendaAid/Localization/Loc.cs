using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Dalamud.Game;
using Newtonsoft.Json;

namespace AlthyksAgendaAid.Localization;

/// <summary>The language choice stored in the settings.</summary>
public enum LanguageSetting
{
    /// <summary>Follow the game client language.</summary>
    Auto = 0,
    English = 1,
    German = 2,
    French = 3,
}

public enum Language
{
    English = 0,
    German = 1,
    French = 2,
}

/// <summary>
/// Minimal localization: flat key/value tables (en, de, fr) embedded in the assembly. Lookup order is the current
/// language, then English, then the key itself. Plural forms use the key suffixes "_one" and "_other".
/// </summary>
public static class Loc
{
    private static readonly Dictionary<Language, Dictionary<string, string>> Tables = [];
    private static readonly ConcurrentDictionary<string, byte> Reported = new();

    public static Language Current { get; private set; } = Language.English;

    /// <summary>Culture matching <see cref="Current"/>, for day names, number and date formatting.</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Maps the game client language to a supported language; everything else (e.g. Japanese) is English.</summary>
    public static Language FromClient(ClientLanguage client) => client switch
    {
        ClientLanguage.German => Language.German,
        ClientLanguage.French => Language.French,
        _ => Language.English,
    };

    /// <summary>Debug aid: show the translation keys instead of the texts.</summary>
    public static bool ShowKeys { get; set; }

    /// <summary>The language to use for a setting; <see cref="LanguageSetting.Auto"/> follows the game client.</summary>
    public static Language Resolve(LanguageSetting setting, ClientLanguage client) => setting switch
    {
        LanguageSetting.English => Language.English,
        LanguageSetting.German => Language.German,
        LanguageSetting.French => Language.French,
        _ => FromClient(client),
    };

    /// <summary>Loads the tables and selects <paramref name="language"/>.</summary>
    public static void Initialize(Language language)
    {
        Tables.Clear();
        foreach (var l in Enum.GetValues<Language>())
            Tables[l] = Load(l);

        SetLanguage(language);
    }

    public static void SetLanguage(Language language)
    {
        Current = language;
        Culture = CultureInfo.GetCultureInfo(language switch
        {
            Language.German => "de-DE",
            Language.French => "fr-FR",
            _ => "en-US",
        });
    }

    public static string Code(Language language) => language switch
    {
        Language.German => "de",
        Language.French => "fr",
        _ => "en",
    };

    /// <summary>Looks a key up in one specific language, without any fallback.</summary>
    public static bool TryGet(Language language, string key, out string text)
    {
        text = string.Empty;
        return Tables.TryGetValue(language, out var table) && table.TryGetValue(key, out text!);
    }

    /// <summary>The English text of a key (the stable form that gets stored); the key itself when missing.</summary>
    public static string English(string key) => TryGet(Language.English, key, out var text) ? text : key;

    public static string T(string key)
    {
        if (ShowKeys)
            return key;

        if (Tables.TryGetValue(Current, out var table) && table.TryGetValue(key, out var text))
            return text;
        if (Tables.TryGetValue(Language.English, out var english) && english.TryGetValue(key, out text))
            return text;

        Report(key);
        return key;
    }

    /// <summary>ImGui label with a stable id: the translated text may change, the id after "##" must not.</summary>
    public static string Id(string key, string id) => $"{T(key)}##{id}";

    public static string T(string key, params object?[] args)
    {
        var format = T(key);
        try
        {
            return string.Format(Culture, format, args);
        }
        catch (FormatException)
        {
            Report($"{key} (invalid format)");
            return format;
        }
    }

    /// <summary>Picks <c>{key}_one</c> or <c>{key}_other</c> by <paramref name="count"/>; {0} is the count.</summary>
    public static string Plural(string key, long count, params object?[] args)
    {
        var form = IsSingular(count) ? "_one" : "_other";
        var all = new object?[args.Length + 1];
        all[0] = count;
        args.CopyTo(all, 1);
        return T(key + form, all);
    }

    // English and German: only 1 is singular. French: 0 and 1.
    private static bool IsSingular(long count) =>
        Current == Language.French ? count is 0 or 1 : count == 1;

    private static Dictionary<string, string> Load(Language language)
    {
        var name = $"AlthyksAgendaAid.Localization.{Code(language)}.json";
        try
        {
            using var stream = typeof(Loc).Assembly.GetManifestResourceStream(name);
            if (stream is null)
            {
                Plugin.Log?.Error("Localization resource {Name} not found.", name);
                return [];
            }

            using var reader = new StreamReader(stream);
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd()) ?? [];
        }
        catch (Exception ex)
        {
            Plugin.Log?.Error(ex, "Failed to load localization resource {Name}.", name);
            return [];
        }
    }

    private static void Report(string key)
    {
        if (Reported.TryAdd(key, 0))
            Plugin.Log?.Warning("Missing translation: {Key} ({Language})", key, Current);
    }
}
