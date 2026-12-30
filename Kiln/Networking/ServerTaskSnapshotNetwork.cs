using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Server;
using EmberTasks.Kiln.Storage;
using Kiln;
using System.Text.Json;

namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Retrieves bounded, permission-checked snapshots of server-owned tasks for a connected Ember Tasks client.
/// </summary>
/// <remarks>
/// The server handles requests on its tick thread and derives the personal collection owner only from Kiln's
/// authenticated player record. The client may request a fresh snapshot after an independently validated server action.
/// </remarks>
internal sealed class ServerTaskSnapshotNetwork : IDisposable
{
    private const string ChannelName = "ember-tasks:task-snapshot";
    private const string ProtocolVersion = "1";

    private readonly WorldTaskService sharedTasks;
    private readonly PersonalServerTaskService personalTasks;
    private readonly SharedTaskRights rights;
    private readonly Action<string> logInfo;
    private NetChannel? channel;
    private readonly PendingServerReply pendingReply = new();
    private ServerTaskSnapshotAssembler assembler = new();
    private bool refreshQueued;
    private volatile ServerTaskSnapshotView view = ServerTaskSnapshotView.Unavailable;

    /// <summary>
    /// Initializes the server-task retrieval adapter for the active server task collections.
    /// </summary>
    public ServerTaskSnapshotNetwork(
        WorldTaskService sharedTasks,
        PersonalServerTaskService personalTasks,
        SharedTaskRights rights,
        Action<string> logInfo)
    {
        this.sharedTasks = sharedTasks ?? throw new ArgumentNullException(nameof(sharedTasks));
        this.personalTasks = personalTasks ?? throw new ArgumentNullException(nameof(personalTasks));
        this.rights = rights ?? throw new ArgumentNullException(nameof(rights));
        this.logInfo = logInfo ?? throw new ArgumentNullException(nameof(logInfo));
    }

    /// <summary>
    /// Gets the latest task snapshot from the connected compatible server.
    /// </summary>
    public ServerTaskSnapshotView View => view;

    /// <summary>
    /// Gets the connection state of the optional task-snapshot protocol.
    /// </summary>
    public ServerTaskSnapshotState State { get; private set; } = ServerTaskSnapshotState.NoCompatibleServer;

    /// <summary>
    /// Raised after a client accepts a fresh server snapshot.
    /// </summary>
    public event Action? SnapshotReceived;

    /// <summary>
    /// Registers the optional task-snapshot channel on supported Kiln runtimes.
    /// </summary>
    public void Register()
    {
        if (channel is not null || !Capabilities.Is("kiln.net") || !Network.Available)
        {
            return;
        }

        channel = Network.Channel(ChannelName, ProtocolVersion, required: false, maxMessageBytes: 65_536)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerTaskSnapshotRequest,
                HandleRequest,
                NetDirection.ToServer)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerTaskSnapshotReply,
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
        ClearView();
    }

    /// <summary>
    /// Requests the latest server-owned task pages when the optional channel currently reaches the connected server.
    /// </summary>
    /// <returns><see langword="true"/> when a request was sent; otherwise <see langword="false"/>.</returns>
    public bool RequestRefresh()
    {
        if (channel?.ReachesServer != true)
        {
            return false;
        }

        if (pendingReply.RequestId is not null)
        {
            refreshQueued = true;
            return false;
        }

        assembler = new ServerTaskSnapshotAssembler();
        return RequestNextPage();
    }

    /// <summary>
    /// Restarts a refresh whose reply did not arrive in time. Call this regularly from the client tick.
    /// </summary>
    public void RetryOverdueRequest()
    {
        if (!pendingReply.IsOverdue(Environment.TickCount64))
        {
            return;
        }

        pendingReply.Clear();
        refreshQueued = false;
        RequestRefresh();
    }

    private bool RequestNextPage()
    {
        var requestId = pendingReply.Start(Environment.TickCount64);
        var request = new ServerTaskSnapshotRequest(
            ProtocolVersion,
            requestId,
            assembler.PersonalOffset,
            assembler.SharedOffset);

        if (channel?.SendToServer(request) != true)
        {
            pendingReply.Clear();
            State = view.IsAvailable
                ? ServerTaskSnapshotState.Available
                : ServerTaskSnapshotState.NoCompatibleServer;
            return false;
        }

        State = ServerTaskSnapshotState.AwaitingReply;
        return true;
    }

    private void OnChannelReady(NetPeer peer)
    {
        if (!peer.IsServer)
        {
            return;
        }

        RequestRefresh();
    }

    private void OnDisconnected(NetPeer peer)
    {
        ClearView();
    }

    private void HandleRequest(ServerTaskSnapshotRequest request, NetContext context)
    {
        if (request.ProtocolVersion != ProtocolVersion
            || request.RequestId == Guid.Empty
            || request.PersonalOffset is < 0 or > ServerTaskSnapshotPage.MaximumOffset
            || request.SharedOffset is < 0 or > ServerTaskSnapshotPage.MaximumOffset
            || context.Player == EntityId.None)
        {
            return;
        }

        var personalPage = GetPersonalPage(context.Player, request.PersonalOffset);
        var sharedPage = GetSharedPage(context.Player, request.SharedOffset);
        context.Reply(new ServerTaskSnapshotReply(ProtocolVersion, request.RequestId, personalPage, sharedPage));
    }

    private void HandleReply(ServerTaskSnapshotReply reply, NetContext context)
    {
        if (!context.Sender.IsServer
            || reply.ProtocolVersion != ProtocolVersion
            || pendingReply.RequestId is not Guid requestId
            || reply.RequestId != requestId)
        {
            return;
        }

        pendingReply.Clear();
        assembler.Add(reply.Personal, reply.Shared);

        // The previous view stays visible until every page has arrived, so the list never shows a partial refresh.
        if (!assembler.IsComplete)
        {
            RequestNextPage();
            return;
        }

        var personal = assembler.Personal;
        var shared = assembler.Shared;
        view = new ServerTaskSnapshotView(true, personal, shared, DateTimeOffset.UtcNow);
        State = ServerTaskSnapshotState.Available;
        logInfo($"Ember Tasks received a server task snapshot: personal={personal.Tasks.Length}, shared={shared.Tasks.Length}.");
        SnapshotReceived?.Invoke();

        if (refreshQueued)
        {
            refreshQueued = false;
            RequestRefresh();
        }
    }

    private ServerTaskSnapshotPage GetPersonalPage(EntityId playerEntity, int offset)
    {
        if (!Permissions.Has(playerEntity, ServerTaskPermissions.Personal) || !Players.Available)
        {
            return ServerTaskSnapshotPage.Unavailable;
        }

        var player = Players.Find(playerEntity);

        if (player?.SteamId is not ulong steamId || steamId == 0)
        {
            return ServerTaskSnapshotPage.Unavailable;
        }

        var owner = ServerTaskOwner.FromSteamId(steamId);
        var loadResult = personalTasks.Open(owner);

        return loadResult.CanRestore
            ? ServerTaskSnapshotPage.Create(personalTasks.Query(owner, new TaskQuery()), offset)
            : ServerTaskSnapshotPage.Unavailable;
    }

    private ServerTaskSnapshotPage GetSharedPage(EntityId playerEntity, int offset)
    {
        if (!Permissions.Has(playerEntity, ServerTaskPermissions.SharedView) || !sharedTasks.View.IsAvailable)
        {
            return ServerTaskSnapshotPage.Unavailable;
        }

        return ServerTaskSnapshotPage.Create(
            sharedTasks.Query(new TaskQuery()),
            offset,
            task => rights.MayChange(playerEntity, task.Id.Value));
    }

    private void ClearView()
    {
        pendingReply.Clear();
        refreshQueued = false;
        view = ServerTaskSnapshotView.Unavailable;
        State = ServerTaskSnapshotState.NoCompatibleServer;
    }
}

/// <summary>
/// Describes whether the currently connected server answered the task-snapshot request.
/// </summary>
internal enum ServerTaskSnapshotState
{
    /// <summary>The connected server does not expose the current task-snapshot protocol.</summary>
    NoCompatibleServer,

    /// <summary>A matching task-snapshot channel is ready and the client is waiting for a snapshot reply.</summary>
    AwaitingReply,

    /// <summary>The server supplied the latest accepted task snapshot.</summary>
    Available
}

/// <summary>
/// Requests one page from each server-owned task scope.
/// </summary>
internal sealed record ServerTaskSnapshotRequest(
    string ProtocolVersion,
    Guid RequestId,
    int PersonalOffset,
    int SharedOffset);

/// <summary>
/// Returns server task pages selected only from the authenticated sender's permissions and identity.
/// </summary>
internal sealed record ServerTaskSnapshotReply(
    string ProtocolVersion,
    Guid RequestId,
    ServerTaskSnapshotPage Personal,
    ServerTaskSnapshotPage Shared);

/// <summary>
/// Represents one bounded page of task data in the server task protocol.
/// </summary>
internal sealed record ServerTaskSnapshotPage(bool IsAvailable, bool HasMore, ServerTaskSnapshotTask[] Tasks)
{
    /// <summary>
    /// Gets the largest client-provided offset accepted by the protocol.
    /// </summary>
    public const int MaximumOffset = 10_000;

    private const int MaximumTasks = 100;
    private const int MaximumJsonBytes = 24 * 1024;

    /// <summary>
    /// Gets the state used when a scope is unavailable to the requesting player.
    /// </summary>
    public static ServerTaskSnapshotPage Unavailable { get; } = new(false, false, []);

    /// <summary>
    /// Builds one bounded page without sending unbounded task descriptions in a single network reply.
    /// </summary>
    /// <param name="tasks">All tasks of the scope.</param>
    /// <param name="offset">The first task of the page.</param>
    /// <param name="mayChange">Reports for shared tasks whether the receiving player may change them.</param>
    public static ServerTaskSnapshotPage Create(IReadOnlyList<EmberTask> tasks, int offset, Func<EmberTask, bool>? mayChange = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        if (offset < 0 || offset > MaximumOffset || offset >= tasks.Count)
        {
            return new ServerTaskSnapshotPage(true, false, []);
        }

        var page = new List<ServerTaskSnapshotTask>();
        var usedBytes = 0;
        var index = offset;

        while (index < tasks.Count && page.Count < MaximumTasks)
        {
            var snapshotTask = ServerTaskSnapshotTask.From(tasks[index]) with { CanChange = mayChange?.Invoke(tasks[index]) };
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(
                snapshotTask,
                EmberTasksNetworkJsonContext.Default.ServerTaskSnapshotTask).Length;

            if (page.Count > 0 && usedBytes + jsonBytes > MaximumJsonBytes)
            {
                break;
            }

            page.Add(snapshotTask);
            usedBytes += jsonBytes;
            index++;
        }

        return new ServerTaskSnapshotPage(true, index < tasks.Count, [.. page]);
    }
}

/// <summary>
/// Contains a task's server-owned fields in a form that is safe to serialize to a permitted client.
/// </summary>
/// <remarks>
/// <c>CanChange</c> is an optional addition within protocol version 1. It tells whether the receiving player may rename,
/// reprioritize, and delete a shared task. Servers before 0.8.25 leave it out, so only the management permission counts there.
/// </remarks>
internal sealed record ServerTaskSnapshotTask(
    Guid Id,
    string Title,
    string? Description,
    string CategoryId,
    TaskPriority Priority,
    EmberTaskStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ModifiedAt,
    bool? CanChange = null)
{
    /// <summary>
    /// Copies the immutable task fields required by future remote task views.
    /// </summary>
    public static ServerTaskSnapshotTask From(EmberTask task)
    {
        ArgumentNullException.ThrowIfNull(task);

        return new ServerTaskSnapshotTask(
            task.Id.Value,
            task.Title,
            task.Description,
            task.Category.Value,
            task.Priority,
            task.Status,
            task.CreatedAt,
            task.ModifiedAt);
    }
}

/// <summary>
/// Contains the client-side read-only result of the latest server task snapshot.
/// </summary>
internal sealed record ServerTaskSnapshotView(
    bool IsAvailable,
    ServerTaskSnapshotPage Personal,
    ServerTaskSnapshotPage Shared,
    DateTimeOffset ReceivedAt)
{
    /// <summary>
    /// Gets the state used before a compatible task-snapshot channel replies or after disconnecting.
    /// </summary>
    public static ServerTaskSnapshotView Unavailable { get; } = new(
        false,
        ServerTaskSnapshotPage.Unavailable,
        ServerTaskSnapshotPage.Unavailable,
        DateTimeOffset.MinValue);
}
