using EmberTasks.Core.Crafting;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Knows on the client which recipes are shared in the current world, and sends the player's changes.
/// </summary>
/// <remarks>
/// While hosting, the world is asked directly, and after joining the server. <see cref="View"/>, <see cref="LastError"/>
/// and <see cref="HiddenIds"/> may be read from any thread; everything else belongs to the main thread.
/// A recipe is either noted or shared: sharing removes the player's own entry as soon as the shared one exists, and taking it
/// back notes it again before the shared one is removed. If something fails in between, it exists twice instead of never.
/// </remarks>
internal sealed class SharedRecipes
{
    private const string HiddenFileName = "hidden-shared-recipes.json";
    private const string OwnFileName = "own-shared-recipes.json";
    private const long RefreshMilliseconds = 3000;
    private const long ShareTimeoutMilliseconds = 10_000;

    private readonly SharedRecipeService service;
    private readonly SharedRecipeNetwork network;
    private readonly ClientSettings settings;
    private readonly Action<Action> runOnWorldThread;
    private readonly PinnedTaskStore hidden;
    private readonly RecipeNotes recipes;

    // The server does not say who shared a recipe, and an administrator may change all of them.
    private readonly PinnedTaskStore own;
    private PendingShare? pendingShare;
    private volatile IReadOnlySet<Guid> returningIds = new HashSet<Guid>();

    private uint worldSession;
    private int generation;
    private long nextRequestAt;
    private volatile SharedRecipeReply view = SharedRecipeReply.Unavailable;
    private volatile string? lastError;

    /// <summary>Loads which shared recipes the player removed from the HUD.</summary>
    public SharedRecipes(
        SharedRecipeService service,
        SharedRecipeNetwork network,
        ClientSettings settings,
        RecipeNotes recipes,
        string dataDirectory,
        Action<Action> runOnWorldThread)
    {
        this.service = service ?? throw new ArgumentNullException(nameof(service));
        this.network = network ?? throw new ArgumentNullException(nameof(network));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.runOnWorldThread = runOnWorldThread ?? throw new ArgumentNullException(nameof(runOnWorldThread));

        // Shared recipes are on the HUD unless the player removes them, so the store remembers the removed ones.
        hidden = new PinnedTaskStore(dataDirectory, HiddenFileName);
        own = new PinnedTaskStore(dataDirectory, OwnFileName);
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        network.Received = reply => Receive(reply, generation);
    }

    /// <summary>Gets the shared recipes and the player's rights. Every answer publishes a new object.</summary>
    public SharedRecipeReply View => view;

    /// <summary>Gets why the latest change was refused, or null.</summary>
    public string? LastError => lastError;

    /// <summary>Gets the recipes the player removed from the HUD. Every change publishes a new list.</summary>
    public IReadOnlyList<Guid> HiddenIds => hidden.PinnedIds;

    /// <summary>Gets whether a shared recipe is shown on the HUD.</summary>
    public bool IsOnHud(Guid id) => !hidden.IsPinned(id);

    /// <summary>Asks for the current list when it is time.</summary>
    public void Update()
    {
        if (worldSession != Client.ClientWorldSession)
        {
            worldSession = Client.ClientWorldSession;
            generation++;
            nextRequestAt = 0;
            view = SharedRecipeReply.Unavailable;
            lastError = null;
            pendingShare = null;
            returningIds = new HashSet<Guid>();
        }

        if (!settings.EnabledSections.Contains(HudSection.SharedRecipes) || !Client.InGame || Environment.TickCount64 < nextRequestAt)
        {
            return;
        }

        Send(new SharedRecipeRequest(SharedRecipeAction.List));
    }

    /// <summary>Sends a change. The answer contains the changed list or the reason for a refusal.</summary>
    public void Change(SharedRecipeRequest request)
    {
        lastError = null;
        Send(request);
    }

    /// <summary>Contains a noted recipe that was sent to be shared.</summary>
    /// <param name="Item">The noted recipe.</param>
    /// <param name="KnownIds">The shared recipes that existed before.</param>
    /// <param name="ExpiresAt">When an entry is no longer taken for the answer, because it could be from someone else.</param>
    private sealed record PendingShare(NotedRecipe Item, IReadOnlySet<Guid> KnownIds, long ExpiresAt);

    /// <summary>Shares a noted recipe. It leaves the player's own list once it is among the shared ones.</summary>
    public void Share(NotedRecipe item, Guid[] baseIds)
    {
        pendingShare = new PendingShare(item, view.Recipes.Select(entry => entry.Id).ToHashSet(), Environment.TickCount64 + ShareTimeoutMilliseconds);
        Change(new SharedRecipeRequest(SharedRecipeAction.Share, RecipeId: item.Recipe.Id, Crafts: item.Crafts, BaseIds: baseIds));
    }

    /// <summary>Gets whether this player shared a recipe on this computer and may remove it. May be called from any thread.</summary>
    public bool CanTakeBack(SharedRecipeEntry entry) =>
        entry.CanChange && !entry.IsCompleted && own.IsPinned(entry.Id) && !returningIds.Contains(entry.Id);

    /// <summary>Notes a shared recipe for this player again and then removes it for everyone.</summary>
    public void TakeBack(SharedRecipeEntry entry)
    {
        // A second click before the answer would note it twice.
        if (!CanTakeBack(entry))
        {
            return;
        }

        lastError = null;
        returningIds = returningIds.Append(entry.Id).ToHashSet();
        recipes.AddWhenRead(entry.RecipeId, entry.Crafts, IsOnHud(entry.Id), isAdded =>
        {
            if (isAdded)
            {
                Change(new SharedRecipeRequest(SharedRecipeAction.Remove, entry.Id));
            }
            else
            {
                returningIds = returningIds.Where(id => id != entry.Id).ToHashSet();
            }
        });
    }

    /// <summary>Returns the new shared entry of a recipe, or null while there is none.</summary>
    internal static SharedRecipeEntry? FindNewEntry(SharedRecipeReply reply, uint recipeId, IReadOnlySet<Guid> knownIds) =>
        reply.Recipes.FirstOrDefault(entry =>
            entry.RecipeId == recipeId && entry.CanChange && !entry.IsCompleted && !knownIds.Contains(entry.Id));

    /// <summary>Removes the player's own entry of a recipe that is shared now.</summary>
    private void FinishSharing(SharedRecipeReply reply)
    {
        if (pendingShare is not { } pending)
        {
            return;
        }

        if (reply.Message is not null || !reply.IsAvailable || Environment.TickCount64 > pending.ExpiresAt)
        {
            pendingShare = null;
            return;
        }

        // The answer to an earlier refresh may arrive first. It does not contain the recipe yet.
        if (FindNewEntry(reply, pending.Item.Recipe.Id, pending.KnownIds) is not { } entry)
        {
            return;
        }

        pendingShare = null;

        try
        {
            own.Toggle(entry.Id);

            if (!pending.Item.IsOnHud)
            {
                hidden.Toggle(entry.Id);
            }
        }
        catch (TaskRefusedException)
        {
            // Without the mark, the recipe can still be removed, but not taken back with one click.
        }

        recipes.Apply(store => store.Remove(pending.Item.Recipe.Id));
    }

    /// <summary>Shows a shared recipe on this player's HUD or removes it from there.</summary>
    public TaskOperationResult ToggleOnHud(Guid id)
    {
        try
        {
            hidden.Toggle(id);
            return TaskOperationResult.Success;
        }
        catch (TaskRefusedException exception)
        {
            return TaskOperationResult.FromException(exception);
        }
    }

    /// <summary>Forgets the last refusal.</summary>
    public void ClearLastError() => lastError = null;

    private void Send(SharedRecipeRequest request)
    {
        nextRequestAt = Environment.TickCount64 + RefreshMilliseconds;

        if (Client.IsRemote)
        {
            network.TrySend(request);
        }
        else if (Client.IsHosting && Client.LocalPlayer is var player && player != EntityId.None)
        {
            var currentGeneration = generation;
            runOnWorldThread(() => Receive(service.Handle(player, request, isHost: true), currentGeneration));
        }
    }

    private void Receive(SharedRecipeReply reply, int requestGeneration) => Client.Post(() =>
    {
        // An answer may arrive after the player left the world.
        if (requestGeneration != generation)
        {
            return;
        }

        FinishSharing(reply);
        view = reply;

        if (reply.Message is not null)
        {
            returningIds = new HashSet<Guid>();
        }

        // The regular refresh has no message and must not remove one that the player has not read yet.
        lastError = reply.Message ?? lastError;
    });
}
