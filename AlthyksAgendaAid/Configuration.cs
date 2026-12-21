using System;
using System.Collections.Generic;
using AlthyksAgendaAid.Models;
using Dalamud.Configuration;

namespace AlthyksAgendaAid;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Tasks are shared by all characters.</summary>
    public List<TaskItem> Tasks { get; set; } = [];

    /// <summary>User-created labels; the preset labels are not stored.</summary>
    public List<TaskLabel> CustomLabels { get; set; } = [];

    /// <summary>Task progress per character (content id), keyed by task id.</summary>
    public Dictionary<ulong, Dictionary<Guid, TaskProgress>> Progress { get; set; } = [];

    public bool ShowDtrEntry { get; set; } = true;

    /// <summary>Whether the main window was visible when the plugin was last unloaded.</summary>
    public bool MainWindowOpen { get; set; }

    /// <summary>Minimalized display mode: the main window shows nothing but the overview task list.</summary>
    public bool Minimized { get; set; }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
