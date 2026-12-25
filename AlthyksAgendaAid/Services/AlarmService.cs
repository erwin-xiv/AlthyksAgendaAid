using System;
using System.Collections.Generic;
using System.Linq;
using AlthyksAgendaAid.Models;

namespace AlthyksAgendaAid.Services;

/// <summary>
/// Decides when alarms are raised: finds the visible tasks with an alarm that are due and feeds them to the
/// <see cref="AlarmTracker"/>. It is evaluated on login or character change, periodically and whenever tasks change
/// (see <c>Plugin.OnFrameworkUpdate</c>); never per frame.
/// </summary>
public sealed class AlarmService
{
    private readonly TaskService tasks;
    private readonly AlarmTracker tracker = new();
    private ulong character;

    public AlarmService(TaskService tasks)
    {
        this.tasks = tasks;
    }

    /// <summary>True while an unacknowledged alarm is running.</summary>
    public bool IsActive => tracker.IsActive;

    /// <summary>Raised with the tasks that newly raise the alarm.</summary>
    public event Action<IReadOnlyList<TaskItem>>? Triggered;

    /// <summary>Cheap once-per-second call: detects login, logout and character changes and checks right away.</summary>
    public void Tick()
    {
        var current = TaskService.CurrentCharacter;
        if (current == character)
            return;

        character = current;
        tracker.Reset();
        Check();
    }

    /// <summary>Evaluates all alarm tasks of the current character.</summary>
    public void Check()
    {
        if (TaskService.CurrentCharacter == 0)
        {
            tracker.Reset();
            return;
        }

        var due = tasks.TrackedTasks.Where(t => t.Alarm && tasks.IsDue(t)).ToList();
        var added = tracker.Update(due.Select(t => t.Id).ToList());
        if (added.Count == 0)
            return;

        var triggered = due.Where(t => added.Contains(t.Id)).ToList();
        Plugin.Log.Information("Alarm triggered by {Count} task(s): {Titles}", triggered.Count,
            string.Join(", ", triggered.Select(t => t.Title)));
        Triggered?.Invoke(triggered);
    }

    /// <summary>Silences the alarm for everything that is due right now.</summary>
    public void Acknowledge()
    {
        if (tracker.IsActive)
            Plugin.Log.Information("Alarm acknowledged.");
        tracker.Acknowledge();
    }
}
