namespace EmberTasks.Core.Storage;

/// <summary>
/// Defines supported task-storage schemas and the boundary for future migrations.
/// </summary>
internal static class TaskStorageSchema
{
    /// <summary>
    /// Gets the durable schema that stores stable category identifiers and custom category definitions.
    /// </summary>
    public const int CurrentVersion = 2;

    /// <summary>
    /// Rejects documents that do not have an explicit migration path.
    /// </summary>
    public static void EnsureSupported(int schemaVersion)
    {
        if (schemaVersion is not 1 and not CurrentVersion)
        {
            throw new InvalidDataException(
                $"Task storage schema version '{schemaVersion}' is not supported by this version of Ember Tasks.");
        }
    }
}
