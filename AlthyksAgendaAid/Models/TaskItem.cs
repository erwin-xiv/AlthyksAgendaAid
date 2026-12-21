using System;

namespace AlthyksAgendaAid.Models;

public enum TaskState
{
    Open = 0,
    InProgress = 1,
    Done = 2,
}

public enum RepeatUnit
{
    Days = 0,
    Weeks = 1,
    Months = 2,
}

/// <summary>Repeats every <see cref="Interval"/> <see cref="Unit"/>, optionally until <see cref="EndDate"/>.</summary>
[Serializable]
public class RepetitionPattern
{
    public RepeatUnit Unit { get; set; } = RepeatUnit.Days;
    public int Interval { get; set; } = 1;
    public DateTime? EndDate { get; set; }

    /// <summary>Time of day in UTC; required for every unit.</summary>
    public TimeSpan TimeOfDay { get; set; } = DefaultTime(RepeatUnit.Days);

    /// <summary>Day of the week; used by week (every n weeks on...) and month (nth ... of the month) patterns.</summary>
    public DayOfWeek DayOfWeek { get; set; } = DefaultDayOfWeek;

    /// <summary>For month patterns: which weekday of the month, 1-4, or 5 for the last one.</summary>
    public int WeekOfMonth { get; set; } = 1;

    public static readonly DayOfWeek DefaultDayOfWeek = DayOfWeek.Tuesday;

    /// <summary>Default UTC time: 08:00 for weekly patterns, 15:00 otherwise.</summary>
    public static TimeSpan DefaultTime(RepeatUnit unit) =>
        unit == RepeatUnit.Weeks ? new TimeSpan(8, 0, 0) : new TimeSpan(15, 0, 0);

    public bool IsActive(DateTime nowLocal) => EndDate is not { } end || nowLocal.Date <= end.Date;

    /// <summary>Basic cadence without time details, e.g. "daily" or "every 3 weeks".</summary>
    public string Category
    {
        get
        {
            var n = Math.Max(1, Interval);
            if (n == 1)
            {
                return Unit switch
                {
                    RepeatUnit.Days => "daily",
                    RepeatUnit.Weeks => "weekly",
                    _ => "monthly",
                };
            }

            return $"every {n} {Unit.ToString().ToLowerInvariant()}";
        }
    }

    /// <summary>Cadence including the time details, e.g. "weekly on Monday at 08:00".</summary>
    public string Describe()
    {
        var time = $"{(int)TimeOfDay.TotalHours % 24:00}:{TimeOfDay.Minutes:00}";
        return Unit switch
        {
            RepeatUnit.Days => $"{Category} at {time} UTC",
            RepeatUnit.Weeks => $"{Category} on {DayOfWeek} at {time} UTC",
            _ => $"{Category} on the {OrdinalWeek(WeekOfMonth)} {DayOfWeek} at {time} UTC",
        };
    }

    public static string OrdinalWeek(int week) => week switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        4 => "4th",
        _ => "last",
    };
}

[Serializable]
public class TaskItem
{
    /// <summary>Unique and never edited after creation.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Id of the assigned label; <see cref="TaskLabel.NoneId"/> means no label.</summary>
    public Guid LabelId { get; set; } = TaskLabel.NoneId;

    public DateTime? DueDate { get; set; }
    public RepetitionPattern? Repetition { get; set; }

    /// <summary>
    /// Content id of the character a task without repetition belongs to. Repeating tasks are shared by all
    /// characters and have none. Tasks without repetition and without owner predate this rule and stay visible.
    /// </summary>
    public ulong? OwnerCharacterId { get; set; }
}

/// <summary>Per-character progress of a single task.</summary>
[Serializable]
public class TaskProgress
{
    public TaskState State { get; set; } = TaskState.Open;

    /// <summary>UTC timestamp of the last completion, if any.</summary>
    public DateTime? LastCompleted { get; set; }
}

[Serializable]
public class TaskLabel
{
    public static readonly Guid NoneId = new("00000000-0000-0000-0000-000000000001");
    public static readonly Guid DutyId = new("00000000-0000-0000-0000-000000000002");
    public static readonly Guid GatheringId = new("00000000-0000-0000-0000-000000000003");
    public static readonly Guid EventId = new("00000000-0000-0000-0000-000000000004");

    public static readonly TaskLabel[] Presets =
    [
        new() { Id = NoneId, Name = "None", IsPreset = true },
        new() { Id = DutyId, Name = "Duty", IsPreset = true },
        new() { Id = GatheringId, Name = "Gathering", IsPreset = true },
        new() { Id = EventId, Name = "Event", IsPreset = true },
    ];

    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsPreset { get; init; }
}
