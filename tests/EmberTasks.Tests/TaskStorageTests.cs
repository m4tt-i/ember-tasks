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

        storage.Save(Snapshot([task]));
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

        storage.Save(Snapshot([firstTask]));
        storage.Save(Snapshot([secondTask]));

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
        const string futureDocument = "{\"schemaVersion\": 3, \"tasks\": [], \"categories\": []}";
        Directory.CreateDirectory(temporaryDirectory.Path);
        File.WriteAllText(storage.FilePath, futureDocument);

        var result = storage.Load();

        Assert.Equal(TaskStorageLoadStatus.Invalid, result.Status);
        Assert.Equal(futureDocument, File.ReadAllText(storage.FilePath));
    }

    [Fact]
    public void Version_one_document_migrates_legacy_categories_to_stable_identifiers()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        const string legacyDocument = """
            {"schemaVersion":1,"tasks":[{"id":"d5d7d2d0-1aa9-4dac-a4a5-9876889d548a","title":"Gather resin","description":null,"category":2,"priority":1,"status":0,"createdAt":"2026-12-19T12:00:00+00:00","modifiedAt":"2026-12-19T12:00:00+00:00"}]}
            """;
        Directory.CreateDirectory(temporaryDirectory.Path);
        File.WriteAllText(storage.FilePath, legacyDocument);

        var result = storage.Load();

        var task = Assert.Single(result.Tasks);
        Assert.Equal(TaskStorageLoadStatus.Loaded, result.Status);
        Assert.Equal(TaskCategories.Gathering, task.Category);
        Assert.Empty(result.CustomCategories);

        storage.Save(Snapshot(result.Tasks));
        var migratedDocument = File.ReadAllText(storage.FilePath);
        Assert.Contains("\"schemaVersion\": 2", migratedDocument, StringComparison.Ordinal);
        Assert.Contains("\"category\": \"gathering\"", migratedDocument, StringComparison.Ordinal);
    }

    [Fact]
    public void File_storage_round_trips_custom_categories_with_their_tasks()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        var categories = new TaskCategoryCatalog();
        var category = categories.Create("Expedition");
        var task = EmberTask.Create("Prepare supplies", null, category.Id, TaskPriority.Normal, Timestamp(0));

        storage.Save(new TaskCollectionSnapshot([task], categories.CustomSnapshot()));
        var result = storage.Load();

        var restoredCategory = Assert.Single(result.CustomCategories);
        Assert.Equal(category.Id, restoredCategory.Id);
        Assert.Equal("Expedition", restoredCategory.Name);
        Assert.Equal(category.Id, Assert.Single(result.Tasks).Category);
    }

    [Fact]
    public void Coordinator_writes_changes_only_after_a_safe_load()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var storage = new LocalTaskStorage(temporaryDirectory.Path);
        var manager = new TaskManager();
        var categories = new TaskCategoryCatalog();
        using var coordinator = new TaskPersistenceCoordinator(manager, categories, storage);

        var loadResult = coordinator.Load();
        var createdTask = manager.Create(
            new TaskDraft("Gather resin", "Check the northern forest.", TaskCategories.Gathering, TaskPriority.High),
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
        var categories = new TaskCategoryCatalog();
        using var coordinator = new TaskPersistenceCoordinator(manager, categories, storage);

        var loadResult = coordinator.Load();
        manager.Create(
            new TaskDraft("Gather resin", null, TaskCategories.Gathering, TaskPriority.High),
            Timestamp(0));

        Assert.Equal(TaskStorageLoadStatus.Invalid, loadResult.Status);
        Assert.Equal(invalidDocument, File.ReadAllText(storage.FilePath));
    }

    [Fact]
    public void Coordinator_restores_the_last_persisted_snapshot_when_a_write_fails()
    {
        var manager = new TaskManager();
        var categories = new TaskCategoryCatalog();
        using var coordinator = new TaskPersistenceCoordinator(manager, categories, new FailingTaskStorage());

        coordinator.Load();

        var exception = Assert.Throws<TaskRefusedException>(() => manager.Create(
            new TaskDraft("Gather resin", null, TaskCategories.Gathering, TaskPriority.High),
            Timestamp(0)));
        Assert.Equal(TaskRefusal.StorageFailed, exception.Refusal);
        Assert.IsType<IOException>(exception.InnerException);
        Assert.Empty(manager.Snapshot());
    }

    [Fact]
    public void Coordinator_restores_categories_when_a_category_write_fails()
    {
        var manager = new TaskManager();
        var categories = new TaskCategoryCatalog();
        using var coordinator = new TaskPersistenceCoordinator(manager, categories, new FailingTaskStorage());

        coordinator.Load();

        var exception = Assert.Throws<TaskRefusedException>(() => categories.Create("Expedition"));
        Assert.Equal(TaskRefusal.StorageFailed, exception.Refusal);
        Assert.IsType<IOException>(exception.InnerException);
        Assert.Empty(categories.CustomSnapshot());
    }

    private static EmberTask CreateTask(string title, int minutes)
    {
        return EmberTask.Create(
            title,
            "Check the northern forest.",
            TaskCategories.Gathering,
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

        public void Save(TaskCollectionSnapshot snapshot)
        {
            throw new IOException("The test storage cannot write.");
        }
    }

    private static TaskCollectionSnapshot Snapshot(IReadOnlyList<EmberTask> tasks) => new(tasks, []);
}
