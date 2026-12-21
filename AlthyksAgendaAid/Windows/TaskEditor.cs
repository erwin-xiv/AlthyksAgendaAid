using System;
using System.Globalization;
using System.Linq;
using AlthyksAgendaAid.Models;
using AlthyksAgendaAid.Services;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>Draft-based editor for creating or editing a single task.</summary>
public class TaskEditor
{
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly string[] UnitNames = ["day(s)", "week(s)", "month(s)"];
    private static readonly string[] DayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
    private static readonly string[] WeekNames = ["1st", "2nd", "3rd", "4th", "last"];

    private readonly TaskService tasks;
    private readonly TaskItem? existing;

    private string title;
    private string description;
    private Guid labelId;
    private bool isVisible;
    private bool hasDue;
    private string dueText;
    private bool repeats;
    private int unit;
    private int interval;
    private bool hasEnd;
    private string endText;
    private string timeText;
    private int dayOfWeek;
    private int weekOfMonth;

    public TaskEditor(TaskService tasks, TaskItem? existing)
    {
        this.tasks = tasks;
        this.existing = existing;

        title = existing?.Title ?? string.Empty;
        description = existing?.Description ?? string.Empty;
        labelId = existing?.LabelId ?? TaskLabel.NoneId;
        isVisible = existing is null || tasks.GetVisible(existing);
        hasDue = existing?.DueDate is not null;
        dueText = (existing?.DueDate ?? DateTime.Today).ToString(DateFormat, CultureInfo.InvariantCulture);
        repeats = existing?.Repetition is not null;
        unit = (int)(existing?.Repetition?.Unit ?? RepeatUnit.Days);
        interval = existing?.Repetition?.Interval ?? 1;
        hasEnd = existing?.Repetition?.EndDate is not null;
        timeText = FormatTime(existing?.Repetition?.TimeOfDay ?? RepetitionPattern.DefaultTime((RepeatUnit)unit));
        dayOfWeek = ToIndex(existing?.Repetition?.DayOfWeek ?? RepetitionPattern.DefaultDayOfWeek);
        weekOfMonth = (existing?.Repetition?.WeekOfMonth ?? 1) - 1;
        endText = (existing?.Repetition?.EndDate ?? DateTime.Today.AddMonths(1))
            .ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>Draws the editor; returns true once the editor should be closed.</summary>
    public bool Draw()
    {
        var close = false;


        // Captions sit in a fixed column to the left of their inputs.
        var column = ImGui.CalcTextSize("Description").X + ImGui.GetStyle().ItemSpacing.X * 2;

        Caption("Title", column);
        ImGui.InputText("##title", ref title, 128);

        Caption("Description", column);
        ImGui.InputTextMultiline("##description", ref description, 1024, new System.Numerics.Vector2(-1, 60));

        Caption("Label", column);
        if (ImGui.BeginCombo("##label", tasks.GetLabel(labelId).Name))
        {
            foreach (var label in tasks.AllLabels)
            {
                if (ImGui.Selectable(label.Name, label.Id == labelId))
                    labelId = label.Id;
            }

            ImGui.EndCombo();
        }

        ImGui.BeginDisabled(!tasks.IsLoggedIn);
        ImGui.Checkbox("Visible for this character (shown in the overview and counted)", ref isVisible);
        ImGui.EndDisabled();

        ImGui.Checkbox("Due date", ref hasDue);
        var dueValid = true;
        if (hasDue)
        {
            ImGui.SameLine();
            ImGui.SetNextItemWidth(110);
            ImGui.InputText("##due", ref dueText, 10);
            dueValid = TryParseDate(dueText, out _);
            if (!dueValid)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Red, $"expected {DateFormat}");
            }
        }

        ImGui.Checkbox("Repeat", ref repeats);
        var endValid = true;
        var timeValid = true;
        if (repeats)
        {
            ImGui.Text("Every");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(80);
            ImGui.InputInt("##interval", ref interval);
            interval = Math.Clamp(interval, 1, 999);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(100);
            var previousUnit = unit;
            if (ImGui.Combo("##unit", ref unit, UnitNames, UnitNames.Length) && unit != previousUnit)
            {
                // Switching the unit applies that unit's default time and day.
                timeText = FormatTime(RepetitionPattern.DefaultTime((RepeatUnit)unit));
                dayOfWeek = ToIndex(RepetitionPattern.DefaultDayOfWeek);
            }

            // Week patterns: day of week; month patterns: nth day of week. Every pattern needs a time.
            if (unit == (int)RepeatUnit.Months)
            {
                ImGui.Text("On the");
                ImGui.SameLine();
                ImGui.SetNextItemWidth(70);
                ImGui.Combo("##nth", ref weekOfMonth, WeekNames, WeekNames.Length);
                ImGui.SameLine();
                ImGui.SetNextItemWidth(110);
                ImGui.Combo("##dow", ref dayOfWeek, DayNames, DayNames.Length);
                ImGui.SameLine();
                ImGui.Text("of the month");
            }
            else if (unit == (int)RepeatUnit.Weeks)
            {
                ImGui.Text("On");
                ImGui.SameLine();
                ImGui.SetNextItemWidth(110);
                ImGui.Combo("##dow", ref dayOfWeek, DayNames, DayNames.Length);
            }

            ImGui.Text("At (UTC)");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(60);
            ImGui.InputText("##time", ref timeText, 5);
            timeValid = TryParseTime(timeText, out _);
            if (!timeValid)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Red, "expected HH:mm");
            }

            ImGui.Checkbox("End date", ref hasEnd);
            if (hasEnd)
            {
                ImGui.SameLine();
                ImGui.SetNextItemWidth(110);
                ImGui.InputText("##end", ref endText, 10);
                endValid = TryParseDate(endText, out _);
                if (!endValid)
                {
                    ImGui.SameLine();
                    ImGui.TextColored(Theme.Red, $"expected {DateFormat}");
                }
            }
        }

        ImGui.Separator();

        // Tasks without repetition belong to a character, so one has to be logged in to save them.
        var needsCharacter = !repeats && existing?.OwnerCharacterId is null && !tasks.IsLoggedIn;
        if (needsCharacter)
            ImGui.TextColored(Theme.Red, "Log in to a character to save a task without repetition.");

        var canSave = !string.IsNullOrWhiteSpace(title) && dueValid && endValid && timeValid && !needsCharacter;
        ImGui.BeginDisabled(!canSave);
        if (ImGui.Button("Save"))
        {
            Apply();
            close = true;
        }

        ImGui.EndDisabled();

        ImGui.SameLine();
        if (ImGui.Button("Cancel"))
            close = true;

        if (existing is not null)
        {
            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Red);
            var delete = ImGui.Button("Delete");
            ImGui.PopStyleColor();
            if (delete)
            {
                tasks.RemoveTask(existing);
                close = true;
            }
        }

        return close;
    }

    private static void Caption(string text, float column)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(text);
        ImGui.SameLine(column);
        ImGui.SetNextItemWidth(-1);
    }

    private void Apply()
    {
        var task = existing ?? tasks.AddTask(title);
        task.Title = title.Trim();
        task.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        task.LabelId = labelId;
        task.DueDate = hasDue && TryParseDate(dueText, out var due) ? due : null;
        task.Repetition = !repeats
            ? null
            : new RepetitionPattern
            {
                Unit = (RepeatUnit)unit,
                Interval = interval,
                TimeOfDay = TryParseTime(timeText, out var time) ? time : RepetitionPattern.DefaultTime((RepeatUnit)unit),
                DayOfWeek = FromIndex(dayOfWeek),
                WeekOfMonth = weekOfMonth + 1,
                EndDate = hasEnd && TryParseDate(endText, out var end) ? end : null,
            };

        tasks.UpdateOwnership(task);
        if (tasks.IsLoggedIn)
            tasks.SetVisible(task, isVisible);
        tasks.Save();
    }

    private static bool TryParseDate(string text, out DateTime date) =>
        DateTime.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static bool TryParseTime(string text, out TimeSpan time) =>
        TimeSpan.TryParseExact(text.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out time)
        && time < TimeSpan.FromHours(24);

    private static string FormatTime(TimeSpan time) => $"{time.Hours:00}:{time.Minutes:00}";

    // The day combo starts on Monday, System.DayOfWeek on Sunday.
    private static int ToIndex(DayOfWeek day) => ((int)day + 6) % 7;
    private static DayOfWeek FromIndex(int index) => (DayOfWeek)((index + 1) % 7);
}
