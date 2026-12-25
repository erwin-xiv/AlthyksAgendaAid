using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Localization;
using System.Linq;
using System.Globalization;
using Newtonsoft.Json;

namespace AlthyksAgendaAid.Models;

/// <summary>
/// JSON interchange format for tasks (clipboard export/import). It carries only what is needed to recreate an
/// identical task: no id, owner or per-character progress, and only the repetition fields that apply.
/// </summary>
public static class TaskExchange
{
    private const string DateFormat = "yyyy-MM-dd";

    private static readonly JsonSerializerSettings Settings = new()
    {
        TypeNameHandling = TypeNameHandling.None,
        NullValueHandling = NullValueHandling.Ignore,
        Formatting = Newtonsoft.Json.Formatting.None,
    };

    private sealed class TaskDto
    {
        [JsonProperty("title")] public string? Title { get; set; }
        [JsonProperty("description")] public string? Description { get; set; }
        [JsonProperty("labels")] public List<string>? Labels { get; set; }
        [JsonProperty("due")] public string? Due { get; set; }
        [JsonProperty("alarm")] public bool? Alarm { get; set; }
        [JsonProperty("repeat")] public RepeatDto? Repeat { get; set; }
    }

    private sealed class RepeatDto
    {
        [JsonProperty("unit")] public string? Unit { get; set; }
        [JsonProperty("every")] public int Every { get; set; } = 1;
        [JsonProperty("time")] public string? Time { get; set; }
        [JsonProperty("day")] public string? Day { get; set; }
        [JsonProperty("week")] public int? Week { get; set; }
        [JsonProperty("end")] public string? End { get; set; }
        [JsonProperty("dueBefore")] public string? DueBefore { get; set; }
    }

    public static string ToJson(TaskItem task, IEnumerable<string> labelNames)
    {
        var dto = new TaskDto
        {
            Title = Localization.Formatting.TaskTitle(task),
            Description = string.IsNullOrWhiteSpace(task.Description) ? null : task.Description,
            Labels = labelNames.Any() ? labelNames.ToList() : null,
            Due = task.DueDate is { } due ? DueDateText.Format(due) : null,
            Alarm = task.Alarm ? true : null,
        };

        if (task.Repetition is { } r)
        {
            dto.Repeat = new RepeatDto
            {
                Unit = r.Unit.ToString().ToLowerInvariant(),
                Every = r.Interval,
                Time = $"{r.TimeOfDay.Hours:00}:{r.TimeOfDay.Minutes:00}",
                Day = r.Unit == RepeatUnit.Days ? null : r.DayOfWeek.ToString(),
                Week = r.Unit == RepeatUnit.Months ? r.WeekOfMonth : null,
                End = r.EndDate?.ToString(DateFormat, CultureInfo.InvariantCulture),
                DueBefore = r.DueLeadAmount > 0 ? RepetitionPattern.FormatLead(r.DueLeadAmount, r.DueLeadUnit) : null,
            };
        }

        return JsonConvert.SerializeObject(dto, Settings);
    }

    /// <summary>Parses clipboard text; the label comes back by name and has to be resolved by the caller.</summary>
    public static bool TryParse(string? json, out TaskItem task, out List<string> labelNames, out string error)
    {
        task = new TaskItem();
        labelNames = [];
        error = string.Empty;

        TaskDto? dto;
        try
        {
            dto = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<TaskDto>(json, Settings);
        }
        catch (JsonException)
        {
            dto = null;
        }

        if (dto is null || string.IsNullOrWhiteSpace(dto.Title))
        {
            error = Loc.T("import.not_a_task");
            return false;
        }

        task.Title = dto.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description;
        foreach (var name in dto.Labels ?? [])
        {
            if (!string.IsNullOrWhiteSpace(name) && !labelNames.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase))
                labelNames.Add(name.Trim());
        }

        task.Alarm = dto.Alarm == true;

        if (dto.Due is not null)
        {
            if (!DueDateText.TryParse(dto.Due, out var due))
            {
                error = Loc.T("import.bad_due", dto.Due);
                return false;
            }

            task.DueDate = due;
        }

        if (dto.Repeat is { } r)
        {
            if (!Enum.TryParse<RepeatUnit>(r.Unit, true, out var unit) || !Enum.IsDefined(unit))
            {
                error = Loc.T("import.bad_unit", r.Unit);
                return false;
            }

            if (r.Every is < 1 or > 999)
            {
                error = Loc.T("import.bad_interval");
                return false;
            }

            var pattern = new RepetitionPattern
            {
                Unit = unit,
                Interval = r.Every,
                TimeOfDay = RepetitionPattern.DefaultTime(unit),
            };

            if (r.Time is not null)
            {
                if (!TimeSpan.TryParseExact(r.Time.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out var time)
                    || time >= TimeSpan.FromHours(24))
                {
                    error = Loc.T("import.bad_time", r.Time);
                    return false;
                }

                pattern.TimeOfDay = time;
            }

            if (unit != RepeatUnit.Days && r.Day is not null)
            {
                if (!Enum.TryParse<DayOfWeek>(r.Day, true, out var day) || !Enum.IsDefined(day))
                {
                    error = Loc.T("import.bad_day", r.Day);
                    return false;
                }

                pattern.DayOfWeek = day;
            }

            if (unit == RepeatUnit.Months && r.Week is { } week)
            {
                if (week is < 1 or > 5)
                {
                    error = Loc.T("import.bad_week");
                    return false;
                }

                pattern.WeekOfMonth = week;
            }

            if (r.End is not null)
            {
                if (!TryParseDate(r.End, out var end))
                {
                    error = Loc.T("import.bad_end", r.End);
                    return false;
                }

                pattern.EndDate = end;
            }

            if (r.DueBefore is not null)
            {
                if (!RepetitionPattern.TryParseLead(r.DueBefore, out var amount, out var leadUnit))
                {
                    error = Loc.T("import.bad_due_before", r.DueBefore);
                    return false;
                }

                pattern.DueLeadAmount = amount;
                pattern.DueLeadUnit = leadUnit;
            }

            task.Repetition = pattern;
        }

        return true;
    }

    private static bool TryParseDate(string text, out DateTime date) =>
        DateTime.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
