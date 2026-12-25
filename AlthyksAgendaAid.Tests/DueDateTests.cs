using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Xunit;

namespace AlthyksAgendaAid.Tests;

public class DueDateTests
{
    [Theory]
    [InlineData("2026-12-25", 2026, 12, 25, 0, 0)]
    [InlineData("2026-12-25 14:30", 2026, 12, 25, 14, 30)]
    [InlineData("  2026-12-25 00:05 ", 2026, 12, 25, 0, 5)]
    public void TryParse_AcceptsDateAndDateTime(string text, int y, int m, int d, int h, int min)
    {
        Assert.True(DueDateText.TryParse(text, out var due));
        Assert.Equal(new DateTime(y, m, d, h, min, 0), due);
    }

    [Theory]
    [InlineData("")]
    [InlineData("tomorrow")]
    [InlineData("2026-12-25 25:00")]
    [InlineData("25.12.2026")]
    [InlineData("2026-12-25 14:30:10")]
    public void TryParse_RejectsEverythingElse(string text) =>
        Assert.False(DueDateText.TryParse(text, out _));

    [Fact]
    public void Format_OmitsMidnight_ShowsOtherTimes()
    {
        Assert.Equal("2026-12-25", DueDateText.Format(new DateTime(2026, 12, 25)));
        Assert.Equal("2026-12-25 14:30", DueDateText.Format(new DateTime(2026, 12, 25, 14, 30, 0)));
        Assert.False(DueDateText.HasTime(new DateTime(2026, 12, 25)));
        Assert.True(DueDateText.HasTime(new DateTime(2026, 12, 25, 0, 1, 0)));
    }

    [Fact]
    public void LegacyDateOnly_IsDueFromStartOfThatDay()
    {
        var task = new TaskItem { DueDate = new DateTime(2026, 12, 25) };
        Assert.False(task.IsDueDateReached(new DateTime(2026, 12, 24, 23, 59, 59)));
        Assert.True(task.IsDueDateReached(new DateTime(2026, 12, 25, 0, 0, 0)));
        Assert.True(task.IsDueDateReached(new DateTime(2026, 12, 26, 8, 0, 0)));
    }

    [Fact]
    public void DueWithTime_BecomesDueAtThatMinute()
    {
        var task = new TaskItem { DueDate = new DateTime(2026, 12, 25, 14, 30, 0) };
        Assert.False(task.IsDueDateReached(new DateTime(2026, 12, 25, 14, 29, 59)));
        Assert.True(task.IsDueDateReached(new DateTime(2026, 12, 25, 14, 30, 0)));
    }

    [Fact]
    public void NoDueDate_IsNeverDue() =>
        Assert.False(new TaskItem().IsDueDateReached(DateTime.MaxValue));

    [Theory]
    [InlineData(2026, 12, 25, 0, 0)]
    [InlineData(2026, 12, 25, 14, 30)]
    public void Exchange_RoundTripsDueDate(int y, int m, int d, int h, int min)
    {
        var due = new DateTime(y, m, d, h, min, 0);
        var json = TaskExchange.ToJson(new TaskItem { Title = "Test", DueDate = due }, new List<string>());

        Assert.True(TaskExchange.TryParse(json, out var task, out _, out _));
        Assert.Equal(due, task.DueDate);
    }

    [Fact]
    public void Exchange_ImportsOlderDateOnlyExports()
    {
        Assert.True(TaskExchange.TryParse("{\"title\":\"Old\",\"due\":\"2026-12-25\"}", out var task, out _, out _));
        Assert.Equal(new DateTime(2026, 12, 25), task.DueDate);
    }
}
