using Kiln;

namespace EmberTasks.Configuration;

/// <summary>
/// Contains settings that belong to the Ember Tasks server or locally hosted world.
/// </summary>
public sealed class EmberTasksServerConfiguration
{
    /// <summary>
    /// Gets or sets whether Ember Tasks writes runtime transition diagnostics on this server.
    /// </summary>
    [Comment("Writes extra lines about world and server changes to the Kiln log. Useful when you report a problem.")]
    public bool EnableRuntimeDiagnostics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether players see how many of a recipe's ingredients lie in the chests of the base they stand in.
    /// </summary>
    [Comment("Lets players count the chests of the base they stand in for their noted recipes. Only players who may open chests get an answer.")]
    public bool AllowBaseChestCounting { get; set; } = true;
}
