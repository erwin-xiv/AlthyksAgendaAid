using System;
using System.Numerics;
using AlthyksAgendaAid.Localization;
using AlthyksAgendaAid.Models;
using AlthyksAgendaAid.Services;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AlthyksAgendaAid.Windows;

/// <summary>The single window used to create a new task or edit an existing one.</summary>
public class TaskEditorWindow : Window, IDisposable
{
    private const string TitleId = "###AlthyksAgendaAidTaskEditor";
    private static string NewTitle => Loc.T("editor.title.new") + TitleId;
        private static string EditTitle => Loc.T("editor.title.edit") + TitleId;

    private readonly TaskService tasks;
    private TaskEditor? editor;
    private bool isNew = true;

    public TaskEditorWindow(TaskService tasks)
        : base(NewTitle)
    {
        this.tasks = tasks;

        // The editor keeps its button row at the bottom and scrolls its form itself, so the window must not scroll.
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

        Size = new Vector2(520, 380);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(520, 380),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public void Dispose() { }

    /// <summary>Re-reads the window title, e.g. after the language changed.</summary>
    public void RefreshTitle() => WindowName = isNew ? NewTitle : EditTitle;

    /// <summary>Opens the window for a new task (<c>null</c>) or for editing the given task.</summary>
    public void Show(TaskItem? task)
    {
        editor = new TaskEditor(tasks, task);
        isNew = task is null;
        RefreshTitle();
        IsOpen = true;
    }

    public override void Draw()
    {
        if (editor is null)
        {
            IsOpen = false;
            return;
        }

        if (editor.Draw())
        {
            editor = null;
            IsOpen = false;
        }
    }

    public override void OnClose() => editor = null;
}
