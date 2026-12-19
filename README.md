# Ember Tasks

Ember Tasks is an open-source task management mod for Enshrouded, built with Kiln.

## Status

Version 0.1.3 adds separated Kiln client and server configuration files plus the first English locale resource. Runtime diagnostics can now be enabled or disabled independently for a client and a server. The persistence foundation remains available, but no current feature selects a task-storage scope or creates task data in-game. The mod does not yet provide a user interface, commands, ownership, permissions, networking, or synchronization.

## Requirements

- .NET SDK 10.0.405 or a compatible later feature-band SDK.
- Kiln runtime 0.2.0-dev.33.8.
- Kiln SDK 0.2.0-dev.33.8.

The Kiln runtime and SDK must use matching versions.

## Build

Restore packages and create a release package with:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

Kiln packaging creates a `.kiln` package and a release ZIP in the build output when the build succeeds.

Run the available automated tests with:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

## Testing

The test project verifies task models, in-memory operations, file persistence, backup behavior, corrupt-data protection, configuration defaults, and the runtime diagnostic foundation. World storage and configuration-file editing require real Kiln environments and have not yet been tested in-game. Build, packaging, and in-game verification are documented in [docs/TESTING.md](docs/TESTING.md).

## AI-Assisted Development

Ember Tasks is developed with AI assistance. All framework-specific implementation is checked against the official Kiln documentation before use.

## License

This project is licensed under the [MIT License](LICENSE).
