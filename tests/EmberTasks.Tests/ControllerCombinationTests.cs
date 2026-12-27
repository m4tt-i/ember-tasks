using EmberTasks.Kiln.Ui;
using Kiln;
using Xunit;

namespace EmberTasks.Tests;

public sealed class ControllerCombinationTests
{
    private readonly ControllerCombination combination = new();

    [Fact]
    public void The_press_that_opened_the_window_does_not_close_it()
    {
        Assert.False(combination.Update(areAllDown: true, isAnyDown: true));
        Assert.False(combination.Update(areAllDown: false, isAnyDown: true));
        Assert.False(combination.Update(areAllDown: false, isAnyDown: false));
    }

    [Fact]
    public void The_next_press_is_reported_once_after_every_button_is_up()
    {
        combination.Update(areAllDown: false, isAnyDown: false);

        Assert.False(combination.Update(areAllDown: false, isAnyDown: true));
        Assert.False(combination.Update(areAllDown: true, isAnyDown: true));
        Assert.False(combination.Update(areAllDown: false, isAnyDown: true));
        Assert.True(combination.Update(areAllDown: false, isAnyDown: false));
        Assert.False(combination.Update(areAllDown: false, isAnyDown: false));
    }

    [Fact]
    public void A_part_of_the_combination_is_not_enough()
    {
        combination.Update(areAllDown: false, isAnyDown: false);

        Assert.False(combination.Update(areAllDown: false, isAnyDown: true));
        Assert.False(combination.Update(areAllDown: false, isAnyDown: false));
    }

    [Theory]
    [InlineData("Pad:LS+RS", PadButtons.LeftStick | PadButtons.RightStick)]
    [InlineData("Pad:LB+RT+X", PadButtons.LB | PadButtons.RT | PadButtons.X)]
    [InlineData("Pad:Back", PadButtons.Back)]
    [InlineData("Pad:LB+A", PadButtons.None)]
    [InlineData("Pad:Up", PadButtons.None)]
    [InlineData("None", PadButtons.None)]
    public void The_buttons_follow_the_players_binding(string binding, PadButtons expected)
    {
        Assert.Equal(expected, LocalTasksWindow.GetCloseButtons(KeyChord.Parse(binding)));
    }

    [Fact]
    public void A_reset_forgets_a_press_in_progress()
    {
        combination.Update(areAllDown: false, isAnyDown: false);
        combination.Update(areAllDown: true, isAnyDown: true);

        combination.Reset();

        Assert.False(combination.Update(areAllDown: false, isAnyDown: false));
    }
}
