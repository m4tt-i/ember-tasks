namespace EmberTasks.Core.Crafting;

/// <summary>
/// Adds up what all open noted recipes of the player need, so that a stock that is enough for only one of them is noticed.
/// </summary>
/// <remarks>
/// Recipes count whether they are on the HUD or not. An ingredient such as "any wood" is added up apart from a specific kind
/// of wood, so the same items can count for both.
/// </remarks>
internal sealed class MaterialTotals
{
    private readonly Dictionary<string, int> neededByAll = [];
    private readonly IReadOnlyDictionary<uint, int>? stock;

    /// <summary>Adds up the ingredients of the open recipes.</summary>
    /// <param name="recipes">All noted recipes. Completed ones are ignored.</param>
    /// <param name="stock">The player's stock, or null while it is unknown.</param>
    public MaterialTotals(IEnumerable<NotedRecipe> recipes, IReadOnlyDictionary<uint, int>? stock)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        this.stock = stock;
        var materials = new List<(string Key, RecipeMaterial Material)>();
        var uncountable = new List<(RecipeMaterial Material, MaterialNeed Need)>();

        foreach (var recipe in recipes.Where(item => !item.IsCompleted))
        {
            foreach (var material in recipe.Recipe.Materials)
            {
                if (!material.IsCountable)
                {
                    // Nothing tells whether two of them are the same.
                    uncountable.Add((material, MaterialNeed.Create(material, recipe.Crafts, stock)));
                    continue;
                }

                var key = GetKey(material);

                if (!neededByAll.TryGetValue(key, out var needed))
                {
                    materials.Add((key, material));
                }

                neededByAll[key] = (int)Math.Min(int.MaxValue, needed + ((long)material.AmountPerCraft * recipe.Crafts));
            }
        }

        All =
        [
            .. materials
                .Select(item => (item.Material, Need: MaterialNeed.Create(item.Material, 0, stock) with { Needed = neededByAll[item.Key] }))
                .Concat(uncountable)
                .OrderBy(item => item.Need.IsEnough)
        ];
    }

    /// <summary>Gets every ingredient with the units that all recipes need together, missing ones first.</summary>
    public IReadOnlyList<(RecipeMaterial Material, MaterialNeed Need)> All { get; }

    /// <summary>Compares an ingredient of one open recipe with the stock and with the need of all recipes.</summary>
    public MaterialNeed GetNeed(RecipeMaterial material, int crafts) =>
        MaterialNeed.Create(material, crafts, stock) with { NeededByAll = neededByAll.GetValueOrDefault(GetKey(material)) };

    /// <summary>Two ingredients are the same when the game accepts the same items for them.</summary>
    private static string GetKey(RecipeMaterial material) =>
        string.Join('|', material.Options.OrderBy(option => option.ItemId).Select(option => FormattableString.Invariant($"{option.ItemId}:{option.AmountPerUnit}")));
}
