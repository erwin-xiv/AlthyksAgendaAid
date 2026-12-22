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

    /// <summary>
    /// Fieldset: a subtle outline around <paramref name="content"/> with the caption set into the top edge.
    /// Uses no style pushes, so nothing can get unbalanced.
    /// </summary>
    public static void Fieldset(string caption, System.Action content)
    {
        var scale = Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        var pad = new Vector2(8, 6) * scale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var captionSize = ImGui.CalcTextSize(caption);

        ImGui.SetCursorScreenPos(start + new Vector2(pad.X, captionSize.Y + pad.Y));
        ImGui.BeginGroup();
        content();
        ImGui.EndGroup();
        var contentMax = ImGui.GetItemRectMax();

        var borderMin = new Vector2(start.X, start.Y + captionSize.Y / 2);
        var borderMax = new Vector2(start.X + width, contentMax.Y + pad.Y);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRect(borderMin, borderMax, ImGui.GetColorU32(Theme.SubtleBorder), 4 * scale);

        // Break the top edge behind the caption, then draw the caption on top.
        var captionPos = new Vector2(start.X + pad.X, start.Y);
        var gap = new Vector2(4 * scale, 0);
        drawList.AddRectFilled(captionPos - gap, captionPos + captionSize + gap, ImGui.GetColorU32(Theme.Surface));
        drawList.AddText(captionPos, ImGui.GetColorU32(Theme.SecondaryText), caption);

        ImGui.SetCursorScreenPos(new Vector2(start.X, borderMax.Y));
        ImGui.Dummy(new Vector2(width, 0));
    }
}
