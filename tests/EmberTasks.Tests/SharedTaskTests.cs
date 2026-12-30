using System.Text.Json;
using EmberTasks.Core.Server;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Server;
using EmberTasks.Kiln.Storage;
using EmberTasks.Kiln.Ui;
using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class SharedTaskTests : IDisposable
{
    private const ulong Ada = 76561198000000001;
    private const ulong Ben = 76561198000000002;

    private readonly string directory = Path.Combine(Path.GetTempPath(), $"ember-tasks-links-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void A_link_survives_a_restart_and_is_replaced_by_a_new_one()
    {
        var (own, first, second) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var links = new SharedTaskLinks(directory);

        links.Link(own, first);
        Assert.Equal(first, new SharedTaskLinks(directory).Items[own]);

        links.Link(own, second);
        Assert.Equal(second, Assert.Single(new SharedTaskLinks(directory).Items).Value);
    }

    [Fact]
    public void The_player_sees_an_own_shared_task_only_once()
    {
        var (own, linked, other) = (Guid.NewGuid(), Task("Mine"), Task("Someone else's"));
        var links = new Dictionary<Guid, Guid> { [own] = linked.Id, [Guid.NewGuid()] = other.Id };

        Assert.Same(linked, SharedTaskLinks.Find(links, own, [other, linked], task => task.Id));
        Assert.Equal([other], SharedTaskLinks.GetOthers(links, [own], [linked, other], task => task.Id));

        // The own task was deleted, or belongs to another world: the shared one is listed again.
        Assert.Equal([linked, other], SharedTaskLinks.GetOthers(links, [], [linked, other], task => task.Id));

        // Someone removed the shared task: the own one is no longer shared.
        Assert.Null(SharedTaskLinks.Find(links, own, [other], task => task.Id));
    }

    [Fact]
    public void An_own_task_takes_over_changes_and_keeps_its_description()
    {
        var manager = new TaskManager();
        var own = manager.Create(new TaskDraft("Old", "Private note", TaskCategories.Farming, TaskPriority.Low), DateTimeOffset.UtcNow);

        LocalTasksWindow.ApplyMirroredValues(manager, own.Id, new("New", TaskPriority.High, IsOpen: false), DateTimeOffset.UtcNow);
        var changed = manager.Get(own.Id);
        Assert.Equal(("New", "Private note", TaskPriority.High, EmberTaskStatus.Completed), (changed.Title, changed.Description, changed.Priority, changed.Status));
        Assert.Equal(TaskCategories.Farming, changed.Category);

        LocalTasksWindow.ApplyMirroredValues(manager, own.Id, new("New", TaskPriority.High, IsOpen: true), DateTimeOffset.UtcNow);
        Assert.Equal(EmberTaskStatus.Open, manager.Get(own.Id).Status);
    }

    [Fact]
    public void Sharing_sends_no_description_and_only_a_known_category()
    {
        var draft = LocalTasksWindow.CreateSharedDraft("Build", TaskCategoryId.From("my-own"), TaskPriority.High);

        Assert.Null(draft.Description);
        Assert.Equal((TaskCategories.Other, TaskPriority.High), (draft.Category, draft.Priority));
        Assert.Equal(TaskCategories.Building, LocalTasksWindow.CreateSharedDraft("Build", TaskCategories.Building, TaskPriority.Low).Category);
    }

    [Fact]
    public void Only_a_new_changeable_task_with_the_same_title_is_taken_for_the_shared_one()
    {
        var (known, foreign, linked, created) = (Task("Build"), Task("Build") with { CanChange = false }, Task("Build"), Task("Build"));

        ServerTaskSnapshotTask? Find(params ServerTaskSnapshotTask[] tasks) =>
            LocalTasksWindow.FindNewShared(tasks, "Build", new HashSet<Guid> { known.Id }, [linked.Id]);

        Assert.Same(created, Find(known, foreign, linked, Task("Other"), created));
        Assert.Null(Find(known, foreign, linked));

        // Servers before 0.8.25 do not say who may change a task.
        Assert.NotNull(Find(Task("Build") with { CanChange = null }));
    }

    [Fact]
    public void Answers_of_an_older_server_grant_nothing_new()
    {
        var capabilities = JsonSerializer.Deserialize(
            """{"ProtocolVersion":"2","PersonalTasks":true,"SharedTasks":true,"CompleteSharedTasks":true,"ManageSharedTasks":false}""",
            EmberTasksNetworkJsonContext.Default.ServerCapabilityReply)!;
        Assert.False(capabilities.ShareTasks);

        var json = JsonSerializer.Serialize(Task("Build"), EmberTasksNetworkJsonContext.Default.ServerTaskSnapshotTask).Replace(",\"CanChange\":true", string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("CanChange", json, StringComparison.Ordinal);
        Assert.Null(JsonSerializer.Deserialize(json, EmberTasksNetworkJsonContext.Default.ServerTaskSnapshotTask)!.CanChange);
    }

    [Fact]
    public void The_number_of_shared_tasks_per_player_is_limited_and_deleted_ones_do_not_count()
    {
        var owners = new SharedTaskOwners(new Dictionary<Guid, ulong>(), _ => { });
        List<Guid> ids = [];

        for (var number = 0; number < SharedTaskOwners.MaximumTasksPerPlayer; number++)
        {
            Assert.False(owners.HasReachedLimit(Ada, ids));
            var id = Guid.NewGuid();
            owners.Add(id, Ada, ids);
            ids.Add(id);
        }

        Assert.True(owners.HasReachedLimit(Ada, ids));
        Assert.False(owners.HasReachedLimit(Ben, ids));
        Assert.False(owners.HasReachedLimit(Ada, ids.Skip(1)));
        Assert.False(owners.IsOwner(Guid.NewGuid(), 0));
        Assert.Throws<InvalidDataException>(() => new SharedTaskOwnersDocument { Version = 2, Owners = [] }.Restore());
    }

    [Fact]
    public void Players_share_tasks_and_change_only_their_own_ones()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        var ada = kiln.Players.Join("Ada", Ada).Entity;
        var ben = kiln.Players.Join("Ben", Ben).Entity;
        kiln.Step();

        kiln.As(mod, () =>
        {
            var everyoneMayShare = true;
            var tasks = new WorldTaskService();
            tasks.Activate();
            var rights = new SharedTaskRights(() => everyoneMayShare, _ => { });
            rights.Activate();
            var texts = new PlayerTexts((_, key, _) => key);
            var personal = new PersonalServerTaskService();
            var network = new ServerTaskActionNetwork(tasks, personal, rights, new ServerTaskSnapshotNetwork(tasks, personal, rights, _ => { }), texts, _ => { });

            string? Send(EntityId player, ServerTaskAction action, Guid id = default) => network.TryApply(
                player,
                new("1", Guid.NewGuid(), ServerTaskScope.Shared, action, id, "Build", null, "other", TaskPriority.Low, ServerTaskEditedField.Title),
                out var refusal) ? null : refusal;

            Assert.Null(Send(ada, ServerTaskAction.Create));
            var id = Assert.Single(tasks.View.Tasks).Id.Value;

            Assert.Equal("refusal.noSharedManage", Send(ben, ServerTaskAction.Edit, id));
            Assert.Equal("refusal.noSharedManage", Send(ben, ServerTaskAction.Delete, id));
            Assert.Null(Send(ben, ServerTaskAction.Complete, id));
            Assert.Null(Send(ada, ServerTaskAction.Reopen, id));

            everyoneMayShare = false;
            Assert.Equal("refusal.noSharedManage", Send(ben, ServerTaskAction.Create));
            Assert.False(rights.MayShare(ben));

            // After a restart, the task still belongs to Ada. A task of an older version belongs to no player.
            tasks.Apply(manager => manager.Create(new TaskDraft("Older", null, TaskCategories.Other, TaskPriority.Low), DateTimeOffset.UtcNow), new TaskQuery());
            var older = tasks.View.Tasks.Single(task => task.Title == "Older").Id.Value;
            rights.Deactivate();
            Assert.False(rights.MayChange(ada, id));
            rights.Activate();
            Assert.Equal((true, false, false), (rights.MayChange(ada, id), rights.MayChange(ben, id), rights.MayChange(ada, older)));
            Assert.Null(Send(ada, ServerTaskAction.Delete, id));
            Assert.Equal(older, Assert.Single(tasks.View.Tasks).Id.Value);
        });
    }

    private static ServerTaskSnapshotTask Task(string title) => new(
        Guid.NewGuid(), title, null, "other", TaskPriority.Low, EmberTaskStatus.Open, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, CanChange: true);
}
