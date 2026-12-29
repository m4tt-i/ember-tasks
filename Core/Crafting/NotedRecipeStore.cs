using System.Security.Cryptography;
using System.Text;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Crafting;

/// <summary>
/// A recipe the player wants to craft.
/// </summary>
/// <param name="Recipe">The recipe with its ingredients.</param>
/// <param name="Crafts">How often it should be crafted.</param>
/// <param name="IsCompleted">Whether the player ticked it off.</param>
/// <param name="IsOnHud">Whether it is shown on the HUD while it is open.</param>
/// <param name="SharedId">The shared recipe this one mirrors, or null. It may belong to another world or be gone by now.</param>
internal sealed record NotedRecipe(RecipeDetails Recipe, int Crafts, bool IsCompleted = false, bool IsOnHud = true, Guid? SharedId = null);

/// <summary>
/// Remembers on this computer which recipes the player noted, in the order they were added. The player's own worlds
/// share one list, and every server has a list of its own.
/// </summary>
/// <remarks>
/// The ingredients are stored too, so they can be shown before the game's recipes are available. Change the store from
/// one thread; <see cref="Items"/> may be read from any thread, and every change publishes a new list. When saving
/// fails, a change throws <see cref="TaskRefusedException"/> and the previous list stays in use.
/// </remarks>
internal sealed class NotedRecipeStore
{
    public const int MaximumCrafts = 999;
    public const int MaximumRecipes = 100;

    private const string LocalFileName = "noted-recipes.json";

    private readonly JsonListFile<NotedRecipe> file;
    private volatile IReadOnlyList<NotedRecipe> items;

    /// <summary>Loads the recipes below the supplied client-local data directory.</summary>
    /// <param name="dataDirectory">The directory that contains every list.</param>
    /// <param name="serverId">The server the list belongs to, or null for the player's own worlds.</param>
    public NotedRecipeStore(string dataDirectory, string? serverId = null)
    {
        file = new JsonListFile<NotedRecipe>(dataDirectory, serverId is null ? LocalFileName : GetServerFileName(serverId));
        items = [.. file.Load()
            .Where(IsValid)
            .DistinctBy(item => item.Recipe.Id)
            .Take(MaximumRecipes)
            .Select(item => item with { Crafts = LimitCrafts(item.Crafts) })];
    }

    /// <summary>Gets the noted recipes.</summary>
    public IReadOnlyList<NotedRecipe> Items => items;

    /// <summary>
    /// Notes a recipe, or raises the number of crafts when it is already noted. A completed one starts again.
    /// </summary>
    /// <returns>The noted recipe after the change.</returns>
    public NotedRecipe Add(RecipeDetails recipe, int crafts = 1)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var existing = items.FirstOrDefault(item => item.Recipe.Id == recipe.Id);

        if (existing is null)
        {
            if (items.Count >= MaximumRecipes)
            {
                throw new TaskRefusedException(TaskRefusal.LimitReached, "There are too many noted recipes.");
            }

            var added = new NotedRecipe(recipe, LimitCrafts(crafts));
            Publish([.. items, added]);
            return added;
        }

        // The ingredients are replaced as well, because a game update may have changed them.
        var changed = existing.IsCompleted
            ? new NotedRecipe(recipe, LimitCrafts(crafts), SharedId: existing.SharedId)
            : existing with { Recipe = recipe, Crafts = LimitCrafts(existing.Crafts + crafts) };
        Publish([.. items.Select(item => ReferenceEquals(item, existing) ? changed : item)]);
        return changed;
    }

    /// <summary>Changes how often a recipe should be crafted, within 1 and <see cref="MaximumCrafts"/>.</summary>
    public void ChangeCrafts(uint recipeId, int difference) =>
        Change(recipeId, item => item with { Crafts = LimitCrafts(item.Crafts + difference) });

    /// <summary>Ticks a recipe off or opens it again.</summary>
    public void SetCompleted(uint recipeId, bool isCompleted) =>
        Change(recipeId, item => item with { IsCompleted = isCompleted });

    /// <summary>Shows a recipe on the HUD or removes it from there.</summary>
    public void ToggleOnHud(uint recipeId) =>
        Change(recipeId, item => item with { IsOnHud = !item.IsOnHud });

    /// <summary>Remembers which shared recipe a noted one mirrors.</summary>
    public void Link(uint recipeId, Guid sharedId) => Change(recipeId, item => item with { SharedId = sharedId });

    /// <summary>
    /// Takes over the state of the shared recipes in the ones that mirror them. The others stay as they are, also when
    /// their shared recipe is missing: it was removed, or it belongs to another world.
    /// </summary>
    public void Mirror(IReadOnlyDictionary<Guid, (int Crafts, bool IsCompleted)> shared) =>
        Change(item => item.SharedId is { } id && shared.TryGetValue(id, out var state)
            ? item with { Crafts = LimitCrafts(state.Crafts), IsCompleted = state.IsCompleted }
            : item);

    /// <summary>Forgets a recipe.</summary>
    public void Remove(uint recipeId) => Publish([.. items.Where(item => item.Recipe.Id != recipeId)]);

    private void Change(uint recipeId, Func<NotedRecipe, NotedRecipe> change) =>
        Change(item => item.Recipe.Id == recipeId ? change(item) : item);

    private void Change(Func<NotedRecipe, NotedRecipe> change)
    {
        var changed = items.Select(change).ToList();

        if (!changed.SequenceEqual(items))
        {
            Publish(changed);
        }
    }

    private void Publish(IReadOnlyList<NotedRecipe> changed)
    {
        file.Save(changed, "The noted recipes could not be saved.");
        items = changed;
    }

    /// <summary>The identifier comes from the server, so it must not become part of a path as it is.</summary>
    private static string GetServerFileName(string serverId) =>
        $"noted-recipes-server-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(serverId)))[..16]}.json";

    private static int LimitCrafts(int crafts) => Math.Clamp(crafts, 1, MaximumCrafts);

    /// <summary>Skips entries that a damaged or manually edited file left incomplete.</summary>
    private static bool IsValid(NotedRecipe? item) =>
        item?.Recipe?.Materials is { } materials && materials.All(material => material?.Options is not null);
}
