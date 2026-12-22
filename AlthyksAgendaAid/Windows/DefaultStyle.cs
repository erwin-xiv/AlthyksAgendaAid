using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AlthyksAgendaAid.Windows;

/// <summary>
/// Pushes the fixed "Althyk - The Keeper" style around all of the plugin's windows, so that the theme selected in
/// Dalamud's settings has no influence on the plugin's appearance. Nothing is read from <c>ImGui.GetStyle()</c>.
///
/// Step 4d: colours (including tabs, tables, plots and navigation), float variables, padding, spacing and text alignment. More colours and style variables follow in later steps.
/// </summary>
internal static class DefaultStyle
{
    private static int pushedColors;
    private static int pushedVars;

    private static readonly (ImGuiCol Target, Vector4 Value)[] Colors =
    [
        (ImGuiCol.Text, Theme.PrimaryText),
        (ImGuiCol.TextDisabled, Theme.DisabledText),
        (ImGuiCol.WindowBg, Theme.Surface),
        (ImGuiCol.PopupBg, Theme.Elevated),

        // Frames (inputs, combo boxes, checkboxes)
        (ImGuiCol.FrameBg, Theme.Elevated),
        (ImGuiCol.FrameBgHovered, Theme.Selected),
        (ImGuiCol.FrameBgActive, Theme.Selected),

        // Buttons
        (ImGuiCol.Button, Theme.Elevated),
        (ImGuiCol.ButtonHovered, Theme.Selected),
        (ImGuiCol.ButtonActive, Theme.Amethyst),

        // Headers (selectables, list entries)
        (ImGuiCol.Header, Theme.Selected with { W = 0.6f }),
        (ImGuiCol.HeaderHovered, Theme.Selected),
        (ImGuiCol.HeaderActive, Theme.Amethyst),

        // Title bar and borders
        (ImGuiCol.TitleBg, Theme.Background),
        (ImGuiCol.TitleBgActive, Theme.Selected),
        (ImGuiCol.TitleBgCollapsed, Theme.Background),
        (ImGuiCol.MenuBarBg, Theme.Surface),
        (ImGuiCol.Border, Theme.SubtleBorder),
        (ImGuiCol.BorderShadow, new Vector4(0f, 0f, 0f, 0f)),

        // Scrollbars
        (ImGuiCol.ScrollbarBg, Theme.Background),
        (ImGuiCol.ScrollbarGrab, Theme.SubtleBorder),
        (ImGuiCol.ScrollbarGrabHovered, Theme.ControlBorder),
        (ImGuiCol.ScrollbarGrabActive, Theme.Lavender),

        // Separators and resize grips
        (ImGuiCol.Separator, Theme.SubtleBorder),
        (ImGuiCol.SeparatorHovered, Theme.ControlBorder),
        (ImGuiCol.SeparatorActive, Theme.Gold),
        (ImGuiCol.ResizeGrip, Theme.SubtleBorder),
        (ImGuiCol.ResizeGripHovered, Theme.ControlBorder),
        (ImGuiCol.ResizeGripActive, Theme.Gold),

        // Accents
        (ImGuiCol.CheckMark, Theme.Gold),
        (ImGuiCol.SliderGrab, Theme.Gold),
        (ImGuiCol.SliderGrabActive, Theme.GoldHover),

        // Not used by the plugin yet; set so that a Dalamud theme cannot leak into future UI.
        (ImGuiCol.TextSelectedBg, Theme.Amethyst with { W = 0.5f }),
        (ImGuiCol.ChildBg, new Vector4(0f, 0f, 0f, 0f)),
        (ImGuiCol.ModalWindowDimBg, new Vector4(0f, 0f, 0f, 0.5f)),
        (ImGuiCol.Tab, Theme.Surface),
        (ImGuiCol.TabHovered, Theme.Selected),
        (ImGuiCol.TabActive, Theme.Selected),
        (ImGuiCol.TabUnfocused, Theme.Surface),
        (ImGuiCol.TabUnfocusedActive, Theme.Selected),
        (ImGuiCol.PlotLines, Theme.Lavender),
        (ImGuiCol.PlotLinesHovered, Theme.Gold),
        (ImGuiCol.PlotHistogram, Theme.Gold),
        (ImGuiCol.PlotHistogramHovered, Theme.GoldHover),
        (ImGuiCol.TableHeaderBg, Theme.Elevated),
        (ImGuiCol.TableBorderStrong, Theme.SubtleBorder),
        (ImGuiCol.TableBorderLight, Theme.SubtleBorder with { W = 0.5f }),
        (ImGuiCol.TableRowBg, new Vector4(0f, 0f, 0f, 0f)),
        (ImGuiCol.TableRowBgAlt, new Vector4(1f, 1f, 1f, 0.03f)),
        (ImGuiCol.DragDropTarget, Theme.Focus),
        (ImGuiCol.NavHighlight, Theme.Focus),
        (ImGuiCol.NavWindowingHighlight, new Vector4(1f, 1f, 1f, 0.7f)),
        (ImGuiCol.NavWindowingDimBg, new Vector4(0f, 0f, 0f, 0.4f)),
    ];

    // Factors, not pixels: not scaled.
    private static readonly (ImGuiStyleVar Target, float Value)[] UnscaledFloats =
    [
        (ImGuiStyleVar.Alpha, 1f),
        (ImGuiStyleVar.DisabledAlpha, 0.6f),
    ];

    // Pixel metrics at scale 1; multiplied by the global UI scale when pushed.
    private static readonly (ImGuiStyleVar Target, float Value)[] Floats =
    [
        (ImGuiStyleVar.WindowRounding, 4f),
        (ImGuiStyleVar.WindowBorderSize, 1f),
        (ImGuiStyleVar.ChildRounding, 4f),
        (ImGuiStyleVar.ChildBorderSize, 1f),
        (ImGuiStyleVar.PopupRounding, 4f),
        (ImGuiStyleVar.PopupBorderSize, 1f),
        (ImGuiStyleVar.FrameRounding, 3f),
        (ImGuiStyleVar.FrameBorderSize, 0f),
        (ImGuiStyleVar.ScrollbarRounding, 6f),
        (ImGuiStyleVar.GrabRounding, 3f),
        (ImGuiStyleVar.TabRounding, 3f),
        (ImGuiStyleVar.ScrollbarSize, 14f),
        (ImGuiStyleVar.GrabMinSize, 12f),
        (ImGuiStyleVar.IndentSpacing, 21f),
    ];

    // Pixel metrics at scale 1; multiplied by the global UI scale when pushed.
    private static readonly (ImGuiStyleVar Target, Vector2 Value)[] Vectors =
    [
        (ImGuiStyleVar.WindowPadding, new Vector2(8f, 8f)),
        (ImGuiStyleVar.FramePadding, new Vector2(4f, 3f)),
        (ImGuiStyleVar.ItemSpacing, new Vector2(8f, 4f)),
        (ImGuiStyleVar.ItemInnerSpacing, new Vector2(4f, 4f)),
        (ImGuiStyleVar.CellPadding, new Vector2(4f, 2f)),
    ];

    // Alignments are ratios, not pixels: not scaled.
    private static readonly (ImGuiStyleVar Target, Vector2 Value)[] Alignments =
    [
        (ImGuiStyleVar.WindowTitleAlign, new Vector2(0f, 0.5f)),
        (ImGuiStyleVar.ButtonTextAlign, new Vector2(0.5f, 0.5f)),
        (ImGuiStyleVar.SelectableTextAlign, new Vector2(0f, 0f)),
    ];

    /// <summary>Pushes the style. Must be followed by exactly one <see cref="Pop"/> after a successful draw.</summary>
    public static void Push()
    {
        pushedColors = 0;
        pushedVars = 0;

        foreach (var (target, value) in Colors)
        {
            ImGui.PushStyleColor(target, value);
            pushedColors++;
        }

        foreach (var (target, value) in UnscaledFloats)
        {
            ImGui.PushStyleVar(target, value);
            pushedVars++;
        }

        var scale = ImGuiHelpers.GlobalScale;
        foreach (var (target, value) in Floats)
        {
            ImGui.PushStyleVar(target, value * scale);
            pushedVars++;
        }

        foreach (var (target, value) in Vectors)
        {
            ImGui.PushStyleVar(target, value * scale);
            pushedVars++;
        }

        foreach (var (target, value) in Alignments)
        {
            ImGui.PushStyleVar(target, value);
            pushedVars++;
        }
    }

    /// <summary>Pops exactly what <see cref="Push"/> pushed.</summary>
    public static void Pop()
    {
        if (pushedVars > 0)
            ImGui.PopStyleVar(pushedVars);
        if (pushedColors > 0)
            ImGui.PopStyleColor(pushedColors);

        pushedColors = 0;
        pushedVars = 0;
    }

    public static string Describe() => $"colors={pushedColors}, vars={pushedVars}";
}
