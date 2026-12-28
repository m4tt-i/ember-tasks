namespace EmberTasks.Core.Crafting;

/// <summary>Holds the shared recipes of one world and applies changes to them.</summary>
/// <remarks>
/// A change is saved before it applies, so a failed save leaves the previous list in use. Permissions are checked by the
/// caller. Every change returns null on success, and otherwise the key of the text that explains the refusal.
/// </remarks>
/// <param name="initial">The recipes stored before.</param>
/// <param name="save">Stores the complete list, or throws.</param>
internal sealed class SharedRecipeList(IReadOnlyList<SharedRecipe> initial, Action<IReadOnlyList<SharedRecipe>> save)
{
    /// <summary>The most entries of a world. The complete list has to fit into one network message.</summary>
    public const int MaximumRecipes = 50;

    /// <summary>The most entries of one player, so that nobody can use up the space of all others.</summary>
    public const int MaximumRecipesPerPlayer = 20;

    /// <summary>Gets the shared recipes, oldest first.</summary>
    public IReadOnlyList<SharedRecipe> Items { get; private set; } = initial;

    /// <summary>Returns an entry, or null when it does not exist.</summary>
    public SharedRecipe? Find(Guid id) => Items.FirstOrDefault(item => item.Id == id);

    /// <summary>Shares a recipe for some bases. A completed entry of the same recipe that shares a base is replaced.</summary>
    public string? Share(RecipeDetails recipe, int crafts, IReadOnlyList<Guid> baseIds, ulong sharedBy)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var existing = Items.Where(item => item.Recipe.Id == recipe.Id && item.BaseIds.Intersect(baseIds).Any()).ToList();

        if (existing.Any(item => !item.IsCompleted))
        {
            return "recipes.alreadyShared";
        }

        var others = Items.Where(item => !existing.Contains(item)).ToList();

        if (others.Count >= MaximumRecipes || others.Count(item => item.SharedBy == sharedBy) >= MaximumRecipesPerPlayer)
        {
            return "recipes.sharedLimit";
        }

        return Publish([.. others, new SharedRecipe(Guid.NewGuid(), recipe, LimitCrafts(crafts), baseIds, sharedBy)]);
    }

    /// <summary>Changes how often a recipe should be crafted.</summary>
    public string? ChangeCrafts(Guid id, int difference) =>
        Change(id, item => item with { Crafts = LimitCrafts((long)item.Crafts + difference) });

    /// <summary>Changes the bases whose chests count.</summary>
    public string? SetBases(Guid id, IReadOnlyList<Guid> baseIds) => Change(id, item => item with { BaseIds = baseIds });

    /// <summary>Ticks a recipe off or opens it again.</summary>
    public string? SetCompleted(Guid id, bool isCompleted) =>
        Change(id, item => item with { IsCompleted = isCompleted });

    /// <summary>Removes a recipe for everyone.</summary>
    public string? Remove(Guid id) =>
        Find(id) is null ? "recipes.sharedMissing" : Publish([.. Items.Where(item => item.Id != id)]);

    private string? Change(Guid id, Func<SharedRecipe, SharedRecipe> change)
    {
        if (Find(id) is not { } item)
        {
            return "recipes.sharedMissing";
        }

        var changed = change(item);
        return changed == item ? null : Publish([.. Items.Select(entry => ReferenceEquals(entry, item) ? changed : entry)]);
    }

    private string? Publish(IReadOnlyList<SharedRecipe> changed)
    {
        try
        {
            save(changed);
        }
        catch (Exception)
        {
            return "error.storagefailed";
        }

        Items = changed;
        return null;
    }

    private static int LimitCrafts(long crafts) => (int)Math.Clamp(crafts, 1, NotedRecipeStore.MaximumCrafts);
}
