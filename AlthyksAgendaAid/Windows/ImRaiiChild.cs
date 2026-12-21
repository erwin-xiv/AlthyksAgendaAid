using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace AlthyksAgendaAid.Windows;

/// <summary>Scope helper that always calls EndChild.</summary>
internal readonly struct ImRaiiChild : IDisposable
{
    private ImRaiiChild(bool _) { }

    public static ImRaiiChild Begin(string id, Vector2 size)
    {
        ImGui.BeginChild(id, size);
        return new ImRaiiChild(true);
    }

    public void Dispose() => ImGui.EndChild();
}
