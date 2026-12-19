namespace EmberTasks.Core.Storage;

/// <summary>
/// Defines supported task-storage schemas and the boundary for future migrations.
/// </summary>
internal static class TaskStorageSchema
{
    /// <summary>
    /// Gets the first supported durable task-storage schema.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// Rejects documents that do not have an explicit migration path.
    /// </summary>
    public static void EnsureSupported(int schemaVersion)
    {
        if (schemaVersion != CurrentVersion)
        {
            throw new InvalidDataException(
                $"Task storage schema version '{schemaVersion}' is not supported by this version of Ember Tasks.");
        }
    }
}
