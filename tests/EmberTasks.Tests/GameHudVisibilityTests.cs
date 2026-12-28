using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class GameHudVisibilityTests
{
    [Fact]
    public void In_a_new_world_the_hud_waits_for_the_games_own()
    {
        var visibility = new GameHudVisibility();
        visibility.Update(isDrawn: false, 1000);
        visibility.Update(isDrawn: false, 21_000);
        Assert.False(visibility.IsShown);

        visibility.Update(isDrawn: true, 21_010);
        Assert.True(visibility.IsShown);

        visibility.Reset();
        visibility.Update(isDrawn: false, 50_000);
        Assert.False(visibility.IsShown);
    }

    [Fact]
    public void The_hud_disappears_shortly_after_the_games_own_and_returns_at_once()
    {
        var visibility = new GameHudVisibility();
        visibility.Update(isDrawn: true, 1000);
        visibility.Update(isDrawn: false, 1000 + GameHudVisibility.DelayMilliseconds - 1);
        Assert.True(visibility.IsShown);

        visibility.Update(isDrawn: false, 1000 + GameHudVisibility.DelayMilliseconds);
        Assert.False(visibility.IsShown);

        visibility.Update(isDrawn: true, 90_000);
        Assert.True(visibility.IsShown);
    }

    [Fact]
    public void A_hud_that_cannot_be_recognised_does_not_stay_hidden()
    {
        var visibility = new GameHudVisibility();
        visibility.Update(isDrawn: false, 1000);
        visibility.Update(isDrawn: false, 1000 + GameHudVisibility.LongestWaitMilliseconds);
        Assert.True(visibility.IsShown);

        visibility.Reset();
        visibility.UpdateUnknown(200_000);
        Assert.True(visibility.IsShown);
    }

    [Fact]
    public void The_hud_waits_until_the_player_is_ready_and_leaves_during_a_teleport()
    {
        var readiness = new PlayerReadiness();
        readiness.Update(isReady: false, 1000);
        Assert.False(readiness.IsReady);

        readiness.Update(isReady: true, 9000);
        Assert.True(readiness.IsReady);

        readiness.Update(isReady: false, 100_000);
        Assert.False(readiness.IsReady);

        readiness.Update(isReady: true, 104_000);
        Assert.True(readiness.IsReady);
    }

    [Fact]
    public void An_unknown_or_useless_ready_state_does_not_hide_the_hud_for_good()
    {
        var readiness = new PlayerReadiness();
        readiness.Update(isReady: null, 1000);
        Assert.True(readiness.IsReady);

        readiness.Update(isReady: false, 2000);
        readiness.Update(isReady: false, 2000 + PlayerReadiness.LongestWaitMilliseconds);
        Assert.True(readiness.IsReady);
    }

    [Fact]
    public void Closing_the_chat_causes_no_flicker()
    {
        var visibility = new GameHudVisibility();
        visibility.Update(isDrawn: true, 1000);
        visibility.UpdateUnknown(9000);
        visibility.Update(isDrawn: false, 9010);
        Assert.True(visibility.IsShown);
    }
}
