using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class HudFadeTests
{
    [Fact]
    public void The_hud_fades_in_and_out_completely()
    {
        var fade = new HudFade();
        fade.Update(isShown: true, 0, isEnabled: true);
        Assert.Equal(0, fade.Opacity);

        var time = Run(fade, isShown: true, 0, HudFade.InMilliseconds / 2);
        Assert.InRange(fade.Opacity, 0.4f, 0.6f);

        time = Run(fade, isShown: true, time, HudFade.InMilliseconds);
        Assert.Equal(1, fade.Opacity);

        time = Run(fade, isShown: false, time, HudFade.OutMilliseconds / 2);
        Assert.InRange(fade.Opacity, 0.4f, 0.6f);

        Run(fade, isShown: false, time, HudFade.OutMilliseconds);
        Assert.Equal(0, fade.Opacity);
    }

    [Fact]
    public void A_long_frame_does_not_skip_the_fade()
    {
        var fade = new HudFade();
        fade.Update(isShown: true, 0, isEnabled: true);
        fade.Update(isShown: true, 5000, isEnabled: true);
        Assert.InRange(fade.Opacity, 0.01f, 0.2f);
    }

    [Fact]
    public void Without_effects_and_after_a_reset_the_hud_changes_at_once()
    {
        var fade = new HudFade();
        fade.Update(isShown: true, 0, isEnabled: false);
        Assert.Equal(1, fade.Opacity);

        fade.Update(isShown: false, 10, isEnabled: false);
        Assert.Equal(0, fade.Opacity);

        fade.Update(isShown: true, 20, isEnabled: false);
        fade.Reset();
        Assert.Equal(0, fade.Opacity);
    }

    private static long Run(HudFade fade, bool isShown, long from, long duration)
    {
        for (var time = from + 10; time <= from + duration; time += 10)
        {
            fade.Update(isShown, time, isEnabled: true);
        }

        return from + duration;
    }
}
