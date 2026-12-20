using EmberTasks.Core.Server;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Server;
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
        ServerTaskPermissions.Register();

        if (!Capabilities.Is("kiln.chat"))
        {
            return;
        }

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

        if (!Permissions.Has(context.Source, ServerTaskPermissions.Personal))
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

        if (!Permissions.Has(context.Source, ServerTaskPermissions.SharedView))
        {
            context.Fail("You may not view shared tasks on this server.");
            return;
        }

        if (!sharedTasks.View.IsAvailable)
        {
            context.Fail("Shared tasks are unavailable until the current world has finished loading.");
            return;
        }

        var operation = context.ArgOrDefault(1, "list")!.ToLowerInvariant();

        if (operation is "done" or "undo")
        {
            if (!Permissions.Has(context.Source, ServerTaskPermissions.SharedComplete))
            {
                context.Fail("You may not complete shared tasks on this server.");
                return;
            }
        }
        else if (operation is not "list" and not "all" && !Permissions.Has(context.Source, ServerTaskPermissions.SharedManage))
        {
            context.Fail("You may not manage shared tasks on this server.");
            return;
        }

        HandleCollection(
            context,
            argumentOffset: 1,
            list: sharedTasks.Query,
            apply: operation => sharedTasks.TryApply(operation, new TaskQuery()),
            title: "Shared tasks");
    }

    private static bool Is(CommandContext context, int index, string value) =>
        context.Count > index && string.Equals(context.Arg(index), value, StringComparison.OrdinalIgnoreCase);

    private static void ReplyHelp(CommandContext context)
    {
        context.Reply("/todo list|all");
        context.Reply("/todo add <title>");
        context.Reply("/todo done|undo|delete <title search>");
        context.Reply("/todo edit <title search> | <new title>");
        context.Reply("/todo category <title search> | <built-in-category>");
        context.Reply("/todo priority <title search> | <low|normal|high>");
        context.Reply("A title search must match exactly one task. Use a more specific part of its title when needed.");
        context.Reply("Use /todo shared before the same command to view shared tasks. Everyone may complete shared tasks; server administrators manage them.");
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

        switch (operation)
        {
            case "done":
                if (TryFindTask(context, list, context.Rest(argumentOffset + 1), out var taskToComplete))
                {
                    Apply(context, apply, manager => manager.Complete(taskToComplete.Id, DateTimeOffset.UtcNow));
                }

                return;
            case "undo":
                if (TryFindTask(context, list, context.Rest(argumentOffset + 1), out var taskToReopen))
                {
                    Apply(context, apply, manager => manager.Reopen(taskToReopen.Id, DateTimeOffset.UtcNow));
                }

                return;
            case "delete":
                if (TryFindTask(context, list, context.Rest(argumentOffset + 1), out var taskToDelete))
                {
                    Apply(context, apply, manager => manager.Delete(taskToDelete.Id));
                }

                return;
            case "edit":
                if (!TryReadTaskAndValue(context, argumentOffset + 1, out var editSearch, out var newTitle)
                    || !TryFindTask(context, list, editSearch, out var taskToEdit))
                {
                    return;
                }

                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskToEdit.Id);
                    manager.Edit(taskToEdit.Id, new TaskDraft(newTitle, task.Description, task.Category, task.Priority), DateTimeOffset.UtcNow);
                });
                return;
            case "category":
                if (!TryReadTaskAndValue(context, argumentOffset + 1, out var categorySearch, out var categoryName)
                    || !TryReadCategory(context, categoryName, out var categoryId)
                    || !TryFindTask(context, list, categorySearch, out var taskToCategorize))
                {
                    return;
                }

                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskToCategorize.Id);
                    manager.Edit(taskToCategorize.Id, new TaskDraft(task.Title, task.Description, categoryId, task.Priority), DateTimeOffset.UtcNow);
                });
                return;
            case "priority":
                if (!TryReadTaskAndValue(context, argumentOffset + 1, out var prioritySearch, out var priorityName)
                    || !TryReadPriority(context, priorityName, out var priority)
                    || !TryFindTask(context, list, prioritySearch, out var taskToPrioritize))
                {
                    return;
                }

                Apply(context, apply, manager =>
                {
                    var task = manager.Get(taskToPrioritize.Id);
                    manager.Edit(taskToPrioritize.Id, new TaskDraft(task.Title, task.Description, task.Category, priority), DateTimeOffset.UtcNow);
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
            context.Reply($"[{task.Status}] {task.Title} | {task.Priority} | {task.Category}");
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
            context.Fail("The task could not be changed. Check your task permission and try again.");
            return;
        }

        context.Reply("Task updated.");
    }

    private static bool TryFindTask(
        CommandContext context,
        Func<TaskQuery, IReadOnlyList<EmberTask>> list,
        string titleSearch,
        out EmberTask task)
    {
        task = null!;
        var normalizedSearch = titleSearch.Trim();

        if (string.IsNullOrWhiteSpace(normalizedSearch))
        {
            context.Fail("Enter part of the task title to select a task.");
            return false;
        }

        var matches = list(new TaskQuery())
            .Where(candidate => candidate.Title.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var exactMatches = matches
            .Where(candidate => string.Equals(candidate.Title, normalizedSearch, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (exactMatches.Count == 1)
        {
            task = exactMatches[0];
            return true;
        }

        if (matches.Count == 1)
        {
            task = matches[0];
            return true;
        }

        if (matches.Count == 0)
        {
            context.Fail($"No task title matches '{normalizedSearch}'.");
            return false;
        }

        context.Reply($"More than one task matches '{normalizedSearch}'. Use a more specific part of the title:");

        foreach (var match in matches.Take(5))
        {
            context.Reply($"- {match.Title}");
        }

        if (matches.Count > 5)
        {
            context.Reply("Only the first 5 matching tasks are shown.");
        }

        context.Fail("The task was not changed.");
        return false;
    }

    private static bool TryReadTaskAndValue(CommandContext context, int index, out string titleSearch, out string value)
    {
        titleSearch = string.Empty;
        value = string.Empty;
        var input = context.Rest(index);
        var separatorIndex = input.IndexOf(" | ", StringComparison.Ordinal);

        if (separatorIndex <= 0 || separatorIndex == input.Length - 3)
        {
            context.Fail("Separate the task search and the new value with ' | '.");
            return false;
        }

        titleSearch = input[..separatorIndex].Trim();
        value = input[(separatorIndex + 3)..].Trim();

        if (string.IsNullOrWhiteSpace(titleSearch) || string.IsNullOrWhiteSpace(value))
        {
            context.Fail("Both a task search and a new value are required.");
            return false;
        }

        return true;
    }

    private static bool TryReadCategory(CommandContext context, string categoryName, out TaskCategoryId categoryId)
    {
        categoryId = default;

        categoryId = categoryName.ToLowerInvariant() switch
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

    private static bool TryReadPriority(CommandContext context, string priorityName, out TaskPriority priority)
    {
        priority = default;

        if (!Enum.TryParse(priorityName, ignoreCase: true, out priority) || !Enum.IsDefined(priority))
        {
            context.Fail("Use one of the priorities: low, normal, or high.");
            return false;
        }

        return true;
    }
}
