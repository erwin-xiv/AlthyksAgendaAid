using System;
using System.Linq;
using AlthyksAgendaAid.Services;
using Xunit;

namespace AlthyksAgendaAid.Tests;

public class AlarmTrackerTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    [Fact]
    public void NothingDue_NothingActive()
    {
        var tracker = new AlarmTracker();
        Assert.Empty(tracker.Update([]));
        Assert.False(tracker.IsActive);
    }

    [Fact]
    public void TaskBecomingDue_TriggersOnce()
    {
        var tracker = new AlarmTracker();
        Assert.Equal([A], tracker.Update([A]));
        Assert.True(tracker.IsActive);

        // Still due on the next checks: no new trigger, but the alarm keeps running.
        Assert.Empty(tracker.Update([A]));
        Assert.Empty(tracker.Update([A]));
        Assert.True(tracker.IsActive);
    }

    [Fact]
    public void Acknowledge_SilencesCurrentTasks()
    {
        var tracker = new AlarmTracker();
        tracker.Update([A]);
        tracker.Acknowledge();

        Assert.False(tracker.IsActive);
        Assert.Empty(tracker.Update([A]));
        Assert.False(tracker.IsActive);
    }

    [Fact]
    public void AfterAcknowledge_OnlyNewlyDueTasksRearm()
    {
        var tracker = new AlarmTracker();
        tracker.Update([A]);
        tracker.Acknowledge();

        Assert.Equal([B], tracker.Update([A, B]));
        Assert.True(tracker.IsActive);
        Assert.Equal([B], tracker.Active);
    }

    [Fact]
    public void TaskNoLongerDue_StopsAlarm_AndRearmsWhenDueAgain()
    {
        var tracker = new AlarmTracker();
        tracker.Update([A]);

        // Done (or reset): not due any more, the alarm ends without acknowledging.
        Assert.Empty(tracker.Update([]));
        Assert.False(tracker.IsActive);

        // Due again in the next period: a fresh trigger, even if it had been acknowledged before.
        tracker.Update([A]);
        tracker.Acknowledge();
        tracker.Update([]);
        Assert.Equal([A], tracker.Update([A]));
        Assert.True(tracker.IsActive);
    }

    [Fact]
    public void Acknowledged_ThenOneOfTwoDisappears_StaysSilent()
    {
        var tracker = new AlarmTracker();
        tracker.Update([A, B]);
        tracker.Acknowledge();
        tracker.Update([B]);
        Assert.False(tracker.IsActive);
    }

    [Fact]
    public void Reset_RaisesDueTasksAgain()
    {
        var tracker = new AlarmTracker();
        tracker.Update([A]);
        tracker.Acknowledge();

        tracker.Reset();
        Assert.False(tracker.IsActive);
        Assert.Equal([A], tracker.Update([A]));
        Assert.True(tracker.IsActive);
    }

    [Fact]
    public void DuplicateIds_AreCountedOnce()
    {
        var tracker = new AlarmTracker();
        Assert.Single(tracker.Update([A, A]));
        tracker.Acknowledge();
        Assert.False(tracker.IsActive);
        Assert.Empty(tracker.Active);
    }
}
