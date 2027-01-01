using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PitchStepsTests
{
    private const long Rest = 140;

    [Fact]
    public void Looking_down_goes_down_and_looking_up_goes_up()
    {
        var steps = new PitchSteps();
        Assert.Equal(0, steps.Take(-10, 4, 0, Rest));
        Assert.Equal(0, steps.Take(-13, 4, 10, Rest));
        Assert.Equal(1, steps.Take(-14.5f, 4, 20, Rest));
        Assert.Equal(-1, steps.Take(-10, 4, 20 + Rest, Rest));
    }

    [Fact]
    public void A_quick_movement_skips_no_entry_and_rests_on_each()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4, 0, Rest);
        Assert.Equal(1, steps.Take(-40, 4, 10, Rest));

        // What the mouse does while the selection rests is not made up for later. The camera is held meanwhile.
        Assert.True(steps.IsResting(10 + Rest - 1));
        Assert.False(steps.IsResting(10 + Rest));
        Assert.Equal(0, steps.Take(-60, 4, 10 + Rest - 1, Rest));
        Assert.Equal(0, steps.Take(-63, 4, 10 + Rest, Rest));
        Assert.Equal(1, steps.Take(-64, 4, 20 + Rest, Rest));
    }

    [Fact]
    public void Without_a_rest_every_turn_of_the_camera_counts()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4, 0, 0);
        Assert.Equal(1, steps.Take(-4, 4, 10, 0));
        Assert.False(steps.IsResting(10));
        Assert.Equal(1, steps.Take(-8, 4, 20, 0));
    }

    [Fact]
    public void A_shaking_camera_does_not_jump_between_two_entries()
    {
        var steps = new PitchSteps();
        steps.Take(0, 1, 0, Rest);
        Assert.Equal(1, steps.Take(-1.1f, 1, 10, Rest));
        Assert.Equal(0, steps.Take(-0.6f, 1, 1000, Rest));
        Assert.Equal(0, steps.Take(-1.4f, 1, 2000, Rest));
    }

    [Fact]
    public void Every_hold_begins_where_the_camera_looks()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4, 0, Rest);
        steps.Reset();
        Assert.Equal(0, steps.Take(-60, 4, 10, Rest));
        Assert.Equal(0, steps.Take(float.NaN, 4, 20, Rest));
        Assert.Equal(1, steps.Take(-64, 4, 30, Rest));
    }
}
