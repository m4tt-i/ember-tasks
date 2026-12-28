using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudDockTests
{
    [Fact]
    public void Recipes_follow_the_tasks_with_one_common_margin()
    {
        var dock = HudDock.Create(tasksHeight: 120, recipesHeight: 90);

        Assert.Equal(120 - PinnedTasksLayout.Padding, dock.RecipesTop);
        Assert.Equal(dock.RecipesTop + 90, dock.Height);
    }

    [Fact]
    public void A_single_part_has_the_sheet_for_itself()
    {
        Assert.Equal(new HudDock(0, 90), HudDock.Create(tasksHeight: 0, recipesHeight: 90));
        Assert.Equal(120, HudDock.Create(tasksHeight: 120, recipesHeight: 0).Height);
        Assert.Equal(0, HudDock.Create(tasksHeight: 0, recipesHeight: 0).Height);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(80)]
    [InlineData(200)]
    [InlineData(PinnedTasksLayout.PanelHeight)]
    public void Recipes_that_use_their_space_stay_inside_the_panel(float tasksHeight)
    {
        var space = HudDock.GetRecipeSpace(tasksHeight);

        Assert.InRange(space, RecipesLayout.SmallestSpace, RecipesLayout.LargestSpace);
        Assert.True(HudDock.Create(tasksHeight, space).Height <= HudDock.PanelHeight + 0.01f);
    }

    [Fact]
    public void The_position_still_refers_to_the_middle_of_the_former_task_panel() =>
        Assert.Equal(PinnedTasksLayout.PanelHeight / 2, HudDock.PivotY * HudDock.PanelHeight, 0.01f);
}
