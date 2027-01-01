namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Notices when shown HUD entries become done, and times the short effect that marks them.
/// </summary>
/// <remarks>
/// Only a change of an entry that was already shown counts, so loading a world causes no effect. Use it on one thread.
/// Call <see cref="Update"/> only while the entries are visible; a change behind a menu is then noticed afterwards.
/// </remarks>
internal sealed class CompletionEffects<TKey>
    where TKey : notnull
{
    /// <summary>How long an entry lights up.</summary>
    public const long GlowMilliseconds = 1100;

    /// <summary>How long a completed entry stays before it is removed, including its fade-out.</summary>
    public const long StayMilliseconds = 2800;

    /// <summary>How long the light waits when the change happened behind a menu, so that it is not missed.</summary>
    public const long DelayAfterPauseMilliseconds = 700;

    // Without an update for this long, the entries were hidden, for example by an open chest.
    private const long PauseMilliseconds = 400;
    private const long RiseMilliseconds = 120;
    private const long FadeMilliseconds = 500;

    private readonly Dictionary<TKey, long> startTimes = [];
    private Dictionary<TKey, bool> knownStates = [];
    private HashSet<TKey> announced = [];
    private long updatedAt;

    /// <summary>
    /// Gets the entries that must still be supplied when they are done: the open ones, so that a change can be noticed,
    /// and those that are shown a little longer. Every change publishes a new set.
    /// </summary>
    public IReadOnlySet<TKey> WatchedIds { get; private set; } = new HashSet<TKey>();

    /// <summary>Compares the entries with the previous ones.</summary>
    /// <param name="entries">All entries supplied now.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    /// <param name="isEnabled">Whether a change starts an effect.</param>
    /// <param name="keepsDone">Whether done entries stay regardless of the time.</param>
    public void Update(IEnumerable<(TKey Id, bool IsDone)> entries, long tickCount, bool isEnabled, bool keepsDone)
    {
        var states = new Dictionary<TKey, bool>();
        var watched = new HashSet<TKey>();
        var startTime = tickCount - updatedAt > PauseMilliseconds ? tickCount + DelayAfterPauseMilliseconds : tickCount;
        updatedAt = tickCount;

        foreach (var (id, isDone) in entries)
        {
            states[id] = isDone;

            if (!isDone)
            {
                startTimes.Remove(id);
            }
            else if (isEnabled && knownStates.TryGetValue(id, out var wasDone) && !wasDone)
            {
                startTimes[id] = startTime;
            }

            if (!isDone || keepsDone || IsStaying(id, tickCount))
            {
                watched.Add(id);
            }
        }

        foreach (var id in startTimes.Keys.Where(id => !states.ContainsKey(id) || !IsStaying(id, tickCount)).ToArray())
        {
            startTimes.Remove(id);
        }

        knownStates = states;

        if (!watched.SetEquals(WatchedIds))
        {
            WatchedIds = watched;
        }
    }

    /// <summary>Forgets everything, for example when a world is left.</summary>
    public void Reset()
    {
        startTimes.Clear();
        knownStates.Clear();

        if (WatchedIds.Count > 0)
        {
            WatchedIds = new HashSet<TKey>();
        }
    }

    /// <summary>Returns the progress of the light from 0 to 1, or null when an entry does not light up.</summary>
    public float? GetGlowProgress(TKey id, long tickCount) =>
        startTimes.TryGetValue(id, out var start) && tickCount >= start && tickCount - start < GlowMilliseconds
            ? Math.Clamp((tickCount - start) / (float)GlowMilliseconds, 0, 1)
            : null;

    /// <summary>Returns whether an entry began to light up since the last call, so that one sound can be played for it.</summary>
    public bool TakeNewGlow(long tickCount)
    {
        var glowing = startTimes.Keys.Where(id => GetGlowProgress(id, tickCount) is not null).ToHashSet();
        var hasNew = glowing.Any(id => !announced.Contains(id));
        announced = glowing;
        return hasNew;
    }

    /// <summary>Returns the brightness from 0 to 1 for a progress: a quick rise and a slow end.</summary>
    public static float GetBrightness(float progress)
    {
        const float rise = RiseMilliseconds / (float)GlowMilliseconds;
        return progress < rise ? progress / rise : (1 - progress) / (1 - rise);
    }

    /// <summary>
    /// Returns how opaque an entry is. A completed one goes from 1 down to 0 at the end of its stay, and remains
    /// invisible until it is no longer supplied.
    /// </summary>
    public float GetOpacity(TKey id, bool isDone, long tickCount) =>
        startTimes.TryGetValue(id, out var start)
            ? Math.Clamp((StayMilliseconds - (tickCount - start)) / (float)FadeMilliseconds, 0, 1)
            : isDone && !WatchedIds.Contains(id) ? 0 : 1;

    private bool IsStaying(TKey id, long tickCount) =>
        startTimes.TryGetValue(id, out var start) && tickCount - start < StayMilliseconds;
}
