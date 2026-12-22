using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>
/// Pushes the fixed "Althyk - The Keeper" style around all of the plugin's windows, so that the theme selected in
/// Dalamud's settings has no influence on the plugin's appearance. Nothing is read from <c>ImGui.GetStyle()</c>.
///
/// Step 3: four core colours. Further colours and style variables follow in later steps.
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
