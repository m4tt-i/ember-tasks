using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <content>
/// Shares the player's own tasks with everyone, in the same way as recipes: the own task stays in the player's list and
/// mirrors the shared one, which the others see. Title, priority, and check mark belong to the shared task.
/// </content>
internal sealed partial class LocalTasksWindow
{
    private const long ShareTimeoutMilliseconds = 10_000;

    private readonly SharedTaskLinks sharedTaskLinks;

    // Everything below belongs to the client's main thread.
    private readonly Dictionary<Guid, PendingTaskShare> pendingTaskShares = [];
    private readonly Dictionary<Guid, MirroredValues> sentMirrors = [];
    private (object? Own, object? Shared, object? Links) mirrorSource;

    /// <summary>Contains an own server task that was sent to be shared.</summary>
    /// <param name="Title">The title of the shared task.</param>
    /// <param name="KnownIds">The shared tasks that existed before.</param>
    /// <param name="ExpiresAt">When a task is no longer taken for the new one, because it could be from someone else.</param>
    private sealed record PendingTaskShare(string Title, IReadOnlySet<Guid> KnownIds, long ExpiresAt);

    /// <summary>Contains what an own task takes over from the shared one.</summary>
    internal readonly record struct MirroredValues(string Title, TaskPriority Priority, bool IsOpen);

    private bool ShowsSharedTasks => settings.EnabledSections.Contains(HudSection.World);

    /// <summary>Keeps the own tasks equal to their shared ones. Call it on every client tick; it does nothing until something changes.</summary>
    public void UpdateSharedTasks()
    {
        PinNewServerTasks();

        if (!ShowsSharedTasks)
        {
            return;
        }

        if (UsesServerTasks)
        {
            UpdateSharedServerTasks();
        }
        else
        {
            UpdateSharedWorldTasks();
        }
    }

    private EmberTask? FindShared(EmberTask task) => ShowsSharedTasks
        ? SharedTaskLinks.Find(sharedTaskLinks.Items, task.Id.Value, worldTasks.View.Tasks, shared => shared.Id.Value)
        : null;

    private ServerTaskSnapshotTask? FindShared(ServerTaskSnapshotTask task, ServerTaskSnapshotView view) => ShowsSharedTasks
        ? SharedTaskLinks.Find(sharedTaskLinks.Items, task.Id, view.Shared.Tasks, shared => shared.Id)
        : null;

    /// <summary>Returns the world tasks that are not already shown as own ones.</summary>
    private IReadOnlyList<EmberTask> GetOtherWorldTasks(IReadOnlyList<EmberTask> own, IReadOnlyList<EmberTask> world) =>
        settings.EnabledSections.Contains(HudSection.Personal)
            ? SharedTaskLinks.GetOthers(sharedTaskLinks.Items, own.Select(task => task.Id.Value), world, task => task.Id.Value)
            : world;

    /// <summary>Returns the shared server tasks that are not already shown as own ones.</summary>
    private IReadOnlyList<ServerTaskSnapshotTask> GetOtherSharedTasks(ServerTaskSnapshotView view) =>
        settings.EnabledSections.Contains(HudSection.Personal)
            ? SharedTaskLinks.GetOthers(sharedTaskLinks.Items, view.Personal.Tasks.Select(task => task.Id), view.Shared.Tasks, task => task.Id)
            : view.Shared.Tasks;

    /// <summary>Returns the own server tasks. Shared ones show the shared values at once, before the own task took them over.</summary>
    private IReadOnlyList<ServerTaskSnapshotTask> GetOwnServerTasks(ServerTaskSnapshotView view) =>
        [.. view.Personal.Tasks.Select(task => FindShared(task, view) is { } shared
            ? task with { Title = shared.Title, Priority = shared.Priority, Status = shared.Status }
            : task)];

    private bool CanShareServerTasks => serverTaskSnapshots.View.Shared.IsAvailable
        && ShowsSharedTasks
        && serverTaskActions.IsAvailable
        && serverCapabilities.ServerCapabilities is { ManageSharedTasks: true } or { ShareTasks: true };

    /// <summary>Returns whether the player may rename, reprioritize, and delete a shared server task.</summary>
    private bool CanChangeShared(ServerTaskSnapshotTask task) =>
        serverTaskActions.IsAvailable && (task.CanChange ?? CanManageServerScope(isShared: true));

    /// <summary>Returns the action of the people beside an own local task, or null without one.</summary>
    private Action? GetShareAction(EmberTask task, EmberTask? shared) =>
        shared is not null ? () => StopSharing(shared)
        : worldTasks.View.IsAvailable && ShowsSharedTasks ? () => Client.Post(() => Share(task))
        : null;

    /// <summary>Returns the action of the people beside an own server task, or null without one.</summary>
    private Action? GetShareAction(ServerTaskSnapshotTask task, ServerTaskSnapshotTask? shared) =>
        shared is not null ? CanChangeShared(shared) ? () => QueueServerDelete(shared, isShared: true) : null
        : CanShareServerTasks ? () => Client.Post(() => Share(task))
        : null;

    /// <summary>Creates what everyone gets to see. A description stays private, because this window does not show it to its owner.</summary>
    internal static TaskDraft CreateSharedDraft(string title, TaskCategoryId category, TaskPriority priority) =>
        new(title, null, TaskCategories.IsBuiltIn(category) ? category : TaskCategories.Other, priority);

    private void Share(EmberTask task)
    {
        if (!TryBeginSharing(task.Id.Value, task.Title, []))
        {
            return;
        }

        var draft = CreateSharedDraft(task.Title, task.Category, task.Priority);
        postToServer(() =>
        {
            EmberTask? created = null;
            var result = worldTasks.Apply(manager => created = manager.Create(draft, DateTimeOffset.UtcNow), CreateQuery());
            Client.Post(() =>
            {
                pendingTaskShares.Remove(task.Id.Value);
                actionError = RefusalText(result);

                if (result.Succeeded && created is not null)
                {
                    LinkShared(task.Id.Value, created.Id.Value);
                }
            });
        });
    }

    private void Share(ServerTaskSnapshotTask task)
    {
        if (!TryBeginSharing(task.Id, task.Title, serverTaskSnapshots.View.Shared.Tasks.Select(shared => shared.Id)))
        {
            return;
        }

        var draft = CreateSharedDraft(task.Title, TaskCategoryId.From(task.CategoryId), task.Priority);
        QueueServerAction(ServerTaskAction.Create, isShared: true, Guid.Empty, draft.Title, null, draft.Category.Value, draft.Priority);
    }

    /// <summary>Remembers that a task is being shared. A second click before the answer must not share it twice.</summary>
    private bool TryBeginSharing(Guid ownId, string title, IEnumerable<Guid> knownIds)
    {
        var tickCount = Environment.TickCount64;

        if (pendingTaskShares.TryGetValue(ownId, out var pending) && tickCount <= pending.ExpiresAt)
        {
            return false;
        }

        pendingTaskShares[ownId] = new PendingTaskShare(title, knownIds.ToHashSet(), tickCount + ShareTimeoutMilliseconds);
        return true;
    }

    private void StopSharing(EmberTask shared) => Client.Post(() =>
    {
        // The own task keeps what was changed last.
        UpdateSharedWorldTasks();
        QueueLocalDelete(shared.Id, isWorld: true);
    });

    /// <summary>If this cannot be saved, the player sees both tasks, and nothing is lost.</summary>
    private void LinkShared(Guid ownId, Guid sharedId)
    {
        try
        {
            sharedTaskLinks.Link(ownId, sharedId);
        }
        catch (TaskRefusedException exception)
        {
            actionError = RefusalText(TaskOperationResult.FromException(exception));
        }
    }

    private void UpdateSharedWorldTasks()
    {
        var world = worldTasks.View;

        if (!world.IsAvailable || !HasMirrorSourceChanged(displayedTasks, world))
        {
            return;
        }

        foreach (var own in displayedTasks)
        {
            if (FindShared(own) is { } shared
                && GetValues(shared.Title, shared.Priority, shared.Status) is var values
                && values != GetValues(own.Title, own.Priority, own.Status)
                && !TryMirror(own, values))
            {
                return;
            }
        }
    }

    private bool TryMirror(EmberTask own, MirroredValues values)
    {
        var previousTasks = taskManager.Snapshot();

        try
        {
            ApplyMirroredValues(taskManager, own.Id, values, DateTimeOffset.UtcNow);
            RefreshDisplayedTasks(CreateQuery());
            return true;
        }
        catch (Exception exception)
        {
            taskManager.ReplaceAll(previousTasks);
            actionError = RefusalText(TaskOperationResult.FromException(exception));
            return false;
        }
    }

    /// <summary>Changes an own task to the values of the shared one and keeps its description and category.</summary>
    internal static void ApplyMirroredValues(TaskManager manager, EmberTaskId id, MirroredValues values, DateTimeOffset modifiedAt)
    {
        var task = manager.Get(id);
        manager.Edit(id, new TaskDraft(values.Title, task.Description, task.Category, values.Priority), modifiedAt);

        if (IsOpen(task.Status) != values.IsOpen)
        {
            _ = values.IsOpen ? manager.Reopen(id, modifiedAt) : manager.Complete(id, modifiedAt);
        }
    }

    private void UpdateSharedServerTasks()
    {
        var view = serverTaskSnapshots.View;

        if (!view.IsAvailable || !view.Shared.IsAvailable)
        {
            pendingTaskShares.Clear();
            sentMirrors.Clear();
            return;
        }

        if (!serverTaskActions.IsAvailable || !HasMirrorSourceChanged(view, view))
        {
            return;
        }

        FinishSharing(view);

        foreach (var own in view.Personal.Tasks)
        {
            if (FindShared(own, view) is not { } shared)
            {
                continue;
            }

            var values = GetValues(shared.Title, shared.Priority, shared.Status);
            var ownValues = GetValues(own.Title, own.Priority, own.Status);

            if (values == ownValues)
            {
                sentMirrors.Remove(own.Id);
                continue;
            }

            // The next snapshot may still be older than the change, which must not be sent twice.
            if (sentMirrors.TryGetValue(own.Id, out var sent) && sent == values)
            {
                continue;
            }

            sentMirrors[own.Id] = values;

            if ((values.Title, values.Priority) != (ownValues.Title, ownValues.Priority))
            {
                QueueServerAction(ServerTaskAction.Edit, isShared: false, own.Id, values.Title, own.Description, own.CategoryId, values.Priority);
            }

            if (values.IsOpen != ownValues.IsOpen)
            {
                QueueServerStatusChange(own, isShared: false, isCompleted: !values.IsOpen);
            }
        }
    }

    /// <summary>Connects own tasks with the shared ones that the server created for them.</summary>
    private void FinishSharing(ServerTaskSnapshotView view)
    {
        var tickCount = Environment.TickCount64;

        foreach (var (ownId, pending) in pendingTaskShares.ToArray())
        {
            if (tickCount > pending.ExpiresAt)
            {
                pendingTaskShares.Remove(ownId);
            }
            else if (FindNewShared(view.Shared.Tasks, pending.Title, pending.KnownIds, sharedTaskLinks.Items.Values) is { } created)
            {
                pendingTaskShares.Remove(ownId);
                LinkShared(ownId, created.Id);
            }
        }
    }

    /// <summary>Returns the new shared task with a title that this player may change, or null while there is none.</summary>
    internal static ServerTaskSnapshotTask? FindNewShared(
        IEnumerable<ServerTaskSnapshotTask> sharedTasks,
        string title,
        IReadOnlySet<Guid> knownIds,
        IEnumerable<Guid> linkedIds) =>
        sharedTasks.FirstOrDefault(task =>
            task.Title == title && task.CanChange != false && IsOpen(task.Status) && !knownIds.Contains(task.Id) && !linkedIds.Contains(task.Id));

    private bool HasMirrorSourceChanged(object own, object shared)
    {
        var links = sharedTaskLinks.Items;

        if (ReferenceEquals(mirrorSource.Own, own) && ReferenceEquals(mirrorSource.Shared, shared) && ReferenceEquals(mirrorSource.Links, links))
        {
            return false;
        }

        mirrorSource = (own, shared, links);
        return true;
    }

    private static MirroredValues GetValues(string title, TaskPriority priority, EmberTaskStatus status) => new(title, priority, IsOpen(status));

    /// <summary>Returns the width of the controls at the end of an own task's row, with or without the people.</summary>
    private float GetOwnTaskControlsWidth(bool hasPeople) => TaskControlsWidth + (hasPeople ? ShareControlWidth : 0);

    /// <summary>Draws the people beside an own task.</summary>
    private void DrawTaskShareControl(UiDraw ui, UiCursor titleStart, Guid id, Action? share, bool isShared, bool isRowHovered)
    {
        PlaceRowControl(ui, titleStart, GetOwnTaskControlsWidth(hasPeople: true));
        DrawPeople(ui, id, share, isShared, isShared ? "list.unshareHint" : "list.shareHint", isRowHovered);
    }
}
