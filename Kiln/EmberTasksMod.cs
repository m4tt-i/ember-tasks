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
/// <remarks>
/// Version 0.4.8 retains the latest server-task snapshot while an updated snapshot is requested.
/// </remarks>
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
            Log.Info("Ember Tasks 0.4.8 unloaded.");
        }
    }

    private void OnClientTick(in TickInfo _)
    {
        LogRuntimeIfChanged();

        if (!Client.IsRemote
            || !Client.InGame
            || serverTaskSnapshotNetwork?.State != ServerTaskSnapshotState.Available
            || serverCapabilityNetwork?.State == ServerCapabilityState.AwaitingReply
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
        Log.Info($"Ember Tasks 0.4.8 runtime changed. {runtime.Describe()}");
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
            Log.Info("Ember Tasks 0.4.8 client UI is unavailable in this runtime.");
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
        Log.Info("Ember Tasks 0.4.8 task window registered. Press F8 to open it.");
    }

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
