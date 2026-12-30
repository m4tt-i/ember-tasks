using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Server;
using EmberTasks.Kiln.Storage;
using Kiln;

namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Applies permission-checked client requests to server-owned task collections and signals clients to refresh snapshots.
/// </summary>
/// <remarks>
/// The client sends only an intended operation and editable values. The server derives the personal owner and all
/// permissions from the authenticated sender for every request. A successful mutation broadcasts no task data; each
/// eligible client requests its own permission-filtered snapshot through the separate snapshot channel.
/// </remarks>
internal sealed class ServerTaskActionNetwork : IDisposable
{
    private const string ChannelName = "ember-tasks:task-actions";
    private const string ProtocolVersion = "1";

    private readonly WorldTaskService sharedTasks;
    private readonly PersonalServerTaskService personalTasks;
    private readonly SharedTaskRights rights;
    private readonly ServerTaskSnapshotNetwork snapshots;
    private readonly PlayerTexts texts;
    private readonly Action<string> logInfo;
    private NetChannel? channel;
    private volatile string? lastError;

    /// <summary>
    /// Initializes the server-action adapter over the existing server task services and client snapshot adapter.
    /// </summary>
    public ServerTaskActionNetwork(
        WorldTaskService sharedTasks,
        PersonalServerTaskService personalTasks,
        SharedTaskRights rights,
        ServerTaskSnapshotNetwork snapshots,
        PlayerTexts texts,
        Action<string> logInfo)
    {
        this.sharedTasks = sharedTasks ?? throw new ArgumentNullException(nameof(sharedTasks));
        this.personalTasks = personalTasks ?? throw new ArgumentNullException(nameof(personalTasks));
        this.rights = rights ?? throw new ArgumentNullException(nameof(rights));
        this.snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
        this.texts = texts ?? throw new ArgumentNullException(nameof(texts));
        this.logInfo = logInfo ?? throw new ArgumentNullException(nameof(logInfo));
    }

    /// <summary>
    /// Gets whether this client can currently send requests through the matching optional server-action channel.
    /// </summary>
    public bool IsAvailable => channel?.ReachesServer == true;

    /// <summary>
    /// Gets the latest server refusal for an action submitted by this client, if any.
    /// </summary>
    public string? LastError => lastError;

    /// <summary>
    /// Registers the optional server-action channel and subscribes to persisted server task changes.
    /// </summary>
    public void Register()
    {
        if (channel is not null || !Capabilities.Is("kiln.net") || !Network.Available)
        {
            return;
        }

        channel = Network.Channel(ChannelName, ProtocolVersion, required: false, maxMessageBytes: 32_768)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerTaskActionRequest,
                HandleRequest,
                NetDirection.ToServer)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerTaskActionReply,
                HandleReply,
                NetDirection.ToClient)
            .RegisterJson(
                EmberTasksNetworkJsonContext.Default.ServerTaskChangedNotice,
                HandleChangedNotice,
                NetDirection.ToClient);
        personalTasks.TasksChanged += OnPersonalTasksChanged;
        sharedTasks.TasksChanged += OnSharedTasksChanged;
        Network.Disconnected += OnDisconnected;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        personalTasks.TasksChanged -= OnPersonalTasksChanged;
        sharedTasks.TasksChanged -= OnSharedTasksChanged;
        Network.Disconnected -= OnDisconnected;

        if (channel is not null)
        {
            channel.Dispose();
            channel = null;
        }

        lastError = null;
    }

    /// <summary>
    /// Sends a client request when the matching server-action channel is available.
    /// </summary>
    public bool TrySend(ServerTaskActionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (channel?.ReachesServer != true || request.ProtocolVersion != ProtocolVersion || request.RequestId == Guid.Empty)
        {
            return false;
        }

        lastError = null;
        return channel.SendToServer(request);
    }

    /// <summary>
    /// Forgets the last refusal after the player has moved on to another task.
    /// </summary>
    public void ClearLastError() => lastError = null;

    private void HandleRequest(ServerTaskActionRequest request, NetContext context)
    {
        if (request.ProtocolVersion != ProtocolVersion || request.RequestId == Guid.Empty || context.Player == EntityId.None)
        {
            return;
        }

        var result = TryApply(context.Player, request, out var refusalKey);
        var refusal = refusalKey is null ? null : texts.For(context.Player)(refusalKey);

        if (result)
        {
            logInfo("Ember Tasks applied a server task action.");
        }

        context.Reply(new ServerTaskActionReply(ProtocolVersion, request.RequestId, result, refusal));
    }

    private void HandleReply(ServerTaskActionReply reply, NetContext context)
    {
        if (!context.Sender.IsServer || reply.ProtocolVersion != ProtocolVersion)
        {
            return;
        }

        lastError = reply.Succeeded ? null : reply.Message ?? texts.In(Game.Language)("error.actionfailed");
    }

    private void HandleChangedNotice(ServerTaskChangedNotice notice, NetContext context)
    {
        if (!context.Sender.IsServer || notice.ProtocolVersion != ProtocolVersion)
        {
            return;
        }

        snapshots.RequestRefresh();
    }

    private void OnDisconnected(NetPeer peer)
    {
        lastError = null;
    }

    /// <summary>Applies a request and names the text key of the reason when it is refused.</summary>
    internal bool TryApply(EntityId player, ServerTaskActionRequest request, out string? refusalKey)
    {
        if (!Enum.IsDefined(request.Scope) || !Enum.IsDefined(request.Action))
        {
            refusalKey = "refusal.unsupported";
            return false;
        }

        if (request.Scope == ServerTaskScope.Personal)
        {
            if (!TryGetPersonalOwner(player, out var owner, out refusalKey))
            {
                return false;
            }

            return TryApplyToCollection(
                request,
                operation => personalTasks.Apply(owner, operation),
                out refusalKey);
        }

        if (!Permissions.Has(player, ServerTaskPermissions.SharedView) || !sharedTasks.View.IsAvailable)
        {
            refusalKey = "refusal.noSharedAccess";
            return false;
        }

        var canChangeStatus = request.Action is ServerTaskAction.Complete or ServerTaskAction.Reopen;

        if (canChangeStatus && !Permissions.Has(player, ServerTaskPermissions.SharedComplete))
        {
            refusalKey = "refusal.noSharedComplete";
            return false;
        }

        if (!canChangeStatus && !(request.Action == ServerTaskAction.Create ? rights.MayShare(player) : rights.MayChange(player, request.TaskId)))
        {
            refusalKey = "refusal.noSharedManage";
            return false;
        }

        if (request.Action == ServerTaskAction.Create)
        {
            var result = sharedTasks.Apply(
                (manager, categories) => rights.Create(player, manager, CreateDraft(categories, request)),
                new TaskQuery());
            refusalKey = result.TextKey;
            return result.Succeeded;
        }

        return TryApplyToCollection(
            request,
            operation => sharedTasks.Apply(operation, new TaskQuery()),
            out refusalKey);
    }

    private bool TryGetPersonalOwner(EntityId player, out ServerTaskOwner owner, out string? refusalKey)
    {
        owner = default;

        if (!Permissions.Has(player, ServerTaskPermissions.Personal) || !Players.Available)
        {
            refusalKey = "refusal.noPersonal";
            return false;
        }

        var connectedPlayer = Players.Find(player);

        if (connectedPlayer?.SteamId is not ulong steamId || steamId == 0)
        {
            refusalKey = "refusal.notAuthenticated";
            return false;
        }

        owner = ServerTaskOwner.FromSteamId(steamId);

        if (!personalTasks.Open(owner).CanRestore)
        {
            refusalKey = "refusal.personalUnavailable";
            return false;
        }

        refusalKey = null;
        return true;
    }

    private static bool TryApplyToCollection(
        ServerTaskActionRequest request,
        Func<Action<TaskManager, TaskCategoryCatalog>, TaskOperationResult> apply,
        out string? refusalKey)
    {
        var result = apply((manager, categories) => ApplyOperation(manager, categories, request));
        refusalKey = result.TextKey;
        return result.Succeeded;
    }

    internal static void ApplyOperation(TaskManager manager, TaskCategoryCatalog categories, ServerTaskActionRequest request)
    {
        switch (request.Action)
        {
            case ServerTaskAction.Create:
                manager.Create(CreateDraft(categories, request), DateTimeOffset.UtcNow);
                return;
            case ServerTaskAction.Edit:
                ApplyEdit(manager, categories, request);
                return;
            case ServerTaskAction.Complete:
                manager.Complete(ToTaskId(request.TaskId), DateTimeOffset.UtcNow);
                return;
            case ServerTaskAction.Reopen:
                manager.Reopen(ToTaskId(request.TaskId), DateTimeOffset.UtcNow);
                return;
            case ServerTaskAction.Delete:
                manager.Delete(ToTaskId(request.TaskId));
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(request.Action));
        }
    }

    private static void ApplyEdit(TaskManager manager, TaskCategoryCatalog categories, ServerTaskActionRequest request)
    {
        var id = ToTaskId(request.TaskId);

        switch (request.EditedField)
        {
            case ServerTaskEditedField.All:
                manager.Edit(id, CreateDraft(categories, request), DateTimeOffset.UtcNow);
                return;
            case ServerTaskEditedField.Title:
                manager.Rename(id, request.Title ?? string.Empty, DateTimeOffset.UtcNow);
                return;
            case ServerTaskEditedField.Priority:
                manager.ChangePriority(id, request.Priority, DateTimeOffset.UtcNow);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(request), "The edited field is not supported.");
        }
    }

    private static TaskDraft CreateDraft(TaskCategoryCatalog categories, ServerTaskActionRequest request)
    {
        var category = TaskCategoryId.From(request.CategoryId);

        if (!categories.Contains(category))
        {
            throw new ArgumentException("The task category is not available.", nameof(request));
        }

        return new TaskDraft(request.Title ?? string.Empty, request.Description, category, request.Priority);
    }

    private static EmberTaskId ToTaskId(Guid value)
    {
        return EmberTaskId.From(value);
    }

    private void OnPersonalTasksChanged(ServerTaskOwner owner)
    {
        if (channel is null || !Players.Available)
        {
            return;
        }

        foreach (var peer in Network.Peers)
        {
            if (peer.Player == EntityId.None || Players.Find(peer.Player)?.SteamId is not ulong steamId || steamId == 0)
            {
                continue;
            }

            if (ServerTaskOwner.FromSteamId(steamId) == owner && Permissions.Has(peer.Player, ServerTaskPermissions.Personal))
            {
                channel.SendTo(peer, new ServerTaskChangedNotice(ProtocolVersion));
            }
        }
    }

    private void OnSharedTasksChanged()
    {
        if (channel is null)
        {
            return;
        }

        foreach (var peer in Network.Peers)
        {
            if (peer.Player != EntityId.None && Permissions.Has(peer.Player, ServerTaskPermissions.SharedView))
            {
                channel.SendTo(peer, new ServerTaskChangedNotice(ProtocolVersion));
            }
        }
    }
}

/// <summary>
/// Identifies the server-owned task collection targeted by a client action.
/// </summary>
internal enum ServerTaskScope
{
    /// <summary>The authenticated sender's personal server collection.</summary>
    Personal,

    /// <summary>The shared server collection.</summary>
    Shared
}

/// <summary>
/// Identifies one permitted server task operation.
/// </summary>
internal enum ServerTaskAction
{
    /// <summary>Creates a task from the submitted editable fields.</summary>
    Create,

    /// <summary>Updates a task's editable fields.</summary>
    Edit,

    /// <summary>Marks a task completed.</summary>
    Complete,

    /// <summary>Returns a completed task to the open state.</summary>
    Reopen,

    /// <summary>Deletes a task.</summary>
    Delete
}

/// <summary>
/// Identifies which value the player changed in an edit.
/// </summary>
internal enum ServerTaskEditedField
{
    /// <summary>All submitted values apply. Clients before 0.6.1 do not name a field and always mean this.</summary>
    All,

    /// <summary>Only the title applies.</summary>
    Title,

    /// <summary>Only the priority applies.</summary>
    Priority
}

/// <summary>
/// Contains an untrusted client request to change one server-owned task collection.
/// </summary>
/// <remarks>
/// <c>EditedField</c> is an optional addition within protocol version 1. Older servers ignore it and apply all values, so
/// a client must still send the complete task.
/// </remarks>
internal sealed record ServerTaskActionRequest(
    string ProtocolVersion,
    Guid RequestId,
    ServerTaskScope Scope,
    ServerTaskAction Action,
    Guid TaskId,
    string? Title,
    string? Description,
    string? CategoryId,
    TaskPriority Priority,
    ServerTaskEditedField EditedField = ServerTaskEditedField.All);

/// <summary>
/// Reports whether the server accepted a client task action.
/// </summary>
internal sealed record ServerTaskActionReply(
    string ProtocolVersion,
    Guid RequestId,
    bool Succeeded,
    string? Message);

/// <summary>
/// Signals that an eligible client should request a fresh permission-filtered task snapshot.
/// </summary>
internal sealed record ServerTaskChangedNotice(string ProtocolVersion);
