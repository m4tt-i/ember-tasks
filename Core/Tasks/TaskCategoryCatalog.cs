namespace EmberTasks.Core.Tasks;

/// <summary>
/// Owns the custom categories for one task scope while exposing the permanent built-in categories as well.
/// </summary>
internal sealed class TaskCategoryCatalog
{
    private readonly Dictionary<TaskCategoryId, TaskCategoryDefinition> customCategories = [];

    /// <summary>Raised after a custom category is created, renamed, or deleted.</summary>
    public event EventHandler? CategoriesChanged;

    /// <summary>Gets all built-in and custom category definitions in display order.</summary>
    public IReadOnlyList<TaskCategoryDefinition> Snapshot() =>
        [.. TaskCategories.BuiltInDefinitions, .. customCategories.Values.OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)];

    /// <summary>Gets a snapshot containing custom categories only, for persistence.</summary>
    public IReadOnlyList<TaskCategoryDefinition> CustomSnapshot() =>
        customCategories.Values.OrderBy(category => category.Id.Value, StringComparer.Ordinal).ToList();

    /// <summary>Creates a new custom category with a generated stable identifier.</summary>
    public TaskCategoryDefinition Create(string? name)
    {
        var normalizedName = NormalizeName(name);
        EnsureUniqueName(normalizedName, null);
        var category = new TaskCategoryDefinition(TaskCategoryId.From($"custom-{Guid.NewGuid():N}"), normalizedName, false);
        customCategories.Add(category.Id, category);
        CategoriesChanged?.Invoke(this, EventArgs.Empty);
        return category;
    }

    /// <summary>Renames an existing custom category without changing its stable identifier.</summary>
    public TaskCategoryDefinition Rename(TaskCategoryId categoryId, string? name)
    {
        var existingCategory = GetCustom(categoryId);
        var normalizedName = NormalizeName(name);
        EnsureUniqueName(normalizedName, categoryId);

        if (existingCategory.Name == normalizedName)
        {
            return existingCategory;
        }

        var renamedCategory = existingCategory with { Name = normalizedName };
        customCategories[categoryId] = renamedCategory;
        CategoriesChanged?.Invoke(this, EventArgs.Empty);
        return renamedCategory;
    }

    /// <summary>Deletes a custom category only when no task still references it.</summary>
    public void Delete(TaskCategoryId categoryId, IEnumerable<EmberTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        _ = GetCustom(categoryId);

        if (tasks.Any(task => task.Category == categoryId))
        {
            throw new InvalidOperationException("A category cannot be deleted while tasks still use it.");
        }

        customCategories.Remove(categoryId);
        CategoriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Restores validated custom categories without raising a user-operation event.</summary>
    public void ReplaceCustom(IEnumerable<TaskCategoryDefinition> categories)
    {
        ArgumentNullException.ThrowIfNull(categories);
        var replacement = new Dictionary<TaskCategoryId, TaskCategoryDefinition>();

        foreach (var category in categories)
        {
            ArgumentNullException.ThrowIfNull(category);

            if (category.IsBuiltIn || TaskCategories.IsBuiltIn(category.Id)
                || !category.Id.Value.StartsWith("custom-", StringComparison.Ordinal))
            {
                throw new InvalidDataException("The task storage document contains an invalid custom category identifier.");
            }

            var normalizedName = NormalizeName(category.Name);

            if (!replacement.TryAdd(category.Id, category with { Name = normalizedName, IsBuiltIn = false })
                || replacement.Values.Count(candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.Name, normalizedName)) > 1)
            {
                throw new InvalidDataException("The task storage document contains duplicate custom categories.");
            }
        }

        customCategories.Clear();
        foreach (var pair in replacement)
        {
            customCategories.Add(pair.Key, pair.Value);
        }
    }

    /// <summary>Gets whether this scope exposes a category identifier.</summary>
    public bool Contains(TaskCategoryId categoryId) => TaskCategories.IsBuiltIn(categoryId) || customCategories.ContainsKey(categoryId);

    private TaskCategoryDefinition GetCustom(TaskCategoryId categoryId)
    {
        if (TaskCategories.IsBuiltIn(categoryId))
        {
            throw new InvalidOperationException("Built-in categories cannot be changed.");
        }

        return customCategories.TryGetValue(categoryId, out var category)
            ? category
            : throw new KeyNotFoundException($"The task category '{categoryId}' does not exist.");
    }

    private void EnsureUniqueName(string name, TaskCategoryId? excludedCategoryId)
    {
        if (Snapshot().Any(category => category.Id != excludedCategoryId
                                      && StringComparer.OrdinalIgnoreCase.Equals(category.Name, name)))
        {
            throw new ArgumentException("A category with the same name already exists in this task scope.", nameof(name));
        }
    }

    /// <summary>Validates and normalizes a player-visible category name.</summary>
    public static string NormalizeName(string? name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var normalizedName = name.Trim();

        if (normalizedName.Length > 48)
        {
            throw new ArgumentOutOfRangeException(nameof(name), "A category name cannot exceed 48 characters.");
        }

        return normalizedName;
    }
}
