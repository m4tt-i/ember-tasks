namespace EmberTasks.Core.Integration;

/// <summary>
/// Describes the stable, read-only capabilities exposed through the first
/// Ember Tasks community-library contract.
/// </summary>
[Flags]
internal enum EmberTasksCapabilityFlags : uint
{
    None = 0,

    /// <summary>
    /// The provider supports the versioned capability handshake only.
    /// </summary>
    ReadOnlyCapabilityHandshake = 1 << 0,
}
