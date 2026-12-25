using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using AlthyksAgendaAid.Localization;
using AlthyksAgendaAid.Models;
using AlthyksAgendaAid.Services;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Windowing;

namespace AlthyksAgendaAid.Windows;

public enum Section
{
    Overview,
    Tasks,
    Labels,
    Settings,
}

public class MainWindow : Window, IDisposable
{
    private static string[] RepetitionFilters => Formatting.RepetitionFilterNames();
    private static string[] StateFilters => Formatting.StateFilterNames();
    private static string[] CompletedFilters => Formatting.CompletedFilterNames();

    private readonly Plugin plugin;
    private readonly TaskService tasks;
    private readonly Action<TaskItem?> openEditor;
    private readonly TitleBarButton modeButton;
    private readonly IFontHandle waitingIconFont;

    private Section section = Section.Overview;

    /// <summary>Card height per task from the previous frame, used to draw the card background behind the content.</summary>
    private readonly Dictionary<Guid, float> cardHeights = new();

    // Overview filters
    private int overviewStateFilter;
    private Guid overviewLabelFilter = Guid.Empty;
    private int overviewRepetitionFilter;

    // Tasks filters
    private int repetitionFilter;
    private Guid labelFilter = Guid.Empty;
    private int completedFilter;

    // Labels
    private string newLabelName = string.Empty;

    public MainWindow(Plugin plugin, TaskService tasks, Action<TaskItem?> openEditor)
        : base($"{Plugin.DisplayName} - v{GetVersion()}###AlthyksAgendaAidMain")
    {
        this.plugin = plugin;
        this.tasks = tasks;
        this.openEditor = openEditor;

        Size = new Vector2(620, 400);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(420, 250),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        // A real large FontAwesome font: scaling the small icon font would blur the glyph.
        waitingIconFont = Plugin.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
            e => e.OnPreBuild(tk => tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = WaitingIconSizePx })));

        modeButton = new TitleBarButton
        {
            Icon = FontAwesomeIcon.MinusSquare,
            Click = _ => ToggleCompactMode(),
            ShowTooltip = () => ImGui.SetTooltip(Loc.T(compactMode ? "main.mode.to_full" : "main.mode.to_compact")),
        };
        TitleBarButtons.Add(modeButton);
        ApplyDisplayMode();

        IsOpen = plugin.Configuration.MainWindowOpen;
    }

    private static string GetVersion() =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";

    public void Dispose() => waitingIconFont.Dispose();

    public void Show(Section target)
    {
        section = target;

        // Compact mode only has the overview, so opening any other section leaves it.
        if (compactMode && target != Section.Overview)
            ToggleCompactMode();

        IsOpen = true;
    }

    public override void OnOpen()
    {
        plugin.Configuration.MainWindowOpen = true;
        plugin.Configuration.Save();
    }

    public override void OnClose()
    {
        RememberCurrentSize();
        plugin.Configuration.MainWindowOpen = false;
        plugin.Configuration.Save();
    }

    private bool compactMode => plugin.Configuration.CompactMode;

    private void ToggleCompactMode()
    {
        RememberCurrentSize();
        plugin.Configuration.CompactMode = !plugin.Configuration.CompactMode;
        plugin.Configuration.Save();
        ApplyDisplayMode();
    }

    // ---- Per-mode window size -------------------------------------------------------------------

    private static readonly Vector2 DefaultFullViewSize = new(540, 430);
    private static readonly Vector2 DefaultCompactSize = new(350, 430);

    /// <summary>Window size from the last drawn frame; used to remember the size of the mode being left.</summary>
    private Vector2 lastSize;

    /// <summary>0 = idle, 1 = size is forced on the next frame, 2 = forced size was applied, reset the condition.</summary>
    private int forceSizeState;

    /// <summary>Stores the last drawn window size for the current display mode.</summary>
    private void RememberCurrentSize()
    {
        if (lastSize.X <= 0 || lastSize.Y <= 0)
            return;

        var config = plugin.Configuration;
        if (compactMode)
        {
            config.CompactWidth = lastSize.X;
            config.CompactHeight = lastSize.Y;
        }
        else
        {
            config.FullViewWidth = lastSize.X;
            config.FullViewHeight = lastSize.Y;
        }
    }

    /// <summary>Forces the stored size of the current display mode onto the window for one frame.</summary>
    private void RestoreSizeForMode()
    {
        var config = plugin.Configuration;
        var (width, height, fallback) = compactMode
            ? (config.CompactWidth, config.CompactHeight, DefaultCompactSize)
            : (config.FullViewWidth, config.FullViewHeight, DefaultFullViewSize);

        Size = width > 0 && height > 0 ? new Vector2(width, height) : fallback;
        SizeCondition = ImGuiCond.Always;
        forceSizeState = 1;
    }

    public override void PreDraw()
    {
        if (forceSizeState == 2)
        {
            SizeCondition = ImGuiCond.FirstUseEver;
            forceSizeState = 0;
        }
        else if (forceSizeState == 1)
        {
            forceSizeState = 2;
        }
    }

    /// <summary>Updates the title bar button and the size limits to match the current display mode.</summary>
    private void ApplyDisplayMode()
    {
        RestoreSizeForMode();
        modeButton.Icon = compactMode ? FontAwesomeIcon.PlusSquare : FontAwesomeIcon.MinusSquare;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = compactMode ? new Vector2(200, 80) : new Vector2(420, 250),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void Draw()
    {
        lastSize = ImGui.GetWindowSize();

        if (compactMode)
        {
            DrawOverview();
            return;
        }

        DrawSidebar();
        ImGui.SameLine();

        using (ImRaiiChild.Begin("##content", new Vector2(0, 0)))
        {
            switch (section)
            {
                case Section.Overview: DrawOverview(); break;
                case Section.Tasks: DrawTasks(); break;
                case Section.Labels: DrawLabels(); break;
                case Section.Settings: DrawSettings(); break;
            }
        }
    }

    // ---- Sidebar ------------------------------------------------------------------------------

    private void DrawSidebar()
    {
        var height = ImGui.GetContentRegionAvail().Y;
        var buttonSize = new Vector2(32, 32) * ImGuiHelpers.GlobalScale;
        var width = buttonSize.X + ImGui.GetStyle().WindowPadding.X;

        using (ImRaiiChild.Begin("##sidebar", new Vector2(width, height), ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            SidebarButton(Section.Overview, FontAwesomeIcon.HourglassHalf, Loc.T("nav.overview"), buttonSize);
            SidebarButton(Section.Tasks, FontAwesomeIcon.ListUl, Loc.T("nav.tasks"), buttonSize);
            SidebarButton(Section.Labels, FontAwesomeIcon.Tag, Loc.T("nav.labels"), buttonSize);

            // Settings sits at the bottom.
            var remaining = ImGui.GetContentRegionAvail().Y - buttonSize.Y - ImGui.GetStyle().ItemSpacing.Y;
            if (remaining > 0)
                ImGui.Dummy(new Vector2(0, remaining));
            SidebarButton(Section.Settings, FontAwesomeIcon.Cog, Loc.T("nav.settings"), buttonSize);
        }
    }

    private void SidebarButton(Section target, FontAwesomeIcon icon, string tooltip, Vector2 size)
    {
        var selected = section == target;
        if (selected)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, Theme.Selected);
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Gold);
        }

        if (ImGuiComponents.IconButton($"##nav{target}", icon, null, null, null, size))
        {
            section = target;
        }

        if (selected)
            ImGui.PopStyleColor(2);

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
    }

    // ---- Overview -----------------------------------------------------------------------------

    private const float WaitingIconSizePx = 48f;

    /// <summary>Shown instead of the task list while no character is logged in: a block centered in the available area.</summary>
    private static string waitingText => Loc.T("main.waiting");

    private void DrawWaitingForLogin()
    {
        var avail = ImGui.GetContentRegionAvail();
        var origin = ImGui.GetCursorPos();
        var style = ImGui.GetStyle();
        var gap = style.ItemSpacing.Y * 2;

        // Icon size, measured with the large icon font.
        var icon = FontAwesomeIcon.HourglassHalf.ToIconString();
        Vector2 iconSize;
        using (waitingIconFont.Push())
            iconSize = ImGui.CalcTextSize(icon);

        // Wrap the text when the window is narrower than the sentence.
        var wrapWidth = Math.Max(50f * ImGuiHelpers.GlobalScale, avail.X - style.WindowPadding.X * 2);
        var textSize = ImGui.CalcTextSize(waitingText, false, wrapWidth);

        var blockWidth = Math.Max(iconSize.X, textSize.X);
        var blockHeight = iconSize.Y + gap + textSize.Y;
        var start = new Vector2(
            origin.X + Math.Max(0, (avail.X - blockWidth) / 2),
            origin.Y + Math.Max(0, (avail.Y - blockHeight) / 2));

        ImGui.BeginGroup();

        ImGui.SetCursorPos(new Vector2(start.X + (blockWidth - iconSize.X) / 2, start.Y));
        using (waitingIconFont.Push())
            ImGui.TextColored(Theme.Bronze, icon);

        ImGui.SetCursorPos(new Vector2(start.X + (blockWidth - textSize.X) / 2, start.Y + iconSize.Y + gap));
        ImGui.PushTextWrapPos(ImGui.GetCursorPos().X + wrapWidth);
        ImGui.TextColored(Theme.Dim, waitingText);
        ImGui.PopTextWrapPos();

        ImGui.EndGroup();
    }

    private void DrawOverview()
    {
        if (!compactMode)
        {
            if (Controls.PrimaryButton(Loc.Id("common.new_task", "newTask")))
                openEditor(null);
            ImGui.Separator();
        }

        if (!tasks.IsLoggedIn)
        {
            DrawWaitingForLogin();
            return;
        }

        // Compact mode is the plain task list: no filters, no visibility toggle or edit buttons.
        if (compactMode)
        {
            foreach (var task in tasks.GetOverviewOrder(tasks.TrackedTasks).ToList())
                DrawTaskRow(task, withState: true, showButtons: false);
            return;
        }

        LabelFirstCombo(Loc.T("filter.state"), "##ovState", ref overviewStateFilter, StateFilters);
        LabelFirstCombo(Loc.T("filter.repetition"), "##ovRepetition", ref overviewRepetitionFilter, RepetitionFilters, true);
        LabelFirstLabelCombo(Loc.T("filter.label"), "##ovLabel", ref overviewLabelFilter, true);
        ImGui.Separator();

        var visible = tasks.TrackedTasks.Where(t =>
            (overviewStateFilter == 0 || (int)tasks.GetState(t) == overviewStateFilter - 1)
            && MatchesLabel(t, overviewLabelFilter)
            && MatchesRepetition(t, overviewRepetitionFilter));

        foreach (var task in tasks.GetOverviewOrder(visible).ToList())
            DrawTaskRow(task, withState: true);
    }

    /// <summary>
    /// Starts a filter (caption + selectbox): on the same row as the previous one when it fits, otherwise on a new
    /// row. Widths follow the translated texts, so longer languages wrap instead of getting clipped.
    /// </summary>
    private static void BeginFilter(string caption, float comboWidth, bool sameRow)
    {
        if (sameRow)
        {
            var spacing = ImGui.GetStyle().ItemSpacing.X;
            var groupWidth = ImGui.CalcTextSize(caption).X + spacing + comboWidth;
            var right = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X;
            if (ImGui.GetItemRectMax().X + spacing + groupWidth <= right)
                ImGui.SameLine();
        }

        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Dim, caption);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(comboWidth);
    }

    /// <summary>Selectbox with its label drawn in front of it.</summary>
    private static bool LabelFirstCombo(string label, string id, ref int index, string[] items, bool sameRow = false)
    {
        BeginFilter(label, Controls.ComboWidth(items), sameRow);
        return ImGui.Combo(id, ref index, items, items.Length);
    }

    /// <summary>Label selectbox (with an "Any" entry) with its caption drawn in front of it.</summary>
    private bool LabelFirstLabelCombo(string caption, string id, ref Guid labelId, bool sameRow = false)
    {
        var changed = false;
        var names = tasks.AllLabels.Select(Formatting.LabelName).Append(Loc.T("common.any"));
        BeginFilter(caption, Controls.ComboWidth(names), sameRow);
        if (ImGui.BeginCombo(id, labelId == Guid.Empty ? Loc.T("common.any") : Formatting.LabelName(tasks.GetLabel(labelId))))
        {
            if (ImGui.Selectable(Loc.T("common.any"), labelId == Guid.Empty))
            {
                labelId = Guid.Empty;
                changed = true;
            }

            foreach (var label in tasks.AllLabels)
            {
                if (ImGui.Selectable(Formatting.LabelName(label), labelId == label.Id))
                {
                    labelId = label.Id;
                    changed = true;
                }
            }

            ImGui.EndCombo();
        }

        return changed;
    }

    /// <summary>Guid.Empty matches everything, the "None" label matches tasks without any label.</summary>
    private static bool MatchesLabel(TaskItem task, Guid filter) =>
        filter == Guid.Empty
        || (filter == TaskLabel.NoneId ? task.LabelIds.Count == 0 : task.LabelIds.Contains(filter));

    private static bool MatchesRepetition(TaskItem task, int filterIndex)
    {
        if (filterIndex == 0)
            return true;

        // Index 0 is "Any"; the following entries follow the RepetitionCategory order.
        var category = task.Repetition?.Cadence ?? RepetitionCategory.None;
        return category == (RepetitionCategory)(filterIndex - 1);
    }

    private void DrawTaskRow(TaskItem task, bool withState, bool showButtons = true)
    {
        ImGui.PushID(task.Id.ToString());

        var due = tasks.IsDue(task);
        var state = tasks.GetState(task);

        // Card: the background is drawn first, using the height measured on the previous frame, then the content is
        // drawn inset by the padding. No draw-list channels are involved.
        var scale = ImGuiHelpers.GlobalScale;
        var pad = new Vector2(8, 6) * scale;
        var cardMin = ImGui.GetCursorScreenPos();
        var cardWidth = ImGui.GetContentRegionAvail().X;
        if (cardHeights.TryGetValue(task.Id, out var cardHeight))
        {
            var cardMax = cardMin + new Vector2(cardWidth, cardHeight);
            var cardDrawList = ImGui.GetWindowDrawList();
            if (state == TaskState.Done)
            {
                // Completed: recedes into the window surface and is only outlined.
                cardDrawList.AddRect(cardMin, cardMax, ImGui.GetColorU32(Theme.SubtleBorder), 4 * scale);
            }
            else
            {
                cardDrawList.AddRectFilled(
                    cardMin,
                    cardMax,
                    ImGui.GetColorU32(due ? Theme.Selected : Theme.Elevated),
                    4 * scale);
            }
        }

        ImGui.SetCursorPos(ImGui.GetCursorPos() + pad);
        ImGui.BeginGroup();


        if (withState)
        {
            var (icon, color) = state switch
            {
                TaskState.Done => (FontAwesomeIcon.CheckSquare, Theme.Green),
                TaskState.InProgress => (FontAwesomeIcon.PlayCircle, Theme.Yellow),
                _ => (FontAwesomeIcon.Square, due ? Theme.Red : Theme.PrimaryText),
            };

            ImGui.PushStyleColor(ImGuiCol.Text, color);
            if (ImGuiComponents.IconButton("##state", icon))
                tasks.CycleState(task);
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.T("state.click_to_change", Formatting.StateName(state)));
            ImGui.SameLine();
        }

        var title = Formatting.TaskTitle(task);
        var buttonSize = new Vector2(ImGui.GetFrameHeight());
        var spacing = ImGui.GetStyle().ItemSpacing.X;

        // Markers (left to right): completion, then repetition if the task repeats.
        // Markers use the dim colour; the completion marker is fainter unless the task is currently Done.
        var markers = new List<(FontAwesomeIcon Icon, string Tooltip, bool Muted)>();
        if (tasks.GetLastCompleted(task) is { } lastCompleted)
        {
            var completed = Formatting.LastCompleted(lastCompleted);
            var done = state == TaskState.Done;
            markers.Add((FontAwesomeIcon.CheckCircle, Loc.T(done ? "task.marker.completed" : "task.marker.last_done", completed), !done));
        }

        if (task.Repetition is { } repetition)
            markers.Add((FontAwesomeIcon.History, Loc.T("task.marker.repeats", Formatting.Describe(repetition)), false));

        var markerStep = buttonSize.X + spacing;
        var buttonsWidth = showButtons ? buttonSize.X * 2 + spacing : 0;
        var markersWidth = markers.Count * markerStep - (showButtons ? 0 : spacing);
        var groupX = ImGui.GetContentRegionMax().X - pad.X - buttonsWidth - markersWidth;

        // The title wraps at the window edge, or in front of the markers/buttons.
        ImGui.PushTextWrapPos(groupX - spacing);
        if (due && task.DueDate is { } overdue && overdue <= Clock.Now)
            ImGui.TextColored(Theme.Red, Loc.T("task.due_overdue", title, DueDateText.Format(overdue)));
        else if (due)
            ImGui.TextColored(Theme.Red, Loc.T("task.due_soon", title));
        else if (state == TaskState.Done)
            ImGui.TextColored(Theme.Dim, title);
        else
            ImGui.TextUnformatted(title);
        ImGui.PopTextWrapPos();

        for (var i = 0; i < markers.Count; i++)
        {
            ImGui.SameLine();
            ImGui.SetCursorPosX(groupX + i * markerStep);
            ImGui.AlignTextToFramePadding();
            var icon = markers[i].Icon.ToIconString();
            using (Plugin.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (buttonSize.X - ImGui.CalcTextSize(icon).X) / 2);
                ImGui.TextColored(markers[i].Muted ? Theme.Faint : Theme.Dim, icon);
            }

            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(markers[i].Tooltip);
        }

        if (showButtons)
        {
            // Visibility toggle and edit button, right-aligned.
            ImGui.SameLine();
            ImGui.SetCursorPosX(groupX + markers.Count * markerStep);
            // Visibility is stored per character, so it can only change while logged in.
            ImGui.BeginDisabled(!tasks.IsLoggedIn);
            if (ImGuiComponents.IconButton("##visible", tasks.GetVisible(task) ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash, null, null, null, buttonSize))
            {
                tasks.SetVisible(task, !tasks.GetVisible(task));
            }

            ImGui.EndDisabled();
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.T(tasks.GetVisible(task) ? "task.visible" : "task.hidden"));

            ImGui.SameLine();
            if (ImGuiComponents.IconButton("##edit", FontAwesomeIcon.Cog, null, null, null, buttonSize))
                openEditor(task);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.T("common.edit"));
        }

        ImGui.Indent();
        if (!string.IsNullOrWhiteSpace(task.Description))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Dim);
            ImGui.PushTextWrapPos(ImGui.GetContentRegionMax().X - pad.X);
            ImGui.TextUnformatted(task.Description);
            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
        }

        if (task.LabelIds.Count > 0)
            DrawLabelPills(task.LabelIds.Select(id => Formatting.LabelName(tasks.GetLabel(id))), pad.X);

        if (task.DueDate is { } dueDate && !due)
        {
            ImGui.PushTextWrapPos(ImGui.GetContentRegionMax().X - pad.X);
            ImGui.TextColored(Theme.Dim, Loc.T(DueDateText.HasTime(dueDate) ? "task.due_at" : "task.due", DueDateText.Format(dueDate)));
            ImGui.PopTextWrapPos();
        }
        ImGui.Unindent();

        ImGui.EndGroup();
        cardHeights[task.Id] = ImGui.GetItemRectMax().Y - cardMin.Y + pad.Y;
        ImGui.Dummy(new Vector2(0, pad.Y));
        ImGui.PopID();
    }

    /// <summary>Draws labels as rounded "pills" (tag icon + name), flowing onto new lines when out of width.</summary>
    private static void DrawLabelPills(IEnumerable<string> names, float rightInset)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var padding = new Vector2(8, 2) * scale;
        var gap = 4 * scale;
        var spacing = ImGui.GetStyle().ItemSpacing;
        var icon = FontAwesomeIcon.Tag.ToIconString();
        var lineRight = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X - rightInset;
        var drawList = ImGui.GetWindowDrawList();
        var background = ImGui.GetColorU32(Theme.PillBackground);
        var foreground = ImGui.GetColorU32(ImGuiCol.Text);
        var iconColor = ImGui.GetColorU32(Theme.Lavender);
        var outline = ImGui.GetColorU32(Theme.SubtleBorder);
        var first = true;
        var previousRight = 0f;

        foreach (var name in names)
        {
            Vector2 iconSize;
            using (Plugin.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
                iconSize = ImGui.CalcTextSize(icon);

            var textSize = ImGui.CalcTextSize(name);
            var size = new Vector2(
                padding.X * 2 + iconSize.X + gap + textSize.X,
                Math.Max(iconSize.Y, textSize.Y) + padding.Y * 2);

            if (!first && previousRight + spacing.X + size.X <= lineRight)
                ImGui.SameLine();
            first = false;

            var min = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var max = min + size;
            previousRight = max.X;

            drawList.AddRectFilled(min, max, background, size.Y / 2);
            drawList.AddRect(min, max, outline, size.Y / 2);
            using (Plugin.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
                drawList.AddText(min + new Vector2(padding.X, (size.Y - iconSize.Y) / 2), iconColor, icon);
            drawList.AddText(min + new Vector2(padding.X + iconSize.X + gap, (size.Y - textSize.Y) / 2), foreground, name);
        }
    }

    // ---- Tasks --------------------------------------------------------------------------------

    private void DrawTasks()
    {
        if (Controls.PrimaryButton(Loc.Id("common.new_task", "newTask")))
            openEditor(null);
        ImGui.Separator();

        LabelFirstCombo(Loc.T("filter.repetition"), "##tasksRepetition", ref repetitionFilter, RepetitionFilters);
        LabelFirstCombo(Loc.T("filter.completed"), "##tasksCompleted", ref completedFilter, CompletedFilters, true);
        LabelFirstLabelCombo(Loc.T("filter.label"), "##tasksLabel", ref labelFilter, true);
        ImGui.Separator();

        var filtered = tasks.Tasks.Where(t =>
        {
            if (!MatchesRepetition(t, repetitionFilter))
                return false;

            if (!MatchesLabel(t, labelFilter))
                return false;

            var completed = tasks.GetLastCompleted(t) is not null;
            return completedFilter switch
            {
                1 => completed,
                2 => !completed,
                _ => true,
            };
        }).OrderBy(Formatting.TaskTitle, StringComparer.CurrentCultureIgnoreCase).ToList();

        if (filtered.Count == 0)
            ImGui.TextColored(Theme.Dim, Loc.T("tasks.none"));

        foreach (var task in filtered)
            DrawTaskRow(task, withState: false);
    }

    // ---- Labels -------------------------------------------------------------------------------

    private void DrawLabels()
    {
        ImGui.SetNextItemWidth(Controls.Scale(200));
        ImGui.InputText("##newlabel", ref newLabelName, 32);
        ImGui.SameLine();
        ImGui.BeginDisabled(string.IsNullOrWhiteSpace(newLabelName));
        if (ImGui.Button(Loc.Id("labels.add", "addLabel")))
        {
            tasks.AddLabel(newLabelName);
            newLabelName = string.Empty;
        }

        ImGui.EndDisabled();
        ImGui.Separator();

        foreach (var label in tasks.AllLabels.ToList())
        {
            ImGui.PushID(label.Id.ToString());
            if (label.IsPreset)
            {
                ImGui.TextColored(Theme.Dim, Loc.T("labels.preset", Formatting.LabelName(label)));
            }
            else
            {
                var name = label.Name;
                ImGui.SetNextItemWidth(Controls.Scale(200));
                if (ImGui.InputText("##name", ref name, 32) && !string.IsNullOrWhiteSpace(name))
                {
                    label.Name = name.Trim();
                    tasks.Save();
                }

                ImGui.SameLine();
                if (ImGuiComponents.IconButton("##delete", FontAwesomeIcon.Trash))
                    tasks.RemoveLabel(label);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(Loc.T("common.delete"));
            }

            ImGui.PopID();
        }
    }

    // ---- Settings -----------------------------------------------------------------------------

    // The sound names only change with the language (or the translation-key debug view), not per frame.
    private string[]? soundNames;
    private (Language Language, bool ShowKeys) soundNamesFor;

    private string[] AlarmSoundNames()
    {
        var key = (Loc.Current, Loc.ShowKeys);
        if (soundNames is null || soundNamesFor != key)
        {
            soundNames = Formatting.AlarmSoundNames();
            soundNamesFor = key;
        }

        return soundNames;
    }

    private void DrawSettings()
    {
        var config = plugin.Configuration;

        Controls.Fieldset(Loc.T("settings.language"), () =>
        {
            // Languages are named in their own language, so they stay readable whatever is selected.
            string[] items = [Loc.T("settings.language.auto"), "English", "Deutsch", "Français"];
            var selected = (int)config.Language;
            ImGui.SetNextItemWidth(Controls.ComboWidth(items));
            if (ImGui.Combo("##language", ref selected, items, items.Length))
                plugin.SetLanguage((LanguageSetting)selected);
        });

        Controls.Fieldset(Loc.T("settings.statusbar"), () =>
        {
            var show = config.ShowDtrEntry;
            if (ImGui.Checkbox(Loc.Id("settings.show_dtr", "showDtr"), ref show))
            {
                config.ShowDtrEntry = show;
                config.Save();
                plugin.UpdateDtr();
            }

            var colored = config.DtrColoredDetails;
            if (ImGui.Checkbox(Loc.Id("settings.dtr_colored", "dtrColored"), ref colored))
            {
                config.DtrColoredDetails = colored;
                config.Save();
                plugin.UpdateDtr();
            }
        });
        Controls.Fieldset(Loc.T("settings.alarms"), () =>
        {
            var character = TaskService.CurrentCharacter;
            ImGui.BeginDisabled(character == 0);
            var sound = character != 0 ? config.GetAlarmSound(character) : CharacterSettings.DefaultAlarmSound;
            if (ImGui.Checkbox(Loc.Id("settings.alarm_sound", "alarmSound"), ref sound))
                config.SetAlarmSound(character, sound);

            // Sound selection ("Type 1" to "Type 16", the numbers of <se.N> in chat) and a play button for it.
            var soundNumber = character != 0 ? config.GetAlarmSoundNumber(character) : (int)AlarmSound.DefaultNumber;
            var soundNames = AlarmSoundNames();
            var selected = soundNumber - (int)AlarmSound.MinNumber;
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Loc.T("settings.alarm_sound.choice"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(Controls.ComboWidth(soundNames));
            if (ImGui.Combo("##alarmSoundType", ref selected, soundNames, soundNames.Length))
            {
                soundNumber = selected + (int)AlarmSound.MinNumber;
                config.SetAlarmSoundNumber(character, soundNumber);
            }

            ImGui.SameLine();
            if (ImGuiComponents.IconButton("##alarmSoundPlay", FontAwesomeIcon.Play, null, null, null,
                    new Vector2(ImGui.GetFrameHeight())))
                AlarmSound.Play((uint)soundNumber);
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip(Loc.T("settings.alarm_sound.play"));
            ImGui.EndDisabled();

            ImGui.TextColored(Theme.Dim, Loc.T(character != 0 ? "settings.alarm_sound.note" : "settings.alarm_sound.login"));
        });

    }
}
