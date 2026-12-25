using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Xunit;

namespace AlthyksAgendaAid.Tests;

public class AlarmFlagTests
{
    [Fact]
    public void Alarm_DefaultsToOff() => Assert.False(new TaskItem().Alarm);

    [Fact]
    public void Exchange_RoundTripsAlarm()
    {
        var json = TaskExchange.ToJson(new TaskItem { Title = "A", Alarm = true }, new List<string>());
        Assert.Contains("\"alarm\":true", json);

        Assert.True(TaskExchange.TryParse(json, out var task, out _, out _));
        Assert.True(task.Alarm);
    }

    [Fact]
    public void Exchange_WithoutAlarm_OmitsFieldAndImportsAsOff()
    {
        var json = TaskExchange.ToJson(new TaskItem { Title = "B" }, new List<string>());
        Assert.DoesNotContain("alarm", json);

        Assert.True(TaskExchange.TryParse(json, out var task, out _, out _));
        Assert.False(task.Alarm);
    }

    [Fact]
    public void Exchange_ExplicitFalseAlarm_ImportsAsOff()
    {
        Assert.True(TaskExchange.TryParse("{\"title\":\"C\",\"alarm\":false}", out var task, out _, out _));
        Assert.False(task.Alarm);
    }
}
