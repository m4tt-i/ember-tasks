using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudScrollTests
{
    private const int VisibleCount = 3;

    // Shows three entries at a time. The layout is the first one shown.
    private static int Fit(HudScroll scroll, int count, bool mayFillSpace = true) =>
        scroll.Fit(count, mayFillSpace, first => first, first => first + VisibleCount < count);

    [Fact]
    public void Scrolling_ends_when_the_last_entry_is_visible_and_the_place_stays()
    {
        var scroll = new HudScroll();
        Assert.Equal(0, Fit(scroll, 5));
        Assert.True(scroll.CanScroll);

        scroll.Move(1);
        Assert.True(scroll.HasRequest);
        Assert.Equal(1, Fit(scroll, 5));
        Assert.False(scroll.HasRequest);
        Assert.Equal(1, Fit(scroll, 5));

        scroll.Move(10);
        Assert.Equal(2, Fit(scroll, 5));
        scroll.Move(-1);
        Assert.Equal(1, Fit(scroll, 5));
        scroll.Move(-10);
        Assert.Equal(0, Fit(scroll, 5));
    }

    [Fact]
    public void The_wheel_belongs_to_the_game_while_everything_is_visible()
    {
        var scroll = new HudScroll();
        Fit(scroll, VisibleCount);

        Assert.False(scroll.CanScroll);
        scroll.Move(1);
        Assert.False(scroll.HasRequest);
        Assert.Equal(0, Fit(scroll, 0));
    }

    [Fact]
    public void Removed_entries_leave_no_empty_space_unless_the_pointer_is_shown()
    {
        var scroll = new HudScroll();
        Fit(scroll, 8);
        scroll.Move(5);
        Assert.Equal(5, Fit(scroll, 8));

        Assert.Equal(5, Fit(scroll, 7, mayFillSpace: false));
        Assert.Equal(4, Fit(scroll, 7));
        Assert.Equal(0, Fit(scroll, 2));
        Assert.False(scroll.CanScroll);
    }

    [Fact]
    public void A_hidden_hud_keeps_its_place_and_another_world_starts_at_the_top()
    {
        var scroll = new HudScroll();
        Fit(scroll, 5);
        scroll.Move(1);
        Fit(scroll, 5);

        scroll.Suspend();
        Assert.False(scroll.CanScroll);
        Assert.Equal(1, Fit(scroll, 5));

        scroll.Reset();
        Assert.Equal(0, Fit(scroll, 5));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_task_can_be_reached_and_scrolling_removes_the_uppermost_one(bool showsHeadings)
    {
        var tasks = Enumerable.Range(0, 12)
            .Select(index => new PinnedTask(Guid.NewGuid(), "A very long title that needs two lines", TaskPriority.Low, true,
                Scope: index % 2 == 0 ? PinnedTaskScope.World : PinnedTaskScope.Personal))
            .ToList();
        PinnedTasksLayout Create(int first) => PinnedTasksLayout.Create(tasks, line => line.Length <= 12, showsHeadings, null, first);

        var seen = new HashSet<Guid>();

        for (var first = 0; first < tasks.Count; first++)
        {
            var layout = Create(first);
            seen.UnionWith(layout.Rows.Select(row => row.Task.Id));

            Assert.Equal(tasks.Count, layout.HiddenAbove + layout.Rows.Count + layout.HiddenTaskCount);
            Assert.True(layout.Height <= PinnedTasksLayout.PanelHeight, $"First {first}, height {layout.Height}");
            Assert.All(layout.Rows.Zip(layout.Rows.Skip(1)), pair => Assert.True(pair.First.Top + pair.First.Height < pair.Second.Top));
            Assert.Equal(layout.Headings.Count, layout.Headings.Select(heading => (heading.Scope, heading.Occurrence)).Distinct().Count());

            if (first + 1 < tasks.Count)
            {
                var next = Create(first + 1).Rows.Select(row => row.Task);
                Assert.Equal(layout.Rows.Skip(1).Select(row => row.Task), next.Take(layout.Rows.Count - 1));
            }
        }

        Assert.Equal(tasks.Count, seen.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_note_above_recipes_takes_one_line_of_their_space(bool showsHeadings)
    {
        var items = Enumerable.Range(0, 20)
            .Select(_ => new RecipeHudItem(Guid.NewGuid(), "Torch", 1, true, [new("Wood", "1 / 2", false)]))
            .ToList();
        RecipesLayout Create(int hiddenAbove) => RecipesLayout.Create(items, _ => 0, _ => 0, 160, showsHeadings: showsHeadings, hiddenAbove: hiddenAbove);

        var (plain, scrolled) = (Create(0), Create(3));

        Assert.Equal(plain.Rows[0].Top + PinnedTasksLayout.LineHeight, scrolled.Rows[0].Top);
        Assert.Equal(3, scrolled.HiddenAbove);
        Assert.True(scrolled.HidesEntries);
        Assert.True(scrolled.Height <= RecipesLayout.SmallestSpace);
    }
}
