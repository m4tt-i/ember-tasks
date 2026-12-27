using EmberTasks.Core.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Reads recipes from the game's loaded data, which every client has, also after joining someone else's world.
/// </summary>
/// <remarks>
/// Kiln documents the recipe list, its identifiers, and the ingredient categories, but not the names of the fields inside
/// an ingredient. They are therefore looked up in the game's own type description instead of being assumed. Every read
/// copies the whole recipe list, so callers keep results and stay off the game's main thread.
/// </remarks>
internal static class GameRecipeData
{
    private const string ResourceType = "keen::RecipeRegistryResource";
    private const string RecipeType = "keen::RecipeInfo";
    private static readonly string[] ItemFields = ["item", "itemId"];
    private static readonly string[] CountFields = ["count", "amount", "itemCount", "stackSize"];

    /// <summary>One ingredient as stored by the game: either an item or a category of interchangeable items.</summary>
    internal readonly record struct Input(uint Item, uint Category, int Count);

    /// <summary>Reads the ingredients of a recipe.</summary>
    /// <exception cref="InvalidOperationException">The data is missing or has an unexpected form. The message says why.</exception>
    public static IReadOnlyList<Input> ReadInputs(uint recipeId)
    {
        var data = Open();
        var index = data.FindIndex("recipes", "recipeId", (long)recipeId);

        if (index < 0)
        {
            throw new InvalidOperationException($"recipe 0x{recipeId:x8} is not in the game's list");
        }

        var recipeType = GameTypes.Find(RecipeType)
            ?? throw new InvalidOperationException($"{RecipeType} is unknown");
        var inputs = new List<Input>();

        foreach (var list in recipeType.AllFields.Where(field => IsInputList(field)))
        {
            var element = ElementOf(list.Type);
            var itemField = FindField(element, ItemFields);
            var countField = FindField(element, CountFields);
            var categoryField = FindFieldContaining(element, "category");

            if (countField is null || (itemField is null && categoryField is null))
            {
                continue;
            }

            var path = $"recipes[{index}].{list.Name}";

            for (var position = 0; position < data.Count(path); position++)
            {
                var entry = $"{path}[{position}]";
                var item = itemField is null ? 0 : ReadId(data, $"{entry}.{itemField}");
                var category = categoryField is null ? 0 : ReadId(data, $"{entry}.{categoryField}");
                var count = (int)data.Get<long>($"{entry}.{countField}");

                if (count > 0 && (item != 0 || category != 0))
                {
                    inputs.Add(new Input(item, category, count));
                }
            }
        }

        return inputs.Count > 0
            ? inputs
            : throw new InvalidOperationException($"no ingredients found; {Describe(recipeType)}");
    }

    /// <summary>Reads the items that can be used for a category ingredient, or an empty list when that is not possible.</summary>
    public static IReadOnlyList<MaterialOption> ReadCategory(uint categoryId)
    {
        var data = Open();
        var index = data.FindIndex("inputCategories", "inputCategoryId", (long)categoryId);

        if (index < 0)
        {
            return [];
        }

        var path = $"inputCategories[{index}].items";
        var categoryType = ElementOf(
            data.Type.Field("inputCategories")?.Type ?? throw new InvalidOperationException("inputCategories is unknown"));
        var element = ElementOf(
            categoryType.Field("items")?.Type ?? throw new InvalidOperationException($"no items in {Describe(categoryType)}"));
        var itemField = FindField(element, ItemFields);
        var scaleField = FindFieldContaining(element, "scal");
        var options = new List<MaterialOption>();

        for (var position = 0; position < data.Count(path); position++)
        {
            var entry = $"{path}[{position}]";
            var item = ReadId(data, itemField is null ? entry : $"{entry}.{itemField}");
            var scale = scaleField is null ? 1 : data.Get<float>($"{entry}.{scaleField}");
            options.Add(new MaterialOption(item, scale));
        }

        return options;
    }

    private static ReflectedResource Open()
    {
        if (!ReflectedResources.Available)
        {
            throw new InvalidOperationException("Kiln cannot read game resources here");
        }

        return ReflectedResources.All(ResourceType).FirstOrDefault()
            ?? throw new InvalidOperationException("the game has not loaded its recipe list");
    }

    private static uint ReadId(ReflectedResource data, string path)
    {
        return unchecked((uint)data.Get<long>(path));
    }

    private static bool IsInputList(GameField field)
    {
        return field.Name.StartsWith("input", StringComparison.OrdinalIgnoreCase)
            && field.Type.Resolved.Kind is GameTypeKind.BlobArray or GameTypeKind.StaticArray;
    }

    private static GameType ElementOf(GameType list)
    {
        return list.Resolved.Inner?.Resolved
            ?? throw new InvalidOperationException($"{list.QualifiedName} has no element type");
    }

    private static string? FindField(GameType type, string[] names)
    {
        return names.FirstOrDefault(name => type.Field(name) is not null);
    }

    private static string? FindFieldContaining(GameType type, string part)
    {
        return type.AllFields
            .Select(field => field.Name)
            .FirstOrDefault(name => name.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Lists the field names of a type and of its input lists, so that a report shows what the game offers.</summary>
    private static string Describe(GameType type)
    {
        return string.Join(", ", type.AllFields.Select(field => field.Type.Resolved.Inner is { } inner && IsInputList(field)
            ? $"{field.Name}[{string.Join(" ", inner.Resolved.AllFields.Select(part => part.Name))}]"
            : field.Name));
    }
}
