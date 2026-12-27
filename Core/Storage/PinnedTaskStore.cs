using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Remembers on this computer which tasks the player pinned to the HUD.
/// </summary>
/// <remarks>
/// Pins are display preferences and never part of a task, so they work for tasks the player may not edit and are never
/// sent to a server. Call <see cref="Toggle"/> from one thread; the other members may be read from any thread.
/// </remarks>
internal sealed class PinnedTaskStore
{
    /// <summary>
    /// The number of remembered pins. The oldest ones are forgotten beyond it, because pins of deleted tasks and of
    /// servers the player no longer visits cannot be recognized.
    /// </summary>
    public const int MaximumPins = 500;

    private const string FileName = "pinned-tasks.json";

    private readonly JsonListFile<Guid> file;
    private volatile IReadOnlyList<Guid> pinnedIds = [];
    private volatile HashSet<Guid> lookup = [];

    /// <summary>Loads the pins below the supplied client-local data directory.</summary>
    public PinnedTaskStore(string dataDirectory)
    {
        file = new JsonListFile<Guid>(dataDirectory, FileName);
        Publish([.. file.Load().Distinct().TakeLast(MaximumPins)]);
    }

    /// <summary>Gets the pinned task identifiers, oldest pin first. Every change publishes a new list.</summary>
    public IReadOnlyList<Guid> PinnedIds => pinnedIds;

    /// <summary>Reports whether a task is pinned.</summary>
    public bool IsPinned(Guid taskId) => lookup.Contains(taskId);

    /// <summary>Pins a task or removes its pin, and saves the result.</summary>
    /// <exception cref="TaskRefusedException">The pins could not be saved; the previous pins stay in use.</exception>
    public void Toggle(Guid taskId)
    {
        List<Guid> changed = [.. pinnedIds];

        if (!changed.Remove(taskId))
        {
            changed.Add(taskId);
        }

        if (changed.Count > MaximumPins)
        {
            changed.RemoveRange(0, changed.Count - MaximumPins);
        }

        file.Save(changed, "The pinned tasks could not be saved.");
        Publish(changed);
    }

    private void Publish(List<Guid> ids)
    {
        lookup = [.. ids];
        pinnedIds = ids;
    }
}
