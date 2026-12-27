using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains what both HUD panels have in common.</summary>
internal static class HudDrawing
{
    private static readonly Color GlowColor = new(255, 205, 110);
    private static readonly Color StreakColor = new(255, 244, 214);
    private const float StreakWidth = 46;

    /// <summary>
    /// Reports whether the player sees the world without a menu.
    /// </summary>
    /// <remarks>
    /// Kiln's own rule keeps a panel on screens it does not classify, such as the flame altar, where it is in the way.
    /// </remarks>
    public static bool IsPlaying(GameScreen screen) => screen.Kind is ScreenKind.InGame or ScreenKind.Chat;

    /// <summary>Makes a colour more transparent.</summary>
    public static Color Fade(Color color, float opacity) => new(color.R, color.G, color.B, (byte)(color.A * opacity));

    /// <summary>Lights up a row and lets a bright streak run across it.</summary>
    public static void DrawGlow(
        float progress,
        float left,
        float top,
        float right,
        float bottom,
        float scale,
        Action<float, float, float, float, Color, float> fillRect)
    {
        var brightness = CompletionEffects<Guid>.GetBrightness(progress);
        fillRect(left, top, right, bottom, Fade(new Color(GlowColor.R, GlowColor.G, GlowColor.B, 150), brightness), 4 * scale);

        // The streak crosses the row in the first half.
        var streakStart = left + (((right - left + (StreakWidth * scale)) * progress * 2) - (StreakWidth * scale));
        var streakLeft = MathF.Max(left, streakStart);
        var streakRight = MathF.Min(right, streakStart + (StreakWidth * scale));

        if (streakRight > streakLeft)
        {
            fillRect(streakLeft, top, streakRight, bottom, Fade(new Color(StreakColor.R, StreakColor.G, StreakColor.B, 120), brightness), 4 * scale);
        }
    }
}
