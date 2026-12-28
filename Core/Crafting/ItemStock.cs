namespace EmberTasks.Core.Crafting;

/// <summary>Works with item counts, stored by item identifier.</summary>
internal static class ItemStock
{
    /// <summary>The most different items that are counted in chests at once.</summary>
    public const int MaximumRequestedItems = 512;

    /// <summary>Adds what lies in chests to what the player carries.</summary>
    /// <param name="carried">The player's own items, or null when they are unknown.</param>
    /// <param name="stored">The items in chests, or null when there are none to count.</param>
    /// <returns>The sum, or null when the player's own items are unknown.</returns>
    public static IReadOnlyDictionary<uint, int>? Combine(
        IReadOnlyDictionary<uint, int>? carried,
        IReadOnlyDictionary<uint, int>? stored)
    {
        if (carried is null || stored is null)
        {
            return carried;
        }

        var sum = new Dictionary<uint, int>(carried);

        foreach (var (itemId, count) in stored)
        {
            sum[itemId] = ToCount((long)sum.GetValueOrDefault(itemId) + count);
        }

        return sum;
    }

    /// <summary>Returns the counts of the requested items only. Items that are not there are left out.</summary>
    public static Dictionary<uint, int> Select(IReadOnlyDictionary<uint, long> stock, IEnumerable<uint> itemIds)
    {
        ArgumentNullException.ThrowIfNull(stock);
        ArgumentNullException.ThrowIfNull(itemIds);

        return itemIds
            .Distinct()
            .Take(MaximumRequestedItems)
            .Where(itemId => stock.GetValueOrDefault(itemId) > 0)
            .ToDictionary(itemId => itemId, itemId => ToCount(stock[itemId]));
    }

    /// <summary>Lists the items that open recipes can use, those on the HUD first.</summary>
    public static uint[] GetNeededItems(IEnumerable<NotedRecipe> recipes)
    {
        ArgumentNullException.ThrowIfNull(recipes);

        return [.. recipes
            .Where(item => !item.IsCompleted)
            .OrderByDescending(item => item.IsOnHud)
            .SelectMany(item => item.Recipe.Materials)
            .SelectMany(material => material.Options)
            .Select(option => option.ItemId)
            .Distinct()
            .Take(MaximumRequestedItems)];
    }

    /// <summary>Compares two stocks that may be unknown.</summary>
    public static bool AreSame(IReadOnlyDictionary<uint, int>? first, IReadOnlyDictionary<uint, int>? second)
    {
        if (first is null || second is null)
        {
            return first is null && second is null;
        }

        return first.Count == second.Count
            && first.All(entry => second.TryGetValue(entry.Key, out var count) && count == entry.Value);
    }

    private static int ToCount(long count) => (int)Math.Clamp(count, 0, int.MaxValue);
}
