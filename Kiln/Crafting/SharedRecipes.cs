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
/// A recipe that the player shares stays in the player's own list and mirrors the shared one. Its number of crafts and its
/// check mark belong to the server: a change of it is sent, and the own entry takes over what every answer says. So the two
/// cannot get out of step, and only one of them is shown to the player.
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
    private readonly Action<string> log;
    private string? lastLogged;
    private readonly PinnedTaskStore hidden;
    private readonly RecipeNotes recipes;

    // Version 0.8.18 moved a shared recipe out of the player's own list and remembered it here. Nothing is added any more.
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
        Action<Action> runOnWorldThread,
        Action<string> log)
    {
        this.service = service ?? throw new ArgumentNullException(nameof(service));
        this.network = network ?? throw new ArgumentNullException(nameof(network));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.log = log ?? throw new ArgumentNullException(nameof(log));
        this.runOnWorldThread = runOnWorldThread ?? throw new ArgumentNullException(nameof(runOnWorldThread));

        // Shared recipes are on the HUD unless the player removes them, so the store remembers the removed ones.
        hidden = new PinnedTaskStore(dataDirectory, HiddenFileName);
        own = new PinnedTaskStore(dataDirectory, OwnFileName);
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        recipes.Noted = SendNoted;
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
            lastLogged = null;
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
    /// <param name="RecipeId">The game's recipe.</param>
    /// <param name="KnownIds">The shared recipes that existed before.</param>
    /// <param name="ExpiresAt">When an entry is no longer taken for the answer, because it could be from someone else.</param>
    private sealed record PendingShare(uint RecipeId, IReadOnlySet<Guid> KnownIds, long ExpiresAt);

    /// <summary>Shares a noted recipe. The player's own entry mirrors the shared one as soon as that exists.</summary>
    public void Share(NotedRecipe item, Guid[] baseIds)
    {
        pendingShare = new PendingShare(item.Recipe.Id, view.Recipes.Select(entry => entry.Id).ToHashSet(), Environment.TickCount64 + ShareTimeoutMilliseconds);
        Change(new SharedRecipeRequest(SharedRecipeAction.Share, RecipeId: item.Recipe.Id, Crafts: item.Crafts, BaseIds: baseIds));
    }

    /// <summary>Returns the shared recipe that a noted one mirrors in this world, or null. May be called from any thread.</summary>
    public SharedRecipeEntry? FindShared(NotedRecipe item) =>
        item.SharedId is { } id && settings.EnabledSections.Contains(HudSection.SharedRecipes)
            ? view.Recipes.FirstOrDefault(entry => entry.Id == id)
            : null;

    /// <summary>Returns the shared recipes that the player does not already see among the own ones. May be called from any thread.</summary>
    public IEnumerable<SharedRecipeEntry> GetOthers(SharedRecipeReply shared, IReadOnlyList<NotedRecipe> noted) =>
        recipes.IsEnabled ? shared.Recipes.Where(entry => noted.All(item => item.SharedId != entry.Id)) : shared.Recipes;

    /// <summary>Changes the number of crafts of a noted recipe, for everyone if it is shared.</summary>
    public TaskOperationResult ChangeCrafts(uint recipeId, int difference) => ChangeNoted(
        recipeId,
        entry => new SharedRecipeRequest(SharedRecipeAction.ChangeCrafts, entry.Id, Crafts: difference),
        store => store.ChangeCrafts(recipeId, difference));

    /// <summary>Ticks a noted recipe off or opens it again, for everyone if it is shared.</summary>
    public TaskOperationResult SetCompleted(uint recipeId, bool isCompleted) => ChangeNoted(
        recipeId,
        entry => new SharedRecipeRequest(isCompleted ? SharedRecipeAction.Complete : SharedRecipeAction.Reopen, entry.Id),
        store => store.SetCompleted(recipeId, isCompleted));

    /// <summary>Forgets a noted recipe and removes its shared one for everyone, if the player may do that.</summary>
    public TaskOperationResult Remove(uint recipeId)
    {
        var shared = recipes.Items.FirstOrDefault(item => item.Recipe.Id == recipeId) is { } item ? FindShared(item) : null;
        var result = recipes.Apply(store => store.Remove(recipeId));

        if (result.TextKey is null && shared is { CanChange: true })
        {
            Change(new SharedRecipeRequest(SharedRecipeAction.Remove, shared.Id));
        }

        return result;
    }

    /// <summary>Changes only the shared recipe if there is one. Its answer then changes the player's own entry.</summary>
    private TaskOperationResult ChangeNoted(
        uint recipeId,
        Func<SharedRecipeEntry, SharedRecipeRequest> createRequest,
        Action<NotedRecipeStore> change)
    {
        if (recipes.Items.FirstOrDefault(item => item.Recipe.Id == recipeId) is { } item && FindShared(item) is { } shared)
        {
            Change(createRequest(shared));
            return TaskOperationResult.Success;
        }

        return recipes.Apply(change);
    }

    /// <summary>Sends what the note key changed on a recipe that is shared.</summary>
    private void SendNoted(NotedRecipe? before, NotedRecipe noted)
    {
        if (before is null || FindShared(noted) is not { } shared)
        {
            return;
        }

        if (before.IsCompleted)
        {
            Change(new SharedRecipeRequest(SharedRecipeAction.Reopen, shared.Id));
        }

        // The view may be older than the previous press, so the difference comes from the own entry.
        if (noted.Crafts != before.Crafts)
        {
            Change(new SharedRecipeRequest(SharedRecipeAction.ChangeCrafts, shared.Id, Crafts: noted.Crafts - before.Crafts));
        }
    }

    /// <summary>Gets whether this player shared a recipe with version 0.8.18, which moved it out of the own list, and may take it back. May be called from any thread.</summary>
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

    /// <summary>Connects the player's own entry with the shared one that the server created for it.</summary>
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
        if (FindNewEntry(reply, pending.RecipeId, pending.KnownIds) is not { } entry)
        {
            return;
        }

        // If this cannot be saved, the player sees both entries, and nothing is lost.
        pendingShare = null;
        recipes.Apply(store => store.Link(pending.RecipeId, entry.Id));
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

    /// <summary>Describes what the server lists for all players, and where this player sees it.</summary>
    /// <remarks>It names the game's recipe numbers instead of names, so that a log can be shared.</remarks>
    internal static string Describe(SharedRecipeReply reply, IReadOnlyList<NotedRecipe> noted)
    {
        var entries = reply.Recipes.Select(entry =>
            $"0x{entry.RecipeId:x8} {(entry.IsCompleted ? "completed" : "open")}, "
            + (noted.Any(item => item.SharedId == entry.Id) ? "mirrored in this player's own list" : "only among the shared recipes"));
        return reply.Recipes.Length == 0
            ? "none in this world"
            : $"{reply.Recipes.Length} in this world, sent to every player who may see them: {string.Join("; ", entries)}";
    }

    /// <summary>Writes every change of the shared recipes, so that sharing can be checked without a second player.</summary>
    private void LogState(SharedRecipeReply reply)
    {
        var state = reply.IsAvailable ? Describe(reply, recipes.Items) : "not available to this player";

        if (state != lastLogged)
        {
            lastLogged = state;
            log($"Shared recipes: {state}.");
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
        recipes.Apply(store => store.Mirror(reply.Recipes.DistinctBy(entry => entry.Id).ToDictionary(entry => entry.Id, entry => (entry.Crafts, entry.IsCompleted))));
        LogState(reply);

        if (reply.Message is not null)
        {
            returningIds = new HashSet<Guid>();
        }

        // The regular refresh has no message and must not remove one that the player has not read yet.
        lastError = reply.Message ?? lastError;
    });
}
