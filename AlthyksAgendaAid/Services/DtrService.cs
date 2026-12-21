using System;
using AlthyksAgendaAid.Models;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace AlthyksAgendaAid.Services;

/// <summary>Status bar (DTR) entry showing open, done and due task counts.</summary>
public sealed class DtrService : IDisposable
{
    private const string EntryTitle = "Althyk's Agenda Aid";
    private const ushort GreenColor = 45;
    private const ushort RedColor = 17;
    private const ushort YellowColor = 25;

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

        if (counts.Due > 0)
            builder.AddUiForeground($"{OpenPrefix} {counts.Open} ({counts.Due})", RedColor);
        else
            builder.AddText($"{OpenPrefix} {counts.Open}");

        builder.AddText(" ");
        if (counts.InProgress > 0)
        {
            builder.AddUiForeground($"{InProgressOpen} {counts.InProgress} {InProgressClose}", YellowColor);
            builder.AddText(" ");
        }

        builder.AddUiForeground($"{DonePrefix} {counts.Done}", GreenColor);

        entry.Text = builder.Build();

        var tooltip = $"Todos: {counts.Todo}";
        if (counts.InProgress > 0)
            tooltip += $" - In Progress: {counts.InProgress}";
        if (counts.Due > 0)
            tooltip += $" - Due: {counts.Due}";
        tooltip += $" - Done: {counts.Done}";

        if (tooltip != lastTooltip)
        {
            lastTooltip = tooltip;
            entry.Tooltip = new SeStringBuilder().AddText(tooltip).Build();
        }
    }

    public void Dispose() => entry.Remove();
}
