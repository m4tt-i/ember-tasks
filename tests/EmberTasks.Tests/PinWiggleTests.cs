using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class PinWiggleTests
{
    [Fact]
    public void A_pin_swings_to_both_sides_and_then_rests_until_it_is_pointed_at_again()
    {
        var wiggle = new PinWiggle();
        var steps = Run(wiggle, 1000, 1000 + PinWiggle.DurationMilliseconds - 10);

        Assert.Equal(0, steps[0]);
        Assert.Equal(PinWiggle.LargestStep, steps.Max());
        Assert.InRange(steps.Min(), -PinWiggle.LargestStep, -1);
        Assert.All(Run(wiggle, 1000 + PinWiggle.DurationMilliseconds, 3000), step => Assert.Equal(0, step));

        Assert.Equal(0, wiggle.GetStep("a", isActive: false, wasClicked: false, 3010));
        Assert.Contains(Run(wiggle, 3020, 3200), step => step != 0);
    }

    [Fact]
    public void A_click_starts_again_and_other_pins_stay_still()
    {
        var wiggle = new PinWiggle();
        Run(wiggle, 0, 1000);
        wiggle.GetStep("a", isActive: true, wasClicked: true, 1010);

        Assert.NotEqual(0, wiggle.GetStep("a", isActive: true, wasClicked: false, 1050));
        Assert.Equal(0, wiggle.GetStep("b", isActive: false, wasClicked: false, 1050));
        Assert.NotEqual(0, wiggle.GetStep("a", isActive: true, wasClicked: false, 1060));
    }

    private static List<int> Run(PinWiggle wiggle, long from, long to)
    {
        var steps = new List<int>();

        for (var time = from; time <= to; time += 10)
        {
            steps.Add(wiggle.GetStep("a", isActive: true, wasClicked: false, time));
        }

        return steps;
    }
}
