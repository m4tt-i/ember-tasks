using EmberTasks.Core.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>Reads recipes from Kiln's registry. Call it on the thread of the world that the registry belongs to.</summary>
internal static class WorldRecipeData
{
    /// <summary>Reads a complete recipe on a server or while hosting.</summary>
    /// <exception cref="InvalidOperationException">The recipe is unknown or cannot be read.</exception>
    public static RecipeDetails Read(uint recipeId, Action<string> log) =>
        new(recipeId, [.. ReadInputs(recipeId).Select(input => CreateMaterial(input, ReadCategory, log))]);

    /// <summary>Reads the ingredients of a recipe.</summary>
    /// <exception cref="InvalidOperationException">The recipe is unknown or cannot be read.</exception>
    public static IReadOnlyList<GameRecipeData.Input> ReadInputs(uint recipeId)
    {
        if (!Capabilities.Is("kiln.content"))
        {
            throw new InvalidOperationException("Kiln's recipe registry is unavailable");
        }

        var entry = Content.Recipes.Get(recipeId)
            ?? throw new InvalidOperationException("the world's registry does not list it");
        return [.. entry.Inputs.Select(input => new GameRecipeData.Input(input.Item.Value, input.Category, input.Count))];
    }

    /// <summary>Returns the first item a recipe makes, or null when it is unknown.</summary>
    public static uint? ReadFirstOutput(uint recipeId) =>
        Capabilities.Is("kiln.content") && Content.Recipes.Get(recipeId)?.Outputs is { Count: > 0 } outputs ? outputs[0].Item.Value : null;

    /// <summary>Reads the items of an ingredient category. Works only on a server or while hosting.</summary>
    public static IReadOnlyList<MaterialOption> ReadCategory(uint categoryId)
    {
        return Capabilities.Is("stations.read") && Stations.Category(categoryId) is { } category
            ? [.. category.Options.Select(option => new MaterialOption(option.Item.Value, option.Scaling))]
            : [];
    }

    /// <summary>Creates an ingredient. If its category cannot be read, it is kept without items that could be counted.</summary>
    public static RecipeMaterial CreateMaterial(
        GameRecipeData.Input input,
        Func<uint, IReadOnlyList<MaterialOption>> readCategory,
        Action<string> log)
    {
        if (input.Category == 0)
        {
            return new RecipeMaterial(input.Count, [new MaterialOption(input.Item)]);
        }

        IReadOnlyList<MaterialOption> options = [];

        try
        {
            options = readCategory(input.Category);
        }
        catch (Exception exception)
        {
            // The other ingredients are still useful, so the recipe is not refused.
            log($"Recipes: category 0x{input.Category:x8} could not be read: {exception.Message}");
        }

        return new RecipeMaterial(input.Count, options, AcceptsSimilar: true);
    }
}
