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
        TaskCategoryId category,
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
    public TaskCategoryId Category { get; }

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
        TaskCategoryId category,
        TaskPriority priority,
        DateTimeOffset createdAt)
    {
        var normalizedCreatedAt = createdAt.ToUniversalTime();

        return new EmberTask(
            id: EmberTaskId.CreateNew(),
            title: TaskModelValidation.NormalizeTitle(title),
            description: TaskModelValidation.NormalizeDescription(description),
            category: TaskModelValidation.ValidateCategoryId(category, nameof(category)),
            priority: TaskModelValidation.ValidateEnum(priority, nameof(priority)),
            status: EmberTaskStatus.Open,
            createdAt: normalizedCreatedAt,
            modifiedAt: normalizedCreatedAt);
    }

    /// <summary>
    /// Restores a task that was previously validated and stored by Ember Tasks.
    /// </summary>
    /// <remarks>
    /// Storage adapters must use this method instead of bypassing the domain validation rules.
    /// </remarks>
    public static EmberTask Restore(
        Guid id,
        string? title,
        string? description,
        TaskCategoryId category,
        TaskPriority priority,
        EmberTaskStatus status,
        DateTimeOffset createdAt,
        DateTimeOffset modifiedAt)
    {
        var normalizedCreatedAt = createdAt.ToUniversalTime();
        var normalizedModifiedAt = modifiedAt.ToUniversalTime();

        if (normalizedModifiedAt < normalizedCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modifiedAt),
                "A restored task modification timestamp cannot be earlier than its creation timestamp.");
        }

        return new EmberTask(
            EmberTaskId.From(id),
            TaskModelValidation.NormalizeStoredTitle(title),
            TaskModelValidation.NormalizeDescription(description),
            TaskModelValidation.ValidateCategoryId(category, nameof(category)),
            TaskModelValidation.ValidateEnum(priority, nameof(priority)),
            TaskModelValidation.ValidateEnum(status, nameof(status)),
            normalizedCreatedAt,
            normalizedModifiedAt);
    }

    /// <summary>
    /// Creates an updated copy with new editable values and a later modification timestamp.
    /// </summary>
    public EmberTask Update(TaskDraft draft, DateTimeOffset modifiedAt)
    {
        ArgumentNullException.ThrowIfNull(draft);

        // A legacy title may be longer than the current creation limit. It remains editable until the player changes
        // its title, so editing its other fields never makes an existing persisted task unusable.
        var title = string.Equals(draft.Title.Trim(), Title, StringComparison.Ordinal)
            ? Title
            : TaskModelValidation.NormalizeTitle(draft.Title);
        var description = TaskModelValidation.NormalizeDescription(draft.Description);
        var category = TaskModelValidation.ValidateCategoryId(draft.Category, nameof(draft.Category));
        var priority = TaskModelValidation.ValidateEnum(draft.Priority, nameof(draft.Priority));

        if (Title == title && Description == description && Category == category && Priority == priority)
        {
            return this;
        }

        return new EmberTask(
            Id,
            title,
            description,
            category,
            priority,
            Status,
            CreatedAt,
            NormalizeModifiedAt(modifiedAt));
    }

    /// <summary>
    /// Creates an updated copy with a different lifecycle status and a later modification timestamp.
    /// </summary>
    public EmberTask ChangeStatus(EmberTaskStatus status, DateTimeOffset modifiedAt)
    {
        TaskModelValidation.ValidateEnum(status, nameof(status));

        if (Status == status)
        {
            return this;
        }

        return new EmberTask(
            Id,
            Title,
            Description,
            Category,
            Priority,
            status,
            CreatedAt,
            NormalizeModifiedAt(modifiedAt));
    }

    private DateTimeOffset NormalizeModifiedAt(DateTimeOffset modifiedAt)
    {
        var normalizedModifiedAt = modifiedAt.ToUniversalTime();

        if (normalizedModifiedAt < ModifiedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modifiedAt),
                "A task modification timestamp cannot be earlier than its previous modification timestamp.");
        }

        return normalizedModifiedAt;
    }
}
