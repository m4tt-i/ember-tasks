namespace EmberTasks.Configuration;

/// <summary>
/// Contains settings that belong only to the local Ember Tasks client installation.
/// </summary>
public sealed class EmberTasksClientConfiguration
{
    /// <summary>
    /// Gets or sets whether Ember Tasks writes runtime transition diagnostics on this client.
    /// </summary>
    public bool EnableRuntimeDiagnostics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks are shown on the HUD while playing.
    /// </summary>
    public bool ShowPinnedTasksHud { get; set; } = true;
}
