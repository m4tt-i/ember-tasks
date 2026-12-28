namespace EmberTasks.Core.Crafting;

/// <summary>The stored form of a world's shared recipes.</summary>
internal sealed class SharedRecipesDocument
{
    /// <summary>The version this code writes and understands.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Gets or sets the version of the stored form.</summary>
    public int Version { get; set; }

    /// <summary>Gets or sets the shared recipes.</summary>
    public List<SharedRecipe>? Recipes { get; set; }

    /// <summary>Creates the document for a list.</summary>
    public static SharedRecipesDocument Create(IReadOnlyList<SharedRecipe> recipes) =>
        new() { Version = CurrentVersion, Recipes = [.. recipes] };

    /// <summary>Returns the stored recipes.</summary>
    /// <exception cref="InvalidDataException">The document is damaged or was written by a newer version.</exception>
    public IReadOnlyList<SharedRecipe> Restore()
    {
        if (Version != CurrentVersion
            || Recipes is null
            || Recipes.Any(item => item?.Recipe?.Materials is not { } materials
                || item.Id == Guid.Empty
                || item.Crafts is < 1 or > NotedRecipeStore.MaximumCrafts
                || materials.Any(material => material?.Options is null))
            || Recipes.DistinctBy(item => item.Id).Count() != Recipes.Count)
        {
            throw new InvalidDataException("The shared recipes have an unknown form.");
        }

        // Test builds of 0.8.8 stored one base in another form. Such a recipe stays, and its bases can be chosen again.
        return [.. Recipes.Select(item => item.BaseIds is null ? item with { BaseIds = [] } : item)];
    }
}
