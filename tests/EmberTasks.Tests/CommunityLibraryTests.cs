using Kiln.TestKit;
using Xunit;

namespace EmberTasks.Tests;

/// <summary>
/// Verifies the public Ember Tasks contract through Kiln's package-equivalent
/// folder loader. The consumer remains a separate assembly and does not
/// reference Ember Tasks implementation types.
/// </summary>
public sealed class CommunityLibraryTests
{
    [Fact]
    public void The_internal_probe_can_call_the_capability_contract()
    {
        var repositoryRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent?.Name
            ?? throw new InvalidOperationException("The test output configuration could not be determined.");
        var providerPath = Path.Combine(repositoryRoot, "bin", configuration, "net10.0");
        var probePath = Path.Combine(repositoryRoot, "tests", "EmberTasks.LibraryProbe", "bin", configuration, "net10.0");

        using var kiln = new KilnHarness();
        var provider = kiln.LoadFolder(providerPath);
        var probe = kiln.LoadFolder(probePath);

        kiln.Step();
        kiln.Step();

        Assert.True(provider.IsLoaded, provider.Error ?? kiln.DumpLogs());
        Assert.True(probe.IsLoaded, probe.Error ?? kiln.DumpLogs());
        Assert.True(
            kiln.HasLog("Ember Tasks capability contract accepted: flags=1.", probe.Id),
            kiln.DumpLogs());
    }
}
