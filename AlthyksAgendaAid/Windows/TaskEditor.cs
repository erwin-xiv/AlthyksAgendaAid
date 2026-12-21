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

    private readonly TaskService tasks;
    private readonly TaskItem? existing;

    private string title;
    private string description;
    private Guid labelId;
    private bool hasDue;
    private string dueText;
    private bool repeats;
    private int unit;
    private int interval;
    private bool hasEnd;
    private string endText;

    public TaskEditor(TaskService tasks, TaskItem? existing)
    {
        this.tasks = tasks;
        this.existing = existing;

        title = existing?.Title ?? string.Empty;
        description = existing?.Description ?? string.Empty;
        labelId = existing?.LabelId ?? TaskLabel.NoneId;
        hasDue = existing?.DueDate is not null;
        dueText = (existing?.DueDate ?? DateTime.Today).ToString(DateFormat, CultureInfo.InvariantCulture);
        repeats = existing?.Repetition is not null;
        unit = (int)(existing?.Repetition?.Unit ?? RepeatUnit.Days);
        interval = existing?.Repetition?.Interval ?? 1;
        hasEnd = existing?.Repetition?.EndDate is not null;
        endText = (existing?.Repetition?.EndDate ?? DateTime.Today.AddMonths(1))
            .ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>Draws the editor; returns true once the editor should be closed.</summary>
    public bool Draw()
    {
        var close = false;

        ImGui.TextUnformatted(existing is null ? "New task" : "Edit task");
        ImGui.Separator();

        ImGui.SetNextItemWidth(-120);
        ImGui.InputText("Title", ref title, 128);
        ImGui.SetNextItemWidth(-120);
        ImGui.InputTextMultiline("Description", ref description, 1024, new System.Numerics.Vector2(-120, 60));

        ImGui.SetNextItemWidth(-120);
        if (ImGui.BeginCombo("Label", tasks.GetLabel(labelId).Name))
        {
            foreach (var label in tasks.AllLabels)
            {
                if (ImGui.Selectable(label.Name, label.Id == labelId))
                    labelId = label.Id;
            }

            ImGui.EndCombo();
        }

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
        if (repeats)
        {
            ImGui.Text("Every");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(80);
            ImGui.InputInt("##interval", ref interval);
            interval = Math.Clamp(interval, 1, 999);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(100);
            ImGui.Combo("##unit", ref unit, UnitNames, UnitNames.Length);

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

        var canSave = !string.IsNullOrWhiteSpace(title) && dueValid && endValid;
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
                EndDate = hasEnd && TryParseDate(endText, out var end) ? end : null,
            };

        tasks.Save();
    }

    private static bool TryParseDate(string text, out DateTime date) =>
        DateTime.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
