namespace EmberTasks.Core.Tasks;

/// <summary>
/// Represents the validated, framework-independent data of one task.
/// </summary>
/// <remarks>
/// This model has no persistence, ownership, scope, synchronization, or operation methods. Those responsibilities
/// are introduced in later roadmap milestones.
/// </remarks>
internal sealed class EmberTask
{
    private EmberTask(
        EmberTaskId id,
        string title,
        string? description,
        TaskCategory category,
        TaskPriority priority,
        EmberTaskStatus status,
        DateTimeOffset createdAt,
        DateTimeOffset modifiedAt)
    {
        Id = id;
        Title = title;
        Description = description;
        Category = category;
        Priority = priority;
        Status = status;
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    /// <summary>
    /// Gets the stable identifier of this task.
    /// </summary>
    public EmberTaskId Id { get; }

    /// <summary>
    /// Gets the concise task title.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets the optional detailed task description.
    /// </summary>
    public string? Description { get; }

    /// <summary>
    /// Gets the gameplay category of this task.
    /// </summary>
    public TaskCategory Category { get; }

    /// <summary>
    /// Gets the relative importance of this task.
    /// </summary>
    public TaskPriority Priority { get; }

    /// <summary>
    /// Gets the lifecycle state of this task.
    /// </summary>
    public EmberTaskStatus Status { get; }

    /// <summary>
    /// Gets the UTC timestamp at which this task was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Gets the UTC timestamp at which this task was last modified.
    /// </summary>
    public DateTimeOffset ModifiedAt { get; }

    /// <summary>
    /// Creates a validated task in its initial open state.
    /// </summary>
    public static EmberTask Create(
        string title,
        string? description,
        TaskCategory category,
        TaskPriority priority,
        DateTimeOffset createdAt)
    {
        var normalizedCreatedAt = createdAt.ToUniversalTime();

        return new EmberTask(
            id: EmberTaskId.CreateNew(),
            title: TaskModelValidation.NormalizeTitle(title),
            description: TaskModelValidation.NormalizeDescription(description),
            category: TaskModelValidation.ValidateEnum(category, nameof(category)),
            priority: TaskModelValidation.ValidateEnum(priority, nameof(priority)),
            status: EmberTaskStatus.Open,
            createdAt: normalizedCreatedAt,
            modifiedAt: normalizedCreatedAt);
    }
}
