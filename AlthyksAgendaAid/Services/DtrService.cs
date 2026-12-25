using System;
using AlthyksAgendaAid.Localization;
using AlthyksAgendaAid.Models;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace AlthyksAgendaAid.Services;

/// <summary>Status bar (DTR) entry showing open, done and due task counts.</summary>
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
    private readonly IDtrBarEntry entry;
    private string? lastTooltip;

    public DtrService(Configuration configuration, TaskService tasks, Action onClick)
    {
        this.configuration = configuration;
        this.tasks = tasks;

        entry = Plugin.DtrBar.Get(EntryTitle);
        entry.OnClick = _ => onClick();
        Update();
    }

    public void Update()
    {
        entry.Shown = configuration.ShowDtrEntry;
        if (!entry.Shown)
            return;

        var counts = tasks.GetCounts();
        var builder = new SeStringBuilder();

        var colored = configuration.DtrColoredDetails;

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

        entry.Text = builder.Build();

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

    private static void AddDetail(SeStringBuilder builder, string text, ushort color, bool colored)
    {
        if (colored)
            builder.AddUiForeground(text, color);
        else
            builder.AddText(text);
    }

    public void Dispose() => entry.Remove();
}
