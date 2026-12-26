using System.Text.Json;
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

    private readonly string filePath;
    private bool isFileUnreadable;
    private volatile IReadOnlyList<Guid> pinnedIds = [];
    private volatile HashSet<Guid> lookup = [];

    /// <summary>Loads the pins below the supplied client-local data directory.</summary>
    public PinnedTaskStore(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        filePath = Path.Combine(dataDirectory, FileName);
        Load();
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

        try
        {
            Save(changed);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new TaskRefusedException(TaskRefusal.StorageFailed, "The pinned tasks could not be saved.", exception);
        }

        Publish(changed);
    }

    private void Load()
    {
        if (!File.Exists(filePath))
        {
            return;
        }

        try
        {
            var stored = JsonSerializer.Deserialize<List<Guid>>(File.ReadAllText(filePath)) ?? [];
            Publish([.. stored.Distinct().TakeLast(MaximumPins)]);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            isFileUnreadable = true;
        }
    }

    private void Save(List<Guid> ids)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        if (isFileUnreadable)
        {
            // A damaged file is kept beside the new one instead of being lost.
            File.Copy(filePath, filePath + ".unreadable", overwrite: true);
            isFileUnreadable = false;
        }

        // The complete file is written first, so an interrupted save cannot damage the current one.
        var temporaryPath = filePath + ".temporary";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(ids));
        File.Move(temporaryPath, filePath, overwrite: true);
    }

    private void Publish(List<Guid> ids)
    {
        lookup = [.. ids];
        pinnedIds = ids;
    }
}
