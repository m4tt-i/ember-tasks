using EmberTasks.Kiln.Server;
using Kiln;
using System.Text.Json.Serialization;

namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Discovers the Ember Tasks capabilities offered by a compatible server.
/// </summary>
/// <remarks>
/// This protocol deliberately transfers no task data. The server derives every capability from the authenticated Kiln
/// network player. The separate task-snapshot protocol decides whether task data may be requested.
/// </remarks>
internal sealed class ServerCapabilityNetwork : IDisposable
{
    private const string ChannelName = "ember-tasks:capabilities";
    private const string ProtocolVersion = "2";

    private readonly Action<string> logInfo;
    private readonly PendingServerReply pendingReply = new();
    private readonly SharedTaskRights rights;
    private NetChannel? channel;

    /// <summary>
    /// Initializes the discovery protocol with the mod's lifecycle-safe informational logger.
    /// </summary>
    /// <param name="rights">Decides who may share tasks.</param>
    /// <param name="logInfo">Writes to the mod's log.</param>
    public ServerCapabilityNetwork(SharedTaskRights rights, Action<string> logInfo)
    {
        this.rights = rights ?? throw new ArgumentNullException(nameof(rights));
        this.logInfo = logInfo ?? throw new ArgumentNullException(nameof(logInfo));
    }

    /// <summary>
    /// Gets the current discovery state for the connected server.
    /// </summary>
    public ServerCapabilityState State { get; private set; } = ServerCapabilityState.NoCompatibleServer;

    /// <summary>
    /// Gets the latest compatible-server capability reply, or <see langword="null"/> when the server is unavailable or
    /// does not use this protocol version.
    /// </summary>
    public ServerCapabilityReply? ServerCapabilities { get; private set; }

    /// <summary>
    /// Gets whether a sent request can still be answered in time. An overdue request may be sent again.
    /// </summary>
    public bool IsWaitingForReply =>
        pendingReply.RequestId is not null && !pendingReply.IsOverdue(Environment.TickCount64);

    /// <summary>
    /// Registers the optional discovery channel on supported Kiln runtimes.
    /// </summary>
    public void Register()
    {
        if (channel is not null || !Capabilities.Is("kiln.net") || !Network.Available)
        {
            return;
        }

        channel = Network.Channel(ChannelName, ProtocolVersion, required: false, maxMessageBytes: 1024)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ClientCapabilityRequest,
                HandleRequest,
                NetDirection.ToServer)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerCapabilityReply,
                HandleReply,
                NetDirection.ToClient);
        channel.Ready += OnChannelReady;
        Network.Disconnected += OnDisconnected;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (channel is not null)
        {
            channel.Ready -= OnChannelReady;
            channel.Dispose();
            channel = null;
        }

        Network.Disconnected -= OnDisconnected;
        ClearCapabilities();
    }

    /// <summary>
    /// Requests the current capability reply while the matching optional channel reaches the connected server.
    /// </summary>
    /// <returns><see langword="true"/> when the request was sent; otherwise <see langword="false"/>.</returns>
    public bool RequestRefresh()
    {
        if (channel?.ReachesServer != true)
        {
            return false;
        }

        if (!channel.SendToServer(new ClientCapabilityRequest(ProtocolVersion)))
        {
            pendingReply.Clear();
            State = ServerCapabilityState.NoCompatibleServer;
            return false;
        }

        pendingReply.Start(Environment.TickCount64);
        State = ServerCapabilityState.AwaitingReply;
        return true;
    }

    private void OnChannelReady(NetPeer peer)
    {
        if (!peer.IsServer || channel?.ReachesServer != true)
        {
            return;
        }

        ClearCapabilities();
        RequestRefresh();
    }

    private void OnDisconnected(NetPeer peer)
    {
        ClearCapabilities();
    }

    private void HandleRequest(ClientCapabilityRequest request, NetContext context)
    {
        if (request.ProtocolVersion != ProtocolVersion || context.Player == EntityId.None)
        {
            return;
        }

        context.Reply(new ServerCapabilityReply(
            ProtocolVersion,
            PersonalTasks: Permissions.Has(context.Player, ServerTaskPermissions.Personal),
            SharedTasks: Permissions.Has(context.Player, ServerTaskPermissions.SharedView),
            CompleteSharedTasks: Permissions.Has(context.Player, ServerTaskPermissions.SharedComplete),
            ManageSharedTasks: Permissions.Has(context.Player, ServerTaskPermissions.SharedManage),
            ShareTasks: rights.MayShare(context.Player)));
    }

    private void HandleReply(ServerCapabilityReply reply, NetContext context)
    {
        if (!context.Sender.IsServer || reply.ProtocolVersion != ProtocolVersion)
        {
            ClearCapabilities();
            return;
        }

        pendingReply.Clear();
        var previousCapabilities = ServerCapabilities;
        var discoveredNow = previousCapabilities is null;
        ServerCapabilities = reply;
        State = ServerCapabilityState.Available;

        if (discoveredNow)
        {
            logInfo($"Ember Tasks discovered a compatible server: personal={reply.PersonalTasks}; shared={reply.SharedTasks}; complete-shared={reply.CompleteSharedTasks}; manage-shared={reply.ManageSharedTasks}; share={reply.ShareTasks}.");
        }
        else if (previousCapabilities != reply)
        {
            logInfo($"Ember Tasks refreshed server capabilities: personal={reply.PersonalTasks}; shared={reply.SharedTasks}; complete-shared={reply.CompleteSharedTasks}; manage-shared={reply.ManageSharedTasks}; share={reply.ShareTasks}.");
        }
    }

    private void ClearCapabilities()
    {
        pendingReply.Clear();
        ServerCapabilities = null;
        State = ServerCapabilityState.NoCompatibleServer;
    }
}

/// <summary>
/// Describes whether the currently connected server answered the capability discovery request.
/// </summary>
internal enum ServerCapabilityState
{
    /// <summary>No compatible Ember Tasks protocol is currently reachable.</summary>
    NoCompatibleServer,

    /// <summary>A compatible channel is reachable and the client is waiting for the server reply.</summary>
    AwaitingReply,

    /// <summary>The server replied with permission-derived Ember Tasks capabilities.</summary>
    Available
}

/// <summary>
/// Requests the server's supported Ember Tasks protocol version.
/// </summary>
internal sealed record ClientCapabilityRequest(string ProtocolVersion);

/// <summary>
/// Describes the server-owned Ember Tasks capabilities available to one authenticated player.
/// </summary>
/// <remarks><c>ShareTasks</c> is an optional addition. Servers before 0.8.25 leave it out, so only managers can share there.</remarks>
internal sealed record ServerCapabilityReply(
    string ProtocolVersion,
    bool PersonalTasks,
    bool SharedTasks,
    bool CompleteSharedTasks,
    bool ManageSharedTasks,
    bool ShareTasks = false);

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(ClientCapabilityRequest))]
[JsonSerializable(typeof(ServerCapabilityReply))]
[JsonSerializable(typeof(ServerTaskSnapshotRequest))]
[JsonSerializable(typeof(ServerTaskSnapshotReply))]
[JsonSerializable(typeof(ServerTaskSnapshotTask))]
[JsonSerializable(typeof(ServerTaskActionRequest))]
[JsonSerializable(typeof(ServerTaskActionReply))]
[JsonSerializable(typeof(ServerTaskChangedNotice))]
[JsonSerializable(typeof(BaseStockRequest))]
[JsonSerializable(typeof(BaseStockReply))]
[JsonSerializable(typeof(SharedRecipeRequest))]
[JsonSerializable(typeof(SharedRecipeReply))]
[JsonSerializable(typeof(BaseListRequest))]
[JsonSerializable(typeof(BaseListReply))]
internal sealed partial class EmberTasksNetworkJsonContext : JsonSerializerContext;
