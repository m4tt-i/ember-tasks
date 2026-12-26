using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class TapOrHoldTests
{
    [Fact]
    public void A_short_press_is_reported_on_release()
    {
        var button = new TapOrHold();

        Assert.Equal(TapOrHoldResult.None, button.Update(wasPressed: true, isDown: true, 1000));
        Assert.Equal(TapOrHoldResult.None, button.Update(wasPressed: false, isDown: true, 1200));
        Assert.Equal(TapOrHoldResult.Tap, button.Update(wasPressed: false, isDown: false, 1300));
        Assert.Equal(TapOrHoldResult.None, button.Update(wasPressed: false, isDown: false, 1400));
    }

    [Fact]
    public void Holding_is_reported_once_and_never_as_a_short_press()
    {
        var button = new TapOrHold();
        button.Update(wasPressed: true, isDown: true, 1000);

        Assert.Equal(TapOrHoldResult.Hold, button.Update(false, isDown: true, 1000 + TapOrHold.HoldMilliseconds));
        Assert.Equal(TapOrHoldResult.None, button.Update(false, isDown: true, 3000));
        Assert.Equal(TapOrHoldResult.None, button.Update(false, isDown: false, 3100));
    }

    [Fact]
    public void A_button_held_since_before_the_window_opened_is_ignored()
    {
        var button = new TapOrHold();

        Assert.Equal(TapOrHoldResult.None, button.Update(wasPressed: false, isDown: true, 1000));
        Assert.Equal(TapOrHoldResult.None, button.Update(wasPressed: false, isDown: false, 5000));
    }
}
