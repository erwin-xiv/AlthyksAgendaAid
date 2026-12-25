using System;
using System.Globalization;

namespace AlthyksAgendaAid.Services;

/// <summary>
/// The plugin's source of time. All due, reset and alarm logic reads it instead of <see cref="DateTime"/> directly,
/// so that <c>/agenda debugtime</c> can shift it for testing. The offset is never saved.
/// </summary>
public static class Clock
{
    /// <summary>Offset applied to the real time; zero in normal operation.</summary>
    public static TimeSpan Offset { get; private set; }

    public static bool IsShifted => Offset != TimeSpan.Zero;

    public static DateTime UtcNow => DateTime.UtcNow + Offset;

    public static DateTime Now => DateTime.Now + Offset;

    public static void Reset() => Offset = TimeSpan.Zero;

    /// <summary>Moves the clock relative to its current reading.</summary>
    public static void Shift(TimeSpan delta) => Offset += delta;

    /// <summary>Sets the clock so that it currently reads <paramref name="localTime"/>.</summary>
    public static void SetLocal(DateTime localTime) => Offset = localTime - DateTime.Now;

    /// <summary>
    /// Parses a debugtime argument: a relative shift like <c>+90m</c>, <c>-2h</c>, <c>+1d</c>, or an absolute local
    /// time like <c>2026-12-26 14:00</c> (or just a date, meaning 00:00). Returns false for anything else.
    /// </summary>
    public static bool TryApply(string text, out string error)
    {
        error = string.Empty;
        text = text.Trim();

        if (text.Length >= 2 && (text[0] == '+' || text[0] == '-') && char.IsAsciiLetter(text[^1]))
        {
            var sign = text[0] == '-' ? -1 : 1;
            if (double.TryParse(text.AsSpan(1, text.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out var amount)
                && amount >= 0)
            {
                TimeSpan? delta = char.ToLowerInvariant(text[^1]) switch
                {
                    'm' => TimeSpan.FromMinutes(amount),
                    'h' => TimeSpan.FromHours(amount),
                    'd' => TimeSpan.FromDays(amount),
                    _ => null,
                };

                if (delta is { } d)
                {
                    Shift(sign * d);
                    return true;
                }
            }
        }
        else if (DateTime.TryParseExact(text, ["yyyy-MM-dd HH:mm", "yyyy-MM-dd"], CultureInfo.InvariantCulture,
                     DateTimeStyles.None, out var local))
        {
            SetLocal(local);
            return true;
        }

        error = "Use +90m, -2h, +1d, 'yyyy-MM-dd HH:mm' or 'off'.";
        return false;
    }
}
