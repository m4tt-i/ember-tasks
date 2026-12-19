using System.Text.Json;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Stores one task collection in a JSON file with one replaceable backup copy.
/// </summary>
/// <remarks>
/// The temporary file is written beside the current file so the final replacement stays on the same volume.
/// The existing document is copied to the single backup only immediately before it is replaced.
/// </remarks>
internal sealed class JsonFileTaskStorage : ITaskStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    /// <summary>
    /// Initializes file-backed storage at the supplied path.
    /// </summary>
    public JsonFileTaskStorage(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        FilePath = Path.GetFullPath(filePath);
        BackupPath = FilePath + ".backup";
        TemporaryPath = FilePath + ".temporary";
    }

    /// <summary>
    /// Gets the current document path.
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets the single replaceable backup document path.
    /// </summary>
    public string BackupPath { get; }

    private string TemporaryPath { get; }

    /// <inheritdoc />
    public TaskStorageLoadResult Load()
    {
        return LoadFile(FilePath);
    }

    /// <summary>
    /// Loads the previous document without replacing the current document.
    /// </summary>
    public TaskStorageLoadResult LoadBackup()
    {
        return LoadFile(BackupPath);
    }

    /// <inheritdoc />
    public void Save(IReadOnlyCollection<EmberTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        var directoryPath = Path.GetDirectoryName(FilePath)
            ?? throw new InvalidOperationException("The task storage path does not have a directory.");
        var document = TaskStorageDocument.Create(tasks);
        var serializedDocument = JsonSerializer.Serialize(document, SerializerOptions);

        Directory.CreateDirectory(directoryPath);

        try
        {
            File.WriteAllText(TemporaryPath, serializedDocument);

            if (File.Exists(FilePath))
            {
                File.Copy(FilePath, BackupPath, overwrite: true);
            }

            File.Move(TemporaryPath, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(TemporaryPath))
            {
                File.Delete(TemporaryPath);
            }
        }
    }

    private static TaskStorageLoadResult LoadFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return TaskStorageLoadResult.Missing();
        }

        try
        {
            var serializedDocument = File.ReadAllText(filePath);
            var document = JsonSerializer.Deserialize<TaskStorageDocument>(serializedDocument, SerializerOptions);

            if (document is null)
            {
                return TaskStorageLoadResult.Invalid("The task storage document is empty.");
            }

            return TaskStorageLoadResult.Loaded(document.RestoreTasks());
        }
        catch (Exception exception) when (exception is JsonException
                                         or InvalidDataException
                                         or IOException
                                         or UnauthorizedAccessException
                                         or ArgumentException)
        {
            return TaskStorageLoadResult.Invalid(
                "The task storage document could not be read safely and was left unchanged.");
        }
    }
}
