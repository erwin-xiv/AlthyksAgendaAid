using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Newtonsoft.Json;
using Xunit;

namespace AlthyksAgendaAid.Tests;

/// <summary>
/// Data saved by v1.1.0.0 (before due times, lead times and alarms) must load unchanged. Dalamud stores the plugin
/// configuration with type names, which the fixtures mimic; <c>Configuration</c> itself cannot be loaded in tests, so
/// its task and progress parts are checked.
/// </summary>
public class ConfigCompatibilityTests
{
    private static readonly JsonSerializerSettings DalamudStyle = new()
    {
        TypeNameHandling = TypeNameHandling.Objects,
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
    };

    private const string OldTasks = """
        [
          {
            "$type": "AlthyksAgendaAid.Models.TaskItem, AlthyksAgendaAid",
            "Id": "5f1b6a2e-0000-4000-8000-000000000001",
            "Title": "Old one-time task",
            "Description": null,
            "LabelIds": [],
            "DueDate": "2026-12-25T00:00:00",
            "Repetition": null,
            "OwnerCharacterId": 18014398509481984,
            "PresetRevision": 0
          },
          {
            "$type": "AlthyksAgendaAid.Models.TaskItem, AlthyksAgendaAid",
            "Id": "5f1b6a2e-0000-4000-8000-000000000002",
            "Title": "Old repeating task",
            "Description": null,
            "LabelIds": [],
            "DueDate": null,
            "Repetition": {
              "$type": "AlthyksAgendaAid.Models.RepetitionPattern, AlthyksAgendaAid",
              "Unit": 0,
              "Interval": 1,
              "EndDate": null,
              "TimeOfDay": "15:00:00",
              "DayOfWeek": 2,
              "WeekOfMonth": 1
            },
            "OwnerCharacterId": null,
            "PresetRevision": 0
          }
        ]
        """;

    [Fact]
    public void OldDateOnlyDueDate_StillMeansStartOfThatDay()
    {
        var tasks = JsonConvert.DeserializeObject<List<TaskItem>>(OldTasks, DalamudStyle)!;
        var task = tasks[0];

        Assert.Equal(new DateTime(2026, 12, 25), task.DueDate);
        Assert.False(task.IsDueDateReached(new DateTime(2026, 12, 24, 23, 59, 0)));
        Assert.True(task.IsDueDateReached(new DateTime(2026, 12, 25, 0, 0, 0)));
        Assert.False(task.Alarm);
    }

    [Fact]
    public void OldRepeatingTask_HasNoLeadTimeAndNoAlarm()
    {
        var tasks = JsonConvert.DeserializeObject<List<TaskItem>>(OldTasks, DalamudStyle)!;
        var task = tasks[1];

        Assert.NotNull(task.Repetition);
        Assert.Equal(0, task.Repetition!.DueLeadAmount);
        Assert.Equal(TimeSpan.Zero, task.Repetition.DueLead);
        Assert.False(task.Repetition.IsInDueWindow(new DateTime(2026, 12, 25, 14, 59, 0, DateTimeKind.Utc)));
        Assert.False(task.Alarm);
        Assert.Equal(new DateTime(2026, 12, 25, 15, 0, 0, DateTimeKind.Utc),
            task.Repetition.NextOccurrence(new DateTime(2026, 12, 25, 14, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void OldProgress_LoadsUnchanged()
    {
        const string json = """
            {
              "18014398509481984": {
                "5f1b6a2e-0000-4000-8000-000000000001": { "State": 2, "LastCompleted": "2026-12-20T10:00:00Z", "Visible": false }
              }
            }
            """;
        var progress = JsonConvert.DeserializeObject<Dictionary<ulong, Dictionary<Guid, TaskProgress>>>(json)!;
        var entry = progress[18014398509481984][Guid.Parse("5f1b6a2e-0000-4000-8000-000000000001")];

        Assert.Equal(TaskState.Done, entry.State);
        Assert.False(entry.Visible);
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc), entry.LastCompleted!.Value.ToUniversalTime());
    }

    [Fact]
    public void SavedTaskWithNewFields_RoundTrips()
    {
        var task = new TaskItem
        {
            Title = "New",
            DueDate = new DateTime(2026, 12, 25, 14, 30, 0),
            Alarm = true,
            Repetition = new RepetitionPattern { DueLeadAmount = 2, DueLeadUnit = LeadUnit.Hours },
        };

        var restored = JsonConvert.DeserializeObject<TaskItem>(JsonConvert.SerializeObject(task, DalamudStyle), DalamudStyle)!;
        Assert.Equal(task.DueDate, restored.DueDate);
        Assert.True(restored.Alarm);
        Assert.Equal(2, restored.Repetition!.DueLeadAmount);
        Assert.Equal(LeadUnit.Hours, restored.Repetition.DueLeadUnit);
    }
}

public class ComputedPropertySerializationTests
{
    private static readonly JsonSerializerSettings DalamudStyle = new()
    {
        TypeNameHandling = TypeNameHandling.Objects,
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
    };

    [Fact]
    public void ComputedProperties_AreNotSaved()
    {
        var pattern = new RepetitionPattern { Interval = 3, DueLeadAmount = 2, DueLeadUnit = LeadUnit.Hours };
        var json = JsonConvert.SerializeObject(pattern, DalamudStyle);

        Assert.DoesNotContain("\"DueLead\"", json);
        Assert.DoesNotContain("\"Cadence\"", json);
        Assert.Contains("\"DueLeadAmount\"", json);
        Assert.Contains("\"DueLeadUnit\"", json);
    }

    [Fact]
    public void ConfigSavedWithComputedProperties_StillLoads()
    {
        // The previous build wrote the computed values as well.
        const string json = """
            {
              "$type": "AlthyksAgendaAid.Models.RepetitionPattern, AlthyksAgendaAid",
              "Unit": 1, "Interval": 3, "EndDate": null, "TimeOfDay": "08:00:00", "DayOfWeek": 2,
              "WeekOfMonth": 1, "DueLeadAmount": 2, "DueLeadUnit": 1,
              "DueLead": "02:00:00", "Cadence": 4
            }
            """;
        var pattern = JsonConvert.DeserializeObject<RepetitionPattern>(json, DalamudStyle)!;

        Assert.Equal(TimeSpan.FromHours(2), pattern.DueLead);
        Assert.Equal(RepetitionCategory.Custom, pattern.Cadence);
    }
}
