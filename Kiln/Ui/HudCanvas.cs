using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Draws the HUD panels in the style of the task window: a translucent parchment sheet with handwritten text.
/// </summary>
/// <remarks>
/// Kiln offers the mod's own fonts only in <see cref="global::Kiln.Ui.Frame"/>, which runs after the
/// <see cref="RenderFrameEvent"/> of the same frame. Sheets and symbols are therefore drawn at once, while texts are
/// collected and written afterwards. Both use the layer behind Kiln's windows. Use it on the render thread only.
/// </remarks>
internal sealed class HudCanvas(ParchmentStyle parchment, ClientSettings settings)
{
    private readonly record struct Writing(
        float X, float Y, string Text, Color Color, float Size, bool IsHeading, bool IsRightAligned, bool IsStruck);

    private readonly List<Writing> writings = [];

    /// <summary>
    /// Gets or sets how opaque the whole HUD is, from 0 to 1. The canvas applies it to the sheet and the texts; symbols
    /// that are drawn directly must apply it themselves.
    /// </summary>
    public float Opacity { get; set; } = 1;

    /// <summary>Forgets texts that were not written, before a new frame starts.</summary>
    public void Clear() => writings.Clear();

    /// <summary>Draws the sheet over an area. The opacity is a share of the one that the player chose.</summary>
    public void DrawSheet(RenderDraw draw, HudArea area, float opacity) =>
        parchment.DrawHudSheet(draw, area, settings.HudSheetOpacity * opacity * Opacity);

    /// <summary>Collects one line of text. Its position is the upper left corner, or the upper right one.</summary>
    public void Write(
        float x,
        float y,
        string text,
        Color color,
        float size,
        bool isHeading = false,
        bool isRightAligned = false,
        bool isStruck = false) =>
        writings.Add(new Writing(x, y, text, HudDrawing.Fade(color, Opacity), size, isHeading, isRightAligned, isStruck));

    /// <summary>Writes the collected texts.</summary>
    public void Flush(UiDraw ui)
    {
        foreach (var writing in writings)
        {
            using (writing.IsHeading ? parchment.HeadingFont(ui, writing.Text) : parchment.TextFont(ui, writing.Text))
            {
                var width = writing.IsRightAligned || writing.IsStruck ? ui.MeasureText(writing.Text, writing.Size).Width : 0;
                var left = writing.IsRightAligned ? writing.X - width : writing.X;
                ui.DrawText(UiLayer.Background, left, writing.Y, writing.Text, writing.Color, writing.Size);

                if (writing.IsStruck)
                {
                    var top = writing.Y + (writing.Size * 0.55f);
                    ui.DrawRect(
                        UiLayer.Background,
                        left,
                        top,
                        left + width,
                        top + MathF.Max(1, writing.Size * 0.08f),
                        writing.Color);
                }
            }
        }

        writings.Clear();
    }

    /// <summary>Returns the width of a text in the font used by <see cref="Write"/>.</summary>
    public float MeasureWidth(UiDraw ui, string text, float size)
    {
        using (parchment.TextFont(ui, text))
        {
            return ui.MeasureText(text, size).Width;
        }
    }
}
