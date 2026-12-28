using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Server;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Owns the shared recipes of the running world and answers every request about them. World thread only.
/// </summary>
/// <remarks>
/// A player only names a recipe. The server reads its ingredients itself, checks that the bases exist, and
/// checks every right. The recipes have a storage key of their own, so older versions still read the shared tasks.
/// </remarks>
internal sealed class SharedRecipeService(
    BaseStockReader stock,
    PlayerTexts texts,
    Func<bool> mayEveryoneShare,
    Action<string> log)
{
    private const string StorageKey = "ember-tasks.shared-recipes";

    private SharedRecipeList? list;

    /// <summary>Loads the recipes after Kiln has loaded the world's data. Unreadable data is left unchanged.</summary>
    public void Activate()
    {
        list = null;

        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            return;
        }

        try
        {
            IReadOnlyList<SharedRecipe> stored = WorldData.Contains(StorageKey)
                ? WorldData.Get<SharedRecipesDocument>(StorageKey).Restore()
                : [];
            list = new SharedRecipeList(stored, Save);
        }
        catch (Exception exception)
        {
            log($"Recipes: the shared recipes could not be read and were left unchanged: {exception.Message}");
        }
    }

    /// <summary>Stops offering the recipes when the world stops.</summary>
    public void Deactivate() => list = null;

    /// <summary>Applies a player's request and returns what this player may see.</summary>
    /// <param name="player">The player, as confirmed by Kiln.</param>
    /// <param name="request">The untrusted request.</param>
    /// <param name="isHost">Whether this is the player hosting the world, who may do everything.</param>
    public SharedRecipeReply Handle(EntityId player, SharedRecipeRequest request, bool isHost)
    {
        if (request.BaseIds is { Length: > BaseStockReader.MaximumChosenBases })
        {
            request = request with { BaseIds = [.. request.BaseIds.Take(BaseStockReader.MaximumChosenBases)] };
        }

        if (list is null || !(isHost || Permissions.Has(player, ServerTaskPermissions.SharedView)))
        {
            return SharedRecipeReply.Unavailable;
        }

        var mayManage = isHost || Permissions.Has(player, ServerTaskPermissions.SharedManage);
        var mayComplete = isHost || Permissions.Has(player, ServerTaskPermissions.SharedComplete);
        var mayShare = mayManage || mayEveryoneShare();
        var steamId = GetSteamId(player);

        bool MayChange(SharedRecipe item) => mayManage || (steamId != 0 && item.SharedBy == steamId);

        string? ChangeOwn(Func<SharedRecipeList, string?> change) =>
            list.Find(request.Id) is { } item && !MayChange(item) ? "refusal.unsupported" : change(list);

        var refusal = request.Action switch
        {
            SharedRecipeAction.List => null,
            SharedRecipeAction.Share => !mayShare || (steamId == 0 && !mayManage)
                ? "recipes.mayNotShare"
                : Share(player, steamId, request),
            SharedRecipeAction.ChangeCrafts => ChangeOwn(recipes => recipes.ChangeCrafts(request.Id, request.Crafts)),
            SharedRecipeAction.SetBases => ChangeOwn(recipes =>
                SelectBases(player, request) is { Count: > 0 } baseIds ? recipes.SetBases(request.Id, baseIds) : "recipes.shareInBase"),
            SharedRecipeAction.Remove => ChangeOwn(recipes => recipes.Remove(request.Id)),
            SharedRecipeAction.Complete or SharedRecipeAction.Reopen => mayComplete
                ? list.SetCompleted(request.Id, request.Action == SharedRecipeAction.Complete)
                : "refusal.noSharedComplete",
            _ => "refusal.unsupported"
        };

        var maySeeStock = isHost || BaseStockReader.MayOpenChests(player);
        return new SharedRecipeReply(
            true,
            mayShare,
            mayComplete,
            refusal is null ? null : texts.For(player)(refusal),
            [.. list.Items.Select(item => CreateEntry(item, MayChange(item), maySeeStock))]);
    }

    private static ulong GetSteamId(EntityId player) =>
        Capabilities.Is("kiln.players") && Players.Available && Players.Find(player)?.SteamId is ulong steamId ? steamId : 0;

    private string? Share(EntityId player, ulong steamId, SharedRecipeRequest request)
    {
        var baseIds = SelectBases(player, request);

        if (baseIds.Count == 0)
        {
            return "recipes.shareInBase";
        }

        RecipeDetails recipe;

        try
        {
            recipe = WorldRecipeData.Read(request.RecipeId, log);
        }
        catch (Exception exception)
        {
            log($"Recipes: recipe 0x{request.RecipeId:x8} could not be shared: {exception.Message}");
            return "recipes.unreadable";
        }

        return list!.Share(recipe, request.Crafts, baseIds, steamId);
    }

    private IReadOnlyList<Guid> SelectBases(EntityId player, SharedRecipeRequest request)
    {
        try
        {
            return stock.SelectBases(player, request.BaseIds ?? []);
        }
        catch (Exception exception)
        {
            log($"Recipes: the bases could not be read: {exception.Message}");
            return [];
        }
    }

    private SharedRecipeEntry CreateEntry(SharedRecipe item, bool mayChange, bool maySeeStock)
    {
        // A completed recipe needs no counts, and counting is the expensive part.
        var stored = maySeeStock && !item.IsCompleted ? stock.ReadShared(item.BaseIds) : null;

        return new SharedRecipeEntry(item.Id, item.Recipe.Id, item.Crafts, item.IsCompleted, mayChange,
            [.. item.Recipe.Materials.Select(material => new SharedRecipeMaterial(
                material.IsCountable ? material.Options[0].ItemId : 0,
                material.AmountPerCraft,
                material.AcceptsSimilar,
                stored is null || !material.IsCountable
                    ? null
                    : material.CountAvailable(itemId => (int)Math.Clamp(stored.GetValueOrDefault(itemId), 0, int.MaxValue))))],
            [.. item.BaseIds]);
    }

    private static void Save(IReadOnlyList<SharedRecipe> recipes)
    {
        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            throw new InvalidOperationException("The world's data is unavailable.");
        }

        WorldData.Set(StorageKey, SharedRecipesDocument.Create(recipes));
    }
}
