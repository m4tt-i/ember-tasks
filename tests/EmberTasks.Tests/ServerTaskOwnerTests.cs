using EmberTasks.Core.Server;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ServerTaskOwnerTests
{
    [Fact]
    public void Owner_preserves_a_verified_steam_identity()
    {
        var owner = ServerTaskOwner.FromSteamId(76561198000000001);

        Assert.Equal<ulong>(76561198000000001UL, owner.SteamId);
    }

    [Fact]
    public void Owner_rejects_an_empty_steam_identity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ServerTaskOwner.FromSteamId(0));
    }
}
