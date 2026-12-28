using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Networking;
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
/// Counts the chests of the base a player stands in, or of chosen bases, on a server or while hosting. World thread only.
/// </summary>
/// <remarks>
/// Listing the chests makes Kiln look at every container of the world, so a result is shared by all players for a moment.
/// Kiln does not check any right when it lists chests; this class requires the game's right to open inventories.
/// </remarks>
internal sealed class BaseStockReader(Func<bool> isAllowed, Func<bool> mayChooseBases, Action<string> log)
{
    /// <summary>How long a counted base is used again. A client asks again only after this time.</summary>
    public const long CacheMilliseconds = 1000;

    /// <summary>The most bases that count at once, because every further base makes counting more expensive.</summary>
    public const int MaximumChosenBases = 8;

    /// <summary>The most bases that are listed. Together with the name length, this keeps the list within one message.</summary>
    public const int MaximumListedBases = 128;

    /// <summary>The longest name of a base in the list.</summary>
    public const int MaximumNameLength = 40;

    // Shared recipes ask for several bases at once, also far from any player, so their counts may be a little older.
    private const long SharedCacheMilliseconds = 3000;

    private readonly Dictionary<BaseId, (long ReadAt, Dictionary<uint, long> Stock)> cache = [];
    private bool problemWasLogged;

    /// <summary>Counts the requested items for a player.</summary>
    /// <param name="player">The player, as confirmed by Kiln.</param>
    /// <param name="itemIds">The items to count.</param>
    /// <param name="chosenBaseIds">The bases to count. If none of them exists, the one the player stands in counts.</param>
    /// <param name="isHost">Whether this is the player hosting the world, who may open everything.</param>
    public (BaseStockState State, Dictionary<uint, int> Counts) Read(
        EntityId player,
        IReadOnlyCollection<uint> itemIds,
        IReadOnlyCollection<Guid> chosenBaseIds,
        bool isHost)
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

            if (chosenBaseIds.Count > 0 && mayChooseBases() && FindBases(chosenBaseIds) is { Count: > 0 } chosen)
            {
                return (BaseStockState.Counted, ItemStock.Select(CountChests(chosen), itemIds));
            }

            return Bases.Of(player) is { } home
                ? (BaseStockState.Counted, ItemStock.Select(CountChests(home.Id, CacheMilliseconds), itemIds))
                : (BaseStockState.OutsideBase, []);
        }
        catch (Exception exception)
        {
            LogProblem(exception);
            return (BaseStockState.Unavailable, []);
        }
    }

    /// <summary>
    /// Returns everything in the chests of a shared recipe's bases, or null when none can be counted. The caller checks
    /// who may see it.
    /// </summary>
    /// <param name="baseIds">The stored identifiers of the bases.</param>
    public IReadOnlyDictionary<uint, long>? ReadShared(IReadOnlyCollection<Guid> baseIds)
    {
        try
        {
            if (!isAllowed()
                || !Capabilities.Is("stations.read")
                || !Capabilities.Is("items.inventory_kinds")
                || !Capabilities.Is("kiln.items"))
            {
                return null;
            }

            return FindBases(baseIds) is { Count: > 0 } homes ? CountChests(homes) : null;
        }
        catch (Exception exception)
        {
            LogProblem(exception);
            return null;
        }
    }

    /// <summary>Lists the bases a player may choose from.</summary>
    public BaseListReply ListBases(EntityId player, bool isHost)
    {
        try
        {
            if (!isAllowed() || !mayChooseBases() || !Capabilities.Is("stations.read") || !(isHost || MayOpenChests(player)))
            {
                return BaseListReply.Unavailable;
            }

            var current = Bases.Of(player)?.Id;
            return new BaseListReply(true, [.. Bases.All.Take(MaximumListedBases).Select(item => new BaseEntry(
                item.Id.Value,
                [.. item.Altars.Select(altar => altar.Id.Value).Append(item.Id.Value).Distinct()],
                item.Name is { Length: > MaximumNameLength } name ? name[..MaximumNameLength] : item.Name,
                item.Id == current))]);
        }
        catch (Exception exception)
        {
            LogProblem(exception);
            return BaseListReply.Unavailable;
        }
    }

    /// <summary>
    /// Returns the identifiers of the bases for a new or changed shared recipe: the chosen ones that exist, otherwise
    /// the one the player stands in. Empty when there is neither.
    /// </summary>
    public IReadOnlyList<Guid> SelectBases(EntityId player, IReadOnlyCollection<Guid> chosenBaseIds)
    {
        if (!Capabilities.Is("stations.read"))
        {
            return [];
        }

        if (chosenBaseIds.Count > 0 && mayChooseBases() && FindBases(chosenBaseIds) is { Count: > 0 } chosen)
        {
            return [.. chosen.Select(item => item.Value)];
        }

        return Bases.Of(player) is { } home ? [home.Id.Value] : [];
    }

    /// <summary>Returns whether the game lets a player open chests.</summary>
    public static bool MayOpenChests(EntityId player) =>
        Capabilities.Is("kiln.players")
        && Players.Find(player) is { PermissionsKnown: true } person
        && person.Can(PlayerPermissions.AccessInventories);

    /// <summary>Finds each existing base once.</summary>
    /// <remarks>
    /// A base is named after one of its flame altars. When bases grow together, that may become another altar, so all
    /// altars of a base are compared.
    /// </remarks>
    private static List<BaseId> FindBases(IReadOnlyCollection<Guid> baseIds) => !Capabilities.Is("stations.read")
        ? []
        : [.. Bases.All
            .Where(item => baseIds.Contains(item.Id.Value) || item.Altars.Any(altar => baseIds.Contains(altar.Id.Value)))
            .Select(item => item.Id)
            .Take(MaximumChosenBases)];

    /// <summary>Adds up the chests of several bases.</summary>
    private Dictionary<uint, long> CountChests(IReadOnlyList<BaseId> baseIds)
    {
        if (baseIds.Count == 1)
        {
            return CountChests(baseIds[0], SharedCacheMilliseconds);
        }

        var sum = new Dictionary<uint, long>();

        foreach (var (itemId, count) in baseIds.SelectMany(baseId => CountChests(baseId, SharedCacheMilliseconds)))
        {
            sum[itemId] = sum.GetValueOrDefault(itemId) + count;
        }

        return sum;
    }

    private Dictionary<uint, long> CountChests(BaseId baseId, long maximumAge)
    {
        var tickCount = Environment.TickCount64;

        foreach (var expired in cache.Where(entry => tickCount - entry.Value.ReadAt >= SharedCacheMilliseconds).Select(entry => entry.Key).ToArray())
        {
            cache.Remove(expired);
        }

        if (cache.TryGetValue(baseId, out var known) && tickCount - known.ReadAt < maximumAge)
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

    private void LogProblem(Exception exception)
    {
        if (!problemWasLogged)
        {
            problemWasLogged = true;
            log($"Recipes: the chests of a base could not be counted: {exception.Message}");
        }
    }
}
