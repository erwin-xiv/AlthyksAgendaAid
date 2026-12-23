using System;
using AlthyksAgendaAid.Models;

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
        ["Any", CategoryName(RepetitionCategory.None), CategoryName(RepetitionCategory.Daily),
            CategoryName(RepetitionCategory.Weekly), CategoryName(RepetitionCategory.Monthly),
            CategoryName(RepetitionCategory.Custom)];

    public static string[] StateFilterNames() =>
        ["All", StateName(TaskState.Open), StateName(TaskState.InProgress), StateName(TaskState.Done)];

    public static string[] CompletedFilterNames() => ["Any", "Completed before", "Never completed"];

    public static string CategoryName(RepetitionCategory category) => category switch
    {
        RepetitionCategory.None => "None",
        RepetitionCategory.Daily => "Daily",
        RepetitionCategory.Weekly => "Weekly",
        RepetitionCategory.Monthly => "Monthly",
        _ => "Custom",
    };

    public static string StateName(TaskState state) => state switch
    {
        TaskState.Open => "Open",
        TaskState.InProgress => "In Progress",
        _ => "Done",
    };

    // ---- Repetition editor ----

    public static string[] UnitNames() => ["day(s)", "week(s)", "month(s)"];

    /// <summary>Monday first, matching the editor's combo order.</summary>
    public static string[] DayNames() =>
        ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    public static string[] WeekNames() => ["1st", "2nd", "3rd", "4th", "last"];

    public static string OrdinalWeek(int week) => week switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        4 => "4th",
        _ => "last",
    };

    // ---- Repetition pattern ----

    /// <summary>Basic cadence without time details, e.g. "daily" or "every 3 weeks".</summary>
    public static string Category(RepetitionPattern pattern)
    {
        var n = Math.Max(1, pattern.Interval);
        if (n == 1)
        {
            return pattern.Unit switch
            {
                RepeatUnit.Days => "daily",
                RepeatUnit.Weeks => "weekly",
                _ => "monthly",
            };
        }

        return $"every {n} {pattern.Unit.ToString().ToLowerInvariant()}";
    }

    /// <summary>Cadence including the time details, e.g. "weekly on Monday at 08:00 ST".</summary>
    public static string Describe(RepetitionPattern pattern)
    {
        var time = $"{(int)pattern.TimeOfDay.TotalHours % 24:00}:{pattern.TimeOfDay.Minutes:00}";
        var category = Category(pattern);
        return pattern.Unit switch
        {
            RepeatUnit.Days => $"{category} at {time} ST",
            RepeatUnit.Weeks => $"{category} on {pattern.DayOfWeek} at {time} ST",
            _ => $"{category} on the {OrdinalWeek(pattern.WeekOfMonth)} {pattern.DayOfWeek} at {time} ST",
        };
    }

    // ---- Timestamps ----

    public static string LastCompleted(DateTime? utc)
    {
        if (utc is not { } t)
            return "never";

        var span = DateTime.UtcNow - t;
        if (span < TimeSpan.FromMinutes(1)) return "just now";
        if (span < TimeSpan.FromHours(1)) return $"{(int)span.TotalMinutes} minutes ago";
        if (span < TimeSpan.FromHours(24) && t.ToLocalTime().Date == DateTime.Now.Date)
            return $"{(int)span.TotalHours} hours ago";

        var days = (DateTime.Now.Date - t.ToLocalTime().Date).Days;
        return days switch
        {
            <= 0 => $"{(int)span.TotalHours} hours ago",
            1 => "yesterday",
            _ => $"{days} days ago",
        };
    }
}
