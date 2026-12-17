namespace EmberTasks.Core.Runtime;

/// <summary>
/// Identifies the high-level execution context that determines future client and server responsibilities.
/// </summary>
internal enum EmberTasksRuntimeKind
{
    ServerRuntime,
    DedicatedServer,
    LocalHost,
    RemoteClient,
    Client
}

internal static class EmberTasksRuntimeKindExtensions
{
    public static string ToLogValue(this EmberTasksRuntimeKind kind)
    {
        return kind switch
        {
            EmberTasksRuntimeKind.DedicatedServer => "dedicated-server",
            EmberTasksRuntimeKind.LocalHost => "local-host",
            EmberTasksRuntimeKind.RemoteClient => "remote-client",
            EmberTasksRuntimeKind.Client => "client",
            _ => "server-runtime"
        };
    }
}
