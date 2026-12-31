using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <content>Starts tasks with the Enter key, pins new ones if the player wants that, and removes completed ones together.</content>
internal sealed partial class LocalTasksWindow
{
    private readonly RemovalConfirmation removalConfirmation = new();

    // Own server tasks that were sent and should be pinned. Belongs to the client's main thread.
    private readonly List<PendingTaskShare> pendingPins = [];
    private bool isSelectingWithKeyboard;

    private bool CanCreateTask => settings.EnabledSections.Contains(HudSection.Personal)
        && loadResult.CanRestore
        && (!UsesServerTasks
            || (serverTaskSnapshots.View.Personal.IsAvailable && CanManageServerScope(isShared: false) && serverTaskActions.IsAvailable));

    /// <summary>Starts a new personal task with Enter while nothing else needs that key.</summary>
    /// <remarks>
    /// It runs before the window's contents. An Enter that saves a title still finds the title being entered here, so it
    /// cannot start the next task too.
    /// </remarks>
    private void HandleNewTaskKey(UiDraw ui)
    {
        // In a text field, the arrow keys only move within the text.
        if (inlineTaskCreationActive || IsEditingTaskTitle)
        {
            return;
        }

        UpdateKeyboardSelection(ui);

        if (!settings.StartsTaskWithEnter || isSelectingWithKeyboard || !CanCreateTask)
        {
            return;
        }

        // Claiming the key keeps Kiln from also activating the control that was clicked last.
        if (!ui.KeyPressed(UiKey.Enter, claim: true))
        {
            return;
        }

        if (UsesServerTasks)
        {
            BeginInlineServerTaskCreation();
        }
        else
        {
            BeginInlineLocalTaskCreation();
        }
    }

    /// <summary>
    /// Notices whether the player moves through the window with the keyboard. Enter then activates the selected entry.
    /// </summary>
    private void UpdateKeyboardSelection(UiDraw ui)
    {
        if (ui.KeyPressed(UiKey.Tab) || ui.KeyPressed(UiKey.Up) || ui.KeyPressed(UiKey.Down)
            || ui.KeyPressed(UiKey.Left) || ui.KeyPressed(UiKey.Right))
        {
            isSelectingWithKeyboard = true;
        }
        else if (ui.ButtonHeld(UiMouseButton.Left))
        {
            isSelectingWithKeyboard = false;
        }
    }

    private void CreateLocalTask(TaskDraft draft)
    {
        var query = CreateQuery();
        Client.Post(() =>
        {
            EmberTask? created = null;
            RunLocalTaskAction(() => created = taskManager.Create(draft, DateTimeOffset.UtcNow), query);

            // After a failure, the task is gone again and the reason must stay visible.
            if (settings.PinsNewTasks && created is not null && actionError is null)
            {
                TogglePin(created.Id.Value);
            }
        });
    }

    /// <summary>Remembers a task that is sent to the server, which assigns its identifier only there.</summary>
    private void ExpectNewServerTaskToPin(string title)
    {
        if (!settings.PinsNewTasks)
        {
            return;
        }

        var knownIds = serverTaskSnapshots.View.Personal.Tasks.Select(task => task.Id).ToHashSet();
        var expiresAt = Environment.TickCount64 + ShareTimeoutMilliseconds;
        Client.Post(() => pendingPins.Add(new PendingTaskShare(title.Trim(), knownIds, expiresAt)));
    }

    /// <summary>Pins the own server tasks that have arrived since they were created.</summary>
    private void PinNewServerTasks()
    {
        if (pendingPins.Count == 0)
        {
            return;
        }

        var tasks = serverTaskSnapshots.View.Personal.Tasks;
        var tickCount = Environment.TickCount64;

        foreach (var pending in pendingPins.ToArray())
        {
            if (FindNewTaskToPin(tasks, pending.Title, pending.KnownIds, pins.IsPinned) is { } created)
            {
                pendingPins.Remove(pending);
                TogglePin(created.Id);
            }
            else if (tickCount > pending.ExpiresAt)
            {
                pendingPins.Remove(pending);
            }
        }
    }

    /// <summary>Returns the own task with a title that did not exist before, or null while there is none.</summary>
    internal static ServerTaskSnapshotTask? FindNewTaskToPin(
        IEnumerable<ServerTaskSnapshotTask> tasks,
        string title,
        IReadOnlySet<Guid> knownIds,
        Func<Guid, bool> isPinned) =>
        tasks.FirstOrDefault(task => task.Title == title && !knownIds.Contains(task.Id) && !isPinned(task.Id));

    /// <summary>Draws the control below the own tasks that removes the completed ones after a second click.</summary>
    private void DrawRemoveCompleted(UiDraw ui, int completedCount, Action remove)
    {
        if (completedCount == 0 || !settings.OffersRemoveCompleted)
        {
            return;
        }

        using (ui.FontSize(NoteTextSize * window.ContentScale))
        {
            var start = ui.Cursor;
            var isAsking = removalConfirmation.IsAsking(completedCount, Environment.TickCount64);
            var label = $"{Text(isAsking ? "list.removeCompletedConfirm" : "list.removeCompleted")} ({completedCount})";
            var labelSize = ui.MeasureText(label);
            var padding = 4 * ui.Scale;
            var height = labelSize.Height + (2 * padding);

            // The identifier stays the same while the label changes, so that a controller keeps its selection.
            if (ParchmentStyle.InkButton(ui, "##remove-completed", labelSize.Width + (2 * padding), height)
                && removalConfirmation.Click(completedCount, Environment.TickCount64))
            {
                remove();
            }

            ParchmentStyle.Tooltip(ui, Text("list.removeCompletedHint"));
            ui.SetCursor(start.X + padding, start.Y + padding);
            ui.Text(isAsking ? ParchmentStyle.ErrorInk : ParchmentStyle.FadedInk, label);
            ui.SetCursor(start.X, start.Y + height);
        }
    }

    /// <summary>Removes the completed ones of the given own tasks, and those that everyone sees of them.</summary>
    private void RemoveCompletedLocalTasks(IReadOnlyList<EmberTask> tasks)
    {
        var completed = tasks.Where(task => task.Status == EmberTaskStatus.Completed).ToList();
        var ids = completed.Select(task => task.Id).ToList();
        var sharedIds = completed.Select(FindShared).OfType<EmberTask>().Select(task => task.Id).ToList();
        QueueTaskAction(isWorld: false, manager => DeleteExisting(manager, ids), CreateQuery());

        if (sharedIds.Count > 0)
        {
            QueueTaskAction(isWorld: true, manager => DeleteExisting(manager, sharedIds), CreateQuery());
        }
    }

    /// <summary>Removes the completed ones of the given own server tasks, and those that everyone sees of them if the player may.</summary>
    private void RemoveCompletedServerTasks(IReadOnlyList<ServerTaskSnapshotTask> tasks)
    {
        var view = serverTaskSnapshots.View;

        foreach (var task in tasks.Where(task => task.Status == EmberTaskStatus.Completed))
        {
            QueueServerDelete(task, isShared: false);

            if (FindShared(task, view) is { } shared && CanChangeShared(shared))
            {
                QueueServerDelete(shared, isShared: true);
            }
        }
    }

    /// <summary>Deletes tasks and skips those that were deleted elsewhere in the meantime.</summary>
    internal static void DeleteExisting(TaskManager manager, IReadOnlyList<EmberTaskId> ids)
    {
        foreach (var id in manager.Snapshot().Select(task => task.Id).Where(ids.Contains).ToList())
        {
            manager.Delete(id);
        }
    }
}
