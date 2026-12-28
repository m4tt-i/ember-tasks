namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Remembers which recipes show their ingredients in the task window. A recipe folds up by itself when it becomes ready
/// and opens again when something is missing; the player can change both with a click.
/// </summary>
/// <remarks>Use it on the render thread only.</remarks>
internal sealed class RecipeFolding
{
    private readonly HashSet<Guid> closedIds = [];
    private readonly HashSet<Guid> openedReadyIds = [];

    /// <summary>Returns whether the ingredients are shown.</summary>
    /// <param name="id">The recipe's row.</param>
    /// <param name="isReady">Whether everything the recipe needs is available.</param>
    public bool IsOpen(Guid id, bool isReady)
    {
        if (isReady)
        {
            return openedReadyIds.Contains(id);
        }

        // The next time the recipe is ready, it folds up again.
        openedReadyIds.Remove(id);
        return !closedIds.Contains(id);
    }

    /// <summary>Opens or closes a recipe after a click.</summary>
    public void Toggle(Guid id, bool isReady)
    {
        var ids = isReady ? openedReadyIds : closedIds;

        if (!ids.Remove(id))
        {
            ids.Add(id);
        }
    }
}
