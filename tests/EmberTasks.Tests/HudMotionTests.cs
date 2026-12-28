using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudMotionTests
{
    private const long FadeEnd = HudMotion<int>.FadeDelayMilliseconds + HudMotion<int>.FadeMilliseconds;

    [Fact]
    public void Rows_glide_up_steadily_after_one_above_disappeared()
    {
        var motion = new HudMotion<int>();
        motion.Update([(1, 0), (2, 50)], 100, 0, isEnabled: true);
        var previousTop = 50f;
        var previousHeight = 100f;

        for (var time = 16; time <= 160; time += 16)
        {
            motion.Update([(2, 0)], 50, time, isEnabled: true);
            Assert.InRange(motion.GetTop(2, -1), 0, previousTop - 0.01f);
            Assert.InRange(motion.Height, 50, previousHeight - 0.01f);
            previousTop = motion.GetTop(2, -1);
            previousHeight = motion.Height;
        }

        motion.Update([(2, 0)], 50, 1500, isEnabled: true);
        Assert.Equal((0f, 50f), (motion.GetTop(2, -1), motion.Height));
    }

    [Fact]
    public void A_new_row_fades_in_at_its_place_while_the_others_stay_visible()
    {
        var motion = new HudMotion<int>();
        motion.Update([(1, 0)], 50, 0, isEnabled: true);
        motion.Update([(2, 0), (1, 50)], 100, 2000, isEnabled: true);

        Assert.Equal(0, motion.GetTop(2, -1));
        Assert.Equal(0, motion.GetOpacity(2, 2000));
        Assert.InRange(motion.GetOpacity(2, 2000 + (FadeEnd / 2)), 0.1f, 0.9f);
        Assert.Equal(1, motion.GetOpacity(2, 2000 + FadeEnd));
        Assert.Equal(1, motion.GetOpacity(1, 2000));
        Assert.Equal(1, motion.GetSheetOpacity(2000));
    }

    [Fact]
    public void The_sheet_fades_in_with_its_first_row_and_again_after_a_reset()
    {
        var motion = new HudMotion<int>();
        motion.Update([(1, 0)], 50, 1000, isEnabled: true);
        Assert.Equal((0f, 50f), (motion.GetSheetOpacity(1000), motion.Height));
        Assert.Equal(1, motion.GetSheetOpacity(1000 + FadeEnd));

        motion.Reset();
        motion.Update([(1, 0)], 50, 5000, isEnabled: true);
        Assert.Equal(0, motion.GetSheetOpacity(5000));
    }

    [Fact]
    public void Without_effects_everything_changes_at_once()
    {
        var motion = new HudMotion<int>();
        motion.Update([(1, 0), (2, 50)], 100, 0, isEnabled: false);
        Assert.Equal((1f, 1f), (motion.GetOpacity(2, 0), motion.GetSheetOpacity(0)));

        motion.Update([(2, 0)], 50, 1, isEnabled: false);
        Assert.Equal((0f, 50f), (motion.GetTop(2, -1), motion.Height));
    }
}
