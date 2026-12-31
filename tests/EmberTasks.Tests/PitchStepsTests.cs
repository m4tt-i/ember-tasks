using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PitchStepsTests
{
    [Fact]
    public void Looking_down_goes_down_and_looking_up_goes_up()
    {
        var steps = new PitchSteps();
        Assert.Equal(0, steps.Take(-10, 4));
        Assert.Equal(0, steps.Take(-13, 4));
        Assert.Equal(1, steps.Take(-14.5f, 4));
        Assert.Equal(2, steps.Take(-23, 4));
        Assert.Equal(-1, steps.Take(-18.5f, 4));
    }

    [Fact]
    public void A_shaking_camera_does_not_jump_between_two_entries()
    {
        var steps = new PitchSteps();
        steps.Take(0, 1);
        Assert.Equal(1, steps.Take(-1.1f, 1));
        Assert.Equal(0, steps.Take(-0.6f, 1));
        Assert.Equal(0, steps.Take(-1.4f, 1));
    }

    [Fact]
    public void Every_hold_begins_where_the_camera_looks()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4);
        steps.Reset();
        Assert.Equal(0, steps.Take(-60, 4));
        Assert.Equal(0, steps.Take(float.NaN, 4));
        Assert.Equal(1, steps.Take(-64, 4));
    }
}
