using System;
using System.Globalization;

namespace AlthyksAgendaAid.Models;

/// <summary>
/// Text form of a task's due date and time (local time). A date without time (including all due dates saved before
/// times existed) means 00:00, so such tasks become due at the start of that day, exactly as before.
/// </summary>
public static class DueDateText
{
    public const string DateFormat = "yyyy-MM-dd";
    public const string DateTimeFormat = "yyyy-MM-dd HH:mm";

    private static readonly string[] Formats = [DateTimeFormat, DateFormat];

    public static bool TryParse(string? text, out DateTime due) =>
        DateTime.TryParseExact(text?.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out due);

    /// <summary>Date only when the time is midnight, otherwise date and time.</summary>
    public static string Format(DateTime due) =>
        due.TimeOfDay == TimeSpan.Zero
            ? due.ToString(DateFormat, CultureInfo.InvariantCulture)
            : due.ToString(DateTimeFormat, CultureInfo.InvariantCulture);

    public static bool HasTime(DateTime due) => due.TimeOfDay != TimeSpan.Zero;
}
