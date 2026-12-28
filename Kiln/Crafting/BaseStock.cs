using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Networking;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Knows on the client what lies in the chests of the base the player is in or was in last.
/// </summary>
/// <remarks>
/// While hosting, the chests are read directly. After joining, only a server with Ember Tasks can count them, because a
/// client does not know the contents of closed chests. The last counts are kept outside a base, so that the player
/// still sees what is missing while gathering. Main thread only, except <see cref="Counts"/>.
/// </remarks>
internal sealed class BaseStock(
    BaseStockReader reader,
    BaseStockNetwork network,
    Action<Action> runOnWorldThread,
    Action<string> log)
{
    private const long RefreshMilliseconds = 3000;

    private long nextRequestAt;
    private int generation;
    private BaseStockState? loggedState;
    private volatile IReadOnlyDictionary<uint, int>? counts;

    /// <summary>Gets the last counts, or null when no base was counted. Every change publishes a new object.</summary>
    public IReadOnlyDictionary<uint, int>? Counts => counts;

    /// <summary>Asks for new counts when it is time.</summary>
    public void Update(IReadOnlyList<NotedRecipe> recipes)
    {
        var tickCount = Environment.TickCount64;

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

        var currentGeneration = generation;

        void Receive(BaseStockState state, IReadOnlyDictionary<uint, int> received) => Client.Post(() =>
        {
            // An answer may arrive after the player left the world or switched counting off.
            if (currentGeneration == generation)
            {
                Apply(state, received);
            }
        });

        if (Client.IsRemote)
        {
            network.Request(itemIds, Receive);
        }
        else if (Client.IsHosting && Client.LocalPlayer is var player && player != EntityId.None)
        {
            runOnWorldThread(() =>
            {
                var (state, read) = reader.Read(player, itemIds, isHost: true);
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
    }

    private void Apply(BaseStockState state, IReadOnlyDictionary<uint, int> received)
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
    }
}
