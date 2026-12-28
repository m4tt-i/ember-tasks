using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class EyeMotionTests
{
    [Fact]
    public void An_open_eye_grows_without_blinking_and_calms_down()
    {
        var eye = new EyeMotion();
        eye.Update(isOpen: true, isHovered: false, 1000);
        Assert.Equal(1, eye.Openness);

        eye.Update(isOpen: true, isHovered: true, 1040);
        Assert.InRange(eye.Openness, 1, EyeMotion.Surprised);
        Assert.InRange(eye.Size, 1.01f, EyeMotion.LargestSize);

        Run(eye, isOpen: true, isHovered: true, 1050, 1500);
        Assert.Equal(EyeMotion.Surprised, eye.Openness);
        Assert.Equal(EyeMotion.LargestSize, eye.Size);

        Run(eye, isOpen: true, isHovered: false, 1510, 1700);
        Assert.Equal(1, eye.Openness);
        Assert.Equal(1, eye.Size);
    }

    [Fact]
    public void A_closed_eye_peeks_only_while_pointed_at()
    {
        var eye = new EyeMotion();
        eye.Update(isOpen: false, isHovered: false, 0);
        Assert.Equal(0, eye.Openness);

        Run(eye, isOpen: false, isHovered: true, 10, 500);
        Assert.Equal(EyeMotion.Peeking, eye.Openness);

        Run(eye, isOpen: false, isHovered: false, 510, 700);
        Assert.Equal(0, eye.Openness);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void After_a_click_the_new_state_shows_until_the_pointer_returns(bool isOpenAfterwards)
    {
        var eye = new EyeMotion();
        Run(eye, !isOpenAfterwards, isHovered: true, 0, 500);
        Run(eye, isOpenAfterwards, isHovered: true, 510, 900);
        Assert.Equal(isOpenAfterwards ? 1 : 0, eye.Openness);

        Run(eye, isOpenAfterwards, isHovered: false, 910, 1100);
        Run(eye, isOpenAfterwards, isHovered: true, 1110, 1700);
        Assert.Equal(isOpenAfterwards ? EyeMotion.Surprised : EyeMotion.Peeking, eye.Openness);
    }

    private static void Run(EyeMotion eye, bool isOpen, bool isHovered, long from, long to)
    {
        for (var time = from; time <= to; time += 10)
        {
            eye.Update(isOpen, isHovered, time);
        }
    }
}
