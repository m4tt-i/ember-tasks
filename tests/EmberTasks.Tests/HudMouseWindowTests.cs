using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

/// <summary>Verifies which Kiln versions offer the shared HUD key.</summary>
public sealed class HudMouseWindowTests
{
    [Theory]
    [InlineData("0.2.73", false)]
    [InlineData("0.10.0", false)]
    [InlineData("1.0.0", true)]
    [InlineData("1.0.0-beta.1", true)]
    [InlineData("10.2", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("unknown", false)]
    public void Only_Kiln_1_0_and_later_have_the_shared_HUD_key(string? apiVersion, bool isSupported) =>
        Assert.Equal(isSupported, HudMouseWindow.HasSharedHudKey(apiVersion));
}
