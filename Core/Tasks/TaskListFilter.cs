namespace EmberTasks.Core.Tasks;

/// <summary>
/// Decides which tasks a list shows for the chosen priorities and the "open only" option.
/// </summary>
/// <remarks>
/// A task that is already shown stays until the filter changes or <see cref="Restart"/> is called. Otherwise ticking a
/// task off or changing its priority would make it vanish under the pointer, with no chance to correct a mistake.
/// </remarks>
internal sealed class TaskListFilter
{
    private readonly HashSet<TaskPriority> priorities = [];
    private readonly HashSet<Guid> shownIds = [];
    private readonly HashSet<Guid> hiddenIds = [];
    private string? expectedTitle;
    private bool openOnly;
    private bool ignoresPriorities;

    /// <summary>Gets whether any task can be hidden.</summary>
    public bool IsActive => openOnly || FiltersPriorities;

    /// <summary>Gets or sets whether completed tasks are hidden.</summary>
    public bool OpenOnly
    {
        get => openOnly;
        set
        {
            if (openOnly != value)
            {
                openOnly = value;
                Restart();
            }
        }
    }

    /// <summary>Gets or sets whether the chosen priorities have no effect. The choice itself is kept.</summary>
    public bool IgnoresPriorities
    {
        get => ignoresPriorities;
        set
        {
            if (ignoresPriorities != value)
            {
                ignoresPriorities = value;
                Restart();
            }
        }
    }

    private bool FiltersPriorities => !ignoresPriorities && priorities.Count > 0;

    /// <summary>Reports whether a priority was chosen. Without any choice, every priority is shown.</summary>
    public bool IsChosen(TaskPriority priority) => priorities.Contains(priority);

    /// <summary>Adds a priority to the shown ones, or removes it again.</summary>
    public void Toggle(TaskPriority priority)
    {
        if (!priorities.Remove(priority))
        {
            priorities.Add(priority);
        }

        Restart();
    }

    /// <summary>Applies the filter strictly again, for example when the window is opened.</summary>
    public void Restart()
    {
        shownIds.Clear();
        hiddenIds.Clear();
        expectedTitle = null;
    }

    /// <summary>Announces a task the player just created, so that it is shown even if it does not match.</summary>
    public void ExpectNewTask(string title) => expectedTitle = title.Trim();

    /// <summary>Reports whether a task is shown.</summary>
    public bool Shows(Guid id, string title, TaskPriority priority, bool isCompleted)
    {
        if (!IsActive || shownIds.Contains(id))
        {
            return true;
        }

        var isMatch = (!FiltersPriorities || priorities.Contains(priority)) && !(openOnly && isCompleted);

        // Identifiers are assigned later, on a server even by another computer. A new task is therefore recognized by
        // its title and by not having been in the list before.
        if (expectedTitle is not null
            && !hiddenIds.Contains(id)
            && string.Equals(title, expectedTitle, StringComparison.Ordinal))
        {
            expectedTitle = null;
            isMatch = true;
        }

        if (isMatch)
        {
            hiddenIds.Remove(id);
            shownIds.Add(id);
        }
        else
        {
            hiddenIds.Add(id);
        }

        return isMatch;
    }
}
