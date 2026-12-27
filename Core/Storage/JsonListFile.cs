using System.Text.Json;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Stores a small list of this player's own display data as one JSON file.
/// </summary>
/// <remarks>Use it from one thread. A file that cannot be read is kept beside the new one instead of being lost.</remarks>
internal sealed class JsonListFile<T>
{
    private readonly string filePath;
    private bool isFileUnreadable;

    /// <summary>Selects a file below the supplied client-local data directory without reading it.</summary>
    public JsonListFile(string dataDirectory, string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        filePath = Path.Combine(dataDirectory, fileName);
    }

    /// <summary>Reads the list. It is empty when there is no file or the file cannot be read.</summary>
    public List<T> Load()
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(filePath)) ?? [];
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            isFileUnreadable = true;
            return [];
        }
    }

    /// <summary>Replaces the stored list.</summary>
    /// <param name="items">The complete new list.</param>
    /// <param name="failureMessage">The technical message of the exception thrown when saving fails.</param>
    /// <exception cref="TaskRefusedException">The list could not be saved; the previous file is unchanged.</exception>
    public void Save(IReadOnlyList<T> items, string failureMessage)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            if (isFileUnreadable)
            {
                File.Copy(filePath, filePath + ".unreadable", overwrite: true);
                isFileUnreadable = false;
            }

            // The complete file is written first, so an interrupted save cannot damage the current one.
            var temporaryPath = filePath + ".temporary";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(items));
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new TaskRefusedException(TaskRefusal.StorageFailed, failureMessage, exception);
        }
    }
}
