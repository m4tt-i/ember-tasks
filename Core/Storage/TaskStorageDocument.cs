using System.Text.Json;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Defines the versioned JSON-compatible envelope for one collection of tasks and its custom categories.
/// </summary>
internal sealed class TaskStorageDocument
{
    /// <summary>Gets or sets the version of the document format.</summary>
    public int SchemaVersion { get; set; }

    /// <summary>Gets or sets the tasks stored in this document.</summary>
    public List<StoredTask> Tasks { get; set; } = [];

    /// <summary>Gets or sets custom category definitions owned by this storage scope.</summary>
    public List<StoredTaskCategory> Categories { get; set; } = [];

    /// <summary>Creates the current storage document from a validated scope snapshot.</summary>
    public static TaskStorageDocument Create(TaskCollectionSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return new TaskStorageDocument
        {
            SchemaVersion = TaskStorageSchema.CurrentVersion,
            Tasks = snapshot.Tasks.Select(StoredTask.FromTask).ToList(),
            Categories = snapshot.CustomCategories.Select(StoredTaskCategory.FromCategory).ToList()
        };
    }

    /// <summary>Validates this document and converts it back to a task collection snapshot.</summary>
    public TaskCollectionSnapshot Restore()
    {
        TaskStorageSchema.EnsureSupported(SchemaVersion);

        if (Tasks is null || Categories is null)
        {
            throw new InvalidDataException("The task storage document does not contain its required collections.");
        }

        var restoredCategories = Categories.Select(category => category?.Restore()
            ?? throw new InvalidDataException("The task storage document contains an empty category entry.")).ToList();
        var catalog = new TaskCategoryCatalog();
        catalog.ReplaceCustom(restoredCategories);

        var restoredTasks = new List<EmberTask>(Tasks.Count);
        var identifiers = new HashSet<EmberTaskId>();

        foreach (var storedTask in Tasks)
        {
            if (storedTask is null)
            {
                throw new InvalidDataException("The task storage document contains an empty task entry.");
            }

            var task = storedTask.Restore(SchemaVersion);

            if (!catalog.Contains(task.Category))
            {
                throw new InvalidDataException("The task storage document references a category that does not exist in this scope.");
            }

            if (!identifiers.Add(task.Id))
            {
                throw new InvalidDataException($"The task storage document contains duplicate identifier '{task.Id}'.");
            }

            restoredTasks.Add(task);
        }

        return new TaskCollectionSnapshot(restoredTasks, catalog.CustomSnapshot());
    }
}

/// <summary>Represents one task in the storage document using JSON-compatible primitive values.</summary>
internal sealed class StoredTask
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the category. Schema version 1 used a number; version 2 stores a stable identifier string.
    /// </summary>
    public JsonElement Category { get; set; }

    public TaskPriority Priority { get; set; }
    public EmberTaskStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }

    /// <summary>Copies a validated domain task into its stored representation.</summary>
    public static StoredTask FromTask(EmberTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        using var categoryDocument = JsonDocument.Parse(JsonSerializer.Serialize(task.Category.Value));

        return new StoredTask
        {
            Id = task.Id.Value,
            Title = task.Title,
            Description = task.Description,
            Category = categoryDocument.RootElement.Clone(),
            Priority = task.Priority,
            Status = task.Status,
            CreatedAt = task.CreatedAt,
            ModifiedAt = task.ModifiedAt
        };
    }

    /// <summary>Restores this stored representation through the task domain validation rules.</summary>
    public EmberTask Restore(int schemaVersion)
    {
        var categoryId = schemaVersion switch
        {
            1 when Category.ValueKind == JsonValueKind.Number && Category.TryGetInt32(out var legacyValue) => TaskCategories.FromLegacyValue(legacyValue),
            2 when Category.ValueKind == JsonValueKind.String => TaskCategoryId.From(Category.GetString()),
            _ => throw new InvalidDataException("The task storage document contains an invalid category value.")
        };

        return EmberTask.Restore(Id, Title, Description, categoryId, Priority, Status, CreatedAt, ModifiedAt);
    }
}

/// <summary>Represents a custom task category in the storage document.</summary>
internal sealed class StoredTaskCategory
{
    public string? Id { get; set; }
    public string? Name { get; set; }

    /// <summary>Copies a custom category into its stored representation.</summary>
    public static StoredTaskCategory FromCategory(TaskCategoryDefinition category)
    {
        ArgumentNullException.ThrowIfNull(category);
        return new StoredTaskCategory { Id = category.Id.Value, Name = category.Name };
    }

    /// <summary>Restores the custom category as a non-built-in definition.</summary>
    public TaskCategoryDefinition Restore() => new(TaskCategoryId.From(Id), TaskCategoryCatalog.NormalizeName(Name), false);
}
