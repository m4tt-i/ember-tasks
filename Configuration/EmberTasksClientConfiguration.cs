using Kiln;

namespace EmberTasks.Configuration;

/// <summary>
/// Contains settings that belong only to the local Ember Tasks client installation.
/// </summary>
public sealed class EmberTasksClientConfiguration
{
    /// <summary>
    /// Gets or sets whether Ember Tasks writes runtime transition diagnostics on this client.
    /// </summary>
    [Comment("Writes extra lines about world and server changes to the Kiln log. Useful when you report a problem.")]
    public bool EnableRuntimeDiagnostics { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks are shown on the HUD while playing.
    /// </summary>
    [Comment("Shows your pinned tasks and noted recipes on the screen while you play.")]
    public bool ShowPinnedTasksHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks with low priority are shown on the HUD.
    /// </summary>
    [Comment("Shows pinned tasks with low priority on the screen.")]
    public bool ShowLowPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks with normal priority are shown on the HUD.
    /// </summary>
    [Comment("Shows pinned tasks with normal priority on the screen.")]
    public bool ShowNormalPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned tasks with high priority are shown on the HUD.
    /// </summary>
    [Comment("Shows pinned tasks with high priority on the screen.")]
    public bool ShowHighPriorityOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the task window hides completed tasks.
    /// </summary>
    [Comment("Hides completed tasks in the F8 window.")]
    public bool ShowOpenTasksOnly { get; set; }

    /// <summary>
    /// Gets or sets whether recipes can be noted in the crafting menus and are shown in the task window and on the HUD.
    /// </summary>
    [Comment("Lets you note recipes with F in the crafting menus. Turn this off to hide recipes everywhere and give F back to the game.")]
    public bool ShowRecipes { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the chests of the player's base count for noted recipes.
    /// </summary>
    [Comment("Counts the chests of the base you are in, or were in last, for your noted recipes. On a server this works only if the server also runs Ember Tasks.")]
    public bool CountBaseChests { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned personal tasks are shown on the HUD.
    /// </summary>
    [Comment("Shows your pinned personal tasks on the screen.")]
    public bool ShowPersonalTasksOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned world tasks, or the shared tasks of a server, are shown on the HUD.
    /// </summary>
    [Comment("Shows pinned world tasks, or the shared tasks of a server, on the screen.")]
    public bool ShowWorldTasksOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether pinned recipes are shown on the HUD.
    /// </summary>
    [Comment("Shows noted recipes on the screen. They stay in the F8 window.")]
    public bool ShowRecipesOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether recipes shared by the players of a world are shown on the HUD.
    /// </summary>
    [Comment("Shows shared recipes on the screen. They stay in the F8 window.")]
    public bool ShowSharedRecipesOnHud { get; set; } = true;

    /// <summary>
    /// Gets or sets whether entries on the HUD light up when they are done, fade in, and glide to their places.
    /// </summary>
    [Comment("Lights up completed tasks and ready recipes on the screen, plays a sound for ready recipes, and lets entries fade in and glide to their places.")]
    public bool ShowHudEffects { get; set; } = true;

    /// <summary>
    /// Gets or sets how opaque the parchment on the HUD is, in percent.
    /// </summary>
    [Comment("How solid the parchment on the screen is, in percent. Lower values show more of the world behind it.")]
    [Range(30, 100, 5)]
    public int HudParchmentOpacity { get; set; } = 80;
}
