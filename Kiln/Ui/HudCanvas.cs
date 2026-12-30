using EmberTasks.Configuration;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Draws the HUD panels in the game's own font on translucent parchment, or on a plain black or white background. The fainter the background, the stronger the outline around the texts.
/// When it is barely visible, all texts are bold and light, like in subtitles.
/// </summary>
/// <remarks>
/// Kiln offers a choice of fonts only in <see cref="global::Kiln.Ui.Frame"/>, which runs after the
/// <see cref="RenderFrameEvent"/> of the same frame. Sheets and symbols are therefore drawn at once, while texts are
/// collected and written afterwards. Both use the layer behind Kiln's windows. Use it on the render thread only.
/// </remarks>
internal sealed class HudCanvas(ParchmentStyle parchment, ClientSettings settings)
{
    private readonly record struct Writing(
        float X, float Y, string Text, Color Color, float Size, bool IsBold, bool IsRightAligned, bool IsStruck);

    private readonly List<Writing> writings = [];

    /// <summary>
    /// Gets or sets how opaque the whole HUD is, from 0 to 1. The canvas applies it to the sheet and the texts; symbols
    /// that are drawn directly must apply it themselves.
    /// </summary>
    public float Opacity { get; set; } = 1;

    /// <summary>Gets how strong the flash of a row is. Light texts would vanish in a full one.</summary>
    public float FlashOpacity => Palette.IsLight ? Opacity * 0.4f : Opacity;

    /// <summary>Gets whether the background is so faint that the texts must be readable without it.</summary>
    private bool IsClear => IsClearAt(settings.HudSheetOpacity);

    /// <summary>Gets the colours for the background that the player chose.</summary>
    public HudPalette Palette => IsClear ? HudPalette.Clear : settings.HudBackground switch
    {
        HudBackground.Black => HudPalette.Black,
        HudBackground.White => HudPalette.White,
        _ => HudPalette.Parchment
    };

    /// <summary>Gets how strong the outline of texts and symbols is, from 0 to 1.</summary>
    public float OutlineStrength => GetOutlineStrength(settings.HudSheetOpacity);

    /// <summary>Returns no outline for a background that is solid enough, and a full one for a barely visible one.</summary>
    internal static float GetOutlineStrength(float sheetOpacity) => IsClearAt(sheetOpacity) ? 1 : Math.Clamp((0.6f - sheetOpacity) / 0.4f, 0, 1);

    /// <summary>Returns whether a background with this opacity no longer helps to read the texts.</summary>
    internal static bool IsClearAt(float sheetOpacity) => sheetOpacity < 0.295f;

    /// <summary>Forgets texts that were not written, before a new frame starts.</summary>
    public void Clear() => writings.Clear();

    /// <summary>Draws the background over an area. The opacity is a share of the one that the player chose.</summary>
    public void DrawSheet(RenderDraw draw, HudArea area, float opacity)
    {
        opacity *= settings.HudSheetOpacity * Opacity;

        if (settings.HudBackground is HudBackground.Black or HudBackground.White)
        {
            var color = settings.HudBackground == HudBackground.Black ? new Color(0, 0, 0) : new Color(255, 255, 255);
            parchment.DrawSoftSheet(draw, area, HudDrawing.Fade(color, opacity));
            return;
        }

        parchment.DrawHudSheet(draw, area, opacity);
    }

    /// <summary>Draws the icon of an item. Dark icons get a grey box unless the background is light and solid.</summary>
    public void DrawIcon(RenderDraw draw, UiImage icon, float left, float top, float size, float opacity)
    {
        opacity *= Opacity;
        var boxStrength = Palette.IsLight ? 1 : OutlineStrength;

        if (boxStrength > 0)
        {
            var edge = size * 0.025f;
            draw.FillRect(
                left - edge,
                top - edge,
                left + size + edge,
                top + size + edge,
                HudDrawing.Fade(new Color(150, 147, 140, 150), opacity * boxStrength),
                size * 0.2f);
        }

        draw.ImageTrimmed(icon, left, top, left + size, top + size, HudDrawing.Fade(new Color(255, 255, 255), opacity));
    }

    /// <summary>Draws the two people of an entry that everyone sees, at the end of its first line.</summary>
    public void DrawPeople(RenderDraw draw, float right, float top, float scale, float opacity)
    {
        const float size = PinnedTasksLayout.SharedMarkWidth - 4;
        opacity *= Opacity;
        var left = right - (size * scale);
        top += (PinnedTasksLayout.LineHeight - size) / 2 * scale;
        var outlineOpacity = opacity * OutlineStrength;

        if (outlineOpacity > 0 && Palette.IsLight)
        {
            var distance = MathF.Max(1, 1.2f * scale);

            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    if (x != 0 || y != 0)
                    {
                        parchment.DrawHudPeople(draw, left + (x * distance), top + (y * distance), size * scale, outlineOpacity * 0.55f, isSilhouette: true);
                    }
                }
            }
        }
        else if (outlineOpacity > 0)
        {
            // The picture cannot be tinted lighter, so a light spot replaces the outline.
            draw.FillRect(left, top, right, top + (size * scale), HudDrawing.Fade(Palette.Outline, outlineOpacity * 0.6f), size / 4 * scale);
        }

        parchment.DrawHudPeople(draw, left, top, size * scale, opacity);
    }

    /// <summary>Draws the thin line that separates two groups of entries.</summary>
    public void DrawSeparator(RenderDraw draw, HudArea area, float y, float scale, float opacity)
    {
        opacity *= Opacity;
        var left = area.X + (PinnedTasksLayout.SidePadding * scale);
        var right = area.X + area.Width - (PinnedTasksLayout.SidePadding * scale);
        var half = MathF.Max(0.5f, 0.5f * scale);

        if (OutlineStrength > 0)
        {
            var outline = half + MathF.Max(1, scale);
            draw.FillRect(left - outline, y - outline, right + outline, y + outline, HudDrawing.Fade(Palette.Outline, opacity * OutlineStrength * 0.6f), outline);
        }

        draw.FillRect(left, y - half, right, y + half, HudDrawing.Fade(Palette.FadedInk, opacity * 0.6f), 0);
    }

    /// <summary>Collects one line of text. Its position is the upper left corner, or the upper right one.</summary>
    public void Write(
        float x,
        float y,
        string text,
        Color color,
        float size,
        bool isBold = false,
        bool isRightAligned = false,
        bool isStruck = false) =>
        writings.Add(new Writing(x, y, text, HudDrawing.Fade(color, Opacity), size, isBold, isRightAligned, isStruck));

    /// <summary>Writes the collected texts.</summary>
    public void Flush(UiDraw ui)
    {
        var outlineColor = Palette.Outline;
        var outlineStrength = OutlineStrength;
        var isClear = IsClear;

        foreach (var writing in writings)
        {
            using (SelectFont(ui, writing.IsBold))
            {
                var width = writing.IsRightAligned || writing.IsStruck ? ui.MeasureText(writing.Text, writing.Size).Width : 0;
                var left = writing.IsRightAligned ? writing.X - width : writing.X;

                if (isClear)
                {
                    DrawStrongOutline(ui, writing, left, width, outlineColor);
                }
                else if (outlineStrength > 0)
                {
                    DrawOutline(ui, writing, left, width, HudDrawing.Fade(outlineColor, outlineStrength));
                }

                DrawWriting(ui, writing, left, writing.Y, width, writing.Color);
            }
        }

        writings.Clear();
    }

    /// <summary>Draws copies around a text and one further to the lower right, because Kiln has no outline for a chosen font.</summary>
    private static void DrawOutline(UiDraw ui, Writing writing, float left, float width, Color color)
    {
        // The copies overlap, so each of them is translucent.
        var outline = HudDrawing.Fade(color, writing.Color.A / 255f * 0.55f);
        var distance = MathF.Max(1, writing.Size * 0.06f);
        DrawWriting(ui, writing, left + (2 * distance), writing.Y + (2 * distance), width, outline);

        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                if (x != 0 || y != 0)
                {
                    DrawWriting(ui, writing, left + (x * distance), writing.Y + (y * distance), width, outline);
                }
            }
        }
    }

    /// <summary>Surrounds a text with a solid outline and a wide, soft shadow to the lower right.</summary>
    private static void DrawStrongOutline(UiDraw ui, Writing writing, float left, float width, Color color)
    {
        const int directions = 8;
        var opacity = writing.Color.A / 255f;
        var distance = MathF.Max(1.2f, writing.Size * 0.08f);

        void DrawRing(float radius, float offset, Color ringColor)
        {
            for (var direction = 0; direction < directions; direction++)
            {
                var (sine, cosine) = MathF.SinCos(MathF.Tau * direction / directions);
                DrawWriting(ui, writing, left + offset + (cosine * radius), writing.Y + offset + (sine * radius), width, ringColor);
            }
        }

        // The faint copies of the shadow overlap most in its middle, so that its edge is soft.
        DrawRing(2.2f * distance, distance, HudDrawing.Fade(color, opacity * 0.12f));
        DrawRing(distance, 0, HudDrawing.Fade(color, opacity * 0.8f));
    }

    private UiDraw.FontChoice SelectFont(UiDraw ui, bool isBold) => ui.Font(isBold || IsClear ? UiFont.GameBold : UiFont.Game);

    private static void DrawWriting(UiDraw ui, Writing writing, float left, float y, float width, Color color)
    {
        ui.DrawText(UiLayer.Background, left, y, writing.Text, color, writing.Size);

        if (writing.IsStruck)
        {
            var top = y + (writing.Size * 0.55f);
            ui.DrawRect(UiLayer.Background, left, top, left + width, top + MathF.Max(1, writing.Size * 0.08f), color);
        }
    }

    /// <summary>Returns the width of a text in the font used by <see cref="Write"/>.</summary>
    public float MeasureWidth(UiDraw ui, string text, float size, bool isBold = false)
    {
        using (SelectFont(ui, isBold))
        {
            return ui.MeasureText(text, size).Width;
        }
    }
}
