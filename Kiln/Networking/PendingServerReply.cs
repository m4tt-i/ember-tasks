namespace EmberTasks.Kiln.Networking;

/// <summary>
/// Tracks one outstanding server request and how long the client has been waiting for its reply.
/// </summary>
/// <remarks>
/// The server deliberately ignores requests that it cannot attribute to a player, for example while that player is still
/// joining. Without a deadline, one ignored request would leave the client waiting until it disconnects.
/// Times are monotonic milliseconds such as <see cref="Environment.TickCount64"/>, so clock changes have no effect.
/// </remarks>
internal sealed class PendingServerReply
{
    /// <summary>
    /// Gets the time after which an unanswered request may be sent again.
    /// </summary>
    public const long TimeoutMilliseconds = 5_000;

    private long startedAt;

    /// <summary>
    /// Gets the identifier of the outstanding request, or null when no reply is expected.
    /// </summary>
    public Guid? RequestId { get; private set; }

    /// <summary>
    /// Starts waiting for a new request and returns its identifier.
    /// </summary>
    public Guid Start(long now)
    {
        var requestId = Guid.NewGuid();
        RequestId = requestId;
        startedAt = now;
        return requestId;
    }

    /// <summary>
    /// Stops waiting for a reply.
    /// </summary>
    public void Clear() => RequestId = null;

    /// <summary>
    /// Returns whether a request is outstanding and its deadline has passed.
    /// </summary>
    public bool IsOverdue(long now) => RequestId is not null && now - startedAt >= TimeoutMilliseconds;
}
