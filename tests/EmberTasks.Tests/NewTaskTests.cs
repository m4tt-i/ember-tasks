using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class NewTaskTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false, false, 1)]
    [InlineData(true, false, 10)]
    [InlineData(true, true, 100)]
    [InlineData(false, true, 0)]
    public void The_held_key_and_the_mouse_button_choose_the_step(bool isModifierHeld, bool isRightClick, int expected) =>
        Assert.Equal(expected, LocalTasksWindow.GetCraftsStep(isModifierHeld, isRightClick));

    [Fact]
    public void Completed_tasks_are_removed_only_after_a_second_separate_click()
    {
        var confirmation = new RemovalConfirmation();

        Assert.False(confirmation.Click(3, 1000));
        Assert.True(confirmation.IsAsking(3, 1000));
        Assert.False(confirmation.Click(3, 1000 + RemovalConfirmation.GuardMilliseconds - 1));
        Assert.True(confirmation.Click(3, 1000 + RemovalConfirmation.GuardMilliseconds));
        Assert.False(confirmation.IsAsking(3, 2000));
    }

    [Fact]
    public void The_question_ends_after_a_while_with_another_number_or_when_the_window_closes()
    {
        var confirmation = new RemovalConfirmation();
        confirmation.Click(3, 0);

        Assert.False(confirmation.IsAsking(4, 1000));
        Assert.False(confirmation.IsAsking(3, RemovalConfirmation.TimeoutMilliseconds + 1));
        Assert.False(confirmation.Click(4, 1000));

        confirmation.Reset();
        Assert.False(confirmation.Click(4, 2000));
    }

    [Fact]
    public void Removing_several_tasks_skips_those_that_are_already_gone()
    {
        var manager = new TaskManager();
        var kept = manager.Create(CreateDraft("Kept"), Now);
        var first = manager.Create(CreateDraft("First"), Now);
        var gone = manager.Create(CreateDraft("Gone"), Now);
        manager.Delete(gone.Id);

        LocalTasksWindow.DeleteExisting(manager, [gone.Id, first.Id]);

        Assert.Equal([kept.Id], manager.Snapshot().Select(task => task.Id));
    }

    [Fact]
    public void Only_the_new_server_task_with_the_title_is_pinned()
    {
        var known = CreateServerTask("Gather wood");
        var other = CreateServerTask("Gather stone");
        var pinned = CreateServerTask("Gather wood");
        var created = CreateServerTask("Gather wood");
        var knownIds = new HashSet<Guid> { known.Id };

        Assert.Equal(created, LocalTasksWindow.FindNewTaskToPin([known, other, pinned, created], "Gather wood", knownIds, id => id == pinned.Id));
        Assert.Null(LocalTasksWindow.FindNewTaskToPin([known, other], "Gather wood", knownIds, _ => false));
    }

    private static ServerTaskSnapshotTask CreateServerTask(string title) =>
        new(Guid.NewGuid(), title, null, TaskCategories.Other.Value, TaskPriority.Normal, EmberTaskStatus.Open, Now, Now);

    private static TaskDraft CreateDraft(string title) => new(title, null, TaskCategories.Other, TaskPriority.Normal);
}
