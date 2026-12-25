using FFXIVClientStructs.FFXIV.Client.UI;

namespace AlthyksAgendaAid.Services;

/// <summary>
/// Plays one of the game's interface sound effects. Sounds are addressed by the number used in chat text,
/// <c>&lt;se.1&gt;</c> to <c>&lt;se.16&gt;</c>; the game's internal sound effect ids are offset from these.
/// </summary>
public static unsafe class AlarmSound
{
    /// <summary>The chat sound number (<c>&lt;se.N&gt;</c>) used for alarms.</summary>
    public const uint DefaultNumber = 6;

    public const uint MinNumber = 1;
    public const uint MaxNumber = 16;

    /// <summary>Internal sound effect id of <c>&lt;se.1&gt;</c> minus one: <c>&lt;se.N&gt;</c> is internal id N + 36.</summary>
    public const uint ChatNumberOffset = 36;

    /// <summary>Plays <c>&lt;se.N&gt;</c>; must be called on the framework (main) thread.</summary>
    public static void Play(uint number = DefaultNumber) => PlayRaw(number + ChatNumberOffset);

    /// <summary>Plays an internal sound effect id directly (testing aid); the game applies its own volume.</summary>
    public static void PlayRaw(uint id)
    {
        try
        {
            UIGlobals.PlaySoundEffect(id);
        }
        catch (System.Exception ex)
        {
            Plugin.Log.Error(ex, "Playing sound effect {Id} failed.", id);
        }
    }
}
