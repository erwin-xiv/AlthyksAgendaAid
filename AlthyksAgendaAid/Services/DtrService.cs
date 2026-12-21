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

    private readonly Configuration configuration;
    private readonly TaskService tasks;
    private readonly IDtrBarEntry entry;

    public DtrService(Configuration configuration, TaskService tasks, Action onClick)
    {
        this.configuration = configuration;
        this.tasks = tasks;

        entry = Plugin.DtrBar.Get(EntryTitle);
        entry.Tooltip = new SeStringBuilder().AddText("Click to toggle the Agenda window.").Build();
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
            builder.AddUiForeground($"O: {counts.Open} ({counts.Due}!)", RedColor);
        else
            builder.AddText($"O: {counts.Open}");

        builder.AddText(" ");
        builder.AddUiForeground($"D: {counts.Done}", GreenColor);

        entry.Text = builder.Build();
    }

    public void Dispose() => entry.Remove();
}
