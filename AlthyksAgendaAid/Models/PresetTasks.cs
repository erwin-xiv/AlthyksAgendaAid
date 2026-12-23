using System;
using System.Collections.Generic;
using System.Linq;

namespace AlthyksAgendaAid.Models;

/// <summary>
/// Tasks that ship with the plugin. They use ids from a reserved range so that later versions can refer to,
/// update or extend them: every id starting with <see cref="IdPrefix"/> belongs to a preset task and must never be
/// used for anything else. New presets take the next free number; existing ones keep theirs.
/// </summary>
public static class PresetTasks
{
    /// <summary>Reserved id range of the preset tasks (the preset labels use ...-0000-000000000001 and up).</summary>
    public const string IdPrefix = "00000000-0000-0000-0001-";

    /// <summary>Bump when the definitions below change, so that existing installations pick the changes up.</summary>
    public const int Revision = 1;

    /// <param name="TitleKey">Translation key of the title; stored tasks keep the English text, see <see cref="Localization.Formatting.TaskTitle"/>.</param>
    public sealed record Definition(Guid Id, string TitleKey, Guid[] Labels, RepetitionPattern Repetition);

    public static Definition? Find(Guid id) => All.FirstOrDefault(d => d.Id == id);

    public static bool IsPresetId(Guid id) => id.ToString().StartsWith(IdPrefix, StringComparison.Ordinal);

    private static Guid IdOf(int number) => new($"{IdPrefix}{number:D12}");

    private static RepetitionPattern WeeklyTuesday() => new()
    {
        Unit = RepeatUnit.Weeks,
        Interval = 1,
        DayOfWeek = DayOfWeek.Tuesday,
        TimeOfDay = new TimeSpan(8, 0, 0),
    };

    private static RepetitionPattern WeeklySaturday() => new()
    {
        Unit = RepeatUnit.Weeks,
        Interval = 1,
        DayOfWeek = DayOfWeek.Saturday,
        TimeOfDay = new TimeSpan(20, 0, 0),
    };

    private static RepetitionPattern Daily() => new()
    {
        Unit = RepeatUnit.Days,
        Interval = 1,
        TimeOfDay = new TimeSpan(15, 0, 0),
    };

    public static IReadOnlyList<Definition> All { get; } =
    [
        // Weekly reset, Tuesday 08:00 ST.
        new(IdOf(1), "preset.task.1", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(2), "preset.task.2", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(3), "preset.task.3", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(4), "preset.task.4", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(5), "preset.task.5", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(6), "preset.task.6", [TaskLabel.CraftingId, TaskLabel.GatheringId], WeeklyTuesday()),
        new(IdOf(7), "preset.task.7", [], WeeklyTuesday()),
        new(IdOf(8), "preset.task.8", [TaskLabel.GoldSaucerId], WeeklyTuesday()),
        new(IdOf(13), "preset.task.13", [TaskLabel.DutyId], WeeklyTuesday()),

        // Weekly reset, Saturday 20:00 ST.
        new(IdOf(9), "preset.task.9", [TaskLabel.GoldSaucerId], WeeklySaturday()),

        // Daily reset, 15:00 ST.
        new(IdOf(10), "preset.task.10", [], Daily()),
        new(IdOf(11), "preset.task.11", [TaskLabel.DutyId], Daily()),
        new(IdOf(12), "preset.task.12", [], Daily()),
    ];
}
