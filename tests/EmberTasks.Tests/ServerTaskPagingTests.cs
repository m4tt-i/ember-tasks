using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ServerTaskPagingTests
{
    [Fact]
    public void Assembler_collects_every_task_when_the_scopes_need_different_page_counts()
    {
        var personal = CreateTasks(250);
        var shared = CreateTasks(3);
        var assembler = new ServerTaskSnapshotAssembler();
        var requests = 0;

        while (!assembler.IsComplete)
        {
            Assert.True(++requests <= 10, "The assembler did not finish.");
            assembler.Add(
                ServerTaskSnapshotPage.Create(personal, assembler.PersonalOffset),
                ServerTaskSnapshotPage.Create(shared, assembler.SharedOffset));
        }

        Assert.Equal(personal.Select(task => task.Id.Value), assembler.Personal.Tasks.Select(task => task.Id));
        Assert.Equal(shared.Select(task => task.Id.Value), assembler.Shared.Tasks.Select(task => task.Id));
        Assert.False(assembler.Personal.HasMore);
    }

    [Fact]
    public void Assembler_ignores_a_task_that_moved_onto_the_next_page()
    {
        var tasks = CreateTasks(3).Select(ServerTaskSnapshotTask.From).ToArray();
        var assembler = new ServerTaskSnapshotAssembler();

        assembler.Add(new ServerTaskSnapshotPage(true, true, [tasks[0], tasks[1]]), ServerTaskSnapshotPage.Unavailable);
        assembler.Add(new ServerTaskSnapshotPage(true, false, [tasks[1], tasks[2]]), ServerTaskSnapshotPage.Unavailable);

        Assert.True(assembler.IsComplete);
        Assert.Equal(tasks, assembler.Personal.Tasks);
    }

    [Fact]
    public void Assembler_drops_earlier_pages_when_access_is_lost()
    {
        var task = ServerTaskSnapshotTask.From(CreateTasks(1)[0]);
        var assembler = new ServerTaskSnapshotAssembler();

        assembler.Add(new ServerTaskSnapshotPage(true, true, [task]), ServerTaskSnapshotPage.Unavailable);
        assembler.Add(ServerTaskSnapshotPage.Unavailable, ServerTaskSnapshotPage.Unavailable);

        Assert.True(assembler.IsComplete);
        Assert.False(assembler.Personal.IsAvailable);
        Assert.Empty(assembler.Personal.Tasks);
    }

    [Fact]
    public void Assembler_stops_when_a_server_reports_more_tasks_but_sends_none()
    {
        var assembler = new ServerTaskSnapshotAssembler();

        assembler.Add(new ServerTaskSnapshotPage(true, true, []), new ServerTaskSnapshotPage(true, true, []));

        Assert.True(assembler.IsComplete);
    }

    [Fact]
    public void Pending_reply_becomes_overdue_only_while_a_request_is_outstanding()
    {
        var pending = new PendingServerReply();
        Assert.False(pending.IsOverdue(long.MaxValue));

        pending.Start(1_000);
        Assert.False(pending.IsOverdue(1_000 + PendingServerReply.TimeoutMilliseconds - 1));
        Assert.True(pending.IsOverdue(1_000 + PendingServerReply.TimeoutMilliseconds));

        pending.Clear();
        Assert.False(pending.IsOverdue(long.MaxValue));
    }

    [Fact]
    public void Title_length_check_matches_saving_and_keeps_unchanged_older_titles()
    {
        var allowed = new string('a', TaskModelValidation.MaximumTitleLength);
        var tooLong = allowed + "a";

        Assert.False(TaskModelValidation.IsTitleTooLong($" {allowed} "));
        Assert.True(TaskModelValidation.IsTitleTooLong(tooLong));
        Assert.False(TaskModelValidation.IsTitleTooLong(tooLong, unchangedTitle: tooLong));
        Assert.True(TaskModelValidation.IsTitleTooLong(tooLong + "b", unchangedTitle: tooLong));
    }

    private static List<EmberTask> CreateTasks(int count) =>
        Enumerable.Range(1, count)
            .Select(index => EmberTask.Create($"Task {index}", null, TaskCategories.Other, TaskPriority.Low, DateTimeOffset.UtcNow))
            .ToList();
}
