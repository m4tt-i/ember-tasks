using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ServerTaskSnapshotTests
{
    [Fact]
    public void Snapshot_task_copies_the_server_task_fields_needed_by_a_remote_view()
    {
        var createdAt = new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.Zero);
        var task = EmberTask.Create(
            "Prepare the expedition",
            "Bring healing potions.",
            TaskCategories.Exploration,
            TaskPriority.High,
            createdAt);

        var snapshotTask = ServerTaskSnapshotTask.From(task);

        Assert.Equal(task.Id.Value, snapshotTask.Id);
        Assert.Equal("Prepare the expedition", snapshotTask.Title);
        Assert.Equal("Bring healing potions.", snapshotTask.Description);
        Assert.Equal("exploration", snapshotTask.CategoryId);
        Assert.Equal(TaskPriority.High, snapshotTask.Priority);
        Assert.Equal(EmberTaskStatus.Open, snapshotTask.Status);
        Assert.Equal(createdAt, snapshotTask.CreatedAt);
        Assert.Equal(createdAt, snapshotTask.ModifiedAt);
    }

    [Fact]
    public void Snapshot_page_reports_when_more_tasks_remain()
    {
        var tasks = Enumerable.Range(1, 101)
            .Select(index => EmberTask.Create(
                $"Task {index}",
                null,
                TaskCategories.Other,
                TaskPriority.Normal,
                DateTimeOffset.UtcNow))
            .ToArray();

        var page = ServerTaskSnapshotPage.Create(tasks, 0);

        Assert.True(page.IsAvailable);
        Assert.True(page.HasMore);
        Assert.NotEmpty(page.Tasks);
        Assert.True(page.Tasks.Length < tasks.Length);
    }
}
