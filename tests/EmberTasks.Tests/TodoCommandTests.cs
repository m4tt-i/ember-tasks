using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TodoCommandTests
{
    [Fact]
    public void Commands_keep_personal_tasks_private_and_enforce_shared_task_permissions()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step();
        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());

        var player = kiln.Players.Join("Ada", 76561198000000001UL);
        var administrator = kiln.Players.Join("Bryn", 76561198000000002UL, isAdmin: true);
        kiln.Step();
        kiln.Run(() =>
        {
            Permissions.SetGroup("test-administrators", admin: true);
            Permissions.AddPlayerToGroup(administrator.SteamId, "test-administrators", administrator.Name);
        });

        var added = kiln.RunCommand(player, "todo add Gather resin");
        var listed = kiln.RunCommand(player, "todo list");
        var otherPlayersList = kiln.RunCommand(administrator, "todo list");
        var deniedSharedChange = kiln.RunCommand(player, "todo shared add Build a bridge");
        var addedSharedTask = kiln.RunCommand(administrator, "todo shared add Build a bridge");
        var sharedList = kiln.RunCommand(player, "todo shared list");

        Assert.True(added.Ok, added.Text);
        Assert.True(listed.Ok, listed.Text);
        Assert.Contains("Gather resin", listed.Text, StringComparison.Ordinal);
        Assert.True(otherPlayersList.Ok, otherPlayersList.Text);
        Assert.DoesNotContain("Gather resin", otherPlayersList.Text, StringComparison.Ordinal);
        Assert.False(deniedSharedChange.Ok);
        Assert.True(addedSharedTask.Ok, addedSharedTask.Text);
        Assert.True(sharedList.Ok, sharedList.Text);
        Assert.Contains("Build a bridge", sharedList.Text, StringComparison.Ordinal);
    }
}
