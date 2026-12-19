using EmberTasks.Core.Tasks;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskCategoryCatalogTests
{
    [Fact]
    public void Custom_category_can_be_renamed_without_changing_its_identifier()
    {
        var catalog = new TaskCategoryCatalog();
        var created = catalog.Create("Expedition");

        var renamed = catalog.Rename(created.Id, "Exploration plan");

        Assert.Equal(created.Id, renamed.Id);
        Assert.Equal("Exploration plan", renamed.Name);
        Assert.Contains(catalog.Snapshot(), category => category.Id == created.Id && !category.IsBuiltIn);
    }

    [Fact]
    public void Category_cannot_be_deleted_while_a_task_uses_it()
    {
        var catalog = new TaskCategoryCatalog();
        var category = catalog.Create("Expedition");
        var task = EmberTask.Create("Prepare supplies", null, category.Id, TaskPriority.Normal, DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() => catalog.Delete(category.Id, [task]));
        Assert.Contains(catalog.CustomSnapshot(), existing => existing.Id == category.Id);
    }

    [Fact]
    public void Built_in_categories_cannot_be_renamed_or_deleted()
    {
        var catalog = new TaskCategoryCatalog();

        Assert.Throws<InvalidOperationException>(() => catalog.Rename(TaskCategories.Gathering, "Collecting"));
        Assert.Throws<InvalidOperationException>(() => catalog.Delete(TaskCategories.Gathering, []));
    }

    [Fact]
    public void Duplicate_category_names_are_rejected_without_regard_to_case()
    {
        var catalog = new TaskCategoryCatalog();
        catalog.Create("Expedition");

        Assert.Throws<ArgumentException>(() => catalog.Create(" expedition "));
    }
}
