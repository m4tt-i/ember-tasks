using EmberTasks.Core.Tasks;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskListFilterTests
{
    private readonly TaskListFilter filter = new();

    [Fact]
    public void Without_a_choice_every_task_is_shown()
    {
        Assert.False(filter.IsActive);
        Assert.True(filter.Shows(Guid.NewGuid(), "Task", TaskPriority.Low, isCompleted: true));
    }

    [Fact]
    public void Several_priorities_can_be_chosen_and_removed_again()
    {
        filter.Toggle(TaskPriority.High);
        Assert.True(Shows(TaskPriority.High));
        Assert.False(Shows(TaskPriority.Normal));

        filter.Toggle(TaskPriority.Normal);
        Assert.True(Shows(TaskPriority.Normal));
        Assert.False(Shows(TaskPriority.Low));

        filter.Toggle(TaskPriority.High);
        filter.Toggle(TaskPriority.Normal);
        Assert.False(filter.IsActive);
    }

    [Fact]
    public void Open_only_and_a_priority_apply_together()
    {
        filter.OpenOnly = true;
        filter.Toggle(TaskPriority.High);

        Assert.True(Shows(TaskPriority.High));
        Assert.False(Shows(TaskPriority.High, isCompleted: true));
        Assert.False(Shows(TaskPriority.Low));
    }

    [Fact]
    public void A_shown_task_stays_after_a_change_until_the_filter_restarts()
    {
        var id = Guid.NewGuid();
        filter.OpenOnly = true;
        Assert.True(filter.Shows(id, "Task", TaskPriority.High, isCompleted: false));
        Assert.True(filter.Shows(id, "Task", TaskPriority.High, isCompleted: true));

        // Setting the same value in every frame must not restart the filter.
        filter.OpenOnly = true;
        Assert.True(filter.Shows(id, "Task", TaskPriority.High, isCompleted: true));

        filter.Restart();
        Assert.False(filter.Shows(id, "Task", TaskPriority.High, isCompleted: true));
    }

    [Fact]
    public void A_new_task_is_shown_although_an_older_one_with_the_same_title_stays_hidden()
    {
        var olderId = Guid.NewGuid();
        filter.Toggle(TaskPriority.High);
        Assert.False(filter.Shows(olderId, "Gather resin", TaskPriority.Normal, isCompleted: false));

        filter.ExpectNewTask(" Gather resin ");

        Assert.False(filter.Shows(olderId, "Gather resin", TaskPriority.Normal, isCompleted: false));
        var newId = Guid.NewGuid();
        Assert.True(filter.Shows(newId, "Gather resin", TaskPriority.Normal, isCompleted: false));
        Assert.True(filter.Shows(newId, "Gather resin", TaskPriority.Normal, isCompleted: false));
        Assert.False(Shows(TaskPriority.Normal, title: "Gather resin"));
    }

    private bool Shows(TaskPriority priority, bool isCompleted = false, string title = "Task") =>
        filter.Shows(Guid.NewGuid(), title, priority, isCompleted);

    [Fact]
    public void Chosen_priorities_have_no_effect_while_priorities_are_turned_off()
    {
        var filter = new TaskListFilter();
        filter.Toggle(TaskPriority.High);
        filter.IgnoresPriorities = true;

        Assert.False(filter.IsActive);
        Assert.True(filter.Shows(Guid.NewGuid(), "Task", TaskPriority.Low, false));

        filter.IgnoresPriorities = false;

        Assert.False(filter.Shows(Guid.NewGuid(), "Task", TaskPriority.Low, false));
    }
}
