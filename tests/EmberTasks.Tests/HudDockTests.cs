using EmberTasks.Configuration;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudDockTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(200)]
    public void A_scrolled_sheet_keeps_the_height_of_the_beginning(float tasksHeight)
    {
        foreach (var showsHeadings in new[] { true, false })
        {
            var space = HudDock.GetScrolledRecipeSpace(tasksHeight, 640, showsHeadings);
            Assert.Equal(640, HudDock.Create(tasksHeight, space, showsHeadings).Height, 0.01f);
        }
    }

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

    [Theory]
    [InlineData(0.8f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void Another_text_size_keeps_tasks_and_recipes_inside_the_panel(float textScale)
    {
        foreach (var tasksHeight in new[] { 0, 80, 200, PinnedTasksLayout.PanelHeight })
        {
            var space = HudDock.GetRecipeSpace(tasksHeight, textScale);

            Assert.True(HudDock.Create(tasksHeight, space).Height * textScale <= HudDock.PanelHeight + 0.01f, $"Tasks {tasksHeight}");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5f)]
    public void Without_headings_the_recipes_move_up_to_the_line_and_stay_inside_the_panel(float textScale)
    {
        const float tasksHeight = 120;
        const float lastTaskEnd = tasksHeight - PinnedTasksLayout.Padding - PinnedTasksLayout.RowGap;

        var dock = HudDock.Create(tasksHeight, 90, showsHeadings: false);
        var space = HudDock.GetRecipeSpace(tasksHeight, textScale, showsHeadings: false);

        // The gap is the same as between two groups of tasks.
        Assert.Equal(PinnedTasksLayout.RowGap + PinnedTasksLayout.SeparatorHeight, dock.RecipesTop + PinnedTasksLayout.Padding - lastTaskEnd);
        Assert.True(HudDock.Create(tasksHeight, space, showsHeadings: false).Height * textScale <= HudDock.PanelHeight + 0.01f);
        Assert.Equal(0, HudDock.Create(0, 90, showsHeadings: false).RecipesTop);
    }

    [Fact]
    public void The_smallest_space_still_shows_one_recipe_and_the_note_about_others()
    {
        RecipeHudItem Item() => new(Guid.NewGuid(), "Name", 1, true, [new("Resin", "0 / 1", false)], IsFolded: true);

        var layout = RecipesLayout.Create([Item(), Item(), Item()], _ => 0, _ => 0, 100, RecipesLayout.SpaceForOneName);

        Assert.Single(layout.Rows);
        Assert.Equal(2, layout.HiddenRecipeCount);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0.8f, 0)]
    [InlineData(0.4f, 0.5f)]
    [InlineData(0, 1)]
    public void A_fainter_background_strengthens_the_outline(float opacity, float strength) =>
        Assert.Equal(strength, HudCanvas.GetOutlineStrength(opacity), 0.01f);

    [Theory]
    [InlineData(HudBackground.Parchment, 1)]
    [InlineData(HudBackground.Black, 0.2f)]
    public void Only_the_black_background_can_fade_out(HudBackground background, float opacity) =>
        Assert.Equal(opacity, HudCanvas.GetSheetOpacity(background, 0.2f));

    [Fact]
    public void The_default_background_is_faint_black_with_normal_texts()
    {
        var settings = new HudSettings();

        Assert.Equal(HudBackground.Black, settings.HudBackground);
        Assert.Equal(35, settings.HudParchmentOpacity);
        Assert.False(HudCanvas.IsClearAt(settings.HudParchmentOpacity / 100f));
    }

    [Fact]
    public void Texts_become_clear_only_below_thirty_percent()
    {
        Assert.True(HudCanvas.IsClearAt(0));
        Assert.True(HudCanvas.IsClearAt(25 / 100f));
        Assert.False(HudCanvas.IsClearAt(30 / 100f));
        Assert.Equal(1, HudCanvas.GetOutlineStrength(25 / 100f));
    }

    [Fact]
    public void A_soft_background_is_solid_behind_the_texts()
    {
        const float outside = ParchmentStyle.SoftLeftOutside;
        const float inside = ParchmentStyle.SoftLeftInside;
        var edges = ParchmentStyle.CreateSoftEdges(1000, 1330, outside, 30, inside, 15);

        Assert.Equal([1000 - outside, 1000 + inside, 1315, 1360], edges);

        // The edge begins below the marks. The titles stand on the solid part.
        Assert.True(inside <= PinnedTasksLayout.SidePadding + PinnedTasksHud.MarksWidth);

        // A sheet that has just appeared is lower than both edges.
        var low = ParchmentStyle.CreateSoftEdges(100, 110, 16, 16, 12, 12);
        Assert.Equal(low.Order(), low);
    }

    [Fact]
    public void Larger_text_leaves_less_width_for_a_line()
    {
        Assert.Equal(258, PinnedTasksLayout.GetTextWidth(1));
        Assert.Equal(148, PinnedTasksLayout.GetTextWidth(1.5f), 0.01f);
    }

    [Fact]
    public void The_position_still_refers_to_the_middle_of_the_former_task_panel() =>
        Assert.Equal(PinnedTasksLayout.PanelHeight / 2, HudDock.PivotY * HudDock.PanelHeight, 0.01f);
}
