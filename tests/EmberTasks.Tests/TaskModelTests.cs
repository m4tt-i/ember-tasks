using EmberTasks.Core.Tasks;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TaskModelTests
{
    [Fact]
    public void Create_assigns_validated_data_and_initial_metadata()
    {
        var createdAt = new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.FromHours(1));

        var task = EmberTask.Create(
            title: "  Prepare building materials  ",
            description: "  Gather wood and stone before the build.  ",
            category: TaskCategories.Building,
            priority: TaskPriority.High,
            createdAt: createdAt);

        Assert.NotEqual(Guid.Empty, task.Id.Value);
        Assert.Equal("Prepare building materials", task.Title);
        Assert.Equal("Gather wood and stone before the build.", task.Description);
        Assert.Equal(TaskCategories.Building, task.Category);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(EmberTaskStatus.Open, task.Status);
        Assert.Equal(createdAt.ToUniversalTime(), task.CreatedAt);
        Assert.Equal(task.CreatedAt, task.ModifiedAt);
    }

    [Fact]
    public void Create_treats_a_whitespace_description_as_missing()
    {
        var task = EmberTask.Create(
            title: "Check the altar",
            description: " \t ",
            category: TaskCategories.Exploration,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow);

        Assert.Null(task.Description);
    }

    [Fact]
    public void Create_rejects_a_missing_title()
    {
        Assert.Throws<ArgumentNullException>(() => EmberTask.Create(
            title: null!,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Create_rejects_an_empty_title(string title)
    {
        Assert.Throws<ArgumentException>(() => EmberTask.Create(
            title: title,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Create_rejects_a_title_longer_than_the_supported_limit()
    {
        var title = new string('a', TaskModelValidation.MaximumTitleLength + 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => EmberTask.Create(
            title: title,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Create_accepts_a_title_at_the_supported_limit()
    {
        var title = new string('a', TaskModelValidation.MaximumTitleLength);

        var task = EmberTask.Create(
            title: title,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow);

        Assert.Equal(title, task.Title);
    }

    [Fact]
    public void Restore_accepts_a_title_at_the_previous_storage_limit()
    {
        var title = new string('a', TaskModelValidation.MaximumStoredTitleLength);

        var task = EmberTask.Restore(
            Guid.NewGuid(),
            title,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            status: EmberTaskStatus.Open,
            createdAt: DateTimeOffset.UtcNow,
            modifiedAt: DateTimeOffset.UtcNow);

        Assert.Equal(title, task.Title);
    }

    [Fact]
    public void Update_preserves_an_unchanged_legacy_title()
    {
        var title = new string('a', TaskModelValidation.MaximumStoredTitleLength);
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        var task = EmberTask.Restore(
            Guid.NewGuid(),
            title,
            description: null,
            category: TaskCategories.Other,
            priority: TaskPriority.Normal,
            status: EmberTaskStatus.Open,
            createdAt: createdAt,
            modifiedAt: createdAt);

        var updated = task.Update(
            new TaskDraft(title, "A retained legacy title remains editable.", TaskCategories.Other, TaskPriority.Normal),
            DateTimeOffset.UtcNow);

        Assert.Equal(title, updated.Title);
        Assert.Equal("A retained legacy title remains editable.", updated.Description);
    }

    [Fact]
    public void Create_rejects_a_description_longer_than_the_supported_limit()
    {
        var description = new string('a', TaskModelValidation.MaximumDescriptionLength + 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => EmberTask.Create(
            title: "Review supplies",
            description: description,
            category: TaskCategories.Logistics,
            priority: TaskPriority.Low,
            createdAt: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Create_rejects_an_uninitialized_category_identifier()
    {
        Assert.Throws<ArgumentException>(() => EmberTask.Create(
            title: "Review supplies",
            description: null,
            category: default,
            priority: TaskPriority.Normal,
            createdAt: DateTimeOffset.UtcNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => EmberTask.Create(
            title: "Review supplies",
            description: null,
            category: TaskCategories.Logistics,
            priority: (TaskPriority)999,
            createdAt: DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Identifier_rejects_an_empty_stored_value()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EmberTaskId.From(Guid.Empty));
    }

    [Fact]
    public void Identifier_preserves_a_known_stored_value()
    {
        var value = Guid.Parse("d5d7d2d0-1aa9-4dac-a4a5-9876889d548a");

        var identifier = EmberTaskId.From(value);

        Assert.Equal(value, identifier.Value);
        Assert.Equal("d5d7d2d0-1aa9-4dac-a4a5-9876889d548a", identifier.ToString());
    }
}
