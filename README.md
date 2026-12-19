# Ember Tasks

Ember Tasks is an open-source task management mod for Enshrouded, built with Kiln.

## Status

Version 0.3.0 keeps private local tasks available everywhere and shows `World tasks` only while the player hosts a world. It also establishes server-owned personal task storage per verified SteamID64 and a shared task collection per world, but exposes neither through commands nor ServerUi yet. Press `Alt+Q` to open the current client window. Tasks can use built-in or custom categories; custom categories are stored only in their matching local or hosted-world scope. The mod never transfers local task data or categories to a server. Server commands, player-facing permissions, networking, and synchronization are not included.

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

The test project verifies task models, category migration and validation, in-memory operations, local file persistence, PlayerData isolation, backup behavior, corrupt-data protection, failed-write recovery, configuration defaults, and the runtime diagnostic foundation. Real-game verification is required for dedicated-server persistence, custom-category controls, hosted-world storage, and client rendering. Build, packaging, and in-game verification are documented in [docs/TESTING.md](docs/TESTING.md).

## AI-Assisted Development

Ember Tasks is developed with AI assistance. All framework-specific implementation is checked against the official Kiln documentation before use.

## License

This project is licensed under the [MIT License](LICENSE).
