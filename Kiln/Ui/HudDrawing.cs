using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains what both HUD panels have in common.</summary>
internal static class HudDrawing
{
    private static readonly Color GlowColor = new(255, 176, 48);
    private static readonly Color StreakColor = new(255, 250, 228);
    private const float StreakWidth = 46;

    /// <summary>
    /// Reports whether the player sees the world without a menu.
    /// </summary>
    /// <remarks>
    /// Kiln's own rule keeps a panel on screens it does not classify, such as the flame altar, where it is in the way.
    /// </remarks>
    public static bool IsPlaying(GameScreen screen) => screen.Kind is ScreenKind.InGame or ScreenKind.Chat;

    /// <summary>Returns the rectangle that Kiln gives a panel.</summary>
    public static HudArea GetArea(HudPanel panel) => new(panel.Rect.X, panel.Rect.Y, panel.Rect.Width, panel.Rect.Height);

    /// <summary>Makes a colour more transparent.</summary>
    public static Color Fade(Color color, float opacity) => new(color.R, color.G, color.B, (byte)(color.A * opacity));

    /// <summary>Lights up one row inside the torn edges of its sheet.</summary>
    public static void DrawRowGlow(float progress, HudArea sheet, float top, float height, float scale, RenderDraw draw)
    {
        const float distanceFromEdge = PinnedTasksLayout.SidePadding / 2;
        const float halfGap = PinnedTasksLayout.RowGap / 2;
        DrawGlow(
            progress,
            sheet.X + (distanceFromEdge * scale),
            top - (halfGap * scale),
            sheet.X + sheet.Width - (distanceFromEdge * scale),
            top + ((height + halfGap) * scale),
            scale,
            draw);
    }

    /// <summary>Lights up a row and lets a bright streak run across it.</summary>
    private static void DrawGlow(
        float progress,
        float left,
        float top,
        float right,
        float bottom,
        float scale,
        RenderDraw draw)
    {
        var brightness = CompletionEffects<Guid>.GetBrightness(progress);
        draw.FillRect(left, top, right, bottom, Fade(new Color(GlowColor.R, GlowColor.G, GlowColor.B, 180), brightness), 4 * scale);

        // The streak crosses the row in the first half.
        var streakStart = left + (((right - left + (StreakWidth * scale)) * progress * 2) - (StreakWidth * scale));
        var streakLeft = MathF.Max(left, streakStart);
        var streakRight = MathF.Min(right, streakStart + (StreakWidth * scale));

        if (streakRight > streakLeft)
        {
            draw.FillRect(streakLeft, top, streakRight, bottom, Fade(new Color(StreakColor.R, StreakColor.G, StreakColor.B, 190), brightness), 4 * scale);
        }
    }
}
