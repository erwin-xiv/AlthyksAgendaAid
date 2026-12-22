using System.Numerics;

namespace AlthyksAgendaAid.Windows;

/// <summary>Palette from ".DESIGN/Althyk - The Keeper.md". Plain constants only: nothing here touches the ImGui style stack.</summary>
internal static class Theme
{
    private static Vector4 Hex(uint rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

    // Backgrounds and structure
    public static readonly Vector4 Background = Hex(0x17141B);
    public static readonly Vector4 Surface = Hex(0x241E2B);
    public static readonly Vector4 Elevated = Hex(0x302737);
    public static readonly Vector4 Selected = Hex(0x45364F);
    public static readonly Vector4 SubtleBorder = Hex(0x564B5E);
    public static readonly Vector4 ControlBorder = Hex(0x8C7B96);

    // Text and interaction
    public static readonly Vector4 PrimaryText = Hex(0xF1E9DD);
    public static readonly Vector4 SecondaryText = Hex(0xB6A9BD);
    public static readonly Vector4 DisabledText = Hex(0x82758A);
    public static readonly Vector4 Gold = Hex(0xC9A66A);
    public static readonly Vector4 GoldHover = Hex(0xE3C58D);
    public static readonly Vector4 Amethyst = Hex(0x85679F);
    public static readonly Vector4 Lavender = Hex(0xBBA5CF);
    public static readonly Vector4 Focus = Hex(0xD4B97F);
    public static readonly Vector4 Bronze = Hex(0xA88A64);

    // Semantic colours
    public static readonly Vector4 Green = Hex(0xA4B18A);
    public static readonly Vector4 Yellow = Hex(0xE0B56D);
    public static readonly Vector4 Red = Hex(0xDB8A82);
    public static readonly Vector4 Info = Hex(0xB9A5DA);

    // Names used by the existing UI code.
    /// <summary>Descriptions and metadata.</summary>
    public static readonly Vector4 Dim = SecondaryText;

    public static readonly Vector4 PillBackground = Background;

    /// <summary>Even lower contrast than <see cref="Dim"/>.</summary>
    public static readonly Vector4 Faint = DisabledText;
}
