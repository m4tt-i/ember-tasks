using EmberTasks.Core.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Runtime;

/// <summary>
/// Reads Kiln-specific runtime facts and translates them into the framework-independent core model.
/// </summary>
internal static class KilnRuntimeDetector
{
    /// <summary>
    /// Reads the currently available Kiln runtime state.
    /// </summary>
    public static EmberTasksRuntime Detect()
    {
        var hasClientService = Client.Available;
        var isClient = hasClientService && Client.IsClient;
        var hasNetworkTransport = Network.Available;

        return EmberTasksRuntime.Create(
            isClient: isClient,
            isDedicatedServer: hasClientService && Client.IsDedicatedServer,
            isHosting: isClient && Client.IsHosting,
            isRemoteClient: isClient && Client.IsRemote,
            isInGame: isClient && Client.InGame,
            hasNetworkTransport: hasNetworkTransport,
            isConnectedToKilnServer: isClient && hasNetworkTransport && Network.ServerHasKiln,
            kilnVersion: Game.KilnVersion);
    }
}
