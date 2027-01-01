using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PitchStepsTests
{
    private const long Pause = PitchSteps.StepMilliseconds;

    [Fact]
    public void Looking_down_goes_down_and_looking_up_goes_up()
    {
        var steps = new PitchSteps();
        Assert.Equal(0, steps.Take(-10, 4, 0));
        Assert.Equal(0, steps.Take(-13, 4, 10));
        Assert.Equal(1, steps.Take(-14.5f, 4, 20));
        Assert.Equal(-1, steps.Take(-10, 4, 20 + Pause));
    }

    [Fact]
    public void A_slow_movement_wastes_no_turn_of_the_camera()
    {
        var steps = new PitchSteps();
        var count = 0;

        // Three degrees in every 20 milliseconds are 300 in total, so every 15 of them must be one step.
        for (var frame = 0; frame <= 100; frame++)
        {
            count += steps.Take(-3 * frame, 15, frame * 20);
        }

        Assert.Equal(20, count);
    }

    [Fact]
    public void A_quick_movement_passes_the_entries_one_after_the_other_and_stops_soon()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4, 0);
        Assert.Equal(1, steps.Take(-40, 4, 10));
        Assert.Equal(0, steps.Take(-40, 4, 10 + Pause - 1));
        Assert.Equal(1, steps.Take(-40, 4, 10 + Pause));
        Assert.Equal(0, steps.Take(-40, 4, 1000));
    }

    [Fact]
    public void A_shaking_camera_does_not_jump_between_two_entries()
    {
        var steps = new PitchSteps();
        steps.Take(0, 1, 0);
        Assert.Equal(1, steps.Take(-1.1f, 1, 10));
        Assert.Equal(0, steps.Take(-0.6f, 1, 1000));
        Assert.Equal(0, steps.Take(-1.4f, 1, 2000));
    }

    [Fact]
    public void Every_hold_begins_where_the_camera_looks()
    {
        var steps = new PitchSteps();
        steps.Take(0, 4, 0);
        steps.Reset();
        Assert.Equal(0, steps.Take(-60, 4, 10));
        Assert.Equal(0, steps.Take(float.NaN, 4, 20));
        Assert.Equal(1, steps.Take(-64, 4, 30));
    }
}
