using System;
using System.Numerics;
using AlthyksAgendaAid.Services;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AlthyksAgendaAid.Windows;

/// <summary>Separate window for creating a new task.</summary>
public class NewTaskWindow : Window, IDisposable
{
    private readonly TaskService tasks;
    private TaskEditor? editor;

    public NewTaskWindow(TaskService tasks)
        : base("New task###AlthyksAgendaAidNewTask")
    {
        this.tasks = tasks;

        Size = new Vector2(520, 320);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(380, 280),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public void Dispose() { }

    /// <summary>Opens the window with a fresh, empty editor.</summary>
    public void Show()
    {
        editor = new TaskEditor(tasks, null);
        IsOpen = true;
    }

    public override void Draw()
    {
        editor ??= new TaskEditor(tasks, null);
        if (editor.Draw())
        {
            editor = null;
            IsOpen = false;
        }
    }

    public override void OnClose() => editor = null;
}
