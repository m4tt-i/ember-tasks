using System.Text.RegularExpressions;
using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TodoCommandTests
{
    [Fact]
    public void Commands_select_tasks_by_title_and_enforce_scope_permissions()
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
        var addedSimilarTask = kiln.RunCommand(player, "todo add Gather wood");
        var addedSimilarResinTask = kiln.RunCommand(player, "todo add Gather resin cache");
        var listed = kiln.RunCommand(player, "todo list");
        var otherPlayersList = kiln.RunCommand(administrator, "todo list");
        var completedByTitleSearch = kiln.RunCommand(player, "todo done Gather resin");
        var ambiguousChange = kiln.RunCommand(player, "todo done gather");
        var editedByTitleSearch = kiln.RunCommand(player, "todo edit Gather resin | Gather pine resin");
        var categoryChangedByTitleSearch = kiln.RunCommand(player, "todo category pine resin | gathering");
        var priorityChangedByTitleSearch = kiln.RunCommand(player, "todo priority pine resin | high");
        var allPersonalTasks = kiln.RunCommand(player, "todo all");
        var deniedSharedChange = kiln.RunCommand(player, "todo shared add Build a bridge");
        var addedSharedTask = kiln.RunCommand(administrator, "todo shared add Build a bridge");
        var completedSharedTask = kiln.RunCommand(player, "todo shared done Build a bridge");
        var reopenedSharedTask = kiln.RunCommand(player, "todo shared undo Build a bridge");
        var deniedSharedDeletion = kiln.RunCommand(player, "todo shared delete Build a bridge");
        var sharedList = kiln.RunCommand(player, "todo shared list");

        Assert.True(added.Ok, added.Text);
        Assert.True(addedSimilarTask.Ok, addedSimilarTask.Text);
        Assert.True(addedSimilarResinTask.Ok, addedSimilarResinTask.Text);
        Assert.True(listed.Ok, listed.Text);
        Assert.Contains("Gather resin", listed.Text, StringComparison.Ordinal);
        Assert.DoesNotMatch(new Regex("[0-9a-f]{8}-[0-9a-f]{4}-", RegexOptions.IgnoreCase), listed.Text);
        Assert.True(otherPlayersList.Ok, otherPlayersList.Text);
        Assert.DoesNotContain("Gather resin", otherPlayersList.Text, StringComparison.Ordinal);
        Assert.True(completedByTitleSearch.Ok, completedByTitleSearch.Text);
        Assert.False(ambiguousChange.Ok);
        Assert.Contains("More than one task matches 'gather'", ambiguousChange.Text, StringComparison.Ordinal);
        Assert.True(editedByTitleSearch.Ok, editedByTitleSearch.Text);
        Assert.True(categoryChangedByTitleSearch.Ok, categoryChangedByTitleSearch.Text);
        Assert.True(priorityChangedByTitleSearch.Ok, priorityChangedByTitleSearch.Text);
        Assert.Contains("[Completed] Gather pine resin | High | gathering", allPersonalTasks.Text, StringComparison.Ordinal);
        Assert.Contains("[Open] Gather wood", allPersonalTasks.Text, StringComparison.Ordinal);
        Assert.Contains("[Open] Gather resin cache", allPersonalTasks.Text, StringComparison.Ordinal);
        Assert.False(deniedSharedChange.Ok);
        Assert.True(addedSharedTask.Ok, addedSharedTask.Text);
        Assert.True(completedSharedTask.Ok, completedSharedTask.Text);
        Assert.True(reopenedSharedTask.Ok, reopenedSharedTask.Text);
        Assert.False(deniedSharedDeletion.Ok);
        Assert.True(sharedList.Ok, sharedList.Text);
        Assert.Contains("Build a bridge", sharedList.Text, StringComparison.Ordinal);
    }
}
