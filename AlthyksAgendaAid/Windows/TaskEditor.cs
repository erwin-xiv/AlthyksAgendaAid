using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AlthyksAgendaAid.Localization;
using AlthyksAgendaAid.Models;
using AlthyksAgendaAid.Services;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>Draft-based editor for creating or editing a single task.</summary>
public class TaskEditor
{
    private const string DateFormat = "yyyy-MM-dd";
    private static string[] UnitNames => Formatting.UnitNames();
    private static string[] LeadUnitNames => Formatting.LeadUnitNames();
    private static string[] DayNames => Formatting.DayNames();
    private static string[] WeekNames => Formatting.WeekNames();

    private readonly TaskService tasks;
    private readonly TaskItem? existing;

    private string title = string.Empty;
    private string description = string.Empty;
    private List<Guid> labelIds = [];
    private bool isVisible;
    private bool hasDue;
    private bool alarm;
    private string dueText = string.Empty;
    private string dueTimeText = string.Empty;
    private bool repeats;
    private int unit;
    private int interval;
    private bool hasEnd;
    private string endText = string.Empty;
    private string timeText = string.Empty;
    private bool hasLead;
    private int leadAmount;
    private int leadUnit;
    private int dayOfWeek;
    private int weekOfMonth;
    private string? importError;

    /// <summary>Label names from an import that do not exist yet; they are only created when the task is saved.</summary>
    private List<string> pendingLabelNames = [];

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
        title = source is null ? string.Empty : Formatting.TaskTitle(source);
        description = source?.Description ?? string.Empty;
        labelIds = source?.LabelIds.ToList() ?? [];
        pendingLabelNames = [];
        hasDue = source?.DueDate is not null;
        alarm = source?.Alarm ?? false;
        var dueDefault = source?.DueDate ?? Clock.Now.Date.AddHours(Clock.Now.Hour + 1);
        dueText = dueDefault.ToString(DateFormat, CultureInfo.InvariantCulture);
        dueTimeText = FormatTime(dueDefault.TimeOfDay);
        repeats = source?.Repetition is not null;
        unit = (int)(source?.Repetition?.Unit ?? RepeatUnit.Days);
        interval = source?.Repetition?.Interval ?? 1;
        hasEnd = source?.Repetition?.EndDate is not null;
        timeText = FormatTime(source?.Repetition?.TimeOfDay ?? RepetitionPattern.DefaultTime((RepeatUnit)unit));
        dayOfWeek = ToIndex(source?.Repetition?.DayOfWeek ?? RepetitionPattern.DefaultDayOfWeek);
        hasLead = source?.Repetition is { DueLeadAmount: > 0 };
        leadAmount = source?.Repetition is { DueLeadAmount: > 0 } lead ? lead.DueLeadAmount : 1;
        leadUnit = (int)(source?.Repetition?.DueLeadUnit ?? LeadUnit.Hours);
        weekOfMonth = (source?.Repetition?.WeekOfMonth ?? 1) - 1;
        endText = (source?.Repetition?.EndDate ?? Clock.Now.Date.AddMonths(1))
            .ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>A task (not added to the list) holding the values currently entered in the form.</summary>
    private TaskItem BuildDraft() => new()
    {
        Title = title.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        LabelIds = labelIds.ToList(),
        Alarm = alarm,
        DueDate = hasDue && TryParseDate(dueText, out var dueDay) && TryParseTime(dueTimeText, out var dueTime)
            ? dueDay.Date + dueTime
            : null,
        Repetition = !repeats
            ? null
            : new RepetitionPattern
            {
                Unit = (RepeatUnit)unit,
                Interval = interval,
                TimeOfDay = TryParseTime(timeText, out var time) ? time : RepetitionPattern.DefaultTime((RepeatUnit)unit),
                DayOfWeek = FromIndex(dayOfWeek),
                WeekOfMonth = weekOfMonth + 1,
                DueLeadAmount = hasLead ? leadAmount : 0,
                DueLeadUnit = (LeadUnit)leadUnit,
                EndDate = hasEnd && TryParseDate(endText, out var end) ? end : null,
            },
    };

    private void ExportToClipboard() =>
        ImGui.SetClipboardText(TaskExchange.ToJson(
            BuildDraft(),
            labelIds.Select(id => Formatting.LabelName(tasks.GetLabel(id))).Concat(pendingLabelNames)));

    private void ImportFromClipboard()
    {
        if (!TaskExchange.TryParse(ImGui.GetClipboardText(), out var imported, out var names, out var error))
        {
            importError = error;
            return;
        }

        importError = null;

        // Match labels by name. Unknown ones are only remembered here and created when the task is saved,
        // so cancelling the dialog leaves no label behind.
        var pending = new List<string>();
        foreach (var name in names)
        {
            var known = FindLabel(name);
            if (known is null)
                pending.Add(name);
            else if (known.Id != TaskLabel.NoneId && !imported.LabelIds.Contains(known.Id))
                imported.LabelIds.Add(known.Id);
        }

        LoadDraft(imported);
        pendingLabelNames = pending;
    }

    private TaskLabel? FindLabel(string name) =>
        tasks.AllLabels.FirstOrDefault(l => string.Equals(Formatting.LabelName(l), name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Draws the editor; returns true once the editor should be closed.</summary>
    public bool Draw()
    {
        var close = false;
        var style = ImGui.GetStyle();

        // Tasks without repetition belong to a character, so one has to be logged in to save them.
        var needsCharacter = !repeats && existing?.OwnerCharacterId is null && !tasks.IsLoggedIn;

        // The footer (separator, hints, button row) keeps its place at the bottom of the window; only the form above
        // it scrolls, and only if the window is too small for it.
        var spacing = style.ItemSpacing.Y;
        var footerLines = (needsCharacter ? 1 : 0) + (importError is not null ? 1 : 0);
        var footerHeight = spacing + 1 + spacing + footerLines * (ImGui.GetTextLineHeight() + spacing) + ImGui.GetFrameHeight();

        bool dueValid, endValid, timeValid;
        using (ImRaiiChild.Begin("##form", new System.Numerics.Vector2(0, -footerHeight)))
            DrawForm(out dueValid, out endValid, out timeValid);

        ImGui.Separator();

        if (needsCharacter)
            ImGui.TextColored(Theme.Red, Loc.T("editor.needs_character"));

        if (importError is not null)
            ImGui.TextColored(Theme.Red, importError);

        // Preset tasks are managed by the plugin; changing them needs Control as a safeguard.
        var presetLocked = existing is not null && PresetTasks.IsPresetId(existing.Id) && !ImGui.GetIO().KeyCtrl;

        // The button row is right-aligned.
        string[] buttonLabels = existing is not null
            ? [Loc.T("editor.save"), Loc.T("editor.cancel"), Loc.T("editor.export"), Loc.T("common.delete")]
            : [Loc.T("editor.save"), Loc.T("editor.cancel"), Loc.T("editor.import")];
        var buttonsWidth = buttonLabels.Sum(l => ImGui.CalcTextSize(l).X + style.FramePadding.X * 2)
            + style.ItemSpacing.X * (buttonLabels.Length - 1);
        ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(), ImGui.GetContentRegionMax().X - buttonsWidth));

        var canSave = !string.IsNullOrWhiteSpace(title) && dueValid && endValid && timeValid && !needsCharacter && !presetLocked;
        ImGui.BeginDisabled(!canSave);
        if (ImGui.Button(Loc.Id("editor.save", "save")))
        {
            Apply();
            close = true;
        }
        ImGui.EndDisabled();
        if (presetLocked && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(Loc.T("editor.save.preset_hint"));

        ImGui.SameLine();
        if (ImGui.Button(Loc.Id("editor.cancel", "cancel")))
            close = true;

        if (existing is not null)
        {
            // Export the values currently entered in the form; only possible while they are valid.
            ImGui.SameLine();
            ImGui.BeginDisabled(string.IsNullOrWhiteSpace(title) || !dueValid || !endValid || !timeValid);
            if (ImGui.Button(Loc.Id("editor.export", "export")))
                ExportToClipboard();
            ImGui.EndDisabled();

            ImGui.SameLine();
            // Deleting is only possible while Control is held.
            // Preset tasks come back with every launch, so they cannot be deleted; hide them instead.
            var isPreset = PresetTasks.IsPresetId(existing.Id);
            ImGui.BeginDisabled(isPreset || !ImGui.GetIO().KeyCtrl);
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Red);
            var delete = ImGui.Button(Loc.Id("common.delete", "delete"));
            ImGui.PopStyleColor();
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip(isPreset
                    ? Loc.T("editor.delete.preset_hint")
                    : Loc.T("editor.delete.hint"));
            if (delete)
            {
                tasks.RemoveTask(existing);
                close = true;
            }
        }
        else
        {
            ImGui.SameLine();
            if (ImGui.Button(Loc.Id("editor.import", "import")))
                ImportFromClipboard();
        }

        return close;
    }

    /// <summary>Draws all form fields; reports whether the entered dates and time are valid.</summary>
    private void DrawForm(out bool dueValid, out bool endValid, out bool timeValid)
    {
        // Captions sit in a fixed column to the left of their inputs.
        var column = new[] { "editor.field.title", "editor.field.description", "editor.field.labels" }
            .Max(k => ImGui.CalcTextSize(Loc.T(k)).X) + ImGui.GetStyle().ItemSpacing.X * 2;

        Caption(Loc.T("editor.field.title"), column);
        ImGui.InputText("##title", ref title, 128);

        Caption(Loc.T("editor.field.description"), column);
        ImGui.InputTextMultiline("##description", ref description, 1024, new System.Numerics.Vector2(-1, 60));

        Caption(Loc.T("editor.field.labels"), column);
        var preview = string.Join(", ", labelIds.Select(id => Formatting.LabelName(tasks.GetLabel(id)))
            .Concat(pendingLabelNames.Select(n => Loc.T("editor.label.new", n))));
        if (ImGui.BeginCombo("##labels", preview.Length == 0 ? Loc.T("common.none") : preview))
        {
            // Any number of labels can be ticked; the list stays open while doing so.
            foreach (var label in tasks.AllLabels.Where(l => l.Id != TaskLabel.NoneId))
            {
                var selected = labelIds.Contains(label.Id);
                if (ImGui.Selectable(Formatting.LabelName(label), selected, ImGuiSelectableFlags.DontClosePopups))
                {
                    if (selected)
                        labelIds.Remove(label.Id);
                    else
                        labelIds.Add(label.Id);
                }
            }

            foreach (var name in pendingLabelNames.ToList())
            {
                if (ImGui.Selectable(Loc.T("editor.label.new", name) + "##pending", true, ImGuiSelectableFlags.DontClosePopups))
                    pendingLabelNames.Remove(name);
            }

            ImGui.EndCombo();
        }

        ImGui.BeginDisabled(!tasks.IsLoggedIn);
        ImGui.Checkbox(Loc.Id("editor.visible", "visible"), ref isVisible);
        ImGui.EndDisabled();

        ImGui.Checkbox(Loc.Id("editor.due_date", "hasDue"), ref hasDue);
        dueValid = true;
        if (hasDue)
        {
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.Scale(110));
            ImGui.InputText("##due", ref dueText, 10);
            var dueDateValid = TryParseDate(dueText, out _);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.Scale(60));
            ImGui.InputText("##dueTime", ref dueTimeText, 5);
            var dueTimeValid = TryParseTime(dueTimeText, out _);
            dueValid = dueDateValid && dueTimeValid;
            if (!dueDateValid)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Red, Loc.T("editor.expected_date", DateFormat));
            }
            else if (!dueTimeValid)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Red, Loc.T("editor.expected_time"));
            }
        }

        ImGui.Checkbox(Loc.Id("editor.repeat", "repeats"), ref repeats);
        endValid = true;
        timeValid = true;
        if (repeats)
        {
            ImGui.Text(Loc.T("editor.every"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.Scale(80));
            ImGui.InputInt("##interval", ref interval);
            interval = Math.Clamp(interval, 1, 999);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.ComboWidth(UnitNames));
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
                ImGui.Text(Loc.T("editor.on_the"));
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.ComboWidth(WeekNames));
                ImGui.Combo("##nth", ref weekOfMonth, WeekNames, WeekNames.Length);
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.ComboWidth(DayNames));
                ImGui.Combo("##dow", ref dayOfWeek, DayNames, DayNames.Length);
                ImGui.SameLine();
                ImGui.Text(Loc.T("editor.of_the_month"));
            }
            else if (unit == (int)RepeatUnit.Weeks)
            {
                ImGui.Text(Loc.T("editor.on"));
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.ComboWidth(DayNames));
                ImGui.Combo("##dow", ref dayOfWeek, DayNames, DayNames.Length);
            }

            ImGui.Text(Loc.T("editor.at_st"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.Scale(60));
            ImGui.InputText("##time", ref timeText, 5);
            timeValid = TryParseTime(timeText, out _);
            if (!timeValid)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Red, Loc.T("editor.expected_time"));
            }

            ImGui.Checkbox(Loc.Id("editor.due_before", "hasLead"), ref hasLead);
            if (hasLead)
            {
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.Scale(90));
                ImGui.InputInt("##leadAmount", ref leadAmount);
                leadAmount = Math.Clamp(leadAmount, 1, 9999);
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.ComboWidth(LeadUnitNames));
                ImGui.Combo("##leadUnit", ref leadUnit, LeadUnitNames, LeadUnitNames.Length);

                if (LeadCoversWholePeriod())
                {
                    ImGui.SameLine();
                    ImGui.TextColored(Theme.Red, Loc.T("editor.lead_too_long"));
                }
            }

            ImGui.Checkbox(Loc.Id("editor.end_date", "hasEnd"), ref hasEnd);
            if (hasEnd)
            {
                ImGui.SameLine();
                ImGui.SetNextItemWidth(Controls.Scale(110));
                ImGui.InputText("##end", ref endText, 10);
                endValid = TryParseDate(endText, out _);
                if (!endValid)
                {
                    ImGui.SameLine();
                    ImGui.TextColored(Theme.Red, Loc.T("editor.expected_date", DateFormat));
                }
            }
        }

        // An alarm only makes sense for a task that can become due: it has a due date or a lead time.
        var canAlarm = hasDue || (repeats && hasLead);
        ImGui.BeginDisabled(!canAlarm);
        ImGui.Checkbox(Loc.Id("editor.alarm", "alarm"), ref alarm);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(Loc.T(canAlarm ? "editor.alarm.hint" : "editor.alarm.needs_due"));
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
        // Labels from an import that do not exist yet are only created now.
        foreach (var name in pendingLabelNames)
            labelIds.Add((FindLabel(name) ?? tasks.AddLabel(name)).Id);
        pendingLabelNames.Clear();

        var draft = BuildDraft();
        var task = existing ?? tasks.AddTask(draft.Title);
        task.Title = draft.Title;
        task.Description = draft.Description;
        task.LabelIds = draft.LabelIds;
        task.DueDate = draft.DueDate;
        task.Alarm = draft.Alarm;
        task.Repetition = draft.Repetition;

        tasks.UpdateOwnership(task);
        if (tasks.IsLoggedIn)
            tasks.SetVisible(task, isVisible);
        tasks.Save();
    }

    private static bool TryParseDate(string text, out DateTime date) =>
        DateTime.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>True when the lead time is at least as long as the (shortest possible) repetition period.</summary>
    private bool LeadCoversWholePeriod()
    {
        var lead = new RepetitionPattern { DueLeadAmount = leadAmount, DueLeadUnit = (LeadUnit)leadUnit }.DueLead;
        var days = (RepeatUnit)unit switch
        {
            RepeatUnit.Days => interval,
            RepeatUnit.Weeks => 7 * interval,
            _ => 28 * interval,
        };
        return lead >= TimeSpan.FromDays(days);
    }

    private static bool TryParseTime(string text, out TimeSpan time) =>
        TimeSpan.TryParseExact(text.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out time)
        && time < TimeSpan.FromHours(24);

    private static string FormatTime(TimeSpan time) => $"{time.Hours:00}:{time.Minutes:00}";

    // The day combo starts on Monday, System.DayOfWeek on Sunday.
    private static int ToIndex(DayOfWeek day) => ((int)day + 6) % 7;
    private static DayOfWeek FromIndex(int index) => (DayOfWeek)((index + 1) % 7);
}
