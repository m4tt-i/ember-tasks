namespace EmberTasks.Configuration;

/// <summary>
/// Contains settings that belong to the Ember Tasks server or locally hosted world.
/// </summary>
public sealed class EmberTasksServerConfiguration
{
    /// <summary>
    /// Gets or sets whether Ember Tasks writes runtime transition diagnostics on this server.
    /// </summary>
    public bool EnableRuntimeDiagnostics { get; set; } = true;
}
