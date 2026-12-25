using System;
using AlthyksAgendaAid.Models;
using Xunit;

namespace AlthyksAgendaAid.Tests;

/// <summary>Safety net for the existing occurrence logic, before due times and lead times build on it.</summary>
public class RepetitionPatternTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0) =>
        new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public void Daily_BeforeTodaysTime_ReturnsYesterday()
    {
        var pattern = new RepetitionPattern { Unit = RepeatUnit.Days, Interval = 1, TimeOfDay = new TimeSpan(15, 0, 0) };
        Assert.Equal(Utc(2026, 12, 24, 15), pattern.LatestOccurrence(Utc(2026, 12, 25, 14, 59)));
    }

    [Fact]
    public void Daily_AtTodaysTime_ReturnsToday()
    {
        var pattern = new RepetitionPattern { Unit = RepeatUnit.Days, Interval = 1, TimeOfDay = new TimeSpan(15, 0, 0) };
        Assert.Equal(Utc(2026, 12, 25, 15), pattern.LatestOccurrence(Utc(2026, 12, 25, 15)));
    }

    [Fact]
    public void Weekly_ReturnsMostRecentConfiguredWeekday()
    {
        // 2026-12-25 is a Friday; the latest Tuesday 08:00 is 2026-12-22.
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Weeks, Interval = 1, DayOfWeek = DayOfWeek.Tuesday, TimeOfDay = new TimeSpan(8, 0, 0),
        };
        Assert.Equal(Utc(2026, 12, 22, 8), pattern.LatestOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void Monthly_FirstTuesday()
    {
        // First Tuesday of December 2026 is the 1st.
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Months, Interval = 1, WeekOfMonth = 1, DayOfWeek = DayOfWeek.Tuesday,
            TimeOfDay = new TimeSpan(15, 0, 0),
        };
        Assert.Equal(Utc(2026, 12, 1, 15), pattern.LatestOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void EndDate_DayItself_StillCounts()
    {
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Days, Interval = 1, TimeOfDay = new TimeSpan(15, 0, 0), EndDate = Utc(2026, 12, 24),
        };
        Assert.Equal(Utc(2026, 12, 24, 15), pattern.LatestOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void EndDate_LongPassed_YieldsNoOccurrence()
    {
        // Characterisation: the search only looks back about one interval, so a pattern that ended earlier
        // than that reports no occurrence at all (and thus never resets a Done task again).
        var pattern = new RepetitionPattern
        {
            Unit = RepeatUnit.Days, Interval = 1, TimeOfDay = new TimeSpan(15, 0, 0), EndDate = Utc(2026, 12, 20),
        };
        Assert.Null(pattern.LatestOccurrence(Utc(2026, 12, 25, 12)));
    }

    [Fact]
    public void Interval_EveryThreeDays_IsAnchoredToEpoch()
    {
        var pattern = new RepetitionPattern { Unit = RepeatUnit.Days, Interval = 3, TimeOfDay = TimeSpan.Zero };
        var latest = pattern.LatestOccurrence(Utc(2026, 12, 25, 12));
        Assert.NotNull(latest);
        Assert.Equal(0, (latest!.Value - Utc(2000, 1, 3)).Days % 3);
        Assert.True(Utc(2026, 12, 25, 12) - latest.Value < TimeSpan.FromDays(3));
    }
}
