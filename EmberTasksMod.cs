using Kiln;

namespace EmberTasks;

/// <summary>
/// Initializes the minimal Ember Tasks mod foundation on supported Kiln runtimes.
/// </summary>
/// <remarks>
/// Version 0.0.1 deliberately contains no task, storage, networking, or user-interface functionality.
/// </remarks>
public sealed class EmberTasksMod : Mod
{
    /// <summary>
    /// Records that Kiln loaded the Ember Tasks foundation.
    /// </summary>
    public override void OnLoad()
    {
        Log.Info("Ember Tasks 0.0.1 initialized.");
    }
}
