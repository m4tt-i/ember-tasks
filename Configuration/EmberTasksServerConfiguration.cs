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

    /// <summary>
    /// Gets or sets whether players may choose the bases whose chests count, also while they are somewhere else.
    /// </summary>
    [Comment("Lets players choose the bases whose chests count, also from far away. If this is off, only the base they stand in counts.")]
    [ShowWhen(nameof(AllowBaseChestCounting))]
    public bool AllowChoosingBases { get; set; } = true;

    /// <summary>
    /// Gets or sets whether every player may share recipes, instead of only players who manage shared tasks.
    /// </summary>
    [Comment("Lets every player share recipes with everyone. Turn this off so that only administrators can.")]
    public bool AllowPlayersToShareRecipes { get; set; } = true;

    /// <summary>
    /// Gets or sets whether every player may share tasks, instead of only players who manage shared tasks.
    /// </summary>
    [Comment("Lets every player share tasks with everyone. Turn this off so that only administrators can.")]
    public bool AllowPlayersToShareTasks { get; set; } = true;
}
