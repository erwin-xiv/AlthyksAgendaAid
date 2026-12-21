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

    public bool IsActive(DateTime nowLocal) => EndDate is not { } end || nowLocal.Date <= end.Date;

    public string Describe()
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

    public string Category => Interval <= 1 ? Describe() : "custom";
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
