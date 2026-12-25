using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Dalamud.Configuration;

namespace AlthyksAgendaAid;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Tasks are shared by all characters.</summary>
    public List<TaskItem> Tasks { get; set; } = [];

    /// <summary>User-created labels; the preset labels are not stored.</summary>
    public List<TaskLabel> CustomLabels { get; set; } = [];

    /// <summary>Task progress per character (content id), keyed by task id.</summary>
    public Dictionary<ulong, Dictionary<Guid, TaskProgress>> Progress { get; set; } = [];

    /// <summary>Plugin language; Auto follows the game client language (English if unsupported).</summary>
    public Localization.LanguageSetting Language { get; set; } = Localization.LanguageSetting.Auto;

    /// <summary>Settings that are stored per character (content id).</summary>
    public Dictionary<ulong, CharacterSettings> Characters { get; set; } = [];

    public bool ShowDtrEntry { get; set; } = true;

    /// <summary>Status bar entry: colour the due, in-progress and done counts.</summary>
    public bool DtrColoredDetails { get; set; } = true;

    /// <summary>Whether the main window was visible when the plugin was last unloaded.</summary>
    public bool MainWindowOpen { get; set; }

    /// <summary>Compact mode: the main window shows nothing but the overview task list.</summary>
    public bool CompactMode { get; set; }

    /// <summary>Last window size (width, height) in full view mode; 0 = not stored yet.</summary>
    public float FullViewWidth { get; set; }
    public float FullViewHeight { get; set; }

    /// <summary>Last window size (width, height) in compact mode; 0 = not stored yet.</summary>
    public float CompactWidth { get; set; }
    public float CompactHeight { get; set; }

    /// <summary>Whether alarms play a sound for this character; false for characters without stored settings.</summary>
    public bool GetAlarmSound(ulong character) =>
        CharacterSettings.AlarmSoundOf(Characters, character);

    public void SetAlarmSound(ulong character, bool play)
    {
        GetOrAddCharacter(character).AlarmSound = play;
        Save();
    }

    public int GetAlarmSoundNumber(ulong character) =>
        CharacterSettings.AlarmSoundNumberOf(Characters, character);

    public void SetAlarmSoundNumber(ulong character, int number)
    {
        GetOrAddCharacter(character).AlarmSoundNumber = number;
        Save();
    }

    private CharacterSettings GetOrAddCharacter(ulong character)
    {
        if (!Characters.TryGetValue(character, out var settings))
            settings = Characters[character] = new CharacterSettings();
        return settings;
    }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}

/// <summary>Per-character plugin settings.</summary>
[Serializable]
public class CharacterSettings
{
    /// <summary>Default of the alarm sound for characters that never changed it.</summary>
    public const bool DefaultAlarmSound = true;

    /// <summary>Play a sound when an alarm is triggered.</summary>
    public bool AlarmSound { get; set; } = DefaultAlarmSound;

    /// <summary>Chat sound number (<c>&lt;se.N&gt;</c>, 1-16) played for alarms.</summary>
    public int AlarmSoundNumber { get; set; } = (int)Services.AlarmSound.DefaultNumber;

    /// <summary>Alarm sound setting of a character; the default for characters without stored settings.</summary>
    public static bool AlarmSoundOf(IReadOnlyDictionary<ulong, CharacterSettings> characters, ulong character) =>
        characters.TryGetValue(character, out var settings) ? settings.AlarmSound : DefaultAlarmSound;

    /// <summary>Chosen alarm sound number of a character, always within 1-16 (default for unknown characters).</summary>
    public static int AlarmSoundNumberOf(IReadOnlyDictionary<ulong, CharacterSettings> characters, ulong character) =>
        characters.TryGetValue(character, out var settings)
            ? Math.Clamp(settings.AlarmSoundNumber, (int)Services.AlarmSound.MinNumber, (int)Services.AlarmSound.MaxNumber)
            : (int)Services.AlarmSound.DefaultNumber;
}
