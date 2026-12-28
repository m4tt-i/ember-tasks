using System.Collections.Concurrent;
using EmberTasks.Core.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Provides recipes, player-facing names, and the player's own stock on the game client.
/// </summary>
/// <remarks>
/// Kiln's recipe registry is used in every world. It answers only on the thread of the world it belongs to: the server
/// world while hosting, and the client's own world after joining. If it fails, the game's loaded data is read instead.
/// The items of an ingredient category come from Kiln only while hosting; otherwise the loaded data supplies them.
/// The outcome of every recipe is logged once, because reading after joining was not confirmed in the game yet.
/// </remarks>
internal sealed class RecipeReader(Action<Action> runOnWorldThread, Func<string, string> text, Action<string> log)
{
    private readonly ConcurrentDictionary<uint, RecipeResult> results = new();
    private bool inventoryProblemWasLogged;

    /// <summary>A finished attempt to read a recipe: either its details or the reason why there are none.</summary>
    internal sealed record RecipeResult(RecipeDetails? Recipe, string? Problem);

    /// <summary>
    /// Returns the result for a recipe, or null while it is still being read. The first call starts reading in the background.
    /// </summary>
    public RecipeResult? Get(uint recipeId)
    {
        var pending = new RecipeResult(null, null);
        var result = results.GetOrAdd(recipeId, pending);

        if (ReferenceEquals(result, pending))
        {
            runOnWorldThread(() => ReadOnWorldThread(recipeId));
        }

        return result.Recipe is null && result.Problem is null ? null : result;
    }

    /// <summary>
    /// Returns the recipe's name in the game's language. Any thread.
    /// </summary>
    /// <remarks>Kiln may answer in English until the game's texts are loaded, so names must not be kept.</remarks>
    public string GetRecipeName(uint recipeId)
    {
        return Stations.RecipeName(recipeId) ?? text("recipes.unknownItem");
    }

    /// <summary>Returns the ingredient's name in the game's language. Any thread; must not be kept either.</summary>
    public string GetMaterialName(RecipeMaterial material)
    {
        if (!material.IsCountable)
        {
            return text("recipes.anyItem");
        }

        var name = Items.DisplayName(new ItemId(material.Options[0].ItemId)) ?? text("recipes.unknownItem");
        return material.AcceptsSimilar ? $"{name} {text("recipes.orSimilar")}" : name;
    }

    /// <summary>Reads one recipe again when it is needed next.</summary>
    public void Forget(uint recipeId) => results.TryRemove(recipeId, out _);

    /// <summary>Reads every recipe again when it is needed next, for example in another world.</summary>
    public void Reset()
    {
        results.Clear();
        inventoryProblemWasLogged = false;
    }

    /// <summary>Counts every item the player carries, or returns null when the inventory cannot be read. Main thread only.</summary>
    public IReadOnlyDictionary<uint, int>? ReadStock()
    {
        try
        {
            if (!ClientItems.ReadsAvailable
                || Client.LocalPlayer == EntityId.None
                || ClientItems.Read(Client.LocalPlayer) is not { Initialized: true } inventory)
            {
                LogInventoryProblem("the inventory is not available");
                return null;
            }

            var stock = new Dictionary<uint, int>();

            foreach (var slot in inventory.Slots.Where(slot => !slot.IsEmpty))
            {
                stock[slot.Item.Value] = stock.GetValueOrDefault(slot.Item.Value) + slot.Count;
            }

            return stock;
        }
        catch (Exception exception)
        {
            LogInventoryProblem(exception.Message);
            return null;
        }
    }

    private void ReadOnWorldThread(uint recipeId)
    {
        IReadOnlyList<GameRecipeData.Input>? inputs = null;

        try
        {
            inputs = ReadWorldInputs(recipeId);
        }
        catch (Exception exception)
        {
            log($"Recipes: recipe 0x{recipeId:x8} from the world could not be read: {exception.Message}");
        }

        if (inputs is not null && (Client.IsHosting || inputs.All(input => input.Category == 0)))
        {
            results[recipeId] = CreateResult(recipeId, "the world", () => inputs, ReadWorldCategory);
            return;
        }

        // Reading the loaded data copies the whole recipe list, so it must not hold up the world.
        _ = Task.Run(() => results[recipeId] = inputs is null
            ? CreateResult(recipeId, "game data", () => GameRecipeData.ReadInputs(recipeId), GameRecipeData.ReadCategory)
            : CreateResult(recipeId, "the world, categories from game data", () => inputs, GameRecipeData.ReadCategory));
    }

    private RecipeResult CreateResult(
        uint recipeId,
        string source,
        Func<IReadOnlyList<GameRecipeData.Input>> readInputs,
        Func<uint, IReadOnlyList<MaterialOption>> readCategory)
    {
        try
        {
            var materials = readInputs().Select(input => ReadMaterial(input, readCategory)).ToArray();
            log($"Recipes: recipe 0x{recipeId:x8} from {source}: "
                + string.Join(", ", materials.Select(material => $"{material.AmountPerCraft} x {GetMaterialName(material)} [{material.Options.Count}]")));
            return new RecipeResult(new RecipeDetails(recipeId, materials), null);
        }
        catch (Exception exception)
        {
            log($"Recipes: recipe 0x{recipeId:x8} from {source} could not be read: {exception.Message}");
            return new RecipeResult(null, exception.Message);
        }
    }

    private static IReadOnlyList<GameRecipeData.Input> ReadWorldInputs(uint recipeId)
    {
        if (!Capabilities.Is("kiln.content"))
        {
            throw new InvalidOperationException("Kiln's recipe registry is unavailable");
        }

        var entry = Content.Recipes.Get(recipeId)
            ?? throw new InvalidOperationException("the world's registry does not list it");
        return [.. entry.Inputs.Select(input => new GameRecipeData.Input(input.Item.Value, input.Category, input.Count))];
    }

    private static IReadOnlyList<MaterialOption> ReadWorldCategory(uint categoryId)
    {
        return Capabilities.Is("stations.read") && Stations.Category(categoryId) is { } category
            ? [.. category.Options.Select(option => new MaterialOption(option.Item.Value, option.Scaling))]
            : [];
    }

    private RecipeMaterial ReadMaterial(GameRecipeData.Input input, Func<uint, IReadOnlyList<MaterialOption>> readCategory)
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

    private void LogInventoryProblem(string reason)
    {
        if (!inventoryProblemWasLogged)
        {
            inventoryProblemWasLogged = true;
            log($"Recipes: the player's stock could not be read: {reason}.");
        }
    }
}
