using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>Styled controls following ".DESIGN/Althyk - The Keeper".</summary>
internal static class Controls
{
    /// <summary>
    /// Primary action: Keeper's Gold fill with Eternal Obsidian text. Gold means importance, so use it sparingly.
    /// Pushes and pops its own four colours around a single button.
    /// </summary>
    public static bool PrimaryButton(string label, Vector2 size = default)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, Theme.Gold);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Theme.GoldHover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Theme.Focus);
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.Background);
        var clicked = ImGui.Button(label, size);
        ImGui.PopStyleColor(4);
        return clicked;
    }
}
