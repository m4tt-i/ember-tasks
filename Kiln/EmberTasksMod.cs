using EmberTasks.Core.Runtime;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks;

/// <summary>
/// Initializes the minimal Ember Tasks mod foundation on supported Kiln runtimes.
/// </summary>
/// <remarks>
/// Version 0.1.2 establishes storage adapters and schemas. It deliberately does not create or synchronize task data
/// until a later user-facing feature selects an appropriate storage scope.
/// </remarks>
public sealed class EmberTasksMod : Mod
{
    private EmberTasksRuntime? lastRuntime;

    /// <summary>
    /// Records the available runtime environment when Kiln loads Ember Tasks.
    /// </summary>
    public override void OnLoad()
    {
        LogRuntimeIfChanged();

        if (Client.Available && Client.IsClient)
        {
            Client.Tick += OnClientTick;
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

        Log.Info("Ember Tasks 0.1.2 unloaded.");
    }

    private void OnClientTick(in TickInfo _)
    {
        LogRuntimeIfChanged();
    }

    private void LogRuntimeIfChanged()
    {
        var runtime = KilnRuntimeDetector.Detect();

        if (lastRuntime == runtime)
        {
            return;
        }

        lastRuntime = runtime;
        Log.Info($"Ember Tasks 0.1.2 runtime changed. {runtime.Describe()}");
    }
}
