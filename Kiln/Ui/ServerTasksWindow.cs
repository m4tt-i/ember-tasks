using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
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
    private readonly PlayerTexts texts;
    private IDisposable? registration;

    /// <summary>
    /// Initializes the server window over the existing server-owned task services.
    /// </summary>
    public ServerTasksWindow(WorldTaskService sharedTasks, PersonalServerTaskService personalTasks, PlayerTexts texts)
    {
        this.sharedTasks = sharedTasks ?? throw new ArgumentNullException(nameof(sharedTasks));
        this.personalTasks = personalTasks ?? throw new ArgumentNullException(nameof(personalTasks));
        this.texts = texts ?? throw new ArgumentNullException(nameof(texts));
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
            Title = "Ember Tasks & Recipes",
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
        var text = texts.For(viewer.Player);

        if (viewer.SteamId == 0)
        {
            rows.Add(TextRow("authentication", text("refusal.notAuthenticated"), ServerTextStyle.Error));
            return new ServerPage(rows);
        }

        if (Permissions.Has(viewer.Player, ServerTaskPermissions.Personal))
        {
            AddPersonalRows(rows, text, ServerTaskOwner.FromSteamId(viewer.SteamId));
        }

        if (Permissions.Has(viewer.Player, ServerTaskPermissions.SharedView))
        {
            AddSharedRows(
                rows,
                text,
                Permissions.Has(viewer.Player, ServerTaskPermissions.SharedComplete),
                Permissions.Has(viewer.Player, ServerTaskPermissions.SharedManage));
        }

        return new ServerPage(rows);
    }

    private void AddPersonalRows(ICollection<ServerRow> rows, PlayerText text, ServerTaskOwner owner)
    {
        rows.Add(TextRow("personal-heading", text("list.serverPersonalTasks"), ServerTextStyle.Heading));

        if (!personalTasks.Open(owner).CanRestore)
        {
            rows.Add(TextRow("personal-unavailable", text("refusal.personalUnavailable"), ServerTextStyle.Warning));
            return;
        }

        AddCollectionRows(rows, text, "personal", personalTasks.Query(owner), canComplete: true, canManage: true);
    }

    private void AddSharedRows(ICollection<ServerRow> rows, PlayerText text, bool canComplete, bool canManage)
    {
        rows.Add(TextRow("shared-heading", text("list.sharedServerTasks"), ServerTextStyle.Heading));

        if (!sharedTasks.View.IsAvailable)
        {
            rows.Add(TextRow("shared-unavailable", text("serverWindow.sharedUnavailable"), ServerTextStyle.Warning));
            return;
        }

        AddCollectionRows(rows, text, "shared", sharedTasks.Query(new TaskQuery()), canComplete, canManage);

        if (!canManage)
        {
            rows.Add(TextRow(
                "shared-permissions",
                canComplete
                    ? text("serverWindow.mayComplete")
                    : text("serverWindow.mayView"),
                ServerTextStyle.Muted));
        }
    }

    private static void AddCollectionRows(
        ICollection<ServerRow> rows,
        PlayerText text,
        string prefix,
        IReadOnlyList<EmberTask> tasks,
        bool canComplete,
        bool canManage)
    {
        if (tasks.Count == 0)
        {
            rows.Add(TextRow($"{prefix}-empty", text($"serverWindow.{prefix}Empty"), ServerTextStyle.Muted));
        }
        else
        {
            rows.Add(new ServerTableRow
            {
                Id = $"{prefix}-table",
                Columns =
                [
                    text("serverWindow.columnStatus"),
                    text("serverWindow.columnTitle"),
                    text("serverWindow.columnCategory"),
                    text("serverWindow.columnPriority")
                ],
                Rows = tasks.Take(256)
                    .Select(task => (IReadOnlyList<string>)
                    [
                        text($"status.{task.Status.ToString().ToLowerInvariant()}"),
                        task.Title,
                        TaskCategories.IsBuiltIn(task.Category) ? text($"category.{task.Category.Value}") : task.Category.Value,
                        text($"priority.{task.Priority.ToString().ToLowerInvariant()}")
                    ])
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
                Label = text($"serverWindow.{prefix}NewTitle"),
                Hint = text("serverWindow.titleHint"),
                MaxBytes = TaskModelValidation.MaximumTitleLength * 4
            });
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-add",
                Label = text($"serverWindow.{prefix}Add"),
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
            Label = text($"serverWindow.{prefix}Select"),
            Options = choices,
            Value = choices[0].Value
        });
        if (canComplete)
        {
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-complete",
                Label = text("serverWindow.complete"),
                Sends = [selectedTaskId]
            });
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-reopen",
                Label = text("serverWindow.reopen"),
                Sends = [selectedTaskId]
            });
        }

        if (canManage)
        {
            rows.Add(new ServerButtonRow
            {
                Id = $"{prefix}-delete",
                Label = text("serverWindow.delete"),
                Sends = [selectedTaskId],
                Danger = true,
                Confirm = text("serverWindow.deleteConfirm")
            });
        }

        if (tasks.Count > MaximumSelectableTasks)
        {
            rows.Add(TextRow($"{prefix}-selection-limit", text("serverWindow.selectionLimit", MaximumSelectableTasks), ServerTextStyle.Warning));
        }
    }

    private ValueTask<ServerUiReply> Submit(ServerUiSubmit submit)
    {
        if (!CanView(submit.Viewer))
        {
            return ValueTask.FromResult(ServerUiReply.Refuse(texts.For(submit.Viewer.Player)("serverWindow.noAccess")));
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
            _ => ServerUiReply.Refuse(texts.For(submit.Viewer.Player)("serverWindow.unknownAction"))
        };

        return ValueTask.FromResult(reply);
    }

    private ServerUiReply AddPersonalTask(ServerUiSubmit submit)
    {
        if (!TryGetPersonalOwner(submit.Viewer, out var owner, out var refusal))
        {
            return refusal;
        }

        return TryAddTask(texts.For(submit.Viewer.Player), submit.Text("personal-new-title"), operation => personalTasks.Apply(owner, operation));
    }

    private ServerUiReply ChangePersonalTask(ServerUiSubmit submit, Func<TaskManager, EmberTaskId, DateTimeOffset, EmberTask> operation)
    {
        if (!TryGetPersonalOwner(submit.Viewer, out var owner, out var refusal)
            || !TryReadSelectedTask(submit, "personal-selected-task", out var taskId, out refusal))
        {
            return refusal;
        }

        return ToReply(texts.For(submit.Viewer.Player), personalTasks.Apply(owner, (manager, _) => operation(manager, taskId, DateTimeOffset.UtcNow)), "serverWindow.personalUpdated");
    }

    private ServerUiReply AddSharedTask(ServerUiSubmit submit)
    {
        if (!CanManageShared(submit.Viewer, out var refusal))
        {
            return refusal;
        }

        return TryAddTask(texts.For(submit.Viewer.Player), submit.Text("shared-new-title"), operation => sharedTasks.Apply(operation, new TaskQuery()));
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

        return ToReply(texts.For(submit.Viewer.Player), sharedTasks.Apply((manager, _) => operation(manager, taskId, DateTimeOffset.UtcNow), new TaskQuery()), "serverWindow.sharedUpdated");
    }

    private bool TryGetPersonalOwner(ServerUiViewer viewer, out ServerTaskOwner owner, out ServerUiReply refusal)
    {
        owner = default;

        if (viewer.SteamId == 0 || !Permissions.Has(viewer.Player, ServerTaskPermissions.Personal))
        {
            refusal = ServerUiReply.Refuse(texts.For(viewer.Player)("refusal.noPersonal"));
            return false;
        }

        owner = ServerTaskOwner.FromSteamId(viewer.SteamId);

        if (!personalTasks.Open(owner).CanRestore)
        {
            refusal = ServerUiReply.Refuse(texts.For(viewer.Player)("refusal.personalUnavailable"));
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
            refusal = ServerUiReply.Refuse(texts.For(viewer.Player)("refusal.noSharedManage"));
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
            refusal = ServerUiReply.Refuse(texts.For(viewer.Player)("refusal.noSharedComplete"));
            return false;
        }

        refusal = null!;
        return true;
    }

    private static ServerUiReply TryAddTask(PlayerText text, string? title, Func<Action<TaskManager, TaskCategoryCatalog>, TaskOperationResult> apply)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return ServerUiReply.Refuse(text("serverWindow.enterTitle"));
        }

        return ToReply(text, apply((manager, _) => manager.Create(new TaskDraft(title, null, TaskCategories.Other, TaskDraft.DefaultPriority), DateTimeOffset.UtcNow)), "serverWindow.created");
    }

    private static ServerUiReply ToReply(PlayerText text, TaskOperationResult result, string successKey) =>
        result.TextKey is { } refusalKey ? ServerUiReply.Refuse(text(refusalKey)) : ServerUiReply.Done(text(successKey));

    private bool TryReadSelectedTask(ServerUiSubmit submit, string rowId, out EmberTaskId taskId, out ServerUiReply refusal)
    {
        taskId = default;
        var value = submit.Text(rowId);

        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var guid) || guid == Guid.Empty)
        {
            refusal = ServerUiReply.Refuse(texts.For(submit.Viewer.Player)("serverWindow.selectValid"));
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
