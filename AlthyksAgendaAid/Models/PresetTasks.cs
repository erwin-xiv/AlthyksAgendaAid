using System;
using System.Collections.Generic;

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

    public sealed record Definition(Guid Id, string Title, Guid[] Labels, RepetitionPattern Repetition);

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
        new(IdOf(1), "Savage Raid reward eligibility", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(2), "Alliance Raid reward eligibility", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(3), "Blue Mage: Masked Carnivale Weekly Targets", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(4), "Wondrous Trails journal", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(5), "Faux Hollows availability", [TaskLabel.DutyId], WeeklyTuesday()),
        new(IdOf(6), "Custom Deliveries", [TaskLabel.CraftingId, TaskLabel.GatheringId], WeeklyTuesday()),
        new(IdOf(7), "Doman Enclave Reconstruction Effort donation", [], WeeklyTuesday()),
        new(IdOf(8), "Fashion Report", [TaskLabel.GoldSaucerId], WeeklyTuesday()),
        new(IdOf(13), "Weekly Hunt targets", [TaskLabel.DutyId], WeeklyTuesday()),

        // Weekly reset, Saturday 20:00 ST.
        new(IdOf(9), "Jumbo Cactpot", [TaskLabel.GoldSaucerId], WeeklySaturday()),

        // Daily reset, 15:00 ST.
        new(IdOf(10), "Allied Society daily quests", [], Daily()),
        new(IdOf(11), "Duty Roulette daily bonuses", [TaskLabel.DutyId], Daily()),
        new(IdOf(12), "Frontline duty bonus", [], Daily()),
    ];
}
