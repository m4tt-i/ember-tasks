using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains the colours of the HUD for one background.</summary>
/// <param name="Ink">The colour of open entries.</param>
/// <param name="FadedInk">The colour of headings, notes, and completed entries.</param>
/// <param name="FaintInk">The colour of unfilled priority marks.</param>
/// <param name="Enough">The colour of what is there for all recipes.</param>
/// <param name="EnoughForOne">The colour of what is enough for one recipe, but not for all.</param>
/// <param name="Hover">The colour over the row that the pointer is on.</param>
/// <param name="Outline">The colour around texts and symbols while the background is faint.</param>
/// <param name="BoxFill">The inside of a checkbox.</param>
/// <param name="IsLight">Whether the texts are light.</param>
internal sealed record HudPalette(
    Color Ink,
    Color FadedInk,
    Color FaintInk,
    Color Enough,
    Color EnoughForOne,
    Color Hover,
    Color Outline,
    Color BoxFill,
    bool IsLight)
{
    /// <summary>Gets the dark inks for the parchment sheet.</summary>
    public static HudPalette Parchment { get; } = new(
        ParchmentStyle.Ink,
        ParchmentStyle.FadedInk,
        ParchmentStyle.FaintInk,
        ParchmentStyle.EnoughInk,
        ParchmentStyle.EnoughForOneInk,
        new Color(120, 74, 28, 50),
        new Color(250, 236, 205),
        new Color(244, 224, 184),
        IsLight: false);

    /// <summary>Gets the dark colours for the white background.</summary>
    public static HudPalette White { get; } = new(
        new Color(24, 24, 26),
        new Color(82, 82, 88),
        new Color(82, 82, 88, 130),
        new Color(20, 104, 36),
        new Color(170, 84, 0),
        new Color(0, 0, 0, 35),
        new Color(255, 255, 255),
        new Color(255, 255, 255),
        IsLight: false);

    /// <summary>Gets the light colours for the black background.</summary>
    public static HudPalette Black { get; } = new(
        new Color(250, 244, 230),
        new Color(222, 208, 180),
        new Color(222, 208, 180, 130),
        new Color(150, 230, 130),
        new Color(255, 190, 80),
        new Color(255, 255, 255, 40),
        new Color(0, 0, 0),
        new Color(35, 35, 38),
        IsLight: true);

    /// <summary>Gets the light colours for texts that stand almost directly in front of the world, whatever the background is.</summary>
    public static HudPalette Clear { get; } = Black with
    {
        Ink = new Color(255, 255, 255),
        FadedInk = new Color(226, 224, 218),
        FaintInk = new Color(226, 224, 218, 130)
    };

    /// <summary>Returns the colour that shows how far the stock of an ingredient goes.</summary>
    public Color GetSupply(MaterialSupply supply) => supply switch
    {
        MaterialSupply.EnoughForAll => Enough,
        MaterialSupply.EnoughForOne => EnoughForOne,
        _ => Ink
    };

    /// <summary>Returns the colour of a priority.</summary>
    public Color GetPriority(TaskPriority priority) => !IsLight ? LocalTasksWindow.PriorityColor(priority) : priority switch
    {
        TaskPriority.High => new Color(255, 120, 100),
        TaskPriority.Normal => new Color(255, 190, 80),
        _ => new Color(130, 195, 245)
    };
}
