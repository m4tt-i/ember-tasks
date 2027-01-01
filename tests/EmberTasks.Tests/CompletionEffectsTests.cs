using EmberTasks.Kiln.Ui;
using Xunit;

namespace EmberTasks.Tests;

public sealed class CompletionEffectsTests
{
    private const long Stay = CompletionEffects<int>.StayMilliseconds;

    [Fact]
    public void An_entry_that_becomes_done_lights_up_stays_and_is_released()
    {
        var effects = new CompletionEffects<int>();
        Update(effects, 0, (1, false), (2, false));
        Update(effects, 10, (1, true), (2, false));

        Assert.NotNull(effects.GetGlowProgress(1, 10));
        Assert.Null(effects.GetGlowProgress(2, 10));
        Assert.Contains(1, effects.WatchedIds);

        Update(effects, 10 + Stay - 1, (1, true), (2, false));
        Assert.Contains(1, effects.WatchedIds);
        Assert.InRange(effects.GetOpacity(1, isDone: true, 10 + Stay - 1), 0, 0.01f);

        Update(effects, 10 + Stay, (1, true), (2, false));
        Assert.Equal([2], effects.WatchedIds);
        Assert.Equal(0, effects.GetOpacity(1, isDone: true, 10 + Stay));
        Assert.Equal(1, effects.GetOpacity(2, isDone: false, 10 + Stay));
    }

    [Fact]
    public void The_beginning_of_a_light_is_announced_once_for_the_sound()
    {
        var effects = new CompletionEffects<int>();
        Update(effects, 0, (1, false), (2, false));
        Assert.False(effects.TakeNewGlow(0));

        Update(effects, 10, (1, true), (2, false));
        Assert.True(effects.TakeNewGlow(10));
        Assert.False(effects.TakeNewGlow(20));

        Update(effects, 30, (1, true), (2, true));
        Assert.True(effects.TakeNewGlow(30));

        // Reopened and completed again.
        Update(effects, 40, (1, false), (2, true));
        Assert.False(effects.TakeNewGlow(40));
        Update(effects, 50, (1, true), (2, true));
        Assert.True(effects.TakeNewGlow(50));
    }

    [Fact]
    public void Entries_already_done_when_first_seen_cause_no_effect()
    {
        var effects = new CompletionEffects<int>();
        Update(effects, 0, (1, true));

        Assert.Null(effects.GetGlowProgress(1, 0));
        Assert.Empty(effects.WatchedIds);
    }

    [Fact]
    public void Reopening_ends_the_effect_and_a_reset_forgets_earlier_states()
    {
        var effects = new CompletionEffects<int>();
        Update(effects, 0, (1, false));
        Update(effects, 1, (1, true));
        Update(effects, 2, (1, false));
        Assert.Null(effects.GetGlowProgress(1, 2));

        effects.Reset();
        Update(effects, 3, (1, true));
        Assert.Null(effects.GetGlowProgress(1, 3));
    }

    [Fact]
    public void Disabled_effects_release_done_entries_at_once_unless_they_are_kept()
    {
        var effects = new CompletionEffects<int>();
        effects.Update([(1, false)], 0, isEnabled: false, keepsDone: true);
        effects.Update([(1, true)], 1, isEnabled: false, keepsDone: true);
        Assert.Contains(1, effects.WatchedIds);
        Assert.Null(effects.GetGlowProgress(1, 1));

        effects.Update([(1, true)], 2, isEnabled: false, keepsDone: false);
        Assert.Empty(effects.WatchedIds);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.1f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void The_brightness_stays_in_range(float progress) =>
        Assert.InRange(CompletionEffects<int>.GetBrightness(progress), 0, 1);

    [Fact]
    public void A_change_behind_a_menu_lights_up_only_after_a_moment()
    {
        var effects = new CompletionEffects<int>();
        const long opened = 100_000;
        const long closed = opened + 5000;
        Update(effects, opened, (1, false));
        Update(effects, closed, (1, true));

        Assert.Null(effects.GetGlowProgress(1, closed));
        Assert.Equal(0, effects.GetGlowProgress(1, closed + CompletionEffects<int>.DelayAfterPauseMilliseconds));
        Assert.Equal(1, effects.GetOpacity(1, isDone: true, closed));
    }

    private static void Update(CompletionEffects<int> effects, long time, params (int, bool)[] entries) =>
        effects.Update(entries, time, isEnabled: true, keepsDone: false);
}
