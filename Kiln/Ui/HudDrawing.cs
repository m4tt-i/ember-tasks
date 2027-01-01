using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains what both HUD panels have in common.</summary>
internal static class HudDrawing
{
    /// <summary>
    /// Reports whether the player sees the world without a menu.
    /// </summary>
    /// <remarks>
    /// Kiln's own rule keeps a panel on screens it does not classify, such as the flame altar, where it is in the way.
    /// </remarks>
    public static bool IsPlaying(GameScreen screen) => screen.Kind is ScreenKind.InGame or ScreenKind.Chat;

    /// <summary>Returns the rectangle that Kiln gives a panel.</summary>
    public static HudArea GetArea(HudPanel panel) => new(panel.Rect.X, panel.Rect.Y, panel.Rect.Width, panel.Rect.Height);

    /// <summary>Returns the pixels of one layout unit. Larger text means larger units and fewer of them across the panel.</summary>
    public static float GetScale(HudArea area, float textScale) => area.Width / PinnedTasksLayout.PanelWidth * textScale;

    /// <summary>Makes a colour more transparent.</summary>
    public static Color Fade(Color color, float opacity) => new(color.R, color.G, color.B, (byte)(color.A * opacity));

    /// <summary>Plays the game's own notice sound, which follows the player's volume for the user interface.</summary>
    public static void PlayDoneSound()
    {
#pragma warning disable KILNX033 // Experimental in Kiln. It only answers false when the sound is missing or switched off.
        _ = UiGameLook.PlaySound(UiSound.Notice);
#pragma warning restore KILNX033
    }

    /// <summary>Marks the selected row in the colour of a row under the mouse pointer.</summary>
    public static void DrawSelection(HudArea sheet, float top, float height, float scale, Color color, RenderDraw draw)
    {
        const float halfGap = PinnedTasksLayout.RowGap / 2;
        draw.FillRect(sheet.X, top - (halfGap * scale), sheet.X + sheet.Width, top + ((height + halfGap) * scale), color, 4 * scale);
    }

    /// <summary>Lets a white flash burst out of a row and beyond the edges of its sheet.</summary>
    public static void DrawFlash(float progress, HudArea sheet, float top, float height, float scale, float opacity, RenderDraw draw)
    {
        const int haloSteps = 6;
        const float haloWidth = 42;
        const float halfGap = PinnedTasksLayout.RowGap / 2;
        var brightness = CompletionEffects<Guid>.GetBrightness(progress) * opacity;
        var bottom = top + ((height + halfGap) * scale);
        top -= halfGap * scale;

        // The halo spreads quickly at first. Its layers overlap, so that it is brightest at the row.
        var spread = haloWidth * scale * (1 - ((1 - progress) * (1 - progress)));

        for (var step = haloSteps; step >= 1; step--)
        {
            var distance = spread * step / haloSteps;
            draw.FillRect(
                sheet.X - distance,
                top - distance,
                sheet.X + sheet.Width + distance,
                bottom + distance,
                Fade(new Color(255, 255, 255, 34), brightness),
                distance + (4 * scale));
        }

        draw.FillRect(sheet.X, top, sheet.X + sheet.Width, bottom, Fade(new Color(255, 255, 255, 235), brightness), 4 * scale);
    }
}
