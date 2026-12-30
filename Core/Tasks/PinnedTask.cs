namespace EmberTasks.Core.Tasks;

/// <summary>Names the list a pinned task belongs to, in the order the HUD shows them.</summary>
internal enum PinnedTaskScope
{
    /// <summary>A private local task or a personal server task.</summary>
    Personal,

    /// <summary>A task of the world this player hosts.</summary>
    World,

    /// <summary>A shared task of the connected server.</summary>
    Shared
}

/// <summary>Contains what the HUD shows of one pinned task.</summary>
/// <param name="IsShared">Whether the player shares this personal task with everyone.</param>
internal sealed record PinnedTask(
    Guid Id,
    string Title,
    TaskPriority Priority,
    bool IsOpen,
    bool CanComplete = true,
    PinnedTaskScope Scope = PinnedTaskScope.Personal,
    bool IsShared = false)
{
    /// <summary>Gets whether everyone in this world sees the task, so that the HUD marks it with the people.</summary>
    public bool BelongsToEveryone => IsShared || Scope != PinnedTaskScope.Personal;

    /// <summary>
    /// Selects the open pinned tasks, highest priority first and otherwise in the order they were pinned.
    /// </summary>
    /// <remarks>
    /// Pins of tasks that are not in <paramref name="tasks"/> are ignored. They may belong to another server or world.
    /// </remarks>
    /// <param name="tasks">The tasks that are currently available.</param>
    /// <param name="pinnedIds">The pinned identifiers, oldest pin first.</param>
    /// <param name="keptIds">Pinned tasks to keep in place even when they are completed.</param>
    public static IReadOnlyList<PinnedTask> Select(
        IEnumerable<PinnedTask> tasks,
        IReadOnlyList<Guid> pinnedIds,
        IReadOnlySet<Guid>? keptIds = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(pinnedIds);

        if (pinnedIds.Count == 0)
        {
            return [];
        }

        var positions = new Dictionary<Guid, int>();

        for (var index = 0; index < pinnedIds.Count; index++)
        {
            positions[pinnedIds[index]] = index;
        }

        return
        [
            .. tasks
                .Where(task => (task.IsOpen || keptIds?.Contains(task.Id) == true) && positions.ContainsKey(task.Id))
                .OrderByDescending(task => task.Priority)
                .ThenBy(task => positions[task.Id])
        ];
    }
}
