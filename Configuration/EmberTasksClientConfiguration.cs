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

    /// <summary>
    /// Gets or sets whether pinned tasks with low priority are shown on the HUD.
    /// </summary>
    public bool ShowLowPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks with normal priority are shown on the HUD.
    /// </summary>
    public bool ShowNormalPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks with high priority are shown on the HUD.
    /// </summary>
    public bool ShowHighPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the task window hides completed tasks.
    /// </summary>
    public bool ShowOpenTasksOnly { get; set; }

    /// <summary>
    /// Gets or sets whether recipes can be noted in the crafting menus and are shown in the task window and on the HUD.
    /// </summary>
    public bool ShowRecipes { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned personal tasks are shown on the HUD.
    /// </summary>
    public bool ShowPersonalTasksOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned world tasks, or the shared tasks of a server, are shown on the HUD.
    /// </summary>
    public bool ShowWorldTasksOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned recipes are shown on the HUD.
    /// </summary>
    public bool ShowRecipesOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether completed tasks and ready recipes light up on the HUD.
    /// </summary>
    public bool ShowHudEffects { get; set; } = true;
}
