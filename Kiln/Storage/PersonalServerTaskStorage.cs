using EmberTasks.Core.Server;
using EmberTasks.Core.Storage;
using Kiln;

namespace EmberTasks.Kiln.Storage;

/// <summary>
/// Stores one player's personal server tasks in Kiln PlayerData for the current world.
/// </summary>
/// <remarks>
/// PlayerData is keyed by SteamID64 and belongs to this server world. It never reads local client files and never travels
/// with a character, so a server remains authoritative over the personal tasks it owns.
/// </remarks>
internal sealed class PersonalServerTaskStorage : ITaskStorage
{
    private const string StorageKey = "ember-tasks.personal-tasks";
    private readonly ServerTaskOwner owner;

    /// <summary>
    /// Initializes storage for one already-verified server player identity.
    /// </summary>
    public PersonalServerTaskStorage(ServerTaskOwner owner)
    {
        this.owner = owner;
    }

    /// <inheritdoc />
    public TaskStorageLoadResult Load()
    {
        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            return TaskStorageLoadResult.Unavailable(
                "Personal server task storage is unavailable until Kiln has loaded the current world's persistent data.");
        }

        if (!PlayerData.Contains(owner.SteamId, StorageKey))
        {
            return TaskStorageLoadResult.Missing();
        }

        try
        {
            var document = PlayerData.Get<TaskStorageDocument>(owner.SteamId, StorageKey);
            return TaskStorageLoadResult.Loaded(document.Restore());
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException)
        {
            return TaskStorageLoadResult.Invalid(
                "The personal server task storage document could not be read safely and was left unchanged.");
        }
    }

    /// <inheritdoc />
    public void Save(TaskCollectionSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            throw new InvalidOperationException(
                "Personal server task storage is unavailable until Kiln has loaded the current world's persistent data.");
        }

        PlayerData.Set(owner.SteamId, StorageKey, TaskStorageDocument.Create(snapshot));
    }
}
