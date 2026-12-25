using System;
using System.Collections.Generic;
using System.Linq;

namespace AlthyksAgendaAid.Services;

/// <summary>
/// Remembers which due alarm tasks have been raised and acknowledged. Pure logic without any game dependency.
/// A task triggers when it newly appears in the due set; acknowledging silences everything that is due right now,
/// and only tasks that become due later (or after having stopped being due) raise the alarm again.
/// </summary>
public sealed class AlarmTracker
{
    private readonly HashSet<Guid> current = [];
    private readonly HashSet<Guid> acknowledged = [];

    /// <summary>True while at least one due alarm task has not been acknowledged.</summary>
    public bool IsActive => current.Count > acknowledged.Count;

    /// <summary>Alarm tasks that are due right now and not acknowledged.</summary>
    public IReadOnlyCollection<Guid> Active => current.Where(id => !acknowledged.Contains(id)).ToList();

    /// <summary>
    /// Feeds the ids of the alarm tasks that are due right now. Returns those that were not due at the previous call,
    /// i.e. the tasks that newly raise the alarm.
    /// </summary>
    public IReadOnlyList<Guid> Update(IReadOnlyCollection<Guid> dueNow)
    {
        current.RemoveWhere(id => !dueNow.Contains(id));
        acknowledged.RemoveWhere(id => !current.Contains(id));

        var added = dueNow.Where(id => !current.Contains(id)).Distinct().ToList();
        foreach (var id in added)
            current.Add(id);
        return added;
    }

    /// <summary>Silences all tasks that are due right now.</summary>
    public void Acknowledge() => acknowledged.UnionWith(current);

    /// <summary>Forgets everything (login, character change): due tasks raise the alarm again on the next update.</summary>
    public void Reset()
    {
        current.Clear();
        acknowledged.Clear();
    }
}
