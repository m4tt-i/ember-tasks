using EmberTasks.Core.Tasks;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskManagerTests
{
    [Fact]
    public void Create_adds_an_open_task_and_raises_a_created_event()
    {
        var manager = new TaskManager();
        TaskChangedEventArgs? change = null;
        manager.TaskChanged += (_, eventArgs) => change = eventArgs;

        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.High), Timestamp(0));

        Assert.Same(task, manager.Get(task.Id));
        Assert.NotNull(change);
        Assert.Equal(TaskChangeKind.Created, change.Kind);
        Assert.Same(task, change.Task);
    }

    [Fact]
    public void Edit_preserves_the_identifier_and_updates_editable_fields()
    {
        var manager = new TaskManager();
        var original = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Low), Timestamp(0));
        TaskChangedEventArgs? change = null;
        manager.TaskChanged += (_, eventArgs) => change = eventArgs;

        var updated = manager.Edit(
            original.Id,
            Draft("Gather more resin", TaskCategories.Logistics, TaskPriority.High, "Check the northern forest."),
            Timestamp(5));

        Assert.Equal(original.Id, updated.Id);
        Assert.Equal("Gather more resin", updated.Title);
        Assert.Equal("Check the northern forest.", updated.Description);
        Assert.Equal(TaskCategories.Logistics, updated.Category);
        Assert.Equal(TaskPriority.High, updated.Priority);
        Assert.Equal(original.CreatedAt, updated.CreatedAt);
        Assert.Equal(Timestamp(5), updated.ModifiedAt);
        Assert.NotNull(change);
        Assert.Equal(TaskChangeKind.Edited, change.Kind);
        Assert.Same(updated, change.Task);
    }

    [Fact]
    public void Edit_with_unchanged_values_preserves_the_task_without_an_event()
    {
        var manager = new TaskManager();
        var original = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Low), Timestamp(0));
        var eventCount = 0;
        manager.TaskChanged += (_, _) => eventCount++;

        var result = manager.Edit(original.Id, Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Low), Timestamp(5));

        Assert.Same(original, result);
        Assert.Equal(0, eventCount);
    }

    [Fact]
    public void Complete_and_reopen_update_status_and_raise_events()
    {
        var manager = new TaskManager();
        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Normal), Timestamp(0));
        var changes = new List<TaskChangeKind>();
        manager.TaskChanged += (_, eventArgs) => changes.Add(eventArgs.Kind);

        var completed = manager.Complete(task.Id, Timestamp(5));
        var reopened = manager.Reopen(task.Id, Timestamp(10));

        Assert.Equal(EmberTaskStatus.Completed, completed.Status);
        Assert.Equal(Timestamp(5), completed.ModifiedAt);
        Assert.Equal(EmberTaskStatus.Open, reopened.Status);
        Assert.Equal(Timestamp(10), reopened.ModifiedAt);
        Assert.Equal([TaskChangeKind.Completed, TaskChangeKind.Reopened], changes);
    }

    [Fact]
    public void Complete_and_reopen_reject_invalid_status_transitions()
    {
        var manager = new TaskManager();
        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Normal), Timestamp(0));

        Assert.Throws<TaskRefusedException>(() => manager.Reopen(task.Id, Timestamp(5)));

        manager.Complete(task.Id, Timestamp(5));

        Assert.Throws<TaskRefusedException>(() => manager.Complete(task.Id, Timestamp(10)));
    }

    [Fact]
    public void Delete_removes_the_task_and_raises_a_deleted_event()
    {
        var manager = new TaskManager();
        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Normal), Timestamp(0));
        TaskChangedEventArgs? change = null;
        manager.TaskChanged += (_, eventArgs) => change = eventArgs;

        var deleted = manager.Delete(task.Id);

        Assert.Same(task, deleted);
        Assert.NotNull(change);
        Assert.Equal(TaskChangeKind.Deleted, change.Kind);
        Assert.Throws<KeyNotFoundException>(() => manager.Get(task.Id));
    }

    [Fact]
    public void Query_searches_filters_and_sorts_a_snapshot()
    {
        var manager = new TaskManager();
        var wood = manager.Create(Draft("Gather wood", TaskCategories.Gathering, TaskPriority.High), Timestamp(0));
        var shelter = manager.Create(Draft("Build shelter", TaskCategories.Building, TaskPriority.Low), Timestamp(5));
        var stone = manager.Create(Draft("Gather stone", TaskCategories.Gathering, TaskPriority.Normal, "Bring ore as well."), Timestamp(10));

        var gatheredTasks = manager.Query(new TaskQuery(
            SearchText: "gather",
            Category: TaskCategories.Gathering,
            SortField: TaskSortField.Priority,
            SortDirection: TaskSortDirection.Descending));

        var descriptionMatch = manager.Query(new TaskQuery(
            SearchText: "ore",
            SortField: TaskSortField.Title,
            SortDirection: TaskSortDirection.Ascending));

        Assert.Equal([wood.Id, stone.Id], gatheredTasks.Select(task => task.Id));
        Assert.Equal([stone.Id], descriptionMatch.Select(task => task.Id));
        Assert.DoesNotContain(gatheredTasks, task => task.Id == shelter.Id);
    }

    [Fact]
    public void Query_rejects_unsupported_criteria_values()
    {
        var manager = new TaskManager();

        Assert.Throws<ArgumentOutOfRangeException>(() => manager.Query(new TaskQuery(
            SortField: (TaskSortField)999)));
    }

    [Fact]
    public void A_clock_that_was_set_back_does_not_block_changes()
    {
        var manager = new TaskManager();
        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Normal), Timestamp(10));

        var edited = manager.Rename(task.Id, "Gather more resin", Timestamp(5));

        Assert.Equal("Gather more resin", edited.Title);
        Assert.Equal(Timestamp(10), edited.ModifiedAt);
        Assert.Equal(EmberTaskStatus.Completed, manager.Complete(task.Id, Timestamp(5)).Status);
    }

    [Fact]
    public void Changing_one_field_keeps_a_newer_value_of_the_other_field()
    {
        var manager = new TaskManager();
        var task = manager.Create(Draft("Gather resin", TaskCategories.Gathering, TaskPriority.Normal, "Near the base"), Timestamp(0));

        manager.Rename(task.Id, "Gather more resin", Timestamp(1));
        var result = manager.ChangePriority(task.Id, TaskPriority.High, Timestamp(2));

        Assert.Equal("Gather more resin", result.Title);
        Assert.Equal(TaskPriority.High, result.Priority);
        Assert.Equal("Near the base", result.Description);
    }

    [Fact]
    public void A_full_collection_refuses_new_tasks_but_keeps_restored_ones()
    {
        var source = new TaskManager();

        for (var index = 0; index < 3; index++)
        {
            source.Create(Draft($"Task {index}", TaskCategories.Other, TaskPriority.Normal), Timestamp(index));
        }

        var limited = new TaskManager(maximumTaskCount: 2);
        limited.ReplaceAll(source.Snapshot());

        var exception = Assert.Throws<TaskRefusedException>(
            () => limited.Create(Draft("One more", TaskCategories.Other, TaskPriority.Normal), Timestamp(5)));

        Assert.Equal(TaskRefusal.LimitReached, exception.Refusal);
        Assert.Equal(3, limited.Snapshot().Count);
    }

    private static TaskDraft Draft(
        string title,
        TaskCategoryId category,
        TaskPriority priority,
        string? description = null)
    {
        return new TaskDraft(title, description, category, priority);
    }

    private static DateTimeOffset Timestamp(int minutes)
    {
        return new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero).AddMinutes(minutes);
    }
}
