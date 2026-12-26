using EmberTasks.Core.Server;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Storage;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PersonalServerTaskStorageTests
{
    [Fact]
    public void Personal_service_reports_a_change_only_for_the_verified_owner_after_a_persisted_action()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());

        var owner = ServerTaskOwner.FromSteamId(76561198000000001);
        var service = new PersonalServerTaskService();
        ServerTaskOwner? changedOwner = null;
        service.TasksChanged += reportedOwner => changedOwner = reportedOwner;

        var loadResult = kiln.As(mod, () => service.Open(owner));
        var applied = kiln.As(mod, () => service.Apply(
            owner,
            (manager, _) => manager.Create(
                new TaskDraft("Notify the owner", null, TaskCategories.Other, TaskPriority.Normal),
                DateTimeOffset.UtcNow)));

        Assert.True(loadResult.CanRestore);
        Assert.True(applied.Succeeded);
        Assert.Equal(owner, changedOwner);
        Assert.Equal("Notify the owner", Assert.Single(service.Query(owner)).Title);
        service.Dispose();
    }

    [Fact]
    public void Personal_server_tasks_are_isolated_by_steam_identity_and_persisted_by_player_data()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());

        var firstOwner = ServerTaskOwner.FromSteamId(76561198000000001);
        var secondOwner = ServerTaskOwner.FromSteamId(76561198000000002);

        kiln.As(mod, () =>
        {
            var manager = new TaskManager();
            var categories = new TaskCategoryCatalog();
            using var coordinator = new TaskPersistenceCoordinator(
                manager,
                categories,
                new PersonalServerTaskStorage(firstOwner));

            Assert.True(coordinator.Load().CanRestore);
            manager.Create(
                new TaskDraft("Prepare server supplies", null, TaskCategories.Logistics, TaskPriority.High),
                DateTimeOffset.UtcNow);
        });

        var firstResult = kiln.As(mod, () => new PersonalServerTaskStorage(firstOwner).Load());
        var secondResult = kiln.As(mod, () => new PersonalServerTaskStorage(secondOwner).Load());

        Assert.Equal(TaskStorageLoadStatus.Loaded, firstResult.Status);
        Assert.Equal("Prepare server supplies", Assert.Single(firstResult.Tasks).Title);
        Assert.Equal(TaskStorageLoadStatus.Missing, secondResult.Status);
    }
}
