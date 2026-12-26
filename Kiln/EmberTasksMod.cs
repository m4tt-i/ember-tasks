using EmberTasks.Configuration;
using EmberTasks.Core.Runtime;
using EmberTasks.Kiln.Commands;
using EmberTasks.Kiln.Integration;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Storage;
using EmberTasks.Kiln.Ui;
using Kiln;

namespace EmberTasks;

/// <summary>
/// Initializes the minimal Ember Tasks mod foundation on supported Kiln runtimes.
/// </summary>
public sealed class EmberTasksMod : Mod
{
    private EmberTasksRuntime? lastRuntime;
    private ModConfig<EmberTasksClientConfiguration>? clientConfiguration;
    private ModConfig<EmberTasksServerConfiguration>? serverConfiguration;
    private readonly WorldTaskService worldTasks = new();
    private readonly PersonalServerTaskService personalServerTasks = new();
    private TodoCommands? todoCommands;
    private EmberTasksCommunityLibrary? communityLibrary;
    private ServerCapabilityNetwork? serverCapabilityNetwork;
    private ServerTaskSnapshotNetwork? serverTaskSnapshotNetwork;
    private ServerTaskActionNetwork? serverTaskActionNetwork;
    private ServerTasksWindow? serverTasksWindow;
    private LocalTasksWindow? localTasksWindow;
    private PinnedTasksHud? pinnedTasksHud;
    private KeyBinding? toggleHudBinding;
    private KeyBinding? hudPointerBinding;
    private volatile bool isHudEnabled = true;
    private DateTimeOffset nextCapabilityRefreshAt;

    /// <summary>
    /// Records the available runtime environment when Kiln loads Ember Tasks.
    /// </summary>
    public override void OnLoad()
    {
        clientConfiguration = Config.Register<EmberTasksClientConfiguration>(ConfigKind.Client, "ember-tasks-client");
        serverConfiguration = Config.Register<EmberTasksServerConfiguration>(ConfigKind.Server, "ember-tasks-server");
        LogRuntimeIfChanged();
        communityLibrary = new EmberTasksCommunityLibrary(Context.Libraries);
        communityLibrary.Register();
        todoCommands = new TodoCommands(worldTasks, personalServerTasks);
        todoCommands.Register();
        serverCapabilityNetwork = new ServerCapabilityNetwork(Log.Info);
        serverCapabilityNetwork.Register();
        serverTaskSnapshotNetwork = new ServerTaskSnapshotNetwork(worldTasks, personalServerTasks, Log.Info);
        serverTaskSnapshotNetwork.SnapshotReceived += RefreshServerCapabilities;
        serverTaskSnapshotNetwork.Register();
        serverTaskActionNetwork = new ServerTaskActionNetwork(worldTasks, personalServerTasks, serverTaskSnapshotNetwork, Log.Info);
        serverTaskActionNetwork.Register();
        serverTasksWindow = new ServerTasksWindow(worldTasks, personalServerTasks);
        serverTasksWindow.Register();

        if (Client.Available && Client.IsClient)
        {
            Client.Tick += OnClientTick;
            InitializeClientWindow();
        }
    }

    /// <summary>
    /// Records that Kiln unloaded Ember Tasks.
    /// </summary>
    public override void OnUnload()
    {
        if (Client.Available && Client.IsClient)
        {
            Client.Tick -= OnClientTick;
        }

        hudPointerBinding?.Dispose();
        hudPointerBinding = null;
        toggleHudBinding?.Dispose();
        toggleHudBinding = null;
        pinnedTasksHud?.Dispose();
        pinnedTasksHud = null;
        localTasksWindow?.Dispose();
        localTasksWindow = null;
        communityLibrary = null;
        todoCommands?.Dispose();
        todoCommands = null;
        serverTaskActionNetwork?.Dispose();
        serverTaskActionNetwork = null;
        if (serverTaskSnapshotNetwork is not null)
        {
            serverTaskSnapshotNetwork.SnapshotReceived -= RefreshServerCapabilities;
        }

        serverTaskSnapshotNetwork?.Dispose();
        serverTaskSnapshotNetwork = null;
        serverCapabilityNetwork?.Dispose();
        serverCapabilityNetwork = null;
        serverTasksWindow?.Dispose();
        serverTasksWindow = null;
        worldTasks.Dispose();
        personalServerTasks.Dispose();

        if (RuntimeDiagnosticsEnabled())
        {
            Log.Info($"Ember Tasks {Context.Info.Version} unloaded.");
        }
    }

    private void OnClientTick(in TickInfo _)
    {
        LogRuntimeIfChanged();
        serverTaskSnapshotNetwork?.RetryOverdueRequest();

        if (!Client.IsRemote
            || !Client.InGame
            || serverTaskSnapshotNetwork?.State != ServerTaskSnapshotState.Available
            || serverCapabilityNetwork?.IsWaitingForReply == true
            || DateTimeOffset.UtcNow < nextCapabilityRefreshAt)
        {
            return;
        }

        RefreshServerCapabilities();
    }

    private void RefreshServerCapabilities()
    {
        if (!Client.IsRemote)
        {
            return;
        }

        if (serverCapabilityNetwork?.RequestRefresh() == true)
        {
            nextCapabilityRefreshAt = DateTimeOffset.UtcNow.AddSeconds(2);
        }
    }

    private void LogRuntimeIfChanged()
    {
        if (!RuntimeDiagnosticsEnabled())
        {
            return;
        }

        var runtime = KilnRuntimeDetector.Detect();

        if (lastRuntime == runtime)
        {
            return;
        }

        lastRuntime = runtime;
        Log.Info($"Ember Tasks {Context.Info.Version} runtime changed. {runtime.Describe()}");
    }

    private bool RuntimeDiagnosticsEnabled()
    {
        return Client.Available && Client.IsClient
            ? clientConfiguration?.Value.EnableRuntimeDiagnostics == true
            : serverConfiguration?.Value.EnableRuntimeDiagnostics == true;
    }

    private void InitializeClientWindow()
    {
        if (!Ui.Available)
        {
            Log.Info($"Ember Tasks {Context.Info.Version} client UI is unavailable in this runtime.");
            return;
        }

        localTasksWindow = new LocalTasksWindow(
            Context.DataDirectory,
            key => Text(key),
            worldTasks,
            serverCapabilityNetwork!,
            serverTaskSnapshotNetwork!,
            serverTaskActionNetwork!,
            Context.Scheduler.Post,
            Context.Info.Version);
        Log.Info($"Ember Tasks {Context.Info.Version} task window registered. Press F8 to open it.");
        InitializePinnedTasksHud(localTasksWindow);
    }

    private void InitializePinnedTasksHud(LocalTasksWindow window)
    {
        if (!Hud.Available)
        {
            Log.Info("The Ember Tasks HUD for pinned tasks is unavailable in this runtime.");
            return;
        }

        pinnedTasksHud = new PinnedTasksHud(key => Text(key), window, () => isHudEnabled);
        window.ConnectHud(() => isHudEnabled, ToggleHud, GetHudHint);
        isHudEnabled = clientConfiguration!.Value.ShowPinnedTasksHud;
        clientConfiguration.Changed += _ => isHudEnabled = clientConfiguration.Value.ShowPinnedTasksHud;

        // Unassigned by default, so it cannot conflict with a key the player already uses.
        toggleHudBinding = KeyBindings.Register(
            "ember-tasks.toggle-hud",
            "None",
            ToggleHud,
            Text("key.toggleHud"),
            Text("key.category"));

        // "Backquote" is the key left of 1 on every keyboard layout, for example ^ on a German one.
        hudPointerBinding = KeyBindings.Register(
            "ember-tasks.hud-pointer",
            "Backquote",
            () => pinnedTasksHud?.BeginPointer(),
            Text("key.hudPointer"),
            Text("key.category"));
        hudPointerBinding.OnRelease = () => pinnedTasksHud?.EndPointer();

        // Kiln removes this subscription when the mod unloads.
        Events.On<RenderFrameEvent>(frame => pinnedTasksHud?.Draw(frame));
    }

    /// <summary>Explains the HUD switch and names the key that shows the mouse pointer.</summary>
    private string GetHudHint()
    {
        var hint = Text("hud.switchHint");

        if (hudPointerBinding is not { } binding || binding.KeyboardKey.IsNone)
        {
            return hint;
        }

        var key = binding.KeyboardKey == binding.Default ? Text("hud.defaultPointerKey") : binding.KeyboardKey.ToString();
        return $"{hint}\n{Text("hud.pointerHint")} {key}";
    }

    /// <summary>Shows or hides the HUD at once and saves the choice as soon as Kiln allows it.</summary>
    private void ToggleHud()
    {
        var isEnabled = !isHudEnabled;
        isHudEnabled = isEnabled;

        // Settings may only be saved on Kiln's tick thread, which is not always the client's main thread.
        Client.Post(() =>
        {
            if (Game.IsTickThread)
            {
                SaveHudSetting(isEnabled);
            }
            else
            {
                Context.Scheduler.Post(() => SaveHudSetting(isEnabled));
            }
        });
    }

    private void SaveHudSetting(bool isEnabled) =>
        clientConfiguration?.Set("showPinnedTasksHud", isEnabled);

    [Subscribe]
    private void OnWorldLoaded(WorldLoadedEvent worldLoaded)
    {
        worldTasks.Activate();
        personalServerTasks.Activate();
        serverTasksWindow?.Register();
    }

    [Subscribe]
    private void OnServerStopping(ServerStoppingEvent serverStopping)
    {
        worldTasks.Deactivate();
        personalServerTasks.Deactivate();
    }
}
