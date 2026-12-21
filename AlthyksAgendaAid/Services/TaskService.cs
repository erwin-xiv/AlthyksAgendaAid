using System;
using System.Collections.Generic;
using System.Linq;
using AlthyksAgendaAid.Models;

namespace AlthyksAgendaAid.Services;

public readonly record struct TaskCounts(int Open, int Done, int Due, int Todo, int InProgress);

/// <summary>Task, label and per-character progress logic on top of the <see cref="Configuration"/>.</summary>
public class TaskService
{
    private readonly Configuration configuration;

    public TaskService(Configuration configuration)
    {
        this.configuration = configuration;
    }

    /// <summary>Content id of the current character, or 0 when not logged in.</summary>
    public static ulong CurrentCharacter =>
        Plugin.ClientState.IsLoggedIn && Plugin.PlayerState.IsLoaded ? Plugin.PlayerState.ContentId : 0;

    public bool IsLoggedIn => CurrentCharacter != 0;

    /// <summary>Tasks available to the current character: all repeating ones plus its own one-time tasks.</summary>
    public IEnumerable<TaskItem> Tasks => configuration.Tasks.Where(IsAvailable);

    /// <summary>Available tasks that are also visible for the current character: these are listed in the overview and counted.</summary>
    public IEnumerable<TaskItem> TrackedTasks => Tasks.Where(GetVisible);

    public static bool IsAvailable(TaskItem task) =>
        task.Repetition is not null || task.OwnerCharacterId is null || task.OwnerCharacterId == CurrentCharacter;

    /// <summary>Repeating tasks are shared; tasks without repetition belong to the current character.</summary>
    public void UpdateOwnership(TaskItem task)
    {
        if (task.Repetition is not null)
            task.OwnerCharacterId = null;
        else if (CurrentCharacter != 0)
            task.OwnerCharacterId = CurrentCharacter;
    }

    /// <summary>
    /// Adds the preset tasks that are missing and refreshes those whose definition has a newer revision.
    /// Presets of the same revision are left alone, so changes the user made to them survive restarts.
    /// </summary>
    public void SyncPresetTasks()
    {
        var changed = false;
        foreach (var definition in PresetTasks.All)
        {
            var task = configuration.Tasks.FirstOrDefault(t => t.Id == definition.Id);
            if (task is null)
            {
                task = new TaskItem { Id = definition.Id };
                configuration.Tasks.Add(task);
            }
            else if (task.PresetRevision >= PresetTasks.Revision)
            {
                continue;
            }

            task.Title = definition.Title;
            task.LabelIds = definition.Labels.ToList();
            task.Repetition = definition.Repetition;
            task.OwnerCharacterId = null;
            task.PresetRevision = PresetTasks.Revision;
            changed = true;
        }

        if (changed)
            configuration.Save();
    }

    /// <summary>Deletes finished tasks without repetition (meant for the plugin launch).</summary>
    public int PurgeFinishedOneTimeTasks()
    {
        var finished = configuration.Tasks.Where(t =>
            t.Repetition is null
            && t.OwnerCharacterId is { } owner
            && configuration.Progress.TryGetValue(owner, out var progress)
            && progress.TryGetValue(t.Id, out var p)
            && p.State == TaskState.Done).ToList();

        foreach (var task in finished)
        {
            configuration.Tasks.Remove(task);
            foreach (var perCharacter in configuration.Progress.Values)
                perCharacter.Remove(task.Id);
        }

        if (finished.Count > 0)
            configuration.Save();
        return finished.Count;
    }

    public void Save() => configuration.Save();

    // ---- Labels -------------------------------------------------------------------------------

    public IEnumerable<TaskLabel> AllLabels => TaskLabel.Presets.Concat(configuration.CustomLabels);

    public TaskLabel GetLabel(Guid id) =>
        AllLabels.FirstOrDefault(l => l.Id == id) ?? TaskLabel.Presets[0];

    public TaskLabel AddLabel(string name)
    {
        var label = new TaskLabel { Name = name.Trim() };
        configuration.CustomLabels.Add(label);
        configuration.Save();
        return label;
    }

    public void RemoveLabel(TaskLabel label)
    {
        if (label.IsPreset)
            return;

        configuration.CustomLabels.Remove(label);
        foreach (var task in configuration.Tasks.Where(t => t.LabelIds.Contains(label.Id)))
            task.LabelIds.Remove(label.Id);
        configuration.Save();
    }

    // ---- Tasks --------------------------------------------------------------------------------

    public TaskItem AddTask(string title)
    {
        var task = new TaskItem { Title = title.Trim() };
        configuration.Tasks.Add(task);
        configuration.Save();
        return task;
    }

    public void RemoveTask(TaskItem task)
    {
        configuration.Tasks.Remove(task);
        foreach (var perCharacter in configuration.Progress.Values)
            perCharacter.Remove(task.Id);
        configuration.Save();
    }

    // ---- Per-character progress ---------------------------------------------------------------

    public TaskProgress? GetProgress(TaskItem task, bool create = false)
    {
        var character = CurrentCharacter;
        if (character == 0)
            return null;

        if (!configuration.Progress.TryGetValue(character, out var perCharacter))
        {
            if (!create)
                return null;
            perCharacter = configuration.Progress[character] = [];
        }

        if (!perCharacter.TryGetValue(task.Id, out var progress) && create)
            progress = perCharacter[task.Id] = new TaskProgress();

        return progress;
    }

    public TaskState GetState(TaskItem task) => GetProgress(task)?.State ?? TaskState.Open;

    public void SetState(TaskItem task, TaskState state)
    {
        var progress = GetProgress(task, create: true);
        if (progress is null || progress.State == state)
            return;

        progress.State = state;
        if (state == TaskState.Done)
            progress.LastCompleted = DateTime.UtcNow;
        configuration.Save();
    }

    /// <summary>Clicking the state control: Open -> In Progress -> Done -> Open.</summary>
    public void CycleState(TaskItem task) => SetState(task, GetState(task) switch
    {
        TaskState.Open => TaskState.InProgress,
        TaskState.InProgress => TaskState.Done,
        _ => TaskState.Open,
    });

    public bool GetVisible(TaskItem task) => GetProgress(task)?.Visible ?? true;

    public void SetVisible(TaskItem task, bool visible)
    {
        var progress = GetProgress(task, create: true);
        if (progress is null || progress.Visible == visible)
            return;

        progress.Visible = visible;
        configuration.Save();
    }

    public DateTime? GetLastCompleted(TaskItem task) => GetProgress(task)?.LastCompleted;

    /// <summary>A task is due once its due date has been reached and it is not done.</summary>
    public bool IsDue(TaskItem task) =>
        task.DueDate is { } due && due.Date <= DateTime.Now.Date && GetState(task) != TaskState.Done;

    /// <summary>
    /// Resets Done repeating tasks to Open once a scheduled occurrence has passed since they were completed.
    /// Runs continuously, so it also catches occurrences that passed while the player was offline.
    /// </summary>
    public void ResetDueRepeatingTasks()
    {
        if (!IsLoggedIn)
            return;

        var now = DateTime.UtcNow;
        var changed = false;
        foreach (var task in Tasks)
        {
            if (task.Repetition is not { } pattern)
                continue;

            var progress = GetProgress(task);
            if (progress is not { State: TaskState.Done })
                continue;

            if (pattern.LatestOccurrence(now) is { } occurrence
                && (progress.LastCompleted is not { } completed || completed < occurrence))
            {
                progress.State = TaskState.Open;
                changed = true;
            }
        }

        if (changed)
            configuration.Save();
    }

    public TaskCounts GetCounts()
    {
        int open = 0, done = 0, due = 0, todo = 0, inProgress = 0;
        foreach (var task in TrackedTasks)
        {
            var state = GetState(task);
            if (state == TaskState.Done)
                done++;
            else
                open++;

            if (state == TaskState.Open || IsDue(task))
                todo++;

            if (state == TaskState.InProgress)
                inProgress++;
            if (IsDue(task))
                due++;
        }

        return new TaskCounts(open, done, due, todo, inProgress);
    }

    /// <summary>Due first, then In Progress, Open, Done; then by title.</summary>
    public IEnumerable<TaskItem> GetOverviewOrder(IEnumerable<TaskItem> tasks) => tasks
        .OrderBy(t => IsDue(t) ? 0 : 1)
        .ThenBy(t => GetState(t) switch
        {
            TaskState.InProgress => 0,
            TaskState.Open => 1,
            _ => 2,
        })
        .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase);

    public static string DescribeLastCompleted(DateTime? utc)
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
