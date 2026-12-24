using EmberTasks.Core.Integration;
using Kiln;

namespace EmberTasks.Kiln.Integration;

/// <summary>
/// Publishes Ember Tasks' intentionally minimal first community-library
/// contract. It exposes no task data and cannot mutate any task collection.
/// </summary>
internal sealed class EmberTasksCommunityLibrary
{
    internal const uint ContractMajorVersion = 1;

    private readonly ModLibraries libraries;

    internal EmberTasksCommunityLibrary(ModLibraries libraries)
    {
        this.libraries = libraries;
    }

    internal void Register()
    {
        libraries.Provide(global::Kiln.Contracts.Ember_2Dtasks.Api.Capabilities, ReadCapabilities);
    }

    private static LibraryAnswer<uint> ReadCapabilities(uint requestedMajorVersion)
    {
        return requestedMajorVersion == ContractMajorVersion
            ? LibraryAnswer<uint>.Accept((uint)EmberTasksCapabilityFlags.ReadOnlyCapabilityHandshake)
            : LibraryAnswer<uint>.Reject();
    }
}
