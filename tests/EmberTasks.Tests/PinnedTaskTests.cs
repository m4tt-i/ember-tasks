using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PinnedTaskTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"ember-tasks-pins-{Guid.NewGuid():N}");

    private string PinFile => Path.Combine(directory, "pinned-tasks.json");

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Pins_survive_a_restart_and_can_be_removed()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var store = new PinnedTaskStore(directory);
        store.Toggle(first);
        store.Toggle(second);

        var reloaded = new PinnedTaskStore(directory);
        Assert.Equal([first, second], reloaded.PinnedIds);

        reloaded.Toggle(first);
        Assert.False(reloaded.IsPinned(first));
        Assert.Equal([second], new PinnedTaskStore(directory).PinnedIds);
    }

    [Fact]
    public void A_damaged_pin_file_is_kept_beside_the_new_one()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(PinFile, "not json");

        var store = new PinnedTaskStore(directory);
        Assert.Empty(store.PinnedIds);
        Assert.Equal("not json", File.ReadAllText(PinFile));

        store.Toggle(Guid.NewGuid());

        Assert.Equal("not json", File.ReadAllText(PinFile + ".unreadable"));
        Assert.Single(new PinnedTaskStore(directory).PinnedIds);
    }

    [Fact]
    public void A_failed_save_keeps_the_previous_pins()
    {
        // A file in place of the directory makes every save fail.
        File.WriteAllText(directory, string.Empty);

        try
        {
            var store = new PinnedTaskStore(directory);
            var exception = Assert.Throws<TaskRefusedException>(() => store.Toggle(Guid.NewGuid()));

            Assert.Equal(TaskRefusal.StorageFailed, exception.Refusal);
            Assert.Empty(store.PinnedIds);
        }
        finally
        {
            File.Delete(directory);
        }
    }

    [Fact]
    public void The_oldest_pins_are_forgotten_beyond_the_limit()
    {
        var ids = Enumerable.Range(0, PinnedTaskStore.MaximumPins).Select(_ => Guid.NewGuid()).ToList();
        Directory.CreateDirectory(directory);
        File.WriteAllText(PinFile, System.Text.Json.JsonSerializer.Serialize(ids));
        var store = new PinnedTaskStore(directory);
        var newest = Guid.NewGuid();

        store.Toggle(newest);

        Assert.Equal(PinnedTaskStore.MaximumPins, store.PinnedIds.Count);
        Assert.False(store.IsPinned(ids[0]));
        Assert.True(store.IsPinned(newest));
    }

    [Fact]
    public void Only_open_pinned_tasks_are_selected_by_priority_and_pin_order()
    {
        var normalFirst = Task("Normal first", TaskPriority.Normal);
        var normalSecond = Task("Normal second", TaskPriority.Normal);
        var high = Task("High", TaskPriority.High);
        var completed = Task("Completed", TaskPriority.High) with { IsOpen = false };
        var notPinned = Task("Not pinned", TaskPriority.High);

        var selected = PinnedTask.Select(
            [normalSecond, notPinned, completed, high, normalFirst],
            [normalFirst.Id, Guid.NewGuid(), normalSecond.Id, completed.Id, high.Id]);

        Assert.Equal([high, normalFirst, normalSecond], selected);
    }

    [Fact]
    public void The_largest_layout_fits_the_panel_and_counts_hidden_tasks()
    {
        var tasks = Enumerable.Range(0, 8)
            .Select(index => Task("A very long title that needs far more than two lines", TaskPriority.Low) with
            {
                Scope = index % 2 == 0 ? PinnedTaskScope.Shared : PinnedTaskScope.Personal
            })
            .ToList();

        var layout = PinnedTasksLayout.Create(tasks, line => line.Length <= 12);

        Assert.Equal(PinnedTasksLayout.MaximumTasks, layout.Rows.Count);
        Assert.Equal(3, layout.HiddenTaskCount);
        Assert.True(layout.Height <= PinnedTasksLayout.PanelHeight, $"Height {layout.Height}");
        Assert.All(layout.Rows, row =>
        {
            Assert.Equal(PinnedTasksLayout.MaximumLinesPerTask, row.Lines.Count);
            Assert.All(row.Lines, line => Assert.True(line.Length <= 12, line));
            Assert.EndsWith("...", row.Lines[^1]);
        });
    }

    [Fact]
    public void A_task_ticked_off_on_the_hud_keeps_its_place()
    {
        var first = Task("First", TaskPriority.Normal) with { IsOpen = false };
        var second = Task("Second", TaskPriority.Normal);
        Guid[] pins = [first.Id, second.Id];

        Assert.Equal([first, second], PinnedTask.Select([second, first], pins, new HashSet<Guid> { first.Id }));
        Assert.Equal([second], PinnedTask.Select([second, first], pins, new HashSet<Guid>()));
    }

    [Fact]
    public void Click_areas_do_not_overlap_and_stay_inside_the_panel()
    {
        var tasks = Enumerable.Range(0, 5).Select(index => Task(new string('a', 5 + (index * 9)), TaskPriority.Low)).ToList();
        var layout = PinnedTasksLayout.Create(tasks, line => line.Length <= 12);

        Assert.All(layout.Rows.Zip(layout.Rows.Skip(1)), pair =>
            Assert.Equal(pair.First.Top + pair.First.Height + PinnedTasksLayout.RowGap, pair.Second.Top));
        Assert.True(layout.Rows[^1].Top + layout.Rows[^1].Height + PinnedTasksLayout.RowGap <= layout.Height);
    }

    [Fact]
    public void Tasks_are_grouped_after_choosing_the_most_important_ones()
    {
        var world = Enumerable.Range(0, 5)
            .Select(index => Task($"World {index}", TaskPriority.High) with { Scope = PinnedTaskScope.World })
            .ToList();
        var personal = Task("Personal", TaskPriority.High);

        var layout = PinnedTasksLayout.Create([world[0], personal, .. world.Skip(1)], _ => true);

        Assert.Equal([PinnedTaskScope.Personal, PinnedTaskScope.World], layout.Headings.Select(heading => heading.Scope));
        Assert.Equal([personal, .. world.Take(4)], layout.Rows.Select(row => row.Task));
        Assert.Equal(1, layout.HiddenTaskCount);
        Assert.True(layout.Headings[1].Top >= layout.Rows[0].Top + layout.Rows[0].Height);
        Assert.Equal(layout.Headings[1].Top + PinnedTasksLayout.ScopeHeadingHeight, layout.Rows[1].Top);
    }

    [Fact]
    public void Without_headings_only_a_line_separates_the_groups()
    {
        var personal = Task("Personal", TaskPriority.High);
        var world = Task("World", TaskPriority.High) with { Scope = PinnedTaskScope.World };

        var layout = PinnedTasksLayout.Create([personal, world], _ => true, showsHeadings: false);

        var line = Assert.Single(layout.Headings);
        var (first, second) = (layout.Rows[0], layout.Rows[1]);
        Assert.Equal(PinnedTasksLayout.Padding, first.Top);
        Assert.Equal(first.Top + first.Height + PinnedTasksLayout.RowGap + PinnedTasksLayout.SeparatorHeight, second.Top);
        Assert.Equal((first.Top + first.Height + second.Top) / 2, line.Top, 0.01f);
        Assert.Equal(40, PinnedTasksLayout.Create([personal, world], _ => true).Height - layout.Height);
        Assert.Empty(PinnedTasksLayout.Create([world], _ => true, showsHeadings: false).Headings);
    }

    [Fact]
    public void Titles_leave_space_for_the_people_of_shared_tasks()
    {
        var own = Task("Gather more resin", TaskPriority.Low);
        var shared = own with { Id = Guid.NewGuid(), IsShared = true };

        var rows = PinnedTasksLayout.Create([own, shared], line => line.Length <= 17, false, line => line.Length <= 12).Rows;

        Assert.Equal([1, 2], rows.Select(row => row.Lines.Count));
        Assert.True((own with { Scope = PinnedTaskScope.Shared }).BelongsToEveryone);
        Assert.False(own.BelongsToEveryone);
    }

    [Fact]
    public void A_short_title_stays_unchanged()
    {
        var layout = PinnedTasksLayout.Create([Task("Gather resin", TaskPriority.Low)], line => line.Length <= 12);

        Assert.Equal(["Gather resin"], Assert.Single(layout.Rows).Lines);
        Assert.Equal(0, layout.HiddenTaskCount);
    }

    private static PinnedTask Task(string title, TaskPriority priority) => new(Guid.NewGuid(), title, priority, true);
}
