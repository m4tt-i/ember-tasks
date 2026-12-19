namespace EmberTasks.Core.Server;

/// <summary>
/// Identifies the verified Steam account that owns one personal server-task collection.
/// </summary>
/// <remarks>
/// This value is deliberately an account identity rather than a player or character name. Server adapters must create it
/// only from Kiln's authenticated player or command context; names are display data and must never identify persisted data.
/// </remarks>
internal readonly record struct ServerTaskOwner
{
    private ServerTaskOwner(ulong steamId)
    {
        SteamId = steamId;
    }

    /// <summary>
    /// Gets the persistent SteamID64 used as the PlayerData key.
    /// </summary>
    public ulong SteamId { get; }

    /// <summary>
    /// Creates a validated owner from a verified SteamID64.
    /// </summary>
    public static ServerTaskOwner FromSteamId(ulong steamId)
    {
        if (steamId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(steamId), "A personal server-task owner requires a non-zero SteamID64.");
        }

        return new ServerTaskOwner(steamId);
    }

    /// <inheritdoc />
    public override string ToString() => SteamId.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
