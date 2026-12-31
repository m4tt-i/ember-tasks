using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Xunit;

namespace EmberTasks.Tests;

/// <summary>Verifies the two packages that are built from the same code, one for Kiln 0.2 and one for Kiln 1.0.</summary>
public sealed class PackageTests
{
    [Fact]
    public void Both_manifests_differ_only_in_the_Kiln_version_and_the_update_file()
    {
        var alpha = Read("kiln.mod.json");
        var kiln1 = Read(Path.Combine("kiln1", "kiln.mod.json"));

        // Without different files, a player would be offered the package for the other Kiln version.
        Assert.Equal("ember-tasks-{version}.zip", (string?)alpha["updates"]!["asset"]);
        Assert.Equal("ember-tasks-{version}-for-kiln-1.0.zip", (string?)kiln1["updates"]!["asset"]);
        Assert.StartsWith("0.2.", (string?)alpha["apiVersion"]);
        Assert.Equal("1.0", (string?)kiln1["apiVersion"]);

        foreach (var manifest in new[] { alpha, kiln1 })
        {
            manifest["updates"]!["asset"] = null;
            manifest["apiVersion"] = null;
            manifest["dependencies"]!["kiln"] = null;
        }

        Assert.Equal(alpha.ToJsonString(), kiln1.ToJsonString());
    }

    [Fact]
    public void Only_the_package_for_Kiln_1_0_contains_the_shared_HUD_key()
    {
        var hudMouse = typeof(EmberTasksMod).Assembly.GetType("EmberTasks.Kiln.Ui.HudMouseWindow");
#if KILN_1
        Assert.NotNull(hudMouse);
#else
        Assert.Null(hudMouse);
#endif
    }

    private static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(Path.Combine(GetRepositoryDirectory(), path)))!;

    private static string GetRepositoryDirectory([CallerFilePath] string testFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", ".."));
}
