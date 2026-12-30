using System.Runtime.CompilerServices;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Lets the player click the HUD with the shared HUD key of Kiln 1.0 (F2 by default).
/// </summary>
/// <remarks>
/// Only windows can take part in Kiln's shared key, but Ember Tasks draws its HUD in a panel. This invisible window
/// therefore lies exactly above the panel and contains nothing but the click areas.
/// This is the only class that uses API that Kiln 0.2 does not have. Check <see cref="IsSupported"/> before calling
/// anything else here. The methods are never inlined, because .NET would otherwise look for the missing API while it
/// prepares the calling method, and Ember Tasks would stop working on Kiln 0.2.
/// </remarks>
internal sealed class HudMouseWindow : IDisposable
{
    private readonly Action<UiDraw, HudArea> drawClickAreas;
    private readonly UiWindow window;
    private (HudArea Area, float ScreenWidth, float ScreenHeight, float Scale) placement;
    private HudArea area;

    /// <summary>Registers the hidden window. Must be called while the client mod loads.</summary>
    /// <param name="title">Names the window for the player.</param>
    /// <param name="theme">Makes the window and its buttons invisible.</param>
    /// <param name="drawClickAreas">Adds the click areas. Receives the position of the window on the screen.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public HudMouseWindow(string title, UiTheme theme, Action<UiDraw, HudArea> drawClickAreas)
    {
        this.drawClickAreas = drawClickAreas ?? throw new ArgumentNullException(nameof(drawClickAreas));
        window = KilnUi.Window(title, Draw, new UiWindowOptions
        {
            PlacementId = "hud-mouse",
            Interactive = false,
            HudMouse = true,
            StartOpen = false,
            TitleBar = false,
            Movable = false,
            Resizable = false,
            BackgroundAlpha = 0,
            Theme = theme
        });
    }

    /// <summary>Gets whether the running Kiln has the shared HUD key.</summary>
    public static bool IsSupported => HasSharedHudKey(Mods.RuntimeApiVersion);

    /// <summary>Gets whether the player can click the HUD now.</summary>
    public bool IsActive
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => window.Open && Hud.MouseActive;
    }

    /// <summary>Reports whether a version of the Kiln mod API has the shared HUD key, which came with 1.0.</summary>
    internal static bool HasSharedHudKey(string? apiVersion) =>
        int.TryParse(apiVersion?.Split('.')[0], out var major) && major >= 1;

    /// <summary>Lays the window above the shown HUD.</summary>
    public void Show(HudArea hudArea)
    {
        area = hudArea;

        if (!window.Open)
        {
            window.Show();
        }
    }

    /// <summary>Takes the window away. Kiln then gives the mouse back to the game if no other mod needs it.</summary>
    public void Hide()
    {
        if (window.Open)
        {
            window.Hide();
        }
    }

    /// <inheritdoc />
    public void Dispose() => window.Dispose();

    private void Draw(UiDraw ui)
    {
        // Size and scale are only known here, so a change takes effect in the next frame.
        var wanted = (area, ui.Width, ui.Height, ui.Scale);

        if (placement != wanted && area is { Width: > 0, Height: > 0 } && ui is { Width: > 0, Height: > 0, Scale: > 0 })
        {
            placement = wanted;
            window.Resize(area.Width / ui.Scale, area.Height / ui.Scale);
            window.MoveTo(area.X / ui.Width, area.Y / ui.Height, 0, 0);
        }

        if (IsActive)
        {
            // The real position keeps clicks on the right row, even if Kiln had to move the window.
            var (x, y, width, height) = ui.WindowRect;
            drawClickAreas(ui, new HudArea(x, y, width, height));
        }
    }
}
