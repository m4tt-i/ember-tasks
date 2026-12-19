using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Storage;
using Kiln;

namespace EmberTasks.Kiln.Commands;

/// <summary>
/// Provides permission-checked chat access to personal and shared server task collections.
/// </summary>
/// <remarks>
/// Commands are the first player-facing server adapter. They derive the personal collection only from the authenticated
/// command source and check a separate Kiln permission node before every shared mutation.
/// </remarks>
internal sealed class TodoCommands : IDisposable
{
    private const string PersonalNode = "ember-tasks.todo.personal";
    private const string SharedViewNode = "ember-tasks.todo.shared.view";
    private const string SharedManageNode = "ember-tasks.todo.shared.manage";

    private readonly WorldTaskService sharedTasks;
    private readonly PersonalServerTaskService personalTasks;
    private CommandRegistration? registration;

    /// <summary>
    /// Initializes the command adapter for the active server task services.
    /// </summary>
    public TodoCommands(WorldTaskService sharedTasks, PersonalServerTaskService personalTasks)
    {
        this.sharedTasks = sharedTasks ?? throw new ArgumentNullException(nameof(sharedTasks));
        this.personalTasks = personalTasks ?? throw new ArgumentNullException(nameof(personalTasks));
    }

    /// <summary>
    /// Registers the command and its default permission nodes for this mod lifetime.
    /// </summary>
    public void Register()
    {
        if (!Capabilities.Is("kiln.chat"))
        {
            return;
        }

        Permissions.Register(PersonalNode, PermissionLevel.Everyone, "Manage your personal Ember Tasks.");
        Permissions.Register(SharedViewNode, PermissionLevel.Everyone, "View shared Ember Tasks.");
        Permissions.Register(SharedManageNode, PermissionLevel.Admin, "Manage shared Ember Tasks.");
        registration = global::Kiln.Commands.Register(
            "todo",
            Handle,
            CommandPermission.Everyone,
            usage: "[shared] [list|all|add|done|undo|edit|delete|category|priority|help]",
            description: "Manage personal and shared Ember Tasks.");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        registration?.Dispose();
        registration = null;
    }

    private void Handle(CommandContext context)
    {
        if (context.Count == 0 || Is(context, 0, "help"))
        {
            ReplyHelp(context);
            return;
        }

        if (Is(context, 0, "shared"))
        {
            HandleShared(context);
            return;
        }

        HandlePersonal(context);
    }

    private void HandlePersonal(CommandContext context)
    {
        if (!context.Source.IsPlayer || context.Source.SteamId == 0)
        {
            context.Fail("Personal tasks require an authenticated player.");
            return;
        }

        if (!Permissions.Has(context.Source, PersonalNode))
        {
            context.Fail("You may not manage personal tasks on this server.");
            return;
        }

        var owner = ServerTaskOwner.FromSteamId(context.Source.SteamId);
        var loadResult = personalTasks.Open(owner);

        if (!loadResult.CanRestore)
        {
            context.Fail("Personal server tasks are currently unavailable.");
            return;
        }

        HandleCollection(
            context,
            argumentOffset: 0,
            list: query => personalTasks.Query(owner, query),
            apply: operation => personalTasks.TryApply(owner, operation),
            title: "Personal tasks");
    }

    private void HandleShared(CommandContext context)
    {
        if (context.Count == 1 || Is(context, 1, "help"))
        {
            ReplyHelp(context);
            return;
        }

        if (!Permissions.Has(context.Source, SharedViewNode))
        {
            context.Fail("You may not view shared tasks on this server.");
            return;
        }

        if (!sharedTasks.View.IsAvailable)
        {
            context.Fail("Shared tasks are unavailable until the current world has finished loading.");
            return;
        }

        HandleCollection(
            context,
            argumentOffset: 1,
            list: sharedTasks.Query,
            apply: operation => Permissions.Has(context.Source, SharedManageNode)
                && sharedTasks.TryApply(operation, new TaskQuery()),
            title: "Shared tasks");
    }

    private static bool Is(CommandContext context, int index, string value) =>
        context.Count > index && string.Equals(context.Arg(index), value, StringComparison.OrdinalIgnoreCase);

    private static void ReplyHelp(CommandContext context)
    {
        context.Reply("/todo list|all");
        context.Reply("/todo add <title>");
        context.Reply("/todo done|undo|delete <task-id>");
        context.Reply("/todo edit <task-id> <title>");
        context.Reply("/todo category <task-id> <built-in-category>");
        context.Reply("/todo priority <task-id> <low|normal|high>");
        context.Reply("Use /todo shared before the same command to view shared tasks; only server administrators can change them.");
    }

    private static void HandleCollection(
        CommandContext context,
        int argumentOffset,
        Func<TaskQuery, IReadOnlyList<EmberTask>> list,
        Func<Action<TaskManager, TaskCategoryCatalog>, bool> apply,
        string title)
    {
        var operation = context.ArgOrDefault(argumentOffset, "list")!.ToLowerInvariant();

        if (operation is "list" or "all")
        {
            ReplyTasks(context, title, list(operation == "list" ? new TaskQuery(Status: EmberTaskStatus.Open) : new TaskQuery()));
            return;
        }

        if (operation == "add")
        {
            var taskTitle = context.Rest(argumentOffset + 1);
            Apply(context, apply, manager => manager.Create(new TaskDraft(taskTitle, null, TaskCategories.Other, TaskPriority.Normal), DateTimeOffset.UtcNow));
            return;
        }

        if (!TryReadTaskId(context, argumentOffset + 1, out var taskId))
        {
            return;
        }

        switch (operation)
        {
            case "done":
                Apply(context, apply, manager => manager.Complete(taskId, DateTimeOffset.UtcNow));
                return;
            case "undo":
                Apply(context, apply, manager => manager.Reopen(taskId, DateTimeOffset.UtcNow));
                return;
            case "delete":
                Apply(context, apply, manager => manager.Delete(taskId));
                return;
            case "edit":
                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskId);
                    manager.Edit(taskId, new TaskDraft(context.Rest(argumentOffset + 2), task.Description, task.Category, task.Priority), DateTimeOffset.UtcNow);
                });
                return;
            case "category":
                if (!TryReadCategory(context, argumentOffset + 2, out var categoryId))
                {
                    return;
                }

                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskId);
                    manager.Edit(taskId, new TaskDraft(task.Title, task.Description, categoryId, task.Priority), DateTimeOffset.UtcNow);
                });
                return;
            case "priority":
                if (!TryReadPriority(context, argumentOffset + 2, out var priority))
                {
                    return;
                }

                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskId);
                    manager.Edit(taskId, new TaskDraft(task.Title, task.Description, task.Category, priority), DateTimeOffset.UtcNow);
                });
                return;
            default:
                context.Fail("Unknown task operation. Use /todo help.");
                return;
        }
    }

    private static void ReplyTasks(CommandContext context, string title, IReadOnlyList<EmberTask> tasks)
    {
        context.Reply($"{title}: {tasks.Count} task(s).");

        foreach (var task in tasks.Take(20))
        {
            context.Reply($"[{task.Status}] {task.Id} | {task.Priority} | {task.Category} | {task.Title}");
        }

        if (tasks.Count > 20)
        {
            context.Reply("Only the first 20 tasks are shown.");
        }
    }

    private static void Apply(CommandContext context, Func<Action<TaskManager, TaskCategoryCatalog>, bool> apply, Action<TaskManager> operation)
    {
        if (!apply((manager, _) => operation(manager)))
        {
            context.Fail("The task could not be changed. You may need shared-task administrator permission.");
            return;
        }

        context.Reply("Task updated.");
    }

    private static bool TryReadTaskId(CommandContext context, int index, out EmberTaskId taskId)
    {
        taskId = default;

        if (context.Count <= index || !Guid.TryParse(context.Arg(index), out var parsedId) || parsedId == Guid.Empty)
        {
            context.Fail("A valid task identifier is required.");
            return false;
        }

        taskId = EmberTaskId.From(parsedId);
        return true;
    }

    private static bool TryReadCategory(CommandContext context, int index, out TaskCategoryId categoryId)
    {
        categoryId = default;

        if (context.Count <= index)
        {
            context.Fail("A built-in category is required.");
            return false;
        }

        var categoryName = context.Arg(index).ToLowerInvariant();
        categoryId = categoryName switch
        {
            "building" => TaskCategories.Building,
            "crafting" => TaskCategories.Crafting,
            "gathering" => TaskCategories.Gathering,
            "farming" => TaskCategories.Farming,
            "exploration" => TaskCategories.Exploration,
            "combat" => TaskCategories.Combat,
            "trading" => TaskCategories.Trading,
            "logistics" => TaskCategories.Logistics,
            "other" => TaskCategories.Other,
            _ => default
        };

        if (string.IsNullOrEmpty(categoryId.Value))
        {
            context.Fail("Use one of the built-in categories: building, crafting, gathering, farming, exploration, combat, trading, logistics, or other.");
            return false;
        }

        return true;
    }

    private static bool TryReadPriority(CommandContext context, int index, out TaskPriority priority)
    {
        priority = default;

        if (context.Count <= index || !Enum.TryParse(context.Arg(index), ignoreCase: true, out priority) || !Enum.IsDefined(priority))
        {
            context.Fail("Use one of the priorities: low, normal, or high.");
            return false;
        }

        return true;
    }
}
