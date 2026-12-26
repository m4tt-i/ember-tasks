namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Combines the size-limited pages of one server-task refresh into complete personal and shared lists.
/// </summary>
/// <remarks>
/// Tasks can change while pages are being requested, which may shift a task onto two pages. Duplicate identifiers are
/// therefore ignored. The server also sends a change notice in that case, which starts another complete refresh.
/// </remarks>
internal sealed class ServerTaskSnapshotAssembler
{
    private readonly ScopePages personal = new();
    private readonly ScopePages shared = new();

    /// <summary>
    /// Gets the offset of the next personal-task page.
    /// </summary>
    public int PersonalOffset => personal.NextOffset;

    /// <summary>
    /// Gets the offset of the next shared-task page.
    /// </summary>
    public int SharedOffset => shared.NextOffset;

    /// <summary>
    /// Gets whether both scopes have been received completely.
    /// </summary>
    public bool IsComplete => personal.IsComplete && shared.IsComplete;

    /// <summary>
    /// Gets the combined personal-task list.
    /// </summary>
    public ServerTaskSnapshotPage Personal => personal.ToPage();

    /// <summary>
    /// Gets the combined shared-task list.
    /// </summary>
    public ServerTaskSnapshotPage Shared => shared.ToPage();

    /// <summary>
    /// Adds one reply that was requested with the current offsets.
    /// </summary>
    public void Add(ServerTaskSnapshotPage personalPage, ServerTaskSnapshotPage sharedPage)
    {
        ArgumentNullException.ThrowIfNull(personalPage);
        ArgumentNullException.ThrowIfNull(sharedPage);
        personal.Add(personalPage);
        shared.Add(sharedPage);
    }

    private sealed class ScopePages
    {
        private readonly List<ServerTaskSnapshotTask> tasks = [];
        private readonly HashSet<Guid> identifiers = [];
        private bool isAvailable;
        private bool hasMore;

        public int NextOffset { get; private set; }

        public bool IsComplete { get; private set; }

        public void Add(ServerTaskSnapshotPage page)
        {
            // Both scopes share one request. A finished scope is still included in later replies and must not change.
            if (IsComplete)
            {
                return;
            }

            isAvailable = page.IsAvailable;

            if (!page.IsAvailable)
            {
                // The permission or storage became unavailable, so earlier pages must no longer be shown.
                tasks.Clear();
                hasMore = false;
                IsComplete = true;
                return;
            }

            foreach (var task in page.Tasks)
            {
                if (identifiers.Add(task.Id))
                {
                    tasks.Add(task);
                }
            }

            var followingOffset = NextOffset + page.Tasks.Length;
            hasMore = page.HasMore;

            // An empty page or an offset beyond the protocol limit cannot make progress and must not loop forever.
            IsComplete = !page.HasMore
                || page.Tasks.Length == 0
                || followingOffset > ServerTaskSnapshotPage.MaximumOffset;

            if (!IsComplete)
            {
                NextOffset = followingOffset;
            }
        }

        public ServerTaskSnapshotPage ToPage() => new(isAvailable, hasMore, [.. tasks]);
    }
}
