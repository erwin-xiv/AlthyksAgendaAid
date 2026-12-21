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

    private string title = string.Empty;
    private string description = string.Empty;
    private Guid labelId;
    private bool isVisible;
    private bool hasDue;
    private string dueText = string.Empty;
    private bool repeats;
    private int unit;
    private int interval;
    private bool hasEnd;
    private string endText = string.Empty;
    private string timeText = string.Empty;
    private int dayOfWeek;
    private int weekOfMonth;
    private string? importError;

    /// <summary>Label name from an import that does not exist yet; it is only created when the task is saved.</summary>
    private string? pendingLabelName;

    public TaskEditor(TaskService tasks, TaskItem? existing)
    {
        this.tasks = tasks;
        this.existing = existing;

        LoadDraft(existing);
        isVisible = existing is null || tasks.GetVisible(existing);
    }

    /// <summary>Fills all form fields (except the per-character visibility) from a task.</summary>
    private void LoadDraft(TaskItem? source)
    {
        title = source?.Title ?? string.Empty;
        description = source?.Description ?? string.Empty;
        labelId = source?.LabelId ?? TaskLabel.NoneId;
        hasDue = source?.DueDate is not null;
        dueText = (source?.DueDate ?? DateTime.Today).ToString(DateFormat, CultureInfo.InvariantCulture);
        repeats = source?.Repetition is not null;
        unit = (int)(source?.Repetition?.Unit ?? RepeatUnit.Days);
        interval = source?.Repetition?.Interval ?? 1;
        hasEnd = source?.Repetition?.EndDate is not null;
        timeText = FormatTime(source?.Repetition?.TimeOfDay ?? RepetitionPattern.DefaultTime((RepeatUnit)unit));
        dayOfWeek = ToIndex(source?.Repetition?.DayOfWeek ?? RepetitionPattern.DefaultDayOfWeek);
        weekOfMonth = (source?.Repetition?.WeekOfMonth ?? 1) - 1;
        endText = (source?.Repetition?.EndDate ?? DateTime.Today.AddMonths(1))
            .ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>A task (not added to the list) holding the values currently entered in the form.</summary>
    private TaskItem BuildDraft() => new()
    {
        Title = title.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        LabelId = labelId,
        DueDate = hasDue && TryParseDate(dueText, out var due) ? due : null,
        Repetition = !repeats
            ? null
            : new RepetitionPattern
            {
                Unit = (RepeatUnit)unit,
                Interval = interval,
                TimeOfDay = TryParseTime(timeText, out var time) ? time : RepetitionPattern.DefaultTime((RepeatUnit)unit),
                DayOfWeek = FromIndex(dayOfWeek),
                WeekOfMonth = weekOfMonth + 1,
                EndDate = hasEnd && TryParseDate(endText, out var end) ? end : null,
            },
    };

    private void ExportToClipboard() =>
        ImGui.SetClipboardText(TaskExchange.ToJson(
            BuildDraft(),
            pendingLabelName ?? (labelId == TaskLabel.NoneId ? null : tasks.GetLabel(labelId).Name)));

    private void ImportFromClipboard()
    {
        if (!TaskExchange.TryParse(ImGui.GetClipboardText(), out var imported, out var labelName, out var error))
        {
            importError = error;
            return;
        }

        importError = null;

        // Match the label by name. An unknown label is only remembered here and created when the task is saved,
        // so cancelling the dialog leaves no label behind.
        var known = labelName is null
            ? tasks.GetLabel(TaskLabel.NoneId)
            : FindLabel(labelName);
        imported.LabelId = known?.Id ?? TaskLabel.NoneId;

        LoadDraft(imported);
        pendingLabelName = known is null ? labelName : null;
    }

    private TaskLabel? FindLabel(string name) =>
        tasks.AllLabels.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));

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
        if (ImGui.BeginCombo("##label", pendingLabelName is null ? tasks.GetLabel(labelId).Name : $"{pendingLabelName} (new)"))
        {
            foreach (var label in tasks.AllLabels)
            {
                if (ImGui.Selectable(label.Name, pendingLabelName is null && label.Id == labelId))
                {
                    labelId = label.Id;
                    pendingLabelName = null;
                }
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
            // Export the values currently entered in the form; only possible while they are valid.
            ImGui.SameLine();
            ImGui.BeginDisabled(string.IsNullOrWhiteSpace(title) || !dueValid || !endValid || !timeValid);
            if (ImGui.Button("Export to clipboard"))
                ExportToClipboard();
            ImGui.EndDisabled();

            ImGui.SameLine();
            // Deleting is only possible while Control is held.
            ImGui.BeginDisabled(!ImGui.GetIO().KeyCtrl);
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Red);
            var delete = ImGui.Button("Delete");
            ImGui.PopStyleColor();
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("Hold Ctrl to enable deleting this task");
            if (delete)
            {
                tasks.RemoveTask(existing);
                close = true;
            }
        }

        if (existing is null)
        {
            ImGui.SameLine();
            if (ImGui.Button("Import from clipboard"))
                ImportFromClipboard();
        }

        if (importError is not null)
            ImGui.TextColored(Theme.Red, importError);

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
        if (pendingLabelName is not null)
        {
            labelId = (FindLabel(pendingLabelName) ?? tasks.AddLabel(pendingLabelName)).Id;
            pendingLabelName = null;
        }

        var draft = BuildDraft();
        var task = existing ?? tasks.AddTask(draft.Title);
        task.Title = draft.Title;
        task.Description = draft.Description;
        task.LabelId = draft.LabelId;
        task.DueDate = draft.DueDate;
        task.Repetition = draft.Repetition;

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
