using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskStorageTests
{
    [Fact]
    public void File_storage_round_trips_validated_tasks()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        var task = CreateTask("Gather resin", 0);

        storage.Save([task]);
        var result = storage.Load();

        Assert.Equal(TaskStorageLoadStatus.Loaded, result.Status);
        var restoredTask = Assert.Single(result.Tasks);
        Assert.Equal(task.Id, restoredTask.Id);
        Assert.Equal(task.Title, restoredTask.Title);
        Assert.Equal(task.Description, restoredTask.Description);
        Assert.Equal(task.Category, restoredTask.Category);
        Assert.Equal(task.Priority, restoredTask.Priority);
        Assert.Equal(task.Status, restoredTask.Status);
        Assert.Equal(task.CreatedAt, restoredTask.CreatedAt);
        Assert.Equal(task.ModifiedAt, restoredTask.ModifiedAt);
        Assert.False(File.Exists(storage.BackupPath));
    }

    [Fact]
    public void File_storage_keeps_exactly_one_previous_document_as_a_backup()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        var firstTask = CreateTask("Gather resin", 0);
        var secondTask = CreateTask("Build shelter", 5);

        storage.Save([firstTask]);
        storage.Save([secondTask]);

        var currentResult = storage.Load();
        var backupResult = storage.LoadBackup();

        Assert.Equal(secondTask.Id, Assert.Single(currentResult.Tasks).Id);
        Assert.Equal(firstTask.Id, Assert.Single(backupResult.Tasks).Id);
        Assert.True(File.Exists(storage.BackupPath));
        Assert.Equal(2, Directory.EnumerateFiles(temporaryDirectory.Path).Count());
    }

    [Fact]
    public void Invalid_file_is_left_unchanged_and_is_not_restored_as_an_empty_collection()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        const string invalidDocument = "{ this is not valid JSON }";
        Directory.CreateDirectory(temporaryDirectory.Path);
        File.WriteAllText(storage.FilePath, invalidDocument);

        var result = storage.Load();

        Assert.Equal(TaskStorageLoadStatus.Invalid, result.Status);
        Assert.False(result.CanRestore);
        Assert.Empty(result.Tasks);
        Assert.Equal(invalidDocument, File.ReadAllText(storage.FilePath));
    }

    [Fact]
    public void Unsupported_schema_is_preserved_and_reported_as_invalid()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        const string futureDocument = "{\"schemaVersion\": 2, \"tasks\": []}";
        Directory.CreateDirectory(temporaryDirectory.Path);
        File.WriteAllText(storage.FilePath, futureDocument);

        var result = storage.Load();

        Assert.Equal(TaskStorageLoadStatus.Invalid, result.Status);
        Assert.Equal(futureDocument, File.ReadAllText(storage.FilePath));
    }

    [Fact]
    public void Coordinator_writes_changes_only_after_a_safe_load()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        var manager = new TaskManager();
        using var coordinator = new TaskPersistenceCoordinator(manager, storage);

        var loadResult = coordinator.Load();
        var createdTask = manager.Create(
            new TaskDraft("Gather resin", "Check the northern forest.", TaskCategory.Gathering, TaskPriority.High),
            Timestamp(0));

        var reloadedTasks = storage.Load().Tasks;

        Assert.Equal(TaskStorageLoadStatus.Missing, loadResult.Status);
        Assert.Equal(createdTask.Id, Assert.Single(reloadedTasks).Id);
    }

    [Fact]
    public void Coordinator_does_not_overwrite_invalid_storage_after_load_fails()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        const string invalidDocument = "not a task document";
        Directory.CreateDirectory(temporaryDirectory.Path);
        File.WriteAllText(storage.FilePath, invalidDocument);
        var manager = new TaskManager();
        using var coordinator = new TaskPersistenceCoordinator(manager, storage);

        var loadResult = coordinator.Load();
        manager.Create(
            new TaskDraft("Gather resin", null, TaskCategory.Gathering, TaskPriority.High),
            Timestamp(0));

        Assert.Equal(TaskStorageLoadStatus.Invalid, loadResult.Status);
        Assert.Equal(invalidDocument, File.ReadAllText(storage.FilePath));
    }

    [Fact]
    public void Coordinator_restores_the_last_persisted_snapshot_when_a_write_fails()
    {
        var manager = new TaskManager();
        using var coordinator = new TaskPersistenceCoordinator(manager, new FailingTaskStorage());

        coordinator.Load();

        Assert.Throws<IOException>(() => manager.Create(
            new TaskDraft("Gather resin", null, TaskCategory.Gathering, TaskPriority.High),
            Timestamp(0)));
        Assert.Empty(manager.Snapshot());
    }

    private static EmberTask CreateTask(string title, int minutes)
    {
        return EmberTask.Create(
            title,
            "Check the northern forest.",
            TaskCategory.Gathering,
            TaskPriority.High,
            Timestamp(minutes));
    }

    private static DateTimeOffset Timestamp(int minutes)
    {
        return new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero).AddMinutes(minutes);
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ember-tasks-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }

    private sealed class FailingTaskStorage : ITaskStorage
    {
        public TaskStorageLoadResult Load()
        {
            return TaskStorageLoadResult.Missing();
        }

        public void Save(IReadOnlyCollection<EmberTask> tasks)
        {
            throw new IOException("The test storage cannot write.");
        }
    }
}
