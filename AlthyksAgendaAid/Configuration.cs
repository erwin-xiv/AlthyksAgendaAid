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

    /// <summary>Plugin language; Auto follows the game client language (English if unsupported).</summary>
    public Localization.LanguageSetting Language { get; set; } = Localization.LanguageSetting.Auto;

    public bool ShowDtrEntry { get; set; } = true;

    /// <summary>Status bar entry: colour the due, in-progress and done counts.</summary>
    public bool DtrColoredDetails { get; set; } = true;

    /// <summary>Whether the main window was visible when the plugin was last unloaded.</summary>
    public bool MainWindowOpen { get; set; }

    /// <summary>Compact mode: the main window shows nothing but the overview task list.</summary>
    public bool CompactMode { get; set; }

    /// <summary>Last window size (width, height) in full view mode; 0 = not stored yet.</summary>
    public float FullViewWidth { get; set; }
    public float FullViewHeight { get; set; }

    /// <summary>Last window size (width, height) in compact mode; 0 = not stored yet.</summary>
    public float CompactWidth { get; set; }
    public float CompactHeight { get; set; }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
