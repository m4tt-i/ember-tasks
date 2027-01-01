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
    public void Scrolling_removes_only_the_uppermost_task_until_all_were_shown(bool showsHeadings)
    {
        const float sheetHeight = 320;
        var tasks = PinnedTasksLayout.Order(CreateTasks(12));
        PinnedTasksLayout Create(int first) => PinnedTasksLayout.CreateScrolled(tasks, first, sheetHeight, 2, line => line.Length <= 12, showsHeadings);

        for (var first = 0; first < tasks.Count; first++)
        {
            var layout = Create(first);
            var isEnd = first + layout.Rows.Count == tasks.Count;

            // The rows are exactly those that follow, so none is skipped, and every list has one heading at most.
            Assert.Equal(tasks.Skip(first).Take(layout.Rows.Count), layout.Rows.Select(row => row.Task));
            Assert.Equal(isEnd ? 0 : tasks.Count - first - layout.Rows.Count + 2, layout.HiddenCount);
            Assert.True(isEnd ? layout.Height <= sheetHeight : layout.Height == sheetHeight, $"First {first}, height {layout.Height}");
            Assert.All(layout.Rows.Zip(layout.Rows.Skip(1)), pair => Assert.True(pair.First.Top + pair.First.Height < pair.Second.Top));
            Assert.Equal(layout.Headings.Count, layout.Headings.Select(heading => heading.Scope).Distinct().Count());

            // Scrolling down must never move an entry down.
            if (first + 1 < tasks.Count)
            {
                var next = Create(first + 1);
                Assert.All(layout.Rows.Skip(1).Zip(next.Rows), pair => Assert.True(pair.Second.Top < pair.First.Top));
            }
        }
    }

    [Fact]
    public void The_whole_list_begins_with_the_first_task_of_the_overview()
    {
        // The list that comes first in general has no task among the most important ones.
        var tasks = CreateTasks(7, index => index < 5 ? PinnedTaskScope.World : PinnedTaskScope.Personal);

        var order = PinnedTasksLayout.Order(tasks);

        Assert.Equal(PinnedTasksLayout.Create(tasks, _ => true).Rows[0].Task, order[0]);
        Assert.Equal(tasks, order);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Scrolled_recipes_list_all_ingredients_and_only_the_last_one_is_cut_off(bool showsHeadings)
    {
        const float space = 300;
        var items = CreateRecipes(4, lineCount: 5);

        var layout = CreateScrolledRecipes(items, space, showsHeadings, hiddenAbove: 3);

        Assert.Equal(3, layout.HiddenAbove);
        Assert.Equal(2, layout.Rows.Count);
        Assert.Equal((5, 0), (layout.Rows[0].Lines.Count, layout.Rows[0].HiddenLineCount));
        Assert.InRange(layout.Rows[1].Lines.Count, 1, 4);
        Assert.Equal(5, layout.Rows[1].Lines.Count + layout.Rows[1].HiddenLineCount);
        Assert.True(layout.HidesEntries);
        Assert.Equal(space, layout.Height, 0.01f);

        // The last recipe fits completely, so the end is reached.
        Assert.False(CreateScrolledRecipes(items[3..], space, showsHeadings, hiddenAbove: 6).HidesEntries);
    }

    [Fact]
    public void After_the_release_a_scrolled_place_leaves_out_complete_ingredients_even_with_space()
    {
        var items = CreateRecipes(2, lineCount: 5);

        var layout = RecipesLayout.Create(items, _ => 0, _ => 0, 160, 600, hiddenAbove: 3, hidesComplete: true);

        Assert.Equal(3, layout.HiddenAbove);
        Assert.All(layout.Rows, row => Assert.Equal((2, 3), (row.Lines.Count, row.HiddenLineCount)));
        Assert.Equal(2, layout.Rows.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void After_the_release_a_scrolled_place_shows_few_tasks_from_the_same_one_on(bool showsHeadings)
    {
        var tasks = PinnedTasksLayout.Order(CreateTasks(12));

        for (var first = 1; first < tasks.Count; first++)
        {
            var layout = PinnedTasksLayout.CreateScrolledOverview(tasks, first, 320, line => line.Length <= 12, showsHeadings);

            Assert.Equal(tasks.Skip(first).Take(layout.Rows.Count), layout.Rows.Select(row => row.Task));
            Assert.InRange(layout.Rows.Count, 1, PinnedTasksLayout.MaximumTasks);
            Assert.Equal(tasks.Count, layout.HiddenAbove + layout.Rows.Count + layout.HiddenCount);
            Assert.True(layout.Height <= 320);
        }
    }

    [Fact]
    public void Without_space_for_a_recipe_only_the_top_of_the_sheet_shows_one()
    {
        var items = CreateRecipes(2, lineCount: 5);

        Assert.Same(RecipesLayout.Empty, CreateScrolledRecipes(items, 60, true, hiddenAbove: 0, isBelowTasks: true));
        Assert.Equal(5, Assert.Single(CreateScrolledRecipes(items, 60, true, hiddenAbove: 4).Rows).HiddenLineCount);
        Assert.Single(CreateScrolledRecipes(items, 60, true, hiddenAbove: 0).Rows);
    }

    private static RecipesLayout CreateScrolledRecipes(IReadOnlyList<RecipeHudItem> items, float space, bool showsHeadings, int hiddenAbove, bool isBelowTasks = false) =>
        RecipesLayout.CreateScrolled(items, _ => 0, _ => 0, 160, space, showsHeadings, hiddenAbove, isBelowTasks);

    // Every second ingredient is complete, which the overview could leave out.
    private static RecipeHudItem[] CreateRecipes(int count, int lineCount) =>
    [
        .. Enumerable.Range(0, count).Select(_ => new RecipeHudItem(
            Guid.NewGuid(), "Torch", 1, true, [.. Enumerable.Range(0, lineCount).Select(line => new RecipeHudLine("Wood", "1 / 2", line % 2 == 0))]))
    ];

    private static PinnedTask[] CreateTasks(int count, Func<int, PinnedTaskScope>? getScope = null) =>
    [
        .. Enumerable.Range(0, count).Select(index => new PinnedTask(
            Guid.NewGuid(),
            "A very long title that needs two lines",
            TaskPriority.Low,
            true,
            Scope: getScope?.Invoke(index) ?? (index % 2 == 0 ? PinnedTaskScope.World : PinnedTaskScope.Personal)))
    ];
}
