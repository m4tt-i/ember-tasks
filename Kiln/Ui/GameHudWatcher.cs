using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Notices when the game does not show its own HUD, for example while it loads the surroundings after a teleport or at
/// the start. Kiln already reports the normal game screen then.
/// </summary>
/// <remarks>
/// Kiln counts a part as drawn even when the game fades its whole HUD out, so the parts alone are not enough. The game's
/// screen without any interface and a missing player character are therefore checked too, and also whether the game calls
/// the player ready for gameplay. Kiln documents that state for a server; what a joined client reads is not confirmed, so
/// <see cref="PlayerReadiness"/> ignores it when it never becomes true.
/// Use it on the render thread and call <see cref="Update"/> once per frame.
/// </remarks>
internal sealed class GameHudWatcher(Action<string> log, Func<bool> isLogging)
{
    // Parts that the game always shows while playing. One of them is enough, because a player may have hidden others.
    private static readonly GameHudPart[] WatchedParts = [GameHudPart.Vitals, GameHudPart.Hotbar, GameHudPart.Compass];

    private readonly GameHudVisibility visibility = new();
    private readonly PlayerReadiness readiness = new();
    // Opening menus changes the state too, so a long session must not fill the log.
    private const int MaximumLogEntries = 80;
    private string? lastLogged;
    private bool? readyState;
    private int logEntryCount;

    /// <summary>Gets whether the game shows its HUD. Also true when that cannot be found out.</summary>
    public bool IsShown => visibility.IsShown && readiness.IsReady;

    /// <summary>Looks at the game's HUD.</summary>
    /// <param name="screen">The game's current screen.</param>
    public void Update(GameScreen screen)
    {
        var tickCount = Environment.TickCount64;

        if (!screen.InGame)
        {
            visibility.Reset();
            readiness.Reset();
            return;
        }

        var hasPlayer = !Client.HasLocalPlayer || Client.LocalPlayer != EntityId.None;
        readyState = ReadReadyState();
        readiness.Update(readyState, tickCount);

        if (screen.Hud == HudScreen.NoUi || !hasPlayer)
        {
            visibility.Update(isDrawn: false, tickCount);
            Log(screen, hasPlayer, "not checked");
            return;
        }

        // On other screens, such as the chat, the game may show less of its HUD than usual.
        if (screen.Kind != ScreenKind.InGame || !Capabilities.Is("ui.game_hud_parts") || !KilnUi.GameHud.PartsAvailable)
        {
            visibility.UpdateUnknown(tickCount);
            Log(screen, hasPlayer, "unknown");
            return;
        }

        var isDrawn = false;
        var hiddenCount = 0;

        foreach (var part in WatchedParts)
        {
            if (KilnUi.GameHud.TryGetPart(part, out var info))
            {
                isDrawn |= info.Drawn;
                hiddenCount += info.IsHidden ? 1 : 0;
            }
        }

        // Parts that the player hid on purpose say nothing about the rest of the HUD.
        if (hiddenCount == WatchedParts.Length)
        {
            visibility.UpdateUnknown(tickCount);
            Log(screen, hasPlayer, "hidden by the player");
            return;
        }

        visibility.Update(isDrawn, tickCount);
        Log(screen, hasPlayer, isDrawn ? "drawn" : "not drawn");
    }

    /// <summary>Returns whether the game calls the player ready, or null when that is unknown.</summary>
    /// <remarks>Outside the world's thread, Kiln answers from its copy of the last step, and with null the first time.</remarks>
    private static bool? ReadReadyState() =>
        Client.HasLocalPlayer && Client.LocalPlayer is var player && player != EntityId.None && PlayerStates.Available
            ? PlayerStates.Check(player, PlayerStateId.IsReadyForGameplay)
            : null;

    /// <summary>Writes every change to the log while runtime diagnostics are on, to find out what the game reports.</summary>
    private void Log(GameScreen screen, bool hasPlayer, string parts)
    {
        if (!isLogging() || logEntryCount >= MaximumLogEntries)
        {
            return;
        }

        var state = $"screen {screen.Kind}/{screen.Hud}, player {(hasPlayer ? "present" : "missing")}, HUD parts {parts}, ready {readyState?.ToString() ?? "unknown"}, Ember Tasks HUD {(IsShown ? "shown" : "hidden")}";

        if (state != lastLogged)
        {
            lastLogged = state;
            logEntryCount++;
            log($"Game HUD: {state}.");
        }
    }
}

/// <summary>Decides from the game's ready state whether the player has arrived in the world.</summary>
internal sealed class PlayerReadiness
{
    /// <summary>
    /// How long to believe that the player is not ready. After that, the state probably says nothing on this game, and a
    /// HUD that is visible too early is better than none.
    /// </summary>
    public const long LongestWaitMilliseconds = 60_000;

    private long? notReadySince;

    /// <summary>Gets whether the player is ready. Also true when that is unknown.</summary>
    public bool IsReady { get; private set; } = true;

    /// <summary>Takes over the current state, or null when it is unknown.</summary>
    public void Update(bool? isReady, long tickCount)
    {
        if (isReady != false)
        {
            notReadySince = null;
            IsReady = true;
            return;
        }

        notReadySince ??= tickCount;
        IsReady = tickCount - notReadySince >= LongestWaitMilliseconds;
    }

    /// <summary>Forgets everything after a world was left.</summary>
    public void Reset()
    {
        notReadySince = null;
        IsReady = true;
    }
}

/// <summary>Decides from the drawn parts whether the game's HUD is shown.</summary>
internal sealed class GameHudVisibility
{
    /// <summary>How long the parts must be missing, so that a single frame without them causes no flicker.</summary>
    public const long DelayMilliseconds = 100;

    /// <summary>
    /// How long to wait for the first part in a world. After that, Kiln probably cannot recognise the parts, and a HUD
    /// that is visible too early is better than none.
    /// </summary>
    public const long LongestWaitMilliseconds = 60_000;

    private long? startedAt;
    private long drawnAt;

    /// <summary>Gets whether a part was drawn since the world was entered.</summary>
    public bool WasDrawn { get; private set; }

    /// <summary>Gets whether the HUD is shown. Also true when that is unknown.</summary>
    public bool IsShown { get; private set; }

    /// <summary>Takes over whether at least one part is drawn now.</summary>
    public void Update(bool isDrawn, long tickCount)
    {
        startedAt ??= tickCount;

        if (isDrawn)
        {
            WasDrawn = true;
            drawnAt = tickCount;
        }

        IsShown = WasDrawn
            ? tickCount - drawnAt < DelayMilliseconds
            : tickCount - startedAt >= LongestWaitMilliseconds;
    }

    /// <summary>Shows the HUD while it cannot be found out what the game draws.</summary>
    public void UpdateUnknown(long tickCount)
    {
        IsShown = true;
        drawnAt = tickCount;
    }

    /// <summary>Forgets everything after a world was left.</summary>
    public void Reset()
    {
        startedAt = null;
        WasDrawn = false;
        IsShown = false;
    }
}
