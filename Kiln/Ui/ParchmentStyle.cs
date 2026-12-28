using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Provides the parchment appearance of the client task window: its picture, ink colours, and fixed proportions.
/// </summary>
/// <remarks>
/// Kiln windows are always rectangular. The torn outline comes from a PNG with transparent edges that is drawn behind
/// the contents of a window without its own background, border, or title bar.
/// </remarks>
internal sealed class ParchmentStyle : IDisposable
{
    /// <summary>The window size in pixels at scale 1. It matches the picture's proportions, so the edges are not distorted.</summary>
    public const float WindowWidth = 620;

    /// <inheritdoc cref="WindowWidth" />
    public const float WindowHeight = 744;

    private const string PicturePath = "icons/parchment.png";
    private const float ReferenceScreenHeight = 1080;
    private const float MaximumScreenShare = 0.94f;
    private const float SideMargin = 66;
    private const float TopMargin = 52;
    private const float BottomMargin = 58;

    private const string CheckMarkPath = "icons/check.png";
    private const string PinPath = "icons/pin.png";
    private const string PinOutlinePath = "icons/pin-outline.png";
    private const string HeadingFontPath = "assets/fonts/Almendra-Bold.ttf";
    private const string TextFontPath = "assets/fonts/Fondamento-Regular.ttf";
    private const string AdditionalFontCharacters = "Œœ–—‘’‚“”„…€";
    private const float SmallestContentShare = 0.8f;

    private static readonly Color PlainSheetColor = new(228, 196, 143);

    private readonly UiImage? picture;
    private readonly UiImage? checkMark;
    private readonly UiImage? pin;
    private readonly UiImage? pinOutline;
    private readonly UiFontFile? headingFont;
    private readonly UiFontFile? textFont;

    /// <summary>Loads the picture and defines the theme. Must be called on a client with an available overlay.</summary>
    public ParchmentStyle()
    {
        picture = KilnUi.LoadImage(PicturePath);
        checkMark = KilnUi.LoadImage(CheckMarkPath);
        pin = KilnUi.LoadImage(PinPath);
        pinOutline = KilnUi.LoadImage(PinOutlinePath);
        headingFont = KilnUi.LoadFont(HeadingFontPath);
        textFont = KilnUi.LoadFont(TextFontPath);
        Theme = KilnUi.Themes.Define("parchment", CreateThemeSpec());
    }

    public static Color Ink => new(56, 32, 15);

    public static Color FadedInk => new(104, 70, 40);

    public static Color ErrorInk => new(150, 28, 16);

    /// <summary>Gets the ink for something that is there in a sufficient amount.</summary>
    public static Color EnoughInk => new(46, 96, 40);

    public static Color FaintInk => new(104, 70, 40, 150);

    public static Color Transparent => new(0, 0, 0, 0);

    /// <summary>Gets whether the latest <see cref="Checkbox"/> or <see cref="PinButton"/> has the controller focus.</summary>
    /// <remarks>Both draw a picture afterwards, so the caller cannot ask for the last item itself.</remarks>
    public bool IsLastControlFocused { get; private set; }

    /// <summary>Gets the theme to use for the task window.</summary>
    public UiTheme Theme { get; }

    /// <summary>
    /// Calculates the factor that enlarges the window on tall screens and keeps it inside short ones.
    /// </summary>
    /// <remarks>
    /// A window with its own theme only follows the display's DPI setting. Without this factor it would look tiny on a
    /// 4K screen. The player's own Kiln size is part of <paramref name="uiScale"/> and is never reduced unless the
    /// window would not fit.
    /// </remarks>
    public static float CalculateSizeFactor(float screenHeight, float uiScale)
    {
        if (!float.IsFinite(screenHeight) || !float.IsFinite(uiScale) || screenHeight <= 0 || uiScale <= 0)
        {
            return 1;
        }

        var wanted = MathF.Max(1, screenHeight / (ReferenceScreenHeight * uiScale));
        var largestThatFits = screenHeight * MaximumScreenShare / (WindowHeight * uiScale);
        return MathF.Min(wanted, largestThatFits);
    }

    /// <summary>
    /// Calculates the scale of the contents from the sheet that is really shown.
    /// </summary>
    /// <remarks>
    /// Kiln may show another size than requested, for example a remembered one. Contents then shrink with the sheet, but
    /// not below a readable share of the wanted size.
    /// </remarks>
    public static float CalculateContentFactor(float windowWidth, float uiScale, float wantedFactor)
    {
        if (!float.IsFinite(windowWidth) || windowWidth <= 0 || !float.IsFinite(uiScale) || uiScale <= 0)
        {
            return wantedFactor;
        }

        return Math.Clamp(windowWidth / (WindowWidth * uiScale), wantedFactor * SmallestContentShare, wantedFactor);
    }

    /// <summary>
    /// Reports whether the bundled fonts contain every character of a text.
    /// </summary>
    /// <remarks>
    /// Kiln adds other scripts to the game's font only. Text such as Cyrillic must therefore use that font, or it would
    /// appear as question marks.
    /// </remarks>
    public static bool IsCoveredByBundledFonts(string text) => text.All(character =>
        character is (>= ' ' and <= '~') or (>= '\u00A0' and <= '\u00FF')
        || AdditionalFontCharacters.Contains(character));

    /// <summary>Selects the handwritten text font, or the game's font for characters it lacks.</summary>
    public UiDraw.FontChoice TextFont(UiDraw ui, string text) =>
        textFont is not null && IsCoveredByBundledFonts(text) ? ui.ModFont(textFont) : ui.Font(UiFont.Game);

    /// <summary>Selects the decorative heading font, or the game's bold font for characters it lacks.</summary>
    public UiDraw.FontChoice HeadingFont(UiDraw ui, string text) =>
        headingFont is not null && IsCoveredByBundledFonts(text) ? ui.ModFont(headingFont) : ui.Font(UiFont.GameBold);

    /// <summary>Draws a round checkbox in ink. Returns whether it was clicked and leaves the cursor behind it.</summary>
    /// <remarks>Kiln's theme cannot set the fill of a ticked standard checkbox, which stayed blue on the parchment.</remarks>
    public bool Checkbox(UiDraw ui, string label, float rowHeight, ref bool value)
    {
        var start = ui.Cursor;
        var size = 20 * ui.Scale;
        ui.SetCursor(start.X, start.Y + ((rowHeight - size) / 2));
        var box = ui.Cursor;
        var clicked = InkButton(ui, label, size, size);
        IsLastControlFocused = ui.LastItem.Focused;

        if (clicked)
        {
            value = !value;
        }

        ui.DrawRect(
            UiLayer.Window,
            box.ScreenX,
            box.ScreenY,
            box.ScreenX + size,
            box.ScreenY + size,
            FadedInk,
            size / 2,
            MathF.Max(1, 1.5f * ui.Scale));

        if (value)
        {
            var inset = 3 * ui.Scale;

            if (checkMark is not null)
            {
                ui.SetCursor(box.X + inset, box.Y + inset);
                ui.Image(checkMark, size - (2 * inset), size - (2 * inset));
            }
            else
            {
                inset *= 2;
                ui.DrawRect(
                    UiLayer.Window,
                    box.ScreenX + inset,
                    box.ScreenY + inset,
                    box.ScreenX + size - inset,
                    box.ScreenY + size - inset,
                    Ink,
                    size / 2);
            }
        }

        ui.SetCursor(start.X + size + (9 * ui.Scale), start.Y);
        return clicked;
    }

    /// <summary>Draws a pin button: filled for a pinned task, an outline otherwise. Returns whether it was clicked.</summary>
    public bool PinButton(UiDraw ui, string id, float width, float height, bool isPinned)
    {
        var start = ui.Cursor;
        var image = isPinned ? pin : pinOutline;

        // The letters keep the control usable if a picture could not be loaded.
        var clicked = InkButton(ui, image is null ? $"{(isPinned ? "P" : "p")}{id}" : id, width, height);
        IsLastControlFocused = ui.LastItem.Focused;

        if (image is not null)
        {
            var size = 17 * ui.Scale;
            ui.SetCursor(start.X + ((width - size) / 2), start.Y + ((height - size) / 2));
            ui.Image(image, size, size);
        }

        return clicked;
    }

    /// <summary>Draws the sheet over the whole window and the given contents inside its margins.</summary>
    public void DrawSheet(UiDraw ui, Action<UiDraw> drawContents)
    {
        var (x, y, width, height) = ui.WindowRect;

        if (picture is not null)
        {
            // One pixel less than the window prevents rounding from showing a scroll bar on the sheet itself.
            ui.SetCursor(0, 0);
            ui.Image(picture, width - 1, height - 1);
        }
        else
        {
            ui.DrawRect(UiLayer.Window, x, y, x + width, y + height, PlainSheetColor, 8 * ui.Scale);
        }

        var horizontalUnit = width / WindowWidth;
        var verticalUnit = height / WindowHeight;
        ui.SetCursor(SideMargin * horizontalUnit, TopMargin * verticalUnit);

        if (ui.BeginChild(
            "parchment-contents",
            width - (2 * SideMargin * horizontalUnit),
            height - ((TopMargin + BottomMargin) * verticalUnit),
            UiChildFlags.NavFlattened,
            UiWindowFlags.NoScrollbar | UiWindowFlags.NoScrollWithMouse | UiWindowFlags.NoBackground))
        {
            drawContents(ui);
        }

        ui.EndChild();
    }

    /// <summary>Draws a translucent sheet of any height on the HUD.</summary>
    /// <remarks>
    /// The upper half shows the top of the picture and the lower half its bottom, both in their natural proportions.
    /// Stretching the whole picture would squash its torn edges.
    /// </remarks>
    public void DrawHudSheet(RenderDraw draw, HudArea area, float opacity)
    {
        var right = area.X + area.Width;
        var bottom = area.Y + area.Height;

        if (picture is null)
        {
            draw.FillRect(area.X, area.Y, right, bottom, HudDrawing.Fade(PlainSheetColor, opacity), 6);
            return;
        }

        // A whole pixel keeps the two halves from overlapping or leaving a gap.
        var middle = MathF.Round(area.Y + (area.Height / 2));
        var pictureHeight = area.Width * WindowHeight / WindowWidth;
        var tint = HudDrawing.Fade(new Color(255, 255, 255), opacity);
        draw.ImagePart(picture, area.X, area.Y, right, middle, 0, 0, 1, MathF.Min(1, (middle - area.Y) / pictureHeight), tint);
        draw.ImagePart(picture, area.X, middle, right, bottom, 0, MathF.Max(0, 1 - ((bottom - middle) / pictureHeight)), 1, 1, tint);
    }

    /// <summary>Draws a button that looks like writing on the sheet: no border, and no padding that could cut its symbol.</summary>
    public static bool InkButton(UiDraw ui, string label, float width, float height)
    {
        using (ui.PushVar(UiStyleVar.FramePadding, 0, 0))
        using (ui.PushVar(UiStyleVar.FrameBorderSize, 0))
        {
            return ui.Button(label, width, height);
        }
    }

    /// <summary>Draws an <see cref="InkButton"/> that repeats while it is held.</summary>
    public static bool InkRepeatButton(UiDraw ui, string label, float width, float height)
    {
        using (ui.PushVar(UiStyleVar.FramePadding, 0, 0))
        using (ui.PushVar(UiStyleVar.FrameBorderSize, 0))
        {
            return ui.RepeatButton(label, width, height);
        }
    }

    /// <summary>Shows a tooltip with inner padding, which the padding-free window theme would otherwise remove.</summary>
    public static void Tooltip(UiDraw ui, string message)
    {
        using (ui.PushVar(UiStyleVar.WindowPadding, 10 * ui.Scale, 7 * ui.Scale))
        {
            ui.Tooltip(message);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Theme.Dispose();
        picture?.Dispose();
        checkMark?.Dispose();
        pin?.Dispose();
        pinOutline?.Dispose();
        headingFont?.Dispose();
        textFont?.Dispose();
    }

    private static UiThemeSpec CreateThemeSpec() => new()
    {
        Base = UiStyle.Game,
        Background = 0,
        Rounding = 3,
        Roles =
        {
            [UiThemeRole.Text] = Ink,
            [UiThemeRole.TextMuted] = FadedInk,
            [UiThemeRole.Border] = FadedInk,
            [UiThemeRole.Accent] = Ink
        },
        Colors =
        {
            [UiColorSlot.Text] = Ink,
            [UiColorSlot.TextDisabled] = FadedInk,
            [UiColorSlot.WindowBg] = Transparent,
            [UiColorSlot.ChildBg] = Transparent,
            [UiColorSlot.PopupBg] = new Color(244, 224, 184),
            [UiColorSlot.Border] = FadedInk,
            [UiColorSlot.Separator] = new Color(104, 70, 40, 170),
            [UiColorSlot.FrameBg] = new Color(255, 244, 214, 90),
            [UiColorSlot.FrameBgHovered] = new Color(255, 244, 214, 150),
            [UiColorSlot.FrameBgActive] = new Color(255, 244, 214, 190),
            [UiColorSlot.Button] = Transparent,
            [UiColorSlot.ButtonHovered] = new Color(120, 74, 28, 60),
            [UiColorSlot.ButtonActive] = new Color(120, 74, 28, 100),
            [UiColorSlot.Header] = new Color(120, 74, 28, 40),
            [UiColorSlot.HeaderHovered] = new Color(120, 74, 28, 60),
            [UiColorSlot.HeaderActive] = new Color(120, 74, 28, 90),
            [UiColorSlot.ScrollbarBg] = Transparent,
            [UiColorSlot.ScrollbarGrab] = new Color(104, 70, 40, 130),
            [UiColorSlot.CheckMark] = Ink,
            [UiColorSlot.NavCursor] = Ink,
            [UiColorSlot.TextSelectedBg] = new Color(120, 74, 28, 90)
        },
        Vars =
        {
            [UiStyleVar.WindowPadding] = (0, 0),
            [UiStyleVar.WindowBorderSize] = (0, 0),
            [UiStyleVar.FrameBorderSize] = (1, 0),
            [UiStyleVar.ScrollbarSize] = (9, 0)
        }
    };
}
