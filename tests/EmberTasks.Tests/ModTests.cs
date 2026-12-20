using Kiln;
using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

/// <summary>The mod under a KilnHarness: a Kiln server with no game. kiln.Load loads a second, isolated copy of the mod's
/// assembly, as the game does, with its own kiln.mod.json; Step() runs one server tick (virtual time, 40.8 ms). Kiln API
/// is called on the harness's tick thread: kiln.Run(() => ...). Docs: docs/kiln/modding/unit-tests.md.</summary>
public sealed class ModTests
{
    [Fact]
    public void The_mod_loads_and_writes_its_runtime_diagnostic()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<EmberTasks.EmberTasksMod>();
        kiln.Step(); // The first step loads the mod and starts the server.
        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());
        Assert.True(
            kiln.HasLog("Ember Tasks 0.4.0 runtime changed.", mod.Id),
            kiln.DumpLogs());
    }
}
