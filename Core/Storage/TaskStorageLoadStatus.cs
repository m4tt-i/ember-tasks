namespace EmberTasks.Core.Storage;

/// <summary>
/// Identifies the outcome of a storage read without treating missing data as an error.
/// </summary>
internal enum TaskStorageLoadStatus
{
    /// <summary>The scope has no saved document yet.</summary>
    Missing,

    /// <summary>The scope returned a valid stored document.</summary>
    Loaded,

    /// <summary>The stored document is malformed, unsafe, or belongs to an unsupported schema.</summary>
    Invalid,

    /// <summary>The storage scope is not available in the current runtime.</summary>
    Unavailable
}
