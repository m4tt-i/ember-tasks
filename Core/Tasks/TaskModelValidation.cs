namespace EmberTasks.Core.Tasks;

/// <summary>
/// Validates and normalizes values that belong to the task domain model.
/// </summary>
internal static class TaskModelValidation
{
    /// <summary>
    /// Gets the maximum number of characters allowed in a task title.
    /// </summary>
    public const int MaximumTitleLength = 60;

    /// <summary>
    /// Gets the maximum title length accepted when restoring task data written by earlier Ember Tasks versions.
    /// </summary>
    /// <remarks>
    /// New and renamed tasks use <see cref="MaximumTitleLength"/>. The wider restore-only limit prevents existing task
    /// documents from becoming unreadable after the user-facing title limit was reduced.
    /// </remarks>
    public const int MaximumStoredTitleLength = 120;

    /// <summary>
    /// Gets the maximum number of characters allowed in a task description.
    /// </summary>
    public const int MaximumDescriptionLength = 4_000;

    /// <summary>
    /// Verifies that a category identifier is initialized and has a valid persisted representation.
    /// </summary>
    public static TaskCategoryId ValidateCategoryId(TaskCategoryId categoryId, string parameterName)
    {
        if (string.IsNullOrEmpty(categoryId.Value))
        {
            throw new ArgumentException("A task category identifier is required.", parameterName);
        }

        return TaskCategoryId.From(categoryId.Value);
    }

    /// <summary>
    /// Returns whether a title is too long to be saved. Keeping an unchanged older title is always allowed.
    /// </summary>
    public static bool IsTitleTooLong(string title, string? unchangedTitle = null)
    {
        ArgumentNullException.ThrowIfNull(title);

        var normalizedTitle = title.Trim();
        return normalizedTitle.Length > MaximumTitleLength
            && !string.Equals(normalizedTitle, unchangedTitle, StringComparison.Ordinal);
    }

    /// <summary>
    /// Validates and normalizes a task title.
    /// </summary>
    public static string NormalizeTitle(string? title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var normalizedTitle = title.Trim();

        if (normalizedTitle.Length == 0)
        {
            throw new ArgumentException("A task title cannot be empty.", nameof(title));
        }

        if (normalizedTitle.Length > MaximumTitleLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(title),
                $"A task title cannot exceed {MaximumTitleLength} characters.");
        }

        return normalizedTitle;
    }

    /// <summary>
    /// Validates and normalizes a title restored from a task document written by a previous version.
    /// </summary>
    /// <remarks>
    /// This method is deliberately restore-only. It preserves already-saved titles up to the historical limit but does
    /// not permit creating or renaming a task beyond <see cref="MaximumTitleLength"/>.
    /// </remarks>
    public static string NormalizeStoredTitle(string? title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var normalizedTitle = title.Trim();

        if (normalizedTitle.Length == 0)
        {
            throw new ArgumentException("A task title cannot be empty.", nameof(title));
        }

        if (normalizedTitle.Length > MaximumStoredTitleLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(title),
                $"A stored task title cannot exceed {MaximumStoredTitleLength} characters.");
        }

        return normalizedTitle;
    }

    /// <summary>
    /// Validates and normalizes an optional task description.
    /// </summary>
    public static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalizedDescription = description.Trim();

        if (normalizedDescription.Length > MaximumDescriptionLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(description),
                $"A task description cannot exceed {MaximumDescriptionLength} characters.");
        }

        return normalizedDescription;
    }

    /// <summary>
    /// Verifies that an enum value belongs to its declared enum type.
    /// </summary>
    public static TEnum ValidateEnum<TEnum>(TEnum value, string parameterName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The enum value is not supported.");
        }

        return value;
    }
}
