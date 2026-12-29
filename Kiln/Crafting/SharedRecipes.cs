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
/// </remarks>
internal sealed class SharedRecipes
{
    private const string HiddenFileName = "hidden-shared-recipes.json";
    private const long RefreshMilliseconds = 3000;

    private readonly SharedRecipeService service;
    private readonly SharedRecipeNetwork network;
    private readonly ClientSettings settings;
    private readonly Action<Action> runOnWorldThread;
    private readonly PinnedTaskStore hidden;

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
        string dataDirectory,
        Action<Action> runOnWorldThread)
    {
        this.service = service ?? throw new ArgumentNullException(nameof(service));
        this.network = network ?? throw new ArgumentNullException(nameof(network));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.runOnWorldThread = runOnWorldThread ?? throw new ArgumentNullException(nameof(runOnWorldThread));

        // Shared recipes are on the HUD unless the player removes them, so the store remembers the removed ones.
        hidden = new PinnedTaskStore(dataDirectory, HiddenFileName);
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

        view = reply;

        // The regular refresh has no message and must not remove one that the player has not read yet.
        lastError = reply.Message ?? lastError;
    });
}
