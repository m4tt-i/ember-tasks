using EmberTasks.Configuration;
using EmberTasks.Core.Runtime;
using EmberTasks.Kiln.Commands;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Storage;
using EmberTasks.Kiln.Ui;
using Kiln;

namespace EmberTasks;

/// <summary>
/// Initializes the minimal Ember Tasks mod foundation on supported Kiln runtimes.
/// </summary>
/// <remarks>
/// Version 0.3.7 adds server-owned task windows without exposing remote client synchronization yet.
/// </remarks>
public sealed class EmberTasksMod : Mod
{
    private EmberTasksRuntime? lastRuntime;
    private ModConfig<EmberTasksClientConfiguration>? clientConfiguration;
    private ModConfig<EmberTasksServerConfiguration>? serverConfiguration;
    private readonly WorldTaskService worldTasks = new();
    private readonly PersonalServerTaskService personalServerTasks = new();
    private TodoCommands? todoCommands;
    private ServerTasksWindow? serverTasksWindow;
    private LocalTasksWindow? localTasksWindow;

    /// <summary>
    /// Records the available runtime environment when Kiln loads Ember Tasks.
    /// </summary>
    public override void OnLoad()
    {
        clientConfiguration = Config.Register<EmberTasksClientConfiguration>(ConfigKind.Client, "ember-tasks-client");
        serverConfiguration = Config.Register<EmberTasksServerConfiguration>(ConfigKind.Server, "ember-tasks-server");
        LogRuntimeIfChanged();
        todoCommands = new TodoCommands(worldTasks, personalServerTasks);
        todoCommands.Register();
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
        todoCommands?.Dispose();
        todoCommands = null;
        serverTasksWindow?.Dispose();
        serverTasksWindow = null;
        worldTasks.Dispose();
        personalServerTasks.Dispose();

        if (RuntimeDiagnosticsEnabled())
        {
            Log.Info("Ember Tasks 0.3.7 unloaded.");
        }
    }

    private void OnClientTick(in TickInfo _)
    {
        LogRuntimeIfChanged();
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
        Log.Info($"Ember Tasks 0.3.7 runtime changed. {runtime.Describe()}");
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
            Log.Info("Ember Tasks 0.3.7 client UI is unavailable in this runtime.");
            return;
        }

        localTasksWindow = new LocalTasksWindow(
            Context.DataDirectory,
            key => Text(key),
            worldTasks,
            Context.Scheduler.Post,
            Context.Info.Version);
        Log.Info("Ember Tasks 0.3.7 task window registered. Press Alt+Q to open it.");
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
