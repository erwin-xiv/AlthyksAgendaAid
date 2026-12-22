using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>Scope helper that always calls EndChild.</summary>
internal readonly struct ImRaiiChild : IDisposable
{
    private ImRaiiChild(bool _) { }

    public static ImRaiiChild Begin(string id, Vector2 size, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
    {
        ImGui.BeginChild(id, size, false, flags);
        return new ImRaiiChild(true);
    }

    public void Dispose() => ImGui.EndChild();
}
