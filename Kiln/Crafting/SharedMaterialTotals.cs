using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Networking;

namespace EmberTasks.Kiln.Crafting;

/// <summary>Adds up what several shared recipes need, for the common ingredient list on the HUD.</summary>
internal static class SharedMaterialTotals
{
    /// <summary>Returns every ingredient of the open recipes, missing ones first.</summary>
    /// <remarks>
    /// The server counts the chests of the bases chosen for each recipe. Bases can overlap, so their counts must not be added:
    /// the largest one is certainly there.
    /// </remarks>
    public static IReadOnlyList<(RecipeMaterial Material, MaterialNeed Need)> Create(IEnumerable<SharedRecipeEntry> recipes) =>
    [
        .. recipes
            .Where(recipe => !recipe.IsCompleted)
            .SelectMany(recipe => recipe.Materials.Select((material, index) => (material, recipe.Crafts, Unknown: material.ItemId == 0 ? (recipe.Id, index) : default)))
            // Nothing tells whether two unknown ingredients are the same.
            .GroupBy(item => (item.material.ItemId, item.material.AcceptsSimilar, item.Unknown))
            .Select(group => (
                Material: group.First().material.ToRecipeMaterial(),
                Need: new MaterialNeed(
                    group.Max(item => item.material.Available),
                    (int)Math.Min(int.MaxValue, group.Sum(item => (long)item.material.Amount * item.Crafts)))))
            .OrderBy(item => item.Need.IsEnough)
    ];
}
