namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Lets the entries of a HUD panel fade in and glide to a new place instead of jumping there.
/// </summary>
/// <remarks>
/// All positions are panel units below the panel's top edge. Call <see cref="Update"/> once per drawn frame, on one
/// thread. After a pause, for example behind a menu, entries are at their places at once.
/// </remarks>
internal sealed class HudMotion<TKey>
    where TKey : notnull
{
    /// <summary>How long a new entry waits until the others have made room for it.</summary>
    public const long FadeDelayMilliseconds = 120;

    /// <summary>How long a new entry takes to appear.</summary>
    public const long FadeMilliseconds = 350;

    // After this time, about two thirds of the way are done. The movement starts quickly and ends slowly.
    private const float GlideMilliseconds = 110;
    private const float SnapDistance = 0.3f;

    private readonly record struct Entry(float Top, long AppearedAt);

    private Dictionary<TKey, Entry> entries = [];
    private long sheetAppearedAt;
    private long updatedAt;

    /// <summary>Gets the current height of the sheet.</summary>
    public float Height { get; private set; }

    /// <summary>Moves every entry towards its place. Entries that are no longer supplied are forgotten.</summary>
    /// <param name="targets">All entries with their places.</param>
    /// <param name="height">The height that the sheet should have.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    /// <param name="isEnabled">Whether entries fade and glide. Otherwise they change at once.</param>
    public void Update(IEnumerable<(TKey Id, float Top)> targets, float height, long tickCount, bool isEnabled)
    {
        var step = isEnabled ? 1 - MathF.Exp(-MathF.Max(0, tickCount - updatedAt) / GlideMilliseconds) : 1;
        var isNewSheet = entries.Count == 0;
        var updated = new Dictionary<TKey, Entry>();

        foreach (var (id, top) in targets)
        {
            updated[id] = entries.TryGetValue(id, out var entry)
                ? entry with { Top = Approach(entry.Top, top, step) }
                : new Entry(top, isEnabled ? tickCount : tickCount - FadeDelayMilliseconds - FadeMilliseconds);
        }

        if (isNewSheet)
        {
            sheetAppearedAt = isEnabled ? tickCount : tickCount - FadeMilliseconds;
        }

        Height = isNewSheet ? height : Approach(Height, height, step);
        entries = updated;
        updatedAt = tickCount;
    }

    /// <summary>Forgets everything, so that the next entries appear together with their sheet.</summary>
    public void Reset() => entries.Clear();

    /// <summary>Returns where an entry is now, or the given place when it is unknown.</summary>
    public float GetTop(TKey id, float fallback) => entries.TryGetValue(id, out var entry) ? entry.Top : fallback;

    /// <summary>Returns how opaque an entry is, from 0 to 1.</summary>
    public float GetOpacity(TKey id, long tickCount) =>
        entries.TryGetValue(id, out var entry) ? GetProgress(tickCount - entry.AppearedAt - FadeDelayMilliseconds) : 1;

    /// <summary>Returns how opaque the sheet is, from 0 to 1. It fades in only when the panel was empty before.</summary>
    public float GetSheetOpacity(long tickCount) => GetProgress(tickCount - sheetAppearedAt);

    private static float GetProgress(long elapsed) => Math.Clamp(elapsed / (float)FadeMilliseconds, 0, 1);

    private static float Approach(float current, float target, float step)
    {
        var next = current + ((target - current) * step);
        return MathF.Abs(target - next) < SnapDistance ? target : next;
    }
}
