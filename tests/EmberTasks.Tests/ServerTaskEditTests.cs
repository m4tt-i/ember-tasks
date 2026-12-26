using System.Text.Json;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ServerTaskEditTests
{
    [Fact]
    public void A_priority_change_from_an_outdated_view_keeps_the_new_title()
    {
        var (manager, task) = CreateRenamedTask();

        ServerTaskActionNetwork.ApplyOperation(
            manager, new TaskCategoryCatalog(), CreateEdit(task, ServerTaskEditedField.Priority));

        Assert.Equal("New title", manager.Get(task.Id).Title);
        Assert.Equal(TaskPriority.High, manager.Get(task.Id).Priority);
    }

    [Fact]
    public void A_request_from_an_older_client_still_applies_every_value()
    {
        var (manager, task) = CreateRenamedTask();
        var json = JsonSerializer.Serialize(
            CreateEdit(task, ServerTaskEditedField.All),
            EmberTasksNetworkJsonContext.Default.ServerTaskActionRequest);
        var olderJson = json.Replace(",\"EditedField\":0", string.Empty, StringComparison.Ordinal);
        Assert.NotEqual(json, olderJson);

        var request = JsonSerializer.Deserialize(
            olderJson, EmberTasksNetworkJsonContext.Default.ServerTaskActionRequest)!;
        ServerTaskActionNetwork.ApplyOperation(manager, new TaskCategoryCatalog(), request);

        Assert.Equal(ServerTaskEditedField.All, request.EditedField);
        Assert.Equal("Old title", manager.Get(task.Id).Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901")]
    public void Title_errors_name_the_title(string title)
    {
        var exception = Assert.ThrowsAny<Exception>(() => new TaskManager().Create(
            new TaskDraft(title, null, TaskCategories.Other, TaskDraft.DefaultPriority), DateTimeOffset.UtcNow));

        Assert.Equal(TaskRefusal.InvalidTitle, TaskOperationResult.FromException(exception).Refusal);
    }

    [Fact]
    public void Every_refusal_has_a_server_message_and_a_window_text()
    {
        using var stream = File.OpenRead(FindLocaleFile());
        using var locale = JsonDocument.Parse(stream);
        var errors = locale.RootElement.GetProperty("error");

        foreach (var refusal in Enum.GetValues<TaskRefusal>())
        {
            Assert.False(string.IsNullOrWhiteSpace(new TaskOperationResult(refusal).Message));
            Assert.True(errors.TryGetProperty(refusal.ToString().ToLowerInvariant(), out _), refusal.ToString());
        }
    }

    private static (TaskManager Manager, EmberTask OutdatedTask) CreateRenamedTask()
    {
        var manager = new TaskManager();
        var task = manager.Create(
            new TaskDraft("Old title", null, TaskCategories.Other, TaskPriority.Low), DateTimeOffset.UtcNow);
        manager.Rename(task.Id, "New title", DateTimeOffset.UtcNow);
        return (manager, task);
    }

    private static ServerTaskActionRequest CreateEdit(EmberTask task, ServerTaskEditedField editedField) => new(
        "1",
        Guid.NewGuid(),
        ServerTaskScope.Personal,
        ServerTaskAction.Edit,
        task.Id.Value,
        task.Title,
        task.Description,
        task.Category.Value,
        TaskPriority.High,
        editedField);

    private static string FindLocaleFile()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "locales", "en.json");

            if (File.Exists(path) && File.Exists(Path.Combine(directory.FullName, "EmberTasks.csproj")))
            {
                return path;
            }
        }

        throw new FileNotFoundException("The English locale file was not found.");
    }
}
