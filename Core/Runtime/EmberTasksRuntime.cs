namespace EmberTasks.Core.Runtime;

/// <summary>
/// Describes the execution context that Ember Tasks can support without depending on a framework API.
/// </summary>
/// <remarks>
/// Framework adapters provide the observed facts. Core code owns the classification and text representation so that
/// future application logic remains independent from Kiln service types.
/// </remarks>
internal readonly record struct EmberTasksRuntime(
    EmberTasksRuntimeKind Kind,
    bool IsInGame,
    bool HasNetworkTransport,
    bool IsConnectedToKilnServer,
    string KilnVersion)
{
    /// <summary>
    /// Creates a runtime description from facts supplied by a framework adapter.
    /// </summary>
    public static EmberTasksRuntime Create(
        bool isClient,
        bool isDedicatedServer,
        bool isHosting,
        bool isRemoteClient,
        bool isInGame,
        bool hasNetworkTransport,
        bool isConnectedToKilnServer,
        string kilnVersion)
    {
        var kind = isDedicatedServer
            ? EmberTasksRuntimeKind.DedicatedServer
            : isHosting
                ? EmberTasksRuntimeKind.LocalHost
                : isRemoteClient
                    ? EmberTasksRuntimeKind.RemoteClient
                    : isClient
                        ? EmberTasksRuntimeKind.Client
                        : EmberTasksRuntimeKind.ServerRuntime;

        return new EmberTasksRuntime(
            Kind: kind,
            IsInGame: isInGame,
            HasNetworkTransport: hasNetworkTransport,
            IsConnectedToKilnServer: isConnectedToKilnServer,
            KilnVersion: kilnVersion);
    }

    /// <summary>
    /// Creates a concise, English diagnostic message suitable for server and client logs.
    /// </summary>
    public string Describe()
    {
        return $"Runtime: {Kind.ToLogValue()}; " +
               $"in-game={IsInGame}; " +
               $"network-transport={HasNetworkTransport}; " +
               $"connected-kiln-server={IsConnectedToKilnServer}; " +
               $"kiln={KilnVersion}.";
    }
}
