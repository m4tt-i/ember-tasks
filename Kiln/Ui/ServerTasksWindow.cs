using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Server;
using EmberTasks.Kiln.Storage;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Provides a Kiln ServerUi window for server-owned personal and shared tasks.
/// </summary>
/// <remarks>
/// Every page and submit runs on Kiln's server tick thread. Submitted values are untrusted: ownership, permissions,
/// world availability, and task operations are checked again for every action.
/// </remarks>
internal sealed class ServerTasksWindow : IDisposable
{
    private const string WindowId = "ember-tasks";
    private const int MaximumSelectableTasks = 64;

    private readonly WorldTaskService sharedTasks;
    private readonly PersonalServerTaskService personalTasks;
    private IDisposable? registration;

    /// <summary>
    /// Initializes the server window over the existing server-owned task services.
    /// </summary>
    public ServerTasksWindow(WorldTaskService sharedTasks, PersonalServerTaskService personalTasks)
    {
        this.sharedTasks = sharedTasks ?? throw new ArgumentNullException(nameof(sharedTasks));
        this.personalTasks = personalTasks ?? throw new ArgumentNullException(nameof(personalTasks));
    }

    /// <summary>
    /// Registers the window when the current Kiln server supports ServerUi.
    /// </summary>
    public void Register()
    {
        if (registration is not null || !Capabilities.Is("ui.server_windows") || !ServerUi.Available)
        {
            return;
        }

        registration = ServerUi.Register(new ServerWindow
        {
            Id = WindowId,
            Title = "Ember Tasks",
            Visible = CanView,
            Page = BuildPage,
            Submit = Submit,
            RefreshEvery = TimeSpan.FromSeconds(10)
        });
    }

    /// <inheritdoc />
    public void Dispose()
    {
        registration?.Dispose();
        registration = null;
    }

    private static bool CanView(ServerUiViewer viewer)
    {
        return viewer.SteamId != 0
            && (Permissions.Has(viewer.Player, ServerTaskPermissions.Personal)
                || Permissions.Has(viewer.Player, ServerTaskPermissions.SharedView));
    }

    private ServerPage BuildPage(ServerUiViewer viewer)
    {
        var rows = new List<ServerRow>();

        if (viewer.SteamId == 0)
        {
            rows.Add(TextRow("authentication", "An authenticated player is required to view server tasks.", ServerTextStyle.Error));
            return new ServerPage(rows);
        }

        if (Permissions.Has(viewer.Player, ServerTaskPermissions.Personal))
        {
            AddPersonalRows(rows, ServerTaskOwner.FromSteamId(viewer.SteamId));
        }

        if (Permissions.Has(viewer.Player, ServerTaskPermissions.SharedView))
        {
            AddSharedRows(
                rows,
                Permissions.Has(viewer.Player, ServerTaskPermissions.SharedComplete),
                Permissions.Has(viewer.Player, ServerTaskPermissions.SharedManage));
        }

        return new ServerPage(rows);
    }

    private void AddPersonalRows(ICollection<ServerRow> rows, ServerTaskOwner owner)
    {
        rows.Add(TextRow("personal-heading", "Personal Server Tasks", ServerTextStyle.Heading));

        if (!personalTasks.Open(owner).CanRestore)
        {
            rows.Add(TextRow("personal-unavailable", "Personal server tasks are currently unavailable.", ServerTextStyle.Warning));
            return;
        }

        AddCollectionRows(rows, "personal", "Personal task", personalTasks.Query(owner), canComplete: true, canManage: true);
    }

    private void AddSharedRows(ICollection<ServerRow> rows, bool canComplete, bool canManage)
    {
        rows.Add(TextRow("shared-heading", "Shared Server Tasks", ServerTextStyle.Heading));

        if (!sharedTasks.View.IsAvailable)
        {
            rows.Add(TextRow("shared-unavailable", "Shared server tasks are unavailable until the world has finished loading.", ServerTextStyle.Warning));
            return;
        }

        AddCollectionRows(rows, "shared", "Shared task", sharedTasks.Query(new TaskQuery()), canComplete, canManage);

        if (!canManage)
        {
            rows.Add(TextRow(
                "shared-permissions",
                canComplete
                    ? "You may complete shared tasks, but only server administrators may create or delete them."
                    : "You may view shared tasks, but you may not change them.",
                ServerTextStyle.Muted));
        }
    }

    private static void AddCollectionRows(
        ICollection<ServerRow> rows,
        string prefix,
        string singularTitle,
        IReadOnlyList<EmberTask> tasks,
        bool canComplete,
        bool canManage)
    {
        if (tasks.Count == 0)
        {
            rows.Add(TextRow($"{prefix}-empty", $"No {singularTitle.ToLowerInvariant()}s exist yet.", ServerTextStyle.Muted));
        }
        else
        {
            rows.Add(new ServerTableRow
            {
                Id = $"{prefix}-table",
                Columns = ["Status", "Title", "Category", "Priority"],
                Rows = tasks.Take(256)
                    .Select(task => (IReadOnlyList<string>)[task.Status.ToString(), task.Title, task.Category.Value, task.Priority.ToString()])
                    .ToArray()
            });
        }

        if (!canComplete && !canManage)
        {
            return;
        }

        if (canManage)
        {
            var titleFieldId = $"{prefix}-new-title";
            rows.Add(new ServerFieldRow
            {
                Id = titleFieldId,
                Kind = ServerFieldKind.Text,
                Label = $"New {singularTitle.ToLowerInvariant()} title",
                Hint = "Enter a task title",
                MaxBytes = TaskModelValidation.MaximumTitleLength * 4
            });
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-add",
                Label = $"Add {singularTitle.ToLowerInvariant()}",
                Sends = [titleFieldId]
            });
        }

        var choices = tasks.Take(MaximumSelectableTasks)
            .Select(task => new ServerChoice(task.Id.ToString(), task.Title))
            .ToArray();

        if (choices.Length == 0)
        {
            return;
        }

        var selectedTaskId = $"{prefix}-selected-task";
        rows.Add(new ServerChoiceRow
        {
            Id = selectedTaskId,
            Label = $"Select {singularTitle.ToLowerInvariant()}",
            Options = choices,
            Value = choices[0].Value
        });
        if (canComplete)
        {
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-complete",
                Label = "Complete selected task",
                Sends = [selectedTaskId]
            });
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-reopen",
                Label = "Reopen selected task",
                Sends = [selectedTaskId]
            });
        }

        if (canManage)
        {
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-delete",
                Label = "Delete selected task",
                Sends = [selectedTaskId],
                Danger = true,
                Confirm = "Delete this task permanently?"
            });
        }

        if (tasks.Count > MaximumSelectableTasks)
        {
            rows.Add(TextRow($"{prefix}-selection-limit", $"Only the first {MaximumSelectableTasks} tasks can be selected here. Use /todo for other tasks.", ServerTextStyle.Warning));
        }
    }

    private ValueTask<ServerUiReply> Submit(ServerUiSubmit submit)
    {
        if (!CanView(submit.Viewer))
        {
            return ValueTask.FromResult(ServerUiReply.Refuse("You may not use this server window."));
        }

        var reply = submit.Button switch
        {
            "personal-add" => AddPersonalTask(submit),
            "personal-complete" => ChangePersonalTask(submit, (manager, id, at) => manager.Complete(id, at)),
            "personal-reopen" => ChangePersonalTask(submit, (manager, id, at) => manager.Reopen(id, at)),
            "personal-delete" => ChangePersonalTask(submit, (manager, id, _) => manager.Delete(id)),
            "shared-add" => AddSharedTask(submit),
            "shared-complete" => ChangeSharedTask(submit, requireManagement: false, (manager, id, at) => manager.Complete(id, at)),
            "shared-reopen" => ChangeSharedTask(submit, requireManagement: false, (manager, id, at) => manager.Reopen(id, at)),
            "shared-delete" => ChangeSharedTask(submit, requireManagement: true, (manager, id, _) => manager.Delete(id)),
            _ => ServerUiReply.Refuse("The requested server-window action is not available.")
        };

        return ValueTask.FromResult(reply);
    }

    private ServerUiReply AddPersonalTask(ServerUiSubmit submit)
    {
        if (!TryGetPersonalOwner(submit.Viewer, out var owner, out var refusal))
        {
            return refusal;
        }

        return TryAddTask(submit.Text("personal-new-title"), operation => personalTasks.TryApply(owner, operation));
    }

    private ServerUiReply ChangePersonalTask(ServerUiSubmit submit, Func<TaskManager, EmberTaskId, DateTimeOffset, EmberTask> operation)
    {
        if (!TryGetPersonalOwner(submit.Viewer, out var owner, out var refusal)
            || !TryReadSelectedTask(submit, "personal-selected-task", out var taskId, out refusal))
        {
            return refusal;
        }

        return personalTasks.TryApply(owner, (manager, _) => operation(manager, taskId, DateTimeOffset.UtcNow))
            ? ServerUiReply.Done("Personal task updated.")
            : ServerUiReply.Refuse("The personal task could not be changed.");
    }

    private ServerUiReply AddSharedTask(ServerUiSubmit submit)
    {
        if (!CanManageShared(submit.Viewer, out var refusal))
        {
            return refusal;
        }

        return TryAddTask(submit.Text("shared-new-title"), operation => sharedTasks.TryApply(operation, new TaskQuery()));
    }

    private ServerUiReply ChangeSharedTask(
        ServerUiSubmit submit,
        bool requireManagement,
        Func<TaskManager, EmberTaskId, DateTimeOffset, EmberTask> operation)
    {
        if (!(requireManagement ? CanManageShared(submit.Viewer, out var refusal) : CanCompleteShared(submit.Viewer, out refusal))
            || !TryReadSelectedTask(submit, "shared-selected-task", out var taskId, out refusal))
        {
            return refusal;
        }

        return sharedTasks.TryApply((manager, _) => operation(manager, taskId, DateTimeOffset.UtcNow), new TaskQuery())
            ? ServerUiReply.Done("Shared task updated.")
            : ServerUiReply.Refuse("The shared task could not be changed.");
    }

    private bool TryGetPersonalOwner(ServerUiViewer viewer, out ServerTaskOwner owner, out ServerUiReply refusal)
    {
        owner = default;

        if (viewer.SteamId == 0 || !Permissions.Has(viewer.Player, ServerTaskPermissions.Personal))
        {
            refusal = ServerUiReply.Refuse("You may not manage personal server tasks.");
            return false;
        }

        owner = ServerTaskOwner.FromSteamId(viewer.SteamId);

        if (!personalTasks.Open(owner).CanRestore)
        {
            refusal = ServerUiReply.Refuse("Personal server tasks are currently unavailable.");
            return false;
        }

        refusal = null!;
        return true;
    }

    private bool CanManageShared(ServerUiViewer viewer, out ServerUiReply refusal)
    {
        if (!Permissions.Has(viewer.Player, ServerTaskPermissions.SharedView)
            || !Permissions.Has(viewer.Player, ServerTaskPermissions.SharedManage)
            || !sharedTasks.View.IsAvailable)
        {
            refusal = ServerUiReply.Refuse("You may not manage shared server tasks.");
            return false;
        }

        refusal = null!;
        return true;
    }

    private bool CanCompleteShared(ServerUiViewer viewer, out ServerUiReply refusal)
    {
        if (!Permissions.Has(viewer.Player, ServerTaskPermissions.SharedView)
            || !Permissions.Has(viewer.Player, ServerTaskPermissions.SharedComplete)
            || !sharedTasks.View.IsAvailable)
        {
            refusal = ServerUiReply.Refuse("You may not complete shared server tasks.");
            return false;
        }

        refusal = null!;
        return true;
    }

    private static ServerUiReply TryAddTask(string? title, Func<Action<TaskManager, TaskCategoryCatalog>, bool> apply)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return ServerUiReply.Refuse("Enter a task title.");
        }

        return apply((manager, _) => manager.Create(new TaskDraft(title, null, TaskCategories.Other, TaskPriority.Normal), DateTimeOffset.UtcNow))
            ? ServerUiReply.Done("Task created.")
            : ServerUiReply.Refuse("The task could not be created. Review its title and try again.");
    }

    private static bool TryReadSelectedTask(ServerUiSubmit submit, string rowId, out EmberTaskId taskId, out ServerUiReply refusal)
    {
        taskId = default;
        var value = submit.Text(rowId);

        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var guid) || guid == Guid.Empty)
        {
            refusal = ServerUiReply.Refuse("Select a valid task.");
            return false;
        }

        taskId = EmberTaskId.From(guid);
        refusal = null!;
        return true;
    }

    private static ServerTextRow TextRow(string id, string text, ServerTextStyle style)
    {
        return new ServerTextRow
        {
            Id = id,
            Text = text,
            Style = style
        };
    }
}
