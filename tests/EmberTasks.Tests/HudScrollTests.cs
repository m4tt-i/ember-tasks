using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudScrollTests
{
    private const int VisibleCount = 3;

    private static readonly Guid[] Entries = [.. Enumerable.Range(1, 9).Select(index => new Guid(index, 0, 0, new byte[8]))];

    // Shows three entries at a time. The layout is the first one shown.
    private static int Fit(HudScroll scroll, int count, bool isSelecting = true) => Fit(scroll, Entries[..count], isSelecting);

    private static int Fit(HudScroll scroll, Guid[] entries, bool isSelecting = true) => Fit(scroll, entries, isSelecting, !isSelecting);

    // A pointer selects nothing, but nothing may move below it either.
    private static int FitWithPointer(HudScroll scroll, int count) => Fit(scroll, Entries[..count], isSelecting: false, mayFillSpace: false);

    private static int Fit(HudScroll scroll, Guid[] entries, bool isSelecting, bool mayFillSpace) => scroll.Fit(
        entries,
        isSelecting,
        mayFillSpace,
        first => first,
        (first, id) => entries.Skip(first).Take(VisibleCount).Contains(id),
        first => first + VisibleCount < entries.Length);

    [Fact]
    public void The_hud_scrolls_only_when_the_selection_leaves_it_and_the_place_stays()
    {
        var scroll = new HudScroll();
        Assert.Equal(0, Fit(scroll, 5));
        Assert.Equal(Entries[0], scroll.SelectedId);
        Assert.True(scroll.HidesEntries);

        scroll.Move(2);
        Assert.True(scroll.HasRequest);
        Assert.Equal(0, Fit(scroll, 5));
        Assert.False(scroll.HasRequest);
        Assert.Equal(Entries[2], scroll.SelectedId);

        scroll.Move(1);
        Assert.Equal(1, Fit(scroll, 5));
        scroll.Move(10);
        Assert.Equal(2, Fit(scroll, 5));
        Assert.Equal(Entries[4], scroll.SelectedId);

        // The key is released and held again: the HUD stays, and its first visible entry is selected.
        scroll.ClearSelection();
        Assert.Equal(2, Fit(scroll, 5, isSelecting: false));
        Assert.Null(scroll.SelectedId);
        Assert.Equal(2, Fit(scroll, 5));
        Assert.Equal(Entries[2], scroll.SelectedId);

        scroll.Move(-10);
        Assert.Equal(0, Fit(scroll, 5));
        Assert.Equal(Entries[0], scroll.SelectedId);
    }

    [Fact]
    public void The_wheel_moves_the_whole_list_and_selects_nothing()
    {
        var scroll = new HudScroll();
        scroll.Scroll(1);
        Assert.True(scroll.HasRequest);
        Assert.Equal(1, FitWithPointer(scroll, 5));
        Assert.False(scroll.HasRequest);
        Assert.Null(scroll.SelectedId);

        scroll.Scroll(10);
        Assert.Equal(2, FitWithPointer(scroll, 5));
        scroll.Scroll(-1);
        Assert.Equal(1, FitWithPointer(scroll, 5));
        scroll.Scroll(-10);
        Assert.Equal(0, FitWithPointer(scroll, 5));

        // Everything is visible, so there is nothing to scroll.
        scroll.Scroll(1);
        Assert.Equal(0, FitWithPointer(scroll, VisibleCount));
    }

    [Fact]
    public void The_wheel_keeps_the_selected_entry_while_it_is_visible()
    {
        var scroll = new HudScroll();
        scroll.Move(2);
        Fit(scroll, 9);

        scroll.Scroll(1);
        Assert.Equal(1, Fit(scroll, 9));
        Assert.Equal(Entries[2], scroll.SelectedId);

        // Out of view, the nearest visible entry takes its place, above as well as below.
        scroll.Scroll(4);
        Assert.Equal(5, Fit(scroll, 9));
        Assert.Equal(Entries[5], scroll.SelectedId);
        scroll.Scroll(-4);
        Assert.Equal(1, Fit(scroll, 9));
        Assert.Equal(Entries[3], scroll.SelectedId);
    }

    [Fact]
    public void Below_the_last_entry_going_down_uncovers_what_did_not_fit()
    {
        var scroll = new HudScroll();

        // All three entries are visible, but the last one hides ingredients until it stands alone.
        int FitTall() => scroll.Fit(Entries[..3], true, false, first => first, (_, _) => true, first => first < 2);

        scroll.Move(2);
        Assert.Equal(0, FitTall());
        scroll.Move(1);
        Assert.Equal(1, FitTall());
        scroll.Move(5);
        Assert.Equal(2, FitTall());
        Assert.Equal(Entries[2], scroll.SelectedId);
    }

    [Fact]
    public void The_selection_follows_its_entry_and_moves_to_the_neighbour_when_it_is_gone()
    {
        var scroll = new HudScroll();
        scroll.Move(1);
        Fit(scroll, 3);

        Fit(scroll, [Entries[1], Entries[0], Entries[2]]);
        Assert.Equal(Entries[1], scroll.SelectedId);

        Fit(scroll, [Entries[0], Entries[2]]);
        Assert.Equal(Entries[0], scroll.SelectedId);

        Fit(scroll, []);
        Assert.Null(scroll.SelectedId);
    }

    [Fact]
    public void Removed_entries_leave_no_empty_space_once_the_key_is_released()
    {
        var scroll = new HudScroll();
        scroll.Move(7);
        Assert.Equal(5, Fit(scroll, 8));

        Assert.Equal(5, Fit(scroll, 7));
        Assert.Equal(4, Fit(scroll, 7, isSelecting: false));
        Assert.Equal(0, Fit(scroll, 2, isSelecting: false));
        Assert.False(scroll.HidesEntries);
    }

    [Fact]
    public void A_hidden_hud_keeps_its_place_and_another_world_starts_at_the_top()
    {
        var scroll = new HudScroll();
        scroll.Move(3);
        Assert.Equal(1, Fit(scroll, 5));

        scroll.Suspend();
        Assert.False(scroll.HidesEntries);
        Assert.Equal(1, Fit(scroll, 5, isSelecting: false));

        scroll.Reset();
        Assert.Equal(0, Fit(scroll, 5, isSelecting: false));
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
