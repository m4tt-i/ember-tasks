namespace EmberTasks.Core.Crafting;

/// <summary>A recipe that the players of a world gather ingredients for together.</summary>
/// <param name="Id">The stable identifier of this entry.</param>
/// <param name="Recipe">The recipe with its ingredients, as read by the server.</param>
/// <param name="Crafts">How often it should be crafted.</param>
/// <param name="BaseIds">The bases whose chests count. They belong to the recipe, so that everyone sees the same progress.</param>
/// <param name="SharedBy">The SteamID64 of the player who shared it. It is never sent to other players.</param>
/// <param name="IsCompleted">Whether it was ticked off.</param>
internal sealed record SharedRecipe(
    Guid Id,
    RecipeDetails Recipe,
    int Crafts,
    IReadOnlyList<Guid> BaseIds,
    ulong SharedBy,
    bool IsCompleted = false);
