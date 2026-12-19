using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Defines the versioned JSON-compatible envelope for one collection of tasks.
/// </summary>
internal sealed class TaskStorageDocument
{
    /// <summary>
    /// Gets or sets the version of the document format.
    /// </summary>
    public int SchemaVersion { get; set; }

    /// <summary>
    /// Gets or sets the tasks stored in this document.
    /// </summary>
    public List<StoredTask> Tasks { get; set; } = [];

    /// <summary>
    /// Creates the first supported storage document from a task snapshot.
    /// </summary>
    public static TaskStorageDocument Create(IReadOnlyCollection<EmberTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        return new TaskStorageDocument
        {
            SchemaVersion = TaskStorageSchema.CurrentVersion,
            Tasks = tasks.Select(StoredTask.FromTask).ToList()
        };
    }

    /// <summary>
    /// Validates this document and converts it back to task models.
    /// </summary>
    public IReadOnlyList<EmberTask> RestoreTasks()
    {
        TaskStorageSchema.EnsureSupported(SchemaVersion);

        if (Tasks is null)
        {
            throw new InvalidDataException("The task storage document does not contain a task collection.");
        }

        var restoredTasks = new List<EmberTask>(Tasks.Count);
        var identifiers = new HashSet<EmberTaskId>();

        foreach (var storedTask in Tasks)
        {
            if (storedTask is null)
            {
                throw new InvalidDataException("The task storage document contains an empty task entry.");
            }

            var task = storedTask.Restore();

            if (!identifiers.Add(task.Id))
            {
                throw new InvalidDataException($"The task storage document contains duplicate identifier '{task.Id}'.");
            }

            restoredTasks.Add(task);
        }

        return restoredTasks;
    }
}

/// <summary>
/// Represents one task in the storage document using JSON-compatible primitive values.
/// </summary>
internal sealed class StoredTask
{
    /// <summary>Gets or sets the stable task identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the task title.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets the optional task description.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the task category.</summary>
    public TaskCategory Category { get; set; }

    /// <summary>Gets or sets the task priority.</summary>
    public TaskPriority Priority { get; set; }

    /// <summary>Gets or sets the task lifecycle status.</summary>
    public EmberTaskStatus Status { get; set; }

    /// <summary>Gets or sets the task creation timestamp.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Gets or sets the task modification timestamp.</summary>
    public DateTimeOffset ModifiedAt { get; set; }

    /// <summary>
    /// Copies a validated domain task into its stored representation.
    /// </summary>
    public static StoredTask FromTask(EmberTask task)
    {
        ArgumentNullException.ThrowIfNull(task);

        return new StoredTask
        {
            Id = task.Id.Value,
            Title = task.Title,
            Description = task.Description,
            Category = task.Category,
            Priority = task.Priority,
            Status = task.Status,
            CreatedAt = task.CreatedAt,
            ModifiedAt = task.ModifiedAt
        };
    }

    /// <summary>
    /// Restores this stored representation through the task domain validation rules.
    /// </summary>
    public EmberTask Restore()
    {
        return EmberTask.Restore(Id, Title, Description, Category, Priority, Status, CreatedAt, ModifiedAt);
    }
}
