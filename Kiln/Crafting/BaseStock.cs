using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Networking;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Knows on the client what lies in the chests of the chosen bases, or else of the base the player is in or was in last.
/// </summary>
/// <remarks>
/// While hosting, the chests are read directly. After joining, only a server with Ember Tasks can count them, because a
/// client does not know the contents of closed chests. The last counts are kept outside a base, so that the player
/// still sees what is missing while gathering. Main thread only, except <see cref="Counts"/>.
/// </remarks>
internal sealed class BaseStock(
    BaseStockReader reader,
    BaseStockNetwork network,
    BaseChoice choice,
    Action<Action> runOnWorldThread,
    Action<string> log)
{
    private const long RefreshMilliseconds = 3000;

    private long nextRequestAt;
    private int generation;
    private BaseStockState? loggedState;
    private Guid[] countedBaseIds = [];

    // Set when nothing is counted because the player is outside a base, for example after giving up a choice there.
    private bool asksLastVisited;
    private volatile IReadOnlyDictionary<uint, int>? counts;

    /// <summary>Gets the last counts, or null when no base was counted. Every change publishes a new object.</summary>
    public IReadOnlyDictionary<uint, int>? Counts => counts;

    /// <summary>Asks for new counts when it is time.</summary>
    public void Update(IReadOnlyList<NotedRecipe> recipes)
    {
        var tickCount = Environment.TickCount64;
        var chosenBaseIds = choice.ChosenIds;

        if (!ReferenceEquals(countedBaseIds, chosenBaseIds))
        {
            // The counts of other bases would be wrong now.
            Reset();
            countedBaseIds = chosenBaseIds;
        }

        if (tickCount < nextRequestAt)
        {
            return;
        }

        nextRequestAt = tickCount + RefreshMilliseconds;
        var itemIds = ItemStock.GetNeededItems(recipes);

        if (itemIds.Length == 0)
        {
            return;
        }

        var asksNow = asksLastVisited;
        Guid[] requestedBaseIds = asksNow && choice.LastVisitedId is { } lastVisitedId ? [lastVisitedId] : chosenBaseIds;
        asksLastVisited = false;
        var currentGeneration = generation;

        void Receive(BaseStockState state, IReadOnlyDictionary<uint, int> received) => Client.Post(() =>
        {
            // An answer may arrive after the player left the world or switched counting off.
            if (currentGeneration == generation)
            {
                Apply(state, received, mayAskLastVisited: !asksNow);
            }
        });

        if (Client.IsRemote)
        {
            network.Request(itemIds, requestedBaseIds, Receive);
        }
        else if (Client.IsHosting && Client.LocalPlayer is var player && player != EntityId.None)
        {
            runOnWorldThread(() =>
            {
                var (state, read) = reader.Read(player, itemIds, requestedBaseIds, isHost: true);
                Receive(state, read);
            });
        }
    }

    /// <summary>
    /// Counts again shortly, because the player's own items changed and may now lie in a chest. The delay makes sure
    /// that a server does not answer with counts from before the change.
    /// </summary>
    public void RefreshSoon() =>
        nextRequestAt = Math.Min(nextRequestAt, Environment.TickCount64 + BaseStockReader.CacheMilliseconds + 100);

    /// <summary>Forgets the counts, for example in another world.</summary>
    public void Reset()
    {
        generation++;
        nextRequestAt = 0;
        counts = null;
        loggedState = null;
        asksLastVisited = false;
    }

    private void Apply(BaseStockState state, IReadOnlyDictionary<uint, int> received, bool mayAskLastVisited)
    {
        if (loggedState != state)
        {
            loggedState = state;
            log($"Recipes: chests of the base: {state}, {received.Count} needed items found.");
        }

        if (state == BaseStockState.Unavailable)
        {
            counts = null;
        }
        else if (state == BaseStockState.Counted && !ItemStock.AreSame(counts, received))
        {
            counts = received;
        }
        else if (mayAskLastVisited && state == BaseStockState.OutsideBase && counts is null && choice.LastVisitedId is not null)
        {
            // One request for the last visited base is enough, because its counts are then kept. If that base is gone,
            // the next try waits for the usual interval.
            asksLastVisited = true;
            nextRequestAt = 0;
        }
    }
}
