namespace AlthyksAgendaAid.Windows;

/// <summary>
/// Pushes the fixed "Althyk - The Keeper" style around all of the plugin's windows, so that the theme selected in
/// Dalamud's settings has no influence on the plugin's appearance. Nothing is read from <c>ImGui.GetStyle()</c>.
///
/// Step 2: the scope exists and is balanced, but it does not push anything yet.
/// </summary>
internal static class DefaultStyle
{
    private static int pushedColors;
    private static int pushedVars;

    /// <summary>Pushes the style. Must be followed by exactly one <see cref="Pop"/> after a successful draw.</summary>
    public static void Push()
    {
        // Nothing yet; later steps add colours, then style variables.
        pushedColors = 0;
        pushedVars = 0;
    }

    /// <summary>Pops exactly what <see cref="Push"/> pushed.</summary>
    public static void Pop()
    {
        // Nothing to pop yet; later steps pop pushedVars, then pushedColors.
        pushedColors = 0;
        pushedVars = 0;
    }

    public static string Describe() => $"colors={pushedColors}, vars={pushedVars}";
}
