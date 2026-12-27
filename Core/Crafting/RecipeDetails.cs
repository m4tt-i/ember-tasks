using System.Text.Json.Serialization;

namespace EmberTasks.Core.Crafting;

/// <summary>
/// One item that can be used for an ingredient.
/// </summary>
/// <param name="ItemId">The game's item identifier.</param>
/// <param name="AmountPerUnit">How many of this item count as one unit of the ingredient; the game uses this for ingredients such as "any wood".</param>
internal readonly record struct MaterialOption(uint ItemId, float AmountPerUnit = 1);

/// <summary>
/// One ingredient of a recipe: how much a single craft needs, and which items can be used for it.
/// </summary>
/// <param name="AmountPerCraft">How many units one craft needs.</param>
/// <param name="Options">The items that can be used. Empty when the game's list of alternatives could not be read.</param>
/// <param name="AcceptsSimilar">Whether the game accepts any item of a group, such as "any wood".</param>
internal sealed record RecipeMaterial(
    int AmountPerCraft,
    IReadOnlyList<MaterialOption> Options,
    bool AcceptsSimilar = false)
{
    /// <summary>Gets a value indicating whether the player's stock of this ingredient can be counted.</summary>
    [JsonIgnore]
    public bool IsCountable => Options.Count > 0;

    /// <summary>
    /// Counts the units the player holds.
    /// </summary>
    /// <remarks>
    /// The game takes one kind of item per ingredient and craft. Different kinds are therefore not added up, so that a
    /// recipe is never reported as ready although no single kind is sufficient.
    /// </remarks>
    /// <param name="countItem">Returns how many of an item the player holds.</param>
    public int CountAvailable(Func<uint, int> countItem)
    {
        ArgumentNullException.ThrowIfNull(countItem);

        var best = 0;

        foreach (var option in Options)
        {
            var units = option.AmountPerUnit > 0 ? (int)(countItem(option.ItemId) / option.AmountPerUnit) : 0;
            best = Math.Max(best, units);
        }

        return best;
    }
}

/// <summary>
/// A recipe with its ingredients.
/// </summary>
/// <remarks>
/// It holds identifiers instead of names, because names depend on the language and the game provides them only after a
/// moment. They are looked up when they are shown.
/// </remarks>
internal sealed record RecipeDetails(uint Id, IReadOnlyList<RecipeMaterial> Materials);
