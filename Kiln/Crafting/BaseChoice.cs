using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using Kiln;

namespace EmberTasks.Kiln.Crafting;

/// <summary>
/// Knows on the client which bases exist, and remembers the ones whose chests the player wants to count.
/// </summary>
/// <remarks>
/// Without a choice, the current or last visited base counts. The choice is stored by the identifiers of flame altars,
/// which are unique, so one file serves every world. <see cref="View"/>, <see cref="ChosenIds"/>, and
/// <see cref="IsChosen"/> may be read from any thread; everything else belongs to the main thread.
/// </remarks>
internal sealed class BaseChoice
{
    private const string FileName = "counted-bases.json";
    private const long RefreshMilliseconds = 10_000;
    private const long RetryMilliseconds = 3000;

    private readonly BaseStockReader reader;
    private readonly SharedRecipeNetwork network;
    private readonly Action<Action> runOnWorldThread;
    private readonly PinnedTaskStore chosen;

    private uint worldSession;
    private int generation;
    private long nextRequestAt;
    private volatile BaseListReply view = BaseListReply.Unavailable;
    private volatile Guid[] chosenIds = [];

    /// <summary>Loads the player's earlier choice.</summary>
    public BaseChoice(BaseStockReader reader, SharedRecipeNetwork network, string dataDirectory, Action<Action> runOnWorldThread)
    {
        this.reader = reader ?? throw new ArgumentNullException(nameof(reader));
        this.network = network ?? throw new ArgumentNullException(nameof(network));
        this.runOnWorldThread = runOnWorldThread ?? throw new ArgumentNullException(nameof(runOnWorldThread));
        chosen = new PinnedTaskStore(dataDirectory, FileName);
        network.BasesReceived = reply => Receive(reply, generation);
    }

    /// <summary>Gets the bases of the current world and whether the player may choose between them.</summary>
    public BaseListReply View => view;

    /// <summary>Gets the chosen bases that exist in this world. Every change publishes a new array.</summary>
    public Guid[] ChosenIds => chosenIds;

    /// <summary>Gets the base the player was in last since entering this world, or null. Main thread only.</summary>
    public Guid? LastVisitedId { get; private set; }

    /// <summary>Returns whether the player chose a base.</summary>
    public bool IsChosen(BaseEntry item) => item.AltarIds.Any(chosen.IsPinned);

    /// <summary>Asks for the bases when it is time.</summary>
    public void Update()
    {
        if (worldSession != Client.ClientWorldSession)
        {
            worldSession = Client.ClientWorldSession;
            generation++;
            nextRequestAt = 0;
            view = BaseListReply.Unavailable;
            chosenIds = [];
            LastVisitedId = null;
        }

        var tickCount = Environment.TickCount64;

        if (!Client.InGame || tickCount < nextRequestAt)
        {
            return;
        }

        nextRequestAt = tickCount + (view.CanChoose ? RefreshMilliseconds : RetryMilliseconds);

        if (Client.IsRemote)
        {
            network.TryRequestBases();
        }
        else if (Client.IsHosting && Client.LocalPlayer is var player && player != EntityId.None)
        {
            var currentGeneration = generation;
            runOnWorldThread(() => Receive(reader.ListBases(player, isHost: true), currentGeneration));
        }
    }

    /// <summary>Counts a base or stops counting it.</summary>
    public TaskOperationResult Toggle(BaseEntry item)
    {
        try
        {
            if (!IsChosen(item))
            {
                if (chosenIds.Length < BaseStockReader.MaximumChosenBases)
                {
                    chosen.Toggle(item.Id);
                }
            }
            else
            {
                Forget([item]);
            }

            return TaskOperationResult.Success;
        }
        catch (TaskRefusedException exception)
        {
            return TaskOperationResult.FromException(exception);
        }
        finally
        {
            RefreshChosen();
        }
    }

    /// <summary>Goes back to the current or last visited base. Choices in other worlds are kept.</summary>
    public TaskOperationResult UseAutomatic()
    {
        try
        {
            Forget(view.Bases);
            return TaskOperationResult.Success;
        }
        catch (TaskRefusedException exception)
        {
            return TaskOperationResult.FromException(exception);
        }
        finally
        {
            RefreshChosen();
        }
    }

    /// <summary>Removes every stored identifier of the bases. There can be several after bases grew together.</summary>
    private void Forget(IEnumerable<BaseEntry> bases)
    {
        foreach (var id in bases.SelectMany(item => item.AltarIds).Where(chosen.IsPinned).ToArray())
        {
            chosen.Toggle(id);
        }
    }

    private void Receive(BaseListReply reply, int requestGeneration) => Client.Post(() =>
    {
        // An answer may arrive after the player left the world.
        if (requestGeneration == generation)
        {
            view = reply;
            LastVisitedId = reply.Bases.FirstOrDefault(item => item.IsCurrent)?.Id ?? LastVisitedId;
            RefreshChosen();
        }
    });

    private void RefreshChosen()
    {
        Guid[] current = view.CanChoose
            ? [.. view.Bases.Where(IsChosen).Select(item => item.Id).Take(BaseStockReader.MaximumChosenBases)]
            : [];

        if (!current.SequenceEqual(chosenIds))
        {
            chosenIds = current;
        }
    }
}
