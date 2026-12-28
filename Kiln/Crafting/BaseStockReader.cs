using EmberTasks.Core.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>Describes whether the chests of a base were counted for a player.</summary>
internal enum BaseStockState
{
    /// <summary>Counting is switched off, not permitted for the player, or not possible.</summary>
    Unavailable,

    /// <summary>The player stands in no base.</summary>
    OutsideBase,

    /// <summary>The chests of the base were counted.</summary>
    Counted
}

/// <summary>
/// Counts the chests of the base a player stands in, on a server or while hosting. World thread only.
/// </summary>
/// <remarks>
/// Listing the chests makes Kiln look at every container of the world, so a result is shared by all players for a moment.
/// Kiln does not check any right when it lists chests; this class requires the game's right to open inventories.
/// </remarks>
internal sealed class BaseStockReader(Func<bool> isAllowed, Action<string> log)
{
    /// <summary>How long a counted base is used again. A client asks again only after this time.</summary>
    public const long CacheMilliseconds = 1000;

    private readonly Dictionary<BaseId, (long ReadAt, Dictionary<uint, long> Stock)> cache = [];
    private bool problemWasLogged;

    /// <summary>Counts the requested items for a player.</summary>
    /// <param name="player">The player, as confirmed by Kiln.</param>
    /// <param name="itemIds">The items to count.</param>
    /// <param name="isHost">Whether this is the player hosting the world, who may open everything.</param>
    public (BaseStockState State, Dictionary<uint, int> Counts) Read(EntityId player, IReadOnlyCollection<uint> itemIds, bool isHost)
    {
        try
        {
            if (!isAllowed()
                || !Capabilities.Is("stations.read")
                || !Capabilities.Is("items.inventory_kinds")
                || !Capabilities.Is("kiln.items")
                || !(isHost || MayOpenChests(player)))
            {
                return (BaseStockState.Unavailable, []);
            }

            return Bases.Of(player) is { } home
                ? (BaseStockState.Counted, ItemStock.Select(CountChests(home.Id), itemIds))
                : (BaseStockState.OutsideBase, []);
        }
        catch (Exception exception)
        {
            if (!problemWasLogged)
            {
                problemWasLogged = true;
                log($"Recipes: the chests of a base could not be counted: {exception.Message}");
            }

            return (BaseStockState.Unavailable, []);
        }
    }

    private static bool MayOpenChests(EntityId player) =>
        Capabilities.Is("kiln.players")
        && Players.Find(player) is { PermissionsKnown: true } person
        && person.Can(PlayerPermissions.AccessInventories);

    private Dictionary<uint, long> CountChests(BaseId baseId)
    {
        var tickCount = Environment.TickCount64;

        foreach (var expired in cache.Where(entry => tickCount - entry.Value.ReadAt >= CacheMilliseconds).Select(entry => entry.Key).ToArray())
        {
            cache.Remove(expired);
        }

        if (cache.TryGetValue(baseId, out var known))
        {
            return known.Stock;
        }

        var stock = new Dictionary<uint, long>();

        if (Capabilities.Is("stations.read") && Capabilities.Is("items.inventory_kinds") && Capabilities.Is("kiln.items"))
        {
            foreach (var chest in Bases.Chests(baseId))
            {
                if (Items.Read(chest) is not { Initialized: true } contents)
                {
                    continue;
                }

                foreach (var slot in contents.Slots.Where(slot => !slot.IsEmpty))
                {
                    stock[slot.Item.Value] = stock.GetValueOrDefault(slot.Item.Value) + slot.Count;
                }
            }
        }

        cache[baseId] = (tickCount, stock);
        return stock;
    }
}
