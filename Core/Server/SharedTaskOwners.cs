namespace EmberTasks.Core.Server;

/// <summary>Remembers which player shared which task of one world, so that players can change their own shared tasks.</summary>
/// <remarks>
/// The tasks themselves do not name a player, so older versions still read them. A task without an owner here belongs to
/// those who manage shared tasks. A change is saved before it applies.
/// </remarks>
/// <param name="initial">The owners stored before, as SteamID64 by task.</param>
/// <param name="save">Stores all owners, or throws.</param>
internal sealed class SharedTaskOwners(IReadOnlyDictionary<Guid, ulong> initial, Action<IReadOnlyDictionary<Guid, ulong>> save)
{
    /// <summary>The most shared tasks of one player who does not manage them, so that nobody can flood the list.</summary>
    public const int MaximumTasksPerPlayer = 50;

    private IReadOnlyDictionary<Guid, ulong> owners = initial;

    /// <summary>Returns whether the player shared the task.</summary>
    public bool IsOwner(Guid taskId, ulong steamId) => steamId != 0 && owners.TryGetValue(taskId, out var owner) && owner == steamId;

    /// <summary>Returns whether the player shares as many of the existing tasks as allowed.</summary>
    public bool HasReachedLimit(ulong steamId, IEnumerable<Guid> existingIds) =>
        existingIds.Count(id => IsOwner(id, steamId)) >= MaximumTasksPerPlayer;

    /// <summary>Remembers the owner of a new task and forgets those of deleted ones.</summary>
    public void Add(Guid taskId, ulong steamId, IEnumerable<Guid> existingIds)
    {
        var changed = existingIds.Where(owners.ContainsKey).ToDictionary(id => id, id => owners[id]);
        changed[taskId] = steamId;
        save(changed);
        owners = changed;
    }
}

/// <summary>The stored form of the owners of a world's shared tasks.</summary>
internal sealed class SharedTaskOwnersDocument
{
    /// <summary>The version this code writes and understands.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Gets or sets the version of the stored form.</summary>
    public int Version { get; set; }

    /// <summary>Gets or sets the owners' SteamID64 by task.</summary>
    public Dictionary<Guid, ulong>? Owners { get; set; }

    /// <summary>Creates the document.</summary>
    public static SharedTaskOwnersDocument Create(IReadOnlyDictionary<Guid, ulong> owners) =>
        new() { Version = CurrentVersion, Owners = new Dictionary<Guid, ulong>(owners) };

    /// <summary>Returns the stored owners.</summary>
    /// <exception cref="InvalidDataException">The document is damaged or was written by a newer version.</exception>
    public IReadOnlyDictionary<Guid, ulong> Restore() => Version == CurrentVersion && Owners is not null
        ? Owners
        : throw new InvalidDataException("The owners of the shared tasks have an unknown form.");
}
