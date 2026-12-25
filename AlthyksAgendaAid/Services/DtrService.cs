using System;
using AlthyksAgendaAid.Localization;
using AlthyksAgendaAid.Models;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace AlthyksAgendaAid.Services;

/// <summary>
/// Status bar (DTR) entry showing open, done and due task counts. While an alarm is running, the entry flickers
/// between its normal look and an all-red one. The strings are only rebuilt when the counts or the settings change;
/// flickering just swaps between two cached strings.
/// </summary>
public sealed class DtrService : IDisposable
{
    private const string EntryTitle = "Althyk's Agenda Aid";
    private const ushort DoneTodosColor = 43;
    private const ushort DueTodosColor = 17;
    private const ushort InProgressTodosColor = 22;

    // Game glyphs (private use area of the FFXIV font).
    private const string OpenPrefix = "\ue05c";
    private const string DonePrefix = "\ue05b";
    private const string InProgressOpen = "\ue040";
    private const string InProgressClose = "\ue041";

    private readonly Configuration configuration;
    private readonly TaskService tasks;
    private readonly AlarmService alarm;
    private readonly IDtrBarEntry entry;

    private TaskCounts? builtCounts;
    private bool builtColored;
    private SeString normalText = new();
    private SeString alarmText = new();
    private string? lastTooltip;

    /// <summary>The text currently set on the entry (true = all red); null forces the next apply.</summary>
    private bool? showingRed;

    /// <summary>The phase the next flicker step switches to.</summary>
    private bool redPhase;

    public DtrService(Configuration configuration, TaskService tasks, AlarmService alarm, Action onClick)
    {
        this.configuration = configuration;
        this.tasks = tasks;
        this.alarm = alarm;

        entry = Plugin.DtrBar.Get(EntryTitle);
        entry.OnClick = _ => onClick();
        Rebuild();
    }

    /// <summary>Like <see cref="Update"/>, but rebuilds all strings (settings or language changed).</summary>
    public void Rebuild()
    {
        builtCounts = null;
        lastTooltip = null;
        Update();
    }

    /// <summary>Once per second: refreshes the counts (rebuilding only when they changed) and ends a finished alarm.</summary>
    public void Update()
    {
        entry.Shown = configuration.ShowDtrEntry;
        if (!entry.Shown)
            return;

        var counts = tasks.GetCounts();
        var colored = configuration.DtrColoredDetails;
        var rebuilt = builtCounts != counts || builtColored != colored;
        if (rebuilt)
        {
            builtCounts = counts;
            builtColored = colored;
            normalText = BuildNormal(counts, colored);
            alarmText = new SeStringBuilder().AddUiForeground(PlainText(counts), DueTodosColor).Build();
            showingRed = null;
        }

        if (!alarm.IsActive)
            redPhase = false;
        ApplyText();

        // The tooltip only changes with the counts (and the debug clock note while it is shifted).
        if (!rebuilt && !Clock.IsShifted)
            return;

        var tooltip = Loc.T("dtr.todos", counts.Todo);
        if (counts.Due > 0)
            tooltip += " - " + Loc.T("dtr.due", counts.Due);
        if (counts.InProgress > 0)
            tooltip += " - " + Loc.T("dtr.inprogress", counts.InProgress);
        tooltip += " - " + Loc.T("dtr.done", counts.Done);
        if (Clock.IsShifted)
            tooltip += $" - [debugtime {Clock.Now:yyyy-MM-dd HH:mm}]";

        if (tooltip != lastTooltip)
        {
            lastTooltip = tooltip;
            entry.Tooltip = new SeStringBuilder().AddText(tooltip).Build();
        }
    }

    /// <summary>While an alarm runs: one flicker step, called every few hundred milliseconds.</summary>
    public void Flicker()
    {
        if (!entry.Shown)
            return;

        redPhase = alarm.IsActive && !redPhase;
        ApplyText();
    }

    private void ApplyText()
    {
        var wantRed = alarm.IsActive && redPhase;
        if (wantRed == showingRed)
            return;

        showingRed = wantRed;
        entry.Text = wantRed ? alarmText : normalText;
    }

    private static SeString BuildNormal(TaskCounts counts, bool colored)
    {
        var builder = new SeStringBuilder();

        if (counts.Due > 0)
            AddDetail(builder, $"{OpenPrefix} {counts.Open} ({counts.Due})", DueTodosColor, colored);
        else
            builder.AddText($"{OpenPrefix} {counts.Open}");

        builder.AddText(" ");
        if (counts.InProgress > 0)
        {
            AddDetail(builder, $"{InProgressOpen} {counts.InProgress} {InProgressClose}", InProgressTodosColor, colored);
            builder.AddText(" ");
        }

        AddDetail(builder, $"{DonePrefix} {counts.Done}", DoneTodosColor, colored);
        return builder.Build();
    }

    /// <summary>The entry's text without any colour; the alarm look wraps all of it in red.</summary>
    public static string PlainText(TaskCounts counts)
    {
        var open = counts.Due > 0
            ? $"{OpenPrefix} {counts.Open} ({counts.Due})"
            : $"{OpenPrefix} {counts.Open}";
        var inProgress = counts.InProgress > 0
            ? $"{InProgressOpen} {counts.InProgress} {InProgressClose} "
            : string.Empty;
        return $"{open} {inProgress}{DonePrefix} {counts.Done}";
    }

    private static void AddDetail(SeStringBuilder builder, string text, ushort color, bool colored)
    {
        if (colored)
            builder.AddUiForeground(text, color);
        else
            builder.AddText(text);
    }

    public void Dispose() => entry.Remove();
}
