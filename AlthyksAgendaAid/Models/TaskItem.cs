using System;
using System.Globalization;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AlthyksAgendaAid.Models;

public enum TaskState
{
    Open = 0,
    InProgress = 1,
    Done = 2,
}

public enum RepetitionCategory
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Custom = 4,
}

public enum RepeatUnit
{
    Days = 0,
    Weeks = 1,
    Months = 2,
}

public enum LeadUnit
{
    Minutes = 0,
    Hours = 1,
    Days = 2,
}

/// <summary>Repeats every <see cref="Interval"/> <see cref="Unit"/>, optionally until <see cref="EndDate"/>.</summary>
[Serializable]
public class RepetitionPattern
{
    public RepeatUnit Unit { get; set; } = RepeatUnit.Days;
    public int Interval { get; set; } = 1;
    public DateTime? EndDate { get; set; }

    /// <summary>Time of day in server time (ST, equal to UTC); required for every unit.</summary>
    public TimeSpan TimeOfDay { get; set; } = DefaultTime(RepeatUnit.Days);

    /// <summary>Day of the week; used by week (every n weeks on...) and month (nth ... of the month) patterns.</summary>
    public DayOfWeek DayOfWeek { get; set; } = DefaultDayOfWeek;

    /// <summary>For month patterns: which weekday of the month, 1-4, or 5 for the last one.</summary>
    public int WeekOfMonth { get; set; } = 1;

    /// <summary>
    /// Marks the task as due this long before its next occurrence (the reset): amount in <see cref="DueLeadUnit"/>,
    /// 0 for no lead. Only unfinished tasks count; a task completed in the window is simply done until the reset.
    /// </summary>
    public int DueLeadAmount { get; set; }

    public LeadUnit DueLeadUnit { get; set; } = LeadUnit.Hours;

    [JsonIgnore]
    public TimeSpan DueLead => LeadToTimeSpan(DueLeadAmount, DueLeadUnit);

    /// <summary>Largest lead amount that can be entered or imported.</summary>
    public const int MaxLeadAmount = 9999;

    public static TimeSpan LeadToTimeSpan(int amount, LeadUnit unit) => amount <= 0
        ? TimeSpan.Zero
        : unit switch
        {
            LeadUnit.Minutes => TimeSpan.FromMinutes(amount),
            LeadUnit.Days => TimeSpan.FromDays(amount),
            _ => TimeSpan.FromHours(amount),
        };

    public static readonly DayOfWeek DefaultDayOfWeek = DayOfWeek.Tuesday;

    /// <summary>Default time (ST): 08:00 for weekly patterns, 15:00 otherwise.</summary>
    public static TimeSpan DefaultTime(RepeatUnit unit) =>
        unit == RepeatUnit.Weeks ? new TimeSpan(8, 0, 0) : new TimeSpan(15, 0, 0);

    // Occurrences are anchored to a fixed Monday (2000-01-03, UTC) so that "every n days/weeks/months"
    // is the same schedule for everybody and does not depend on when a task was created or completed.
    private static readonly DateTime Epoch = new(2000, 1, 3, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The most recent scheduled occurrence at or before <paramref name="utcNow"/>, honouring the end date.</summary>
    public DateTime? LatestOccurrence(DateTime utcNow)
    {
        var n = Math.Max(1, Interval);
        var today = utcNow.Date;

        bool Accept(DateTime occurrence) =>
            occurrence <= utcNow && (EndDate is not { } end || occurrence.Date <= end.Date);

        switch (Unit)
        {
            case RepeatUnit.Days:
                for (var i = 0; i <= n; i++)
                {
                    var day = today.AddDays(-i);
                    if ((day - Epoch).Days % n == 0 && Accept(day + TimeOfDay))
                        return day + TimeOfDay;
                }

                break;

            case RepeatUnit.Weeks:
                for (var i = 0; i <= 7 * n + 7; i++)
                {
                    var day = today.AddDays(-i);
                    if (day.DayOfWeek == DayOfWeek && (day - Epoch).Days / 7 % n == 0 && Accept(day + TimeOfDay))
                        return day + TimeOfDay;
                }

                break;

            default:
                var firstOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                for (var i = 0; i <= n; i++)
                {
                    var month = firstOfMonth.AddMonths(-i);
                    if ((month.Year * 12 + month.Month - 1) % n != 0)
                        continue;

                    var occurrence = NthWeekdayOfMonth(month) + TimeOfDay;
                    if (Accept(occurrence))
                        return occurrence;
                }

                break;
        }

        return null;
    }

    /// <summary>Compact text form of a lead time: <c>30m</c>, <c>2h</c> or <c>1d</c>.</summary>
    public static string FormatLead(int amount, LeadUnit unit) =>
        amount + unit switch { LeadUnit.Minutes => "m", LeadUnit.Days => "d", _ => "h" };

    /// <summary>Parses <see cref="FormatLead"/> text; the amount must be 1 to <see cref="MaxLeadAmount"/>.</summary>
    public static bool TryParseLead(string? text, out int amount, out LeadUnit unit)
    {
        amount = 0;
        unit = LeadUnit.Hours;
        text = text?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text) || text.Length < 2)
            return false;

        switch (text[^1])
        {
            case 'm': unit = LeadUnit.Minutes; break;
            case 'h': unit = LeadUnit.Hours; break;
            case 'd': unit = LeadUnit.Days; break;
            default: return false;
        }

        return int.TryParse(text.AsSpan(0, text.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out amount)
               && amount is >= 1 and <= MaxLeadAmount;
    }

    /// <summary>The first scheduled occurrence strictly after <paramref name="utcNow"/>, honouring the end date.</summary>
    public DateTime? NextOccurrence(DateTime utcNow)
    {
        var n = Math.Max(1, Interval);
        var today = utcNow.Date;

        bool Accept(DateTime occurrence) =>
            occurrence > utcNow && (EndDate is not { } end || occurrence.Date <= end.Date);

        switch (Unit)
        {
            case RepeatUnit.Days:
                for (var i = 0; i <= n; i++)
                {
                    var day = today.AddDays(i);
                    if ((day - Epoch).Days % n == 0 && Accept(day + TimeOfDay))
                        return day + TimeOfDay;
                }

                break;

            case RepeatUnit.Weeks:
                for (var i = 0; i <= 7 * n + 7; i++)
                {
                    var day = today.AddDays(i);
                    if (day.DayOfWeek == DayOfWeek && (day - Epoch).Days / 7 % n == 0 && Accept(day + TimeOfDay))
                        return day + TimeOfDay;
                }

                break;

            default:
                var firstOfMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                for (var i = 0; i <= n + 1; i++)
                {
                    var month = firstOfMonth.AddMonths(i);
                    if ((month.Year * 12 + month.Month - 1) % n != 0)
                        continue;

                    var occurrence = NthWeekdayOfMonth(month) + TimeOfDay;
                    if (Accept(occurrence))
                        return occurrence;
                }

                break;
        }

        return null;
    }

    /// <summary>True while <paramref name="utcNow"/> is within <see cref="DueLead"/> before the next occurrence.</summary>
    public bool IsInDueWindow(DateTime utcNow) =>
        DueLead > TimeSpan.Zero && NextOccurrence(utcNow) is { } next && utcNow >= next - DueLead;

    private DateTime NthWeekdayOfMonth(DateTime firstOfMonth)
    {
        if (WeekOfMonth >= 5)
        {
            var last = firstOfMonth.AddMonths(1).AddDays(-1);
            return last.AddDays(-(((int)last.DayOfWeek - (int)DayOfWeek + 7) % 7));
        }

        var offset = ((int)DayOfWeek - (int)firstOfMonth.DayOfWeek + 7) % 7;
        return firstOfMonth.AddDays(offset + 7 * (Math.Max(1, WeekOfMonth) - 1));
    }

    /// <summary>Coarse cadence: every day/week/month, or Custom for any interval above 1.</summary>
    [JsonIgnore]
    public RepetitionCategory Cadence
    {
        get
        {
            if (Math.Max(1, Interval) > 1)
                return RepetitionCategory.Custom;

            return Unit switch
            {
                RepeatUnit.Days => RepetitionCategory.Daily,
                RepeatUnit.Weeks => RepetitionCategory.Weekly,
                _ => RepetitionCategory.Monthly,
            };
        }
    }
}

[Serializable]
public class TaskItem
{
    /// <summary>Unique and never edited after creation.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Ids of the assigned labels; an empty list means the task has no label ("None").</summary>
    public List<Guid> LabelIds { get; set; } = [];

    /// <summary>Due date and time in local time; a plain date (time 00:00) is due from the start of that day.</summary>
    public DateTime? DueDate { get; set; }

    /// <summary>Raise an alarm (flashing status bar entry, optional sound) when this task becomes due.</summary>
    public bool Alarm { get; set; }
    public RepetitionPattern? Repetition { get; set; }

    /// <summary>
    /// Content id of the character a task without repetition belongs to. Repeating tasks are shared by all
    /// characters and have none. Tasks without repetition and without owner predate this rule and stay visible.
    /// </summary>
    public ulong? OwnerCharacterId { get; set; }

    /// <summary>Whether the due date and time have been reached at the given local time.</summary>
    public bool IsDueDateReached(DateTime localNow) => DueDate is { } due && due <= localNow;

    /// <summary>Revision of the preset definition this task was last synchronised with; 0 for normal tasks.</summary>
    public int PresetRevision { get; set; }
}


/// <summary>Per-character progress of a single task.</summary>
[Serializable]
public class TaskProgress
{
    public TaskState State { get; set; } = TaskState.Open;

    /// <summary>UTC timestamp of the last completion, if any.</summary>
    public DateTime? LastCompleted { get; set; }

    /// <summary>Hidden tasks stay in the Tasks list but are not shown in the overview or counted for this character.</summary>
    public bool Visible { get; set; } = true;

    /// <summary>
    /// A completion time later than <paramref name="utcNow"/> cannot be real (it comes from the debug clock being
    /// shifted, or from a changed system clock) and would block resets until then: it is set back to now.
    /// </summary>
    public bool ClampLastCompleted(DateTime utcNow)
    {
        if (LastCompleted is not { } completed || completed <= utcNow)
            return false;

        LastCompleted = utcNow;
        return true;
    }
}

[Serializable]
public class TaskLabel
{
    public static readonly Guid NoneId = new("00000000-0000-0000-0000-000000000001");
    public static readonly Guid DutyId = new("00000000-0000-0000-0000-000000000002");
    public static readonly Guid GatheringId = new("00000000-0000-0000-0000-000000000003");
    public static readonly Guid EventId = new("00000000-0000-0000-0000-000000000004");
    public static readonly Guid CraftingId = new("00000000-0000-0000-0000-000000000005");
    public static readonly Guid GoldSaucerId = new("00000000-0000-0000-0000-000000000006");

    public static readonly TaskLabel[] Presets =
    [
        new() { Id = NoneId, Name = "None", Key = "label.preset.none", IsPreset = true },
        new() { Id = DutyId, Name = "Duty", Key = "label.preset.duty", IsPreset = true },
        new() { Id = GatheringId, Name = "Gathering", Key = "label.preset.gathering", IsPreset = true },
        new() { Id = EventId, Name = "Event", Key = "label.preset.event", IsPreset = true },
        new() { Id = CraftingId, Name = "Crafting", Key = "label.preset.crafting", IsPreset = true },
        new() { Id = GoldSaucerId, Name = "Gold Saucer", Key = "label.preset.goldsaucer", IsPreset = true },
    ];

    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsPreset { get; init; }

    /// <summary>Translation key of a preset label (its Name stays English); null for user labels.</summary>
    public string? Key { get; init; }
}
