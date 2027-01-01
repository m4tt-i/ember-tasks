using Kiln;

namespace EmberTasks.Configuration;

/// <summary>
/// Contains settings that belong only to the local Ember Tasks client installation.
/// </summary>
/// <remarks>
/// Each property is a category on Kiln's settings page and in its launcher. Switches the player uses while playing, such as
/// the eyes in the F8 window, are not settings; see <see cref="Core.Storage.DisplayChoiceStore"/>.
/// <see cref="ShowWhenAttribute"/> only hides a setting on these pages while it has no effect. Its value is kept.
/// </remarks>
public sealed class EmberTasksClientConfiguration
{
    /// <summary>Gets or sets the settings for tasks.</summary>
    [Comment("Which tasks you see.")]
    public TaskSettings Tasks { get; set; } = new();

    /// <summary>Gets or sets the settings for recipes.</summary>
    [Comment("Which recipes you see and how their ingredients are counted and shown.")]
    public RecipeSettings Recipes { get; set; } = new();

    /// <summary>Gets or sets the settings for the look of the HUD.</summary>
    [Comment("How tasks and recipes look on the screen.")]
    public HudSettings Hud { get; set; } = new();

    /// <summary>Gets or sets the settings that help to find problems.</summary>
    [Comment("Helps to find problems.")]
    public TroubleshootingSettings Troubleshooting { get; set; } = new();
}

/// <summary>Contains the settings for tasks. A part that is turned off is only hidden; its tasks and pins are kept.</summary>
public sealed class TaskSettings
{
    /// <summary>Gets or sets whether any tasks are shown.</summary>
    [Comment("Shows tasks in the F8 window and on the screen. Turn this off if you only need recipes. Your tasks are kept.")]
    public bool ShowTasks { get; set; } = true;

    /// <summary>Gets or sets whether personal tasks are shown.</summary>
    [Comment("Shows your personal tasks. If this is off, they are hidden but kept.")]
    [ShowWhen(nameof(ShowTasks))]
    public bool ShowPersonalTasks { get; set; } = true;

    /// <summary>Gets or sets whether world tasks and the shared tasks of a server are shown.</summary>
    [Comment("Shows world tasks and the shared tasks of a server. If this is off, they are hidden only for you.")]
    [ShowWhen(nameof(ShowTasks))]
    public bool ShowSharedTasks { get; set; } = true;

    /// <summary>Gets or sets whether priorities are shown and can be changed and filtered.</summary>
    [Comment("Shows the priorities of tasks and their filters. If this is off, all tasks look the same. The priorities are kept.")]
    [ShowWhen(nameof(ShowTasks))]
    public bool UsePriorities { get; set; } = true;

    /// <summary>Gets or sets whether a task created in the F8 window is pinned at once.</summary>
    [Comment("Shows every new task on the screen at once, without a click on its pin. It applies to tasks you create in the F8 window.")]
    [ShowWhen(nameof(ShowTasks))]
    public bool PinNewTasks { get; set; }

    /// <summary>Gets or sets whether Enter starts a new task in the F8 window.</summary>
    [Comment("Starts a new personal task when you press Enter in the F8 window.")]
    [ShowWhen(nameof(ShowPersonalTasks))]
    public bool NewTaskWithEnter { get; set; } = true;

    /// <summary>Gets or sets whether the control that removes all completed personal tasks is shown.</summary>
    [Comment("Shows a line below your personal tasks that removes all completed ones after a second click.")]
    [ShowWhen(nameof(ShowPersonalTasks))]
    public bool OfferRemoveCompleted { get; set; } = true;
}

/// <summary>Contains the settings for recipes. A part that is turned off is only hidden; its recipes are kept.</summary>
public sealed class RecipeSettings
{
    /// <summary>Gets or sets whether any recipes are shown and can be noted in the crafting menus.</summary>
    [Comment("Lets you note recipes with F in the crafting menus. Turn this off to hide recipes everywhere and give F back to the game.")]
    public bool ShowRecipes { get; set; } = true;

    /// <summary>Gets or sets whether the player can note recipes and sees them.</summary>
    [Comment("Shows the recipes you noted. If this is off, F belongs to the game, and you cannot share recipes.")]
    [ShowWhen(nameof(ShowRecipes))]
    public bool ShowPersonalRecipes { get; set; } = true;

    /// <summary>Gets or sets whether recipes shared by the players of a world are shown.</summary>
    [Comment("Shows recipes that players share with everyone in the world.")]
    [ShowWhen(nameof(ShowRecipes))]
    public bool ShowSharedRecipes { get; set; } = true;

    /// <summary>Gets or sets whether the chests of the player's base count for noted recipes.</summary>
    [Comment("Counts the chests of the base you are in, or were in last, for your noted recipes. On a server this works only if the server also runs Ember Tasks & Recipes.")]
    [ShowWhen(nameof(ShowRecipes))]
    public bool CountBaseChests { get; set; } = true;

    /// <summary>Gets or sets how the HUD shows the ingredients of noted recipes.</summary>
    [Comment("Shows the ingredients on the screen below each recipe, those of all recipes together in one list, or both. Recipes that others share have a list of their own.")]
    [ShowWhen(nameof(ShowRecipes))]
    public HudIngredients HudIngredients { get; set; } = HudIngredients.PerRecipe;
}

/// <summary>Names the ways the HUD can show the ingredients of noted recipes.</summary>
public enum HudIngredients
{
    /// <summary>Every recipe lists its own ingredients.</summary>
    PerRecipe,

    /// <summary>One list adds up the ingredients of all open recipes.</summary>
    OneList,

    /// <summary>Every recipe lists its own ingredients, and a list below adds them up.</summary>
    Both
}

/// <summary>Contains the settings for the look of the HUD.</summary>
public sealed class HudSettings
{
#if KILN_1
    /// <summary>Gets or sets how the player ticks off entries on the HUD while the HUD key is held.</summary>
    /// <remarks>Kiln 0.2 cannot hold the camera, which would turn far too much with the mouse. It always shows the pointer.</remarks>
    [Comment("How you tick off tasks and recipes on the screen while you hold the HUD key. Pointer: click them with a mouse pointer. Mouse movement (experimental): no pointer; move the mouse up or down to highlight an entry and left-click. The view turns a little with it.")]
    public HudControl HudControl { get; set; } = HudControl.Pointer;

#endif
    /// <summary>Gets or sets whether the mouse wheel scrolls the HUD while a pointer is shown for it.</summary>
    [Comment("Scrolls the whole list on the screen with the mouse wheel while the mouse pointer is shown for it.")]
#if KILN_1
    [ShowWhen(nameof(HudControl), HudControl.Pointer)]
#endif
    public bool ScrollHudWithWheel { get; set; } = true;

    /// <summary>Gets or sets whether entries on the HUD light up when they are done, fade in, and glide to their places.</summary>
    [Comment("Lights up completed tasks and ready recipes on the screen, and lets entries fade in and glide to their places.")]
    public bool ShowHudEffects { get; set; } = true;

    /// <summary>Gets or sets whether a sound plays when an entry on the HUD is done. It belongs to the light, so it needs the effects.</summary>
    [Comment("Plays a sound when a task or recipe on the screen is completed, and when you have everything for a recipe. Works only while the HUD effects are on.")]
    [ShowWhen(nameof(ShowHudEffects))]
    public bool PlayHudSounds { get; set; } = true;

    /// <summary>Gets or sets whether every group on the HUD has a heading instead of a line above it.</summary>
    [Comment("Shows a heading above each group on the screen, such as Personal Tasks. If this is off, only a thin line separates the groups, which saves space. Two small people mark what is shared with everyone.")]
    public bool ShowHudHeadings { get; set; }

    /// <summary>Gets or sets what is drawn behind the texts on the HUD.</summary>
    [Comment("What tasks and recipes on the screen stand on: parchment, or a plain black background whose opacity you can change.")]
    public HudBackground HudBackground { get; set; } = HudBackground.Black;

    /// <summary>Gets or sets how large the contents of the HUD are, in percent. The width of the HUD stays the same.</summary>
    [Comment("How large the text and symbols on the screen are, in percent. The width stays the same, so larger text wraps earlier.")]
    [Range(80, 150, 5)]
    public int HudTextSize { get; set; } = 100;

    /// <summary>Gets or sets how opaque the black background of the HUD is, in percent. The name is from a time when it applied to the parchment.</summary>
    [Comment("How solid the black background on the screen is, in percent. Lower values show more of the world behind it, and 0 leaves only the text. Below 30, the text is bold with a dark outline. The parchment is always solid.")]
    [Range(0, 100, 5)]
    [ShowWhen(nameof(HudBackground), HudBackground.Black)]
    public int HudParchmentOpacity { get; set; } = 35;
}

/// <summary>Names the ways to tick off entries on the HUD.</summary>
public enum HudControl
{
    /// <summary>A mouse pointer appears, and entries are clicked.</summary>
    Pointer,

    /// <summary>Without a pointer, moving the mouse up or down highlights an entry, and a click ticks it off.</summary>
    MouseMovement
}

/// <summary>Names what can be drawn behind the texts on the HUD.</summary>
public enum HudBackground
{
    /// <summary>A solid parchment sheet with dark ink.</summary>
    Parchment,

    /// <summary>A plain black background with light texts.</summary>
    Black
}

/// <summary>Contains the settings that help to find problems.</summary>
public sealed class TroubleshootingSettings
{
    /// <summary>Gets or sets whether Ember Tasks writes runtime transition diagnostics on this client.</summary>
    [Comment("Writes extra lines about world and server changes to the Kiln log. Useful when you report a problem.")]
    public bool EnableRuntimeDiagnostics { get; set; } = true;
}
