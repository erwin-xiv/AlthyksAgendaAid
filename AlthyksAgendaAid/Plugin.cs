using AlthyksAgendaAid.Services;
using AlthyksAgendaAid.Windows;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace AlthyksAgendaAid;

public sealed class Plugin : IDalamudPlugin
{
    public const string DisplayName = "Althyk's Agenda Aid";

    private const string CommandName = "/agenda";
    private const string CommandAlias = "/aaa";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IDtrBar DtrBar { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;

    public Configuration Configuration { get; }

    public readonly WindowSystem WindowSystem = new("AlthyksAgendaAid");
    private readonly TaskService tasks;
    private readonly DtrService dtr;
    private MainWindow MainWindow { get; }
    private TaskEditorWindow TaskEditorWindow { get; }

    private long lastUpdate;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        tasks = new TaskService(Configuration);
        tasks.SyncPresetTasks();
        tasks.PurgeFinishedOneTimeTasks();
        TaskEditorWindow = new TaskEditorWindow(tasks);
        MainWindow = new MainWindow(this, tasks, TaskEditorWindow.Show);
        WindowSystem.AddWindow(TaskEditorWindow);
        WindowSystem.AddWindow(MainWindow);

        dtr = new DtrService(Configuration, tasks, ToggleMainUi);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = $"Toggle the {DisplayName} main window. Use \"{CommandName} config\" to open the settings.",
        });
        CommandManager.AddHandler(CommandAlias, new CommandInfo(OnCommand)
        {
            HelpMessage = $"Alias for {CommandName}.",
        });

        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
        Framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;

        WindowSystem.RemoveAllWindows();
        MainWindow.Dispose();
        TaskEditorWindow.Dispose();
        dtr.Dispose();

        CommandManager.RemoveHandler(CommandName);
        CommandManager.RemoveHandler(CommandAlias);
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var now = System.Environment.TickCount64;
        if (now - lastUpdate >= 1000)
        {
            lastUpdate = now;
            tasks.ResetDueRepeatingTasks();
            dtr.Update();
        }
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "config":
            case "settings":
                OpenSettings();
                break;
            default:
                ToggleMainUiOnOverview();
                break;
        }
    }

    public void UpdateDtr() => dtr.Update();

    public void ToggleMainUi() => MainWindow.Toggle();

    /// <summary>Hides the main window, or shows it on the overview section.</summary>
    public void ToggleMainUiOnOverview()
    {
        if (MainWindow.IsOpen)
            MainWindow.IsOpen = false;
        else
            MainWindow.Show(Section.Overview);
    }

    public void OpenSettings() => MainWindow.Show(Section.Settings);
}
