using System;
using System.Linq;
using AlthyksAgendaAid.Models;
using AlthyksAgendaAid.Services;

namespace AlthyksAgendaAid.Localization;

/// <summary>Filter value of the completion combo.</summary>
public enum CompletedFilter
{
    Any = 0,
    Completed = 1,
    Never = 2,
}

/// <summary>
/// Turns model values (enums, patterns, timestamps) into display text. The model and service layers only deal in
/// values; everything the user reads is produced here.
/// </summary>
public static class Formatting
{
    // ---- Preset tasks and labels ----

    /// <summary>
    /// Title to show for a task. Preset tasks store their English title; as long as the stored text is still the
    /// untouched preset title (in any supported language) the current language's title is shown instead. A title
    /// the user changed is shown as is.
    /// </summary>
    public static string TaskTitle(TaskItem task)
    {
        if (PresetTasks.Find(task.Id) is not { } definition)
            return task.Title;

        foreach (var language in Enum.GetValues<Language>())
        {
            if (Loc.TryGet(language, definition.TitleKey, out var text) && text == task.Title)
                return Loc.T(definition.TitleKey);
        }

        return task.Title;
    }

    /// <summary>Preset labels are translated; user labels show their own name.</summary>
    public static string LabelName(TaskLabel label) => label.Key is { } key ? Loc.T(key) : label.Name;

    // ---- Combo items; index 0 is "Any"/"All", the following entries follow the enum order. ----

    public static string[] RepetitionFilterNames() =>
        [Loc.T("common.any"), CategoryName(RepetitionCategory.None), CategoryName(RepetitionCategory.Daily),
            CategoryName(RepetitionCategory.Weekly), CategoryName(RepetitionCategory.Monthly),
            CategoryName(RepetitionCategory.Custom)];

    public static string[] StateFilterNames() =>
        [Loc.T("common.all"), StateName(TaskState.Open), StateName(TaskState.InProgress), StateName(TaskState.Done)];

    public static string[] CompletedFilterNames() =>
        [Loc.T("common.any"), Loc.T("filter.completed.before"), Loc.T("filter.completed.never")];

    public static string CategoryName(RepetitionCategory category) => Loc.T(category switch
    {
        RepetitionCategory.None => "category.none",
        RepetitionCategory.Daily => "category.daily",
        RepetitionCategory.Weekly => "category.weekly",
        RepetitionCategory.Monthly => "category.monthly",
        _ => "category.custom",
    });

    public static string StateName(TaskState state) => Loc.T(state switch
    {
        TaskState.Open => "state.open",
        TaskState.InProgress => "state.inprogress",
        _ => "state.done",
    });

    // ---- Repetition editor ----

    public static string[] UnitNames() => [Loc.T("unit.days"), Loc.T("unit.weeks"), Loc.T("unit.months")];

    public static string[] LeadUnitNames() => [Loc.T("leadunit.minutes"), Loc.T("leadunit.hours"), Loc.T("leadunit.days")];

    /// <summary>"Type 1" to "Type 16": the alarm sounds, numbered like <c><se.N></c> in chat.</summary>
    public static string[] AlarmSoundNames() =>
        Enumerable.Range((int)AlarmSound.MinNumber, (int)(AlarmSound.MaxNumber - AlarmSound.MinNumber + 1))
            .Select(n => Loc.T("settings.alarm_sound.type", n)).ToArray();

    /// <summary>Monday first, matching the editor's combo order.</summary>
    public static string[] DayNames() => Enumerable.Range(1, 7).Select(i => DayName((DayOfWeek)(i % 7))).ToArray();

    public static string DayName(DayOfWeek day) => Loc.T($"day.{day.ToString().ToLowerInvariant()}");

    public static string[] WeekNames() => Enumerable.Range(1, 5).Select(OrdinalWeek).ToArray();

    public static string OrdinalWeek(int week) => Loc.T($"week.{Math.Clamp(week, 1, 5)}");

    // ---- Repetition pattern ----

    /// <summary>Basic cadence without time details, e.g. "daily" or "every 3 weeks".</summary>
    public static string Category(RepetitionPattern pattern)
    {
        var n = Math.Max(1, pattern.Interval);
        if (n == 1)
        {
            return Loc.T(pattern.Unit switch
            {
                RepeatUnit.Days => "repeat.daily",
                RepeatUnit.Weeks => "repeat.weekly",
                _ => "repeat.monthly",
            });
        }

        return Loc.T(pattern.Unit switch
        {
            RepeatUnit.Days => "repeat.every.days",
            RepeatUnit.Weeks => "repeat.every.weeks",
            _ => "repeat.every.months",
        }, n);
    }

    /// <summary>Cadence including the time details, e.g. "weekly on Monday at 08:00 ST".</summary>
    public static string Describe(RepetitionPattern pattern)
    {
        var time = $"{(int)pattern.TimeOfDay.TotalHours % 24:00}:{pattern.TimeOfDay.Minutes:00}";
        var category = Category(pattern);
        var day = DayName(pattern.DayOfWeek);
        return pattern.Unit switch
        {
            RepeatUnit.Days => Loc.T("repeat.desc.days", category, time),
            RepeatUnit.Weeks => Loc.T("repeat.desc.weeks", category, day, time),
            _ => Loc.T("repeat.desc.months", category, OrdinalWeek(pattern.WeekOfMonth), day, time),
        };
    }

    // ---- Timestamps ----

    public static string LastCompleted(DateTime? utc)
    {
        if (utc is not { } t)
            return Loc.T("time.never");

        var span = Clock.UtcNow - t;
        if (span < TimeSpan.FromMinutes(1)) return Loc.T("time.just_now");
        if (span < TimeSpan.FromHours(1)) return Loc.Plural("time.minutes_ago", (int)span.TotalMinutes);
        if (span < TimeSpan.FromHours(24) && t.ToLocalTime().Date == Clock.Now.Date)
            return Loc.Plural("time.hours_ago", (int)span.TotalHours);

        var days = (Clock.Now.Date - t.ToLocalTime().Date).Days;
        return days switch
        {
            <= 0 => Loc.Plural("time.hours_ago", (int)span.TotalHours),
            1 => Loc.T("time.yesterday"),
            _ => Loc.Plural("time.days_ago", days),
        };
    }
}
