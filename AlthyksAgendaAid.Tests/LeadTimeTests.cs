using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Xunit;

namespace AlthyksAgendaAid.Tests;

public class LeadTimeTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0, int s = 0) =>
        new(y, m, d, h, min, s, DateTimeKind.Utc);

    private static RepetitionPattern Daily(int hour = 15) =>
        new() { Unit = RepeatUnit.Days, Interval = 1, TimeOfDay = new TimeSpan(hour, 0, 0) };

    // ---- NextOccurrence -----------------------------------------------------------------------

    [Fact]
    public void Next_Daily_BeforeTodaysTime_ReturnsToday() =>
        Assert.Equal(Utc(2026, 12, 25, 15), Daily().NextOccurrence(Utc(2026, 12, 25, 14, 59)));

    [Fact]
    public void Next_Daily_AtOccurrence_ReturnsTomorrow_StrictlyAfter() =>
        Assert.Equal(Utc(2026, 12, 26, 15), Daily().NextOccurrence(Utc(2026, 12, 25, 15)));

    [Fact]
    public void Next_Weekly_ReturnsNextConfiguredWeekday()
    {
        // 2026-12-25 is a Friday; the next Tuesday 08:00 is 2026-12-29.
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Weeks, Interval = 1, DayOfWeek = DayOfWeek.Tuesday, TimeOfDay = new TimeSpan(8, 0, 0),
        };
        Assert.Equal(Utc(2026, 12, 29, 8), pattern.NextOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void Next_Monthly_FirstTuesday_RollsOverToNextMonth()
    {
        // December's first Tuesday (the 1st) has passed; January 2027's is the 5th.
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Months, Interval = 1, WeekOfMonth = 1, DayOfWeek = DayOfWeek.Tuesday,
            TimeOfDay = new TimeSpan(15, 0, 0),
        };
        Assert.Equal(Utc(2027, 1, 5, 15), pattern.NextOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void Next_EveryThreeDays_IsConsistentWithLatest()
    {
        var pattern = new RepetitionPattern { Unit = RepeatUnit.Days, Interval = 3, TimeOfDay = TimeSpan.Zero };
        var now = Utc(2026, 12, 25, 12);
        var latest = pattern.LatestOccurrence(now)!.Value;
        Assert.Equal(latest.AddDays(3), pattern.NextOccurrence(now));
    }

    [Fact]
    public void Next_RespectsEndDate()
    {
        var pattern = Daily();
        pattern.EndDate = Utc(2026, 12, 25);
        Assert.Equal(Utc(2026, 12, 25, 15), pattern.NextOccurrence(Utc(2026, 12, 25, 12)));
        Assert.Null(pattern.NextOccurrence(Utc(2026, 12, 25, 16)));
    }

    // ---- Lead time / due window ---------------------------------------------------------------

    [Fact]
    public void Window_NoLead_IsNeverDue()
    {
        Assert.False(Daily().IsInDueWindow(Utc(2026, 12, 25, 14, 59)));
    }

    [Theory]
    [InlineData(30, LeadUnit.Minutes, 14, 29, 59, false)]
    [InlineData(30, LeadUnit.Minutes, 14, 30, 0, true)]
    [InlineData(2, LeadUnit.Hours, 12, 59, 59, false)]
    [InlineData(2, LeadUnit.Hours, 13, 0, 0, true)]
    [InlineData(2, LeadUnit.Hours, 14, 59, 59, true)]
    public void Window_Daily_StartsExactlyLeadBeforeReset(int amount, LeadUnit unit, int h, int m, int s, bool expected)
    {
        var pattern = Daily();
        pattern.DueLeadAmount = amount;
        pattern.DueLeadUnit = unit;
        Assert.Equal(expected, pattern.IsInDueWindow(Utc(2026, 12, 25, h, m, s)));
    }

    [Fact]
    public void Window_Days_CanSpanMidnight()
    {
        // Weekly on Tuesday 08:00 with 1 day lead: due from Monday 08:00.
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Weeks, Interval = 1, DayOfWeek = DayOfWeek.Tuesday, TimeOfDay = new TimeSpan(8, 0, 0),
            DueLeadAmount = 1, DueLeadUnit = LeadUnit.Days,
        };
        Assert.False(pattern.IsInDueWindow(Utc(2026, 12, 28, 7, 59)));
        Assert.True(pattern.IsInDueWindow(Utc(2026, 12, 28, 8, 0)));
    }

    [Fact]
    public void Window_ClearsRightAfterReset_AndReturnsForTheNextOne()
    {
        var pattern = Daily();
        pattern.DueLeadAmount = 1;
        pattern.DueLeadUnit = LeadUnit.Hours;

        Assert.True(pattern.IsInDueWindow(Utc(2026, 12, 25, 14, 59)));
        // At 15:00 the occurrence has happened (reset), the next one is a day away.
        Assert.False(pattern.IsInDueWindow(Utc(2026, 12, 25, 15, 0)));
        Assert.False(pattern.IsInDueWindow(Utc(2026, 12, 26, 13, 59)));
        Assert.True(pattern.IsInDueWindow(Utc(2026, 12, 26, 14, 0)));
    }

    [Fact]
    public void Window_LeadLongerThanPeriod_IsAlwaysDue()
    {
        var pattern = Daily();
        pattern.DueLeadAmount = 2;
        pattern.DueLeadUnit = LeadUnit.Days;
        Assert.True(pattern.IsInDueWindow(Utc(2026, 12, 25, 15, 0)));
        Assert.True(pattern.IsInDueWindow(Utc(2026, 12, 25, 3, 0)));
    }

    [Fact]
    public void Window_AfterEndDate_IsNeverDue()
    {
        var pattern = Daily();
        pattern.EndDate = Utc(2026, 12, 25);
        pattern.DueLeadAmount = 1;
        pattern.DueLeadUnit = LeadUnit.Hours;
        Assert.False(pattern.IsInDueWindow(Utc(2026, 12, 26, 14, 30)));
    }

    // ---- Text form / exchange -----------------------------------------------------------------

    [Theory]
    [InlineData("30m", 30, LeadUnit.Minutes)]
    [InlineData("2h", 2, LeadUnit.Hours)]
    [InlineData(" 1D ", 1, LeadUnit.Days)]
    public void TryParseLead_Accepts(string text, int amount, LeadUnit unit)
    {
        Assert.True(RepetitionPattern.TryParseLead(text, out var a, out var u));
        Assert.Equal((amount, unit), (a, u));
    }

    [Theory]
    [InlineData("")]
    [InlineData("h")]
    [InlineData("0m")]
    [InlineData("-5m")]
    [InlineData("5x")]
    [InlineData("10000m")]
    [InlineData("1.5h")]
    public void TryParseLead_Rejects(string text) =>
        Assert.False(RepetitionPattern.TryParseLead(text, out _, out _));

    [Fact]
    public void Exchange_RoundTripsLead()
    {
        var task = new TaskItem { Title = "Lead", Repetition = Daily() };
        task.Repetition.DueLeadAmount = 90;
        task.Repetition.DueLeadUnit = LeadUnit.Minutes;

        var json = TaskExchange.ToJson(task, new List<string>());
        Assert.True(TaskExchange.TryParse(json, out var imported, out _, out _));
        Assert.Equal(90, imported.Repetition!.DueLeadAmount);
        Assert.Equal(LeadUnit.Minutes, imported.Repetition.DueLeadUnit);
    }

    [Fact]
    public void Exchange_WithoutLead_OmitsField()
    {
        var json = TaskExchange.ToJson(new TaskItem { Title = "Plain", Repetition = Daily() }, new List<string>());
        Assert.DoesNotContain("dueBefore", json);
    }
}

public class CompletionClampTests
{
    private static DateTime Utc(int d, int h) => new(2026, 12, d, h, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CompletionInTheFuture_IsSetBackToNow()
    {
        var progress = new TaskProgress { LastCompleted = Utc(26, 12) };
        Assert.True(progress.ClampLastCompleted(Utc(25, 12)));
        Assert.Equal(Utc(25, 12), progress.LastCompleted);
    }

    [Theory]
    [InlineData(25, 12)]
    [InlineData(24, 3)]
    public void CompletionNotInTheFuture_IsKept(int day, int hour)
    {
        var progress = new TaskProgress { LastCompleted = Utc(day, hour) };
        Assert.False(progress.ClampLastCompleted(Utc(25, 12)));
        Assert.Equal(Utc(day, hour), progress.LastCompleted);
    }

    [Fact]
    public void NeverCompleted_StaysNull()
    {
        var progress = new TaskProgress();
        Assert.False(progress.ClampLastCompleted(Utc(25, 12)));
        Assert.Null(progress.LastCompleted);
    }
}
