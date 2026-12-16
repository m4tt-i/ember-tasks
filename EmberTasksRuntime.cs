using Kiln;

namespace EmberTasks;

/// <summary>
/// Reads Kiln runtime facts without starting application features or network communication.
/// </summary>
/// <remarks>
/// The snapshot is intentionally informational. It lets later versions choose client and server
/// responsibilities from verified Kiln APIs without treating an unavailable service as an error.
/// </remarks>
internal readonly record struct EmberTasksRuntime(
    bool IsClient,
    bool IsDedicatedServer,
    bool IsHosting,
    bool IsRemoteClient,
    bool IsInGame,
    bool HasNetworkTransport,
    bool ServerHasKiln,
    string KilnVersion)
{
    /// <summary>
    /// Reads the currently available Kiln runtime state.
    /// </summary>
    public static EmberTasksRuntime Detect()
    {
        var hasClientService = Client.Available;
        var isClient = hasClientService && Client.IsClient;
        var hasNetworkTransport = Network.Available;

        return new EmberTasksRuntime(
            IsClient: isClient,
            IsDedicatedServer: hasClientService && Client.IsDedicatedServer,
            IsHosting: isClient && Client.IsHosting,
            IsRemoteClient: isClient && Client.IsRemote,
            IsInGame: isClient && Client.InGame,
            HasNetworkTransport: hasNetworkTransport,
            ServerHasKiln: isClient && hasNetworkTransport && Network.ServerHasKiln,
            KilnVersion: Game.KilnVersion);
    }

    /// <summary>
    /// Creates a concise, English log message suitable for server and client diagnostics.
    /// </summary>
    public string Describe()
    {
        var execution = IsDedicatedServer
            ? "dedicated-server"
            : IsHosting
                ? "local-host"
                : IsRemoteClient
                    ? "remote-client"
                    : IsClient
                        ? "client"
                        : "server-runtime";

        return $"Runtime: {execution}; " +
               $"in-game={IsInGame}; " +
               $"network-transport={HasNetworkTransport}; " +
               $"connected-kiln-server={ServerHasKiln}; " +
               $"kiln={KilnVersion}.";
    }
}
