using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Stores private local tasks below the writable data directory provided by the current runtime.
/// </summary>
/// <remarks>
/// This storage has no networking behavior. Callers must pass a client-local data directory and must not share it with
/// a server scope.
/// </remarks>
internal sealed class LocalTaskStorage : ITaskStorage
{
    private const string FileName = "local-tasks.json";
    private readonly JsonFileTaskStorage fileStorage;

    /// <summary>
    /// Initializes local task storage below the supplied writable data directory.
    /// </summary>
    public LocalTaskStorage(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        fileStorage = new JsonFileTaskStorage(Path.Combine(dataDirectory, FileName));
    }

    /// <summary>
    /// Gets the current local task document path.
    /// </summary>
    public string FilePath => fileStorage.FilePath;

    /// <summary>
    /// Gets the fixed local backup path.
    /// </summary>
    public string BackupPath => fileStorage.BackupPath;

    /// <inheritdoc />
    public TaskStorageLoadResult Load()
    {
        return fileStorage.Load();
    }

    /// <summary>
    /// Loads the fixed local backup without modifying the current local tasks.
    /// </summary>
    public TaskStorageLoadResult LoadBackup()
    {
        return fileStorage.LoadBackup();
    }

    /// <inheritdoc />
    public void Save(IReadOnlyCollection<EmberTask> tasks)
    {
        fileStorage.Save(tasks);
    }
}
