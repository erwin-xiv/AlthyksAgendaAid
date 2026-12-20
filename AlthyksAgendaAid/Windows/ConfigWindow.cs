using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AlthyksAgendaAid.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration configuration;

    public ConfigWindow(Plugin plugin)
        : base($"{Plugin.DisplayName} Settings###AlthyksAgendaAidConfig")
    {
        configuration = plugin.Configuration;

        Size = new Vector2(300, 150);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Dispose() { }

    public override void Draw()
    {
        // Configuration options go here; call configuration.Save() after changes.
    }
}
