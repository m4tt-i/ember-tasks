using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Lets the player choose entries of the HUD with the mouse while the HUD key is held, without a pointer.
/// </summary>
/// <remarks>
/// Moving the mouse up and down chooses an entry, which <see cref="PitchSteps"/> reads from the camera. The game does not get
/// the mouse buttons meanwhile, and the wheel only if it is not meant for the HUD, but everything else, such as walking.
/// Only the package for Kiln 1.0 offers this, because Kiln 0.2 cannot slow the camera down or hold it.
/// Kiln's documentation says that these sessions were not checked in a real game yet (mod API 0.2.44).
/// </remarks>
internal sealed class HudSelectionInput : IDisposable
{
    private const uint LeftMouseButton = 0x01;

    // How far the camera would turn for one entry if it was not slowed down.
    private const float DegreesPerStep = 5;

#if KILN_1
    // Slow enough to keep the view, but not still, because the camera is what tells how the mouse moves.
    private const float CameraSpeed = 0.25f;

    // While the selection rests on an entry, the camera stands still. That feels like sticking to it and turns no view away.
    private const long RestMilliseconds = 140;
    private volatile GameInputShare? cameraBrake;
    private bool isCameraHeld;
#endif

    // Both are used on the render thread only.
    private readonly PitchSteps pitchSteps = new();
    private ToolInputSession? observedSession;

    // The key begins and ends the selection on the game's window thread, and the drawing can end it too.
    private readonly Lock gate = new();
    private readonly Action<int> move;
    private readonly Action<int> scroll;
    private readonly Action<string> log;
    private volatile ToolInputSession? session;
    private string? lastProblem;
    private int hasClick;

    /// <summary>Prepares the input without taking anything from the game.</summary>
    /// <param name="move">Receives the steps through the entries, down as a positive number, on any thread.</param>
    /// <param name="scroll">Receives the notches of the wheel, down as a positive number, on the game's window thread.</param>
    /// <param name="log">Writes to the mod's log.</param>
    public HudSelectionInput(Action<int> move, Action<int> scroll, Action<string> log)
    {
        this.move = move ?? throw new ArgumentNullException(nameof(move));
        this.scroll = scroll ?? throw new ArgumentNullException(nameof(scroll));
        this.log = log ?? throw new ArgumentNullException(nameof(log));
    }

    /// <summary>Gets whether the mouse buttons belong to the HUD now. Kiln ends this itself when a menu opens.</summary>
    public bool IsActive => session?.Active == true;

    /// <summary>Takes the mouse buttons. Does nothing while it has them already, because a held key can repeat.</summary>
    /// <param name="takesWheel">Whether the wheel scrolls the HUD instead of reaching the game.</param>
    public void Begin(bool takesWheel)
    {
        lock (gate)
        {
            BeginLocked(takesWheel);
        }
    }

    private void BeginLocked(bool takesWheel)
    {
        if (IsActive)
        {
            return;
        }

        if (!ToolInput.Available)
        {
            ReportProblem("this runtime does not offer it");
            return;
        }

        Interlocked.Exchange(ref hasClick, 0);
        var started = ToolInput.Begin(new ToolInputOptions
        {
            Wheel = takesWheel,
            Pointer = true,
            OnWheel = OnWheel,
            OnKey = OnKey
        });

        if (started.Ok)
        {
#if KILN_1
            // Only Kiln 1.0 can slow the camera down. If it refuses, the camera simply turns as usual.
            cameraBrake?.Dispose();
            var brake = GameInput.Share(new GameInputShareOptions
            {
                Take = GameInputChannels.MouseLook,
                Filter = new GameInputFilter { MouseLook = CameraSpeed }
            });
            cameraBrake = brake;

            if (!brake.Ok)
            {
                ReportProblem($"the camera cannot be slowed down: {brake.Reason ?? "unknown reason"}");
            }
#endif
            session = started;
        }
        else
        {
            ReportProblem(started.Reason ?? "unknown reason");
        }
    }

    /// <summary>Gives the wheel and the buttons back to the game.</summary>
    public void End()
    {
        lock (gate)
        {
            EndLocked();
        }
    }

    /// <summary>Lets the camera turn at its normal speed again after Kiln ended the selection itself.</summary>
    public void CleanUpIfEnded()
    {
        lock (gate)
        {
            if (session is { Active: false })
            {
                EndLocked();
            }
        }
    }

    private void EndLocked()
    {
        session?.Dispose();
        session = null;
#if KILN_1
        cameraBrake?.Dispose();
        cameraBrake = null;
#endif
    }

    /// <summary>Chooses another entry if the mouse turned the camera far enough. Call it once in every frame.</summary>
    public void FollowCamera(RenderCamera camera)
    {
        var current = session;

        if (current?.Active != true || !camera.Valid)
        {
            observedSession = null;
            return;
        }

        if (!ReferenceEquals(observedSession, current))
        {
            observedSession = current;
            pitchSteps.Reset();
#if KILN_1
            isCameraHeld = false;
#endif
        }

        var tickCount = Environment.TickCount64;
        var speed = 1f;
        var rest = 0L;
#if KILN_1
        var brake = cameraBrake;

        if (brake?.Active == true)
        {
            (speed, rest) = (CameraSpeed, RestMilliseconds);
        }
#endif

        if (pitchSteps.Take((float)camera.Pitch, DegreesPerStep * speed, tickCount, rest) is not 0 and var steps)
        {
            move(steps);
        }

#if KILN_1
        // If the share has just ended, the camera is free anyway.
        if (pitchSteps.IsResting(tickCount) != isCameraHeld
            && brake?.Set(new GameInputFilter { MouseLook = isCameraHeld ? CameraSpeed : 0 }) == true)
        {
            isCameraHeld = !isCameraHeld;
        }
#endif
    }

    /// <summary>Returns whether the player clicked since the last call.</summary>
    public bool TakeClick() => Interlocked.Exchange(ref hasClick, 0) != 0;

    /// <inheritdoc />
    public void Dispose() => End();

    private void OnWheel(ToolInputWheel wheel)
    {
        if (!wheel.Horizontal)
        {
            scroll(-wheel.Delta);
        }
    }

    private void OnKey(KeyPress press)
    {
        if (press is { Code: LeftMouseButton, Down: true, Repeat: false })
        {
            Interlocked.Exchange(ref hasClick, 1);
        }
    }

    // The key can be pressed often, so the same problem is written only once.
    private void ReportProblem(string problem)
    {
        if (problem != lastProblem)
        {
            lastProblem = problem;
            log($"Mouse movement on the HUD: {problem}.");
        }
    }
}
