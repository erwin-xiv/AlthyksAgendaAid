using System.Numerics;

namespace AlthyksAgendaAid.Windows;

internal static class Theme
{
    public static readonly Vector4 Red = new(1f, 0.35f, 0.35f, 1f);
    public static readonly Vector4 Green = new(0.4f, 0.85f, 0.4f, 1f);
    public static readonly Vector4 Yellow = new(1f, 0.85f, 0.3f, 1f);
    public static readonly Vector4 Dim = new(0.65f, 0.65f, 0.65f, 1f);

    public static readonly Vector4 PillBackground = new(0.25f, 0.30f, 0.40f, 1f);

    /// <summary>Even lower contrast than <see cref="Dim"/>.</summary>
    public static readonly Vector4 Faint = new(0.28f, 0.28f, 0.28f, 1f);
}
