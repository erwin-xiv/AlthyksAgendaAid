using AlthyksAgendaAid.Localization;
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
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;

    public Configuration Configuration { get; }

    public readonly WindowSystem WindowSystem = new("AlthyksAgendaAid");
    private readonly TaskService tasks;
    private readonly AlarmService alarm;
    private readonly DtrService dtr;
    private MainWindow MainWindow { get; }
    private TaskEditorWindow TaskEditorWindow { get; }

    private readonly CommandInfo commandInfo;
    private readonly CommandInfo aliasInfo;

    // Throttles: the status bar and the character check run every second, the repeating-task reset every 10 seconds,
    // the alarm check every minute (and additionally whenever tasks change).
    private const long DtrIntervalMs = 1000;
    private const long ResetIntervalMs = 10_000;
    private const long AlarmIntervalMs = 60_000;
    private const long FlickerIntervalMs = 600;

    private long lastDtrUpdate;
    private long lastReset;
    private long lastAlarmCheck;
    private long lastFlicker;

    private static readonly System.TimeSpan DebugSoundDelay = System.TimeSpan.FromSeconds(1.5);
    private readonly System.Threading.CancellationTokenSource shutdown = new();

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        Loc.Initialize(Loc.Resolve(Configuration.Language, ClientState.ClientLanguage));

        tasks = new TaskService(Configuration);
        tasks.SyncPresetTasks();
        tasks.PurgeFinishedOneTimeTasks();
        TaskEditorWindow = new TaskEditorWindow(tasks);
        MainWindow = new MainWindow(this, tasks, TaskEditorWindow.Show);
        WindowSystem.AddWindow(TaskEditorWindow);
        WindowSystem.AddWindow(MainWindow);

        alarm = new AlarmService(tasks);
        tasks.Changed += alarm.Check;
        alarm.Triggered += OnAlarmTriggered;

        dtr = new DtrService(Configuration, tasks, alarm, OnDtrClick);

        commandInfo = new CommandInfo(OnCommand);
        aliasInfo = new CommandInfo(OnCommand);
        UpdateCommandHelp();
        CommandManager.AddHandler(CommandName, commandInfo);
        CommandManager.AddHandler(CommandAlias, aliasInfo);

        PluginInterface.UiBuilder.Draw += Draw;
        PluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
        Framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        shutdown.Cancel();
        Framework.Update -= OnFrameworkUpdate;
        tasks.Changed -= alarm.Check;
        alarm.Triggered -= OnAlarmTriggered;
        PluginInterface.UiBuilder.Draw -= Draw;
        PluginInterface.UiBuilder.OpenMainUi -= OpenMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;

        WindowSystem.RemoveAllWindows();
        MainWindow.Dispose();
        TaskEditorWindow.Dispose();
        dtr.Dispose();

        CommandManager.RemoveHandler(CommandName);
        CommandManager.RemoveHandler(CommandAlias);
    }

    /// <summary>
    /// Draws all windows inside the plugin's own style scope. An exception is logged and the style is deliberately
    /// not popped afterwards: popping while ImGui is in an unbalanced state crashes the whole client.
    /// </summary>
    private void Draw()
    {
        DefaultStyle.Push();
        try
        {
            WindowSystem.Draw();
        }
        catch (System.Exception ex)
        {
            Log.Error(ex, "Drawing failed ({State}); style scope left as is.", DefaultStyle.Describe());
            throw;
        }

        DefaultStyle.Pop();
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var now = System.Environment.TickCount64;

        if (now - lastReset >= ResetIntervalMs)
        {
            lastReset = now;
            tasks.ResetDueRepeatingTasks();
        }

        if (now - lastAlarmCheck >= AlarmIntervalMs)
        {
            lastAlarmCheck = now;
            alarm.Check();
        }

        // The flicker only runs while an alarm is active; it just swaps between two cached status bar texts.
        if (alarm.IsActive && now - lastFlicker >= FlickerIntervalMs)
        {
            lastFlicker = now;
            dtr.Flicker();
        }

        if (now - lastDtrUpdate >= DtrIntervalMs)
        {
            lastDtrUpdate = now;
            alarm.Tick();
            dtr.Update();
        }
    }

    private void OnCommand(string command, string args)
    {
        var trimmed = args.Trim();
        if (trimmed.StartsWith("debugsound", System.StringComparison.OrdinalIgnoreCase))
        {
            // Testing aid, played after a short delay so that it does not clash with the chat box's own sound for
            // entering a command:
            //   /agenda debugsound <1-16>      plays the sound of <se.N> in chat
            //   /agenda debugsound raw <id>    plays an internal sound effect id (to verify the <se.N> offset)
            var argument = trimmed["debugsound".Length..].Trim();
            var raw = argument.StartsWith("raw", System.StringComparison.OrdinalIgnoreCase);
            var numberText = raw ? argument["raw".Length..].Trim() : argument;
            var number = uint.TryParse(numberText, out var parsed) ? parsed : AlarmSound.DefaultNumber;
            if (!raw && number is < AlarmSound.MinNumber or > AlarmSound.MaxNumber)
            {
                ChatGui.PrintError($"[debugsound] Use a number from {AlarmSound.MinNumber} to {AlarmSound.MaxNumber}, or 'raw <id>'.");
                return;
            }

            var label = raw
                ? $"internal sound effect {number}"
                : $"<se.{number}> (internal {number + AlarmSound.ChatNumberOffset})";
            ChatGui.Print($"[debugsound] Playing {label} in {DebugSoundDelay.TotalSeconds:0.#} s.");
            Framework.RunOnTick(() => { if (raw) AlarmSound.PlayRaw(number); else AlarmSound.Play(number); },
                DebugSoundDelay, cancellationToken: shutdown.Token);
            return;
        }

        if (trimmed.StartsWith("debugtime", System.StringComparison.OrdinalIgnoreCase))
        {
            HandleDebugTime(trimmed["debugtime".Length..].Trim());
            return;
        }

        switch (trimmed.ToLowerInvariant())
        {
            case "config":
            case "settings":
                OpenSettings();
                break;
            case "keys":
                // Debug aid: show the translation keys instead of the texts (not saved).
                Loc.ShowKeys = !Loc.ShowKeys;
                RefreshLanguage();
                break;
            default:
                ToggleMainUiOnOverview();
                break;
        }
    }

    /// <summary>
    /// Testing aid: <c>/agenda debugtime +90m | -2h | +1d | yyyy-MM-dd HH:mm | off</c> shifts the plugin's clock
    /// (not saved); without argument it reports the current state.
    /// </summary>
    private void HandleDebugTime(string argument)
    {
        if (argument.Length > 0)
        {
            if (argument.Equals("off", System.StringComparison.OrdinalIgnoreCase))
                Clock.Reset();
            else if (!Clock.TryApply(argument, out var error))
            {
                ChatGui.PrintError($"[debugtime] {error}");
                return;
            }

            tasks.ResetDueRepeatingTasks();
            alarm.Check();
            dtr.Update();
        }

        ChatGui.Print(Clock.IsShifted
            ? $"[debugtime] Plugin time is {Clock.Now:yyyy-MM-dd HH:mm:ss} local (offset {Clock.Offset:d\\.hh\\:mm\\:ss})."
            : "[debugtime] Off, using the real time.");
    }

    public void UpdateDtr() => dtr.Rebuild();

    /// <summary>Applies the language chosen in the settings and refreshes the texts that are not drawn every frame.</summary>
    public void SetLanguage(LanguageSetting setting)
    {
        Configuration.Language = setting;
        Configuration.Save();
        Loc.SetLanguage(Loc.Resolve(setting, ClientState.ClientLanguage));
        RefreshLanguage();
    }

    private void RefreshLanguage()
    {
        UpdateCommandHelp();
        TaskEditorWindow.RefreshTitle();
        dtr.Rebuild();
    }

    private void UpdateCommandHelp()
    {
        commandInfo.HelpMessage = Loc.T("cmd.help", DisplayName, CommandName);
        aliasInfo.HelpMessage = Loc.T("cmd.alias", CommandName);
    }

    private void OnAlarmTriggered(System.Collections.Generic.IReadOnlyList<Models.TaskItem> triggered)
    {
        var character = TaskService.CurrentCharacter;
        if (character != 0 && Configuration.GetAlarmSound(character))
            AlarmSound.Play((uint)Configuration.GetAlarmSoundNumber(character));
    }

    /// <summary>Clicking the status bar entry acknowledges a running alarm and toggles the overview.</summary>
    private void OnDtrClick()
    {
        alarm.Acknowledge();
        dtr.Update();
        ToggleMainUiOnOverview();
    }

    public void ToggleMainUi() => MainWindow.Toggle();

    /// <summary>Hides the main window, or shows it on the overview section.</summary>
    public void ToggleMainUiOnOverview()
    {
        if (MainWindow.IsOpen)
            MainWindow.IsOpen = false;
        else
            MainWindow.Show(Section.Overview);
    }

    public void OpenMainUi() => MainWindow.Show(Section.Overview);
    public void OpenSettings() => MainWindow.Show(Section.Settings);
}
