using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Crafting;
using Kiln;

namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Lets a client ask how many of certain items lie in the chests of the base its player stands in, or of chosen bases.
/// </summary>
/// <remarks>
/// The client sends only item identifiers. The server takes the player from the authenticated sender, finds the base
/// itself, and answers with the counts of the requested items, never with a list of chests or their other contents.
/// </remarks>
internal sealed class BaseStockNetwork(BaseStockReader reader) : IDisposable
{
    private const string ChannelName = "ember-tasks:base-stock";
    private const string ProtocolVersion = "1";

    private NetChannel? channel;
    private Guid expectedRequestId;
    private Action<BaseStockState, IReadOnlyDictionary<uint, int>>? receiver;

    /// <summary>Registers the optional channel. Players and servers without it keep working.</summary>
    public void Register()
    {
        if (channel is not null || !Capabilities.Is("kiln.net") || !Network.Available)
        {
            return;
        }

        channel = Network.Channel(ChannelName, ProtocolVersion, required: false, maxMessageBytes: 32_768)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.BaseStockRequest, HandleRequest, NetDirection.ToServer)
            .RegisterJson(EmberTasksNetworkJsonContext.Default.BaseStockReply, HandleReply, NetDirection.ToClient);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        channel?.Dispose();
        channel = null;
        receiver = null;
    }

    /// <summary>Asks the server. Nothing happens when it does not offer this; only the latest request is answered.</summary>
    public void Request(uint[] itemIds, Guid[] baseIds, Action<BaseStockState, IReadOnlyDictionary<uint, int>> receive)
    {
        if (channel?.ReachesServer != true)
        {
            return;
        }

        expectedRequestId = Guid.NewGuid();
        receiver = receive;
        channel.SendToServer(new BaseStockRequest(expectedRequestId, itemIds, baseIds));
    }

    private void HandleRequest(BaseStockRequest request, NetContext context)
    {
        if (context.Player == EntityId.None
            || request.RequestId == Guid.Empty
            || request.ItemIds is not { Length: > 0 and <= ItemStock.MaximumRequestedItems }
            || request.BaseIds is { Length: > BaseStockReader.MaximumChosenBases })
        {
            return;
        }

        var (state, counts) = reader.Read(context.Player, request.ItemIds, request.BaseIds ?? [], isHost: false);
        context.Reply(new BaseStockReply(request.RequestId, state, counts));
    }

    private void HandleReply(BaseStockReply reply, NetContext context)
    {
        if (!context.Sender.IsServer || reply.RequestId != expectedRequestId || reply.Counts is null || receiver is not { } receive)
        {
            return;
        }

        receiver = null;
        receive(reply.State, reply.Counts);
    }
}

/// <summary>Asks for the number of certain items in the chests of the player's base, or of chosen bases.</summary>
/// <remarks>
/// <c>BaseIds</c> is an optional addition within protocol version 1. A server before 0.8.8 ignores it, but it also offers
/// no bases to choose from.
/// </remarks>
internal sealed record BaseStockRequest(Guid RequestId, uint[] ItemIds, Guid[]? BaseIds = null);

/// <summary>Contains the counts of the requested items. Items that are not there are left out.</summary>
internal sealed record BaseStockReply(Guid RequestId, BaseStockState State, Dictionary<uint, int> Counts);
