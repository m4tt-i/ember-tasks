# Ember Tasks

Ember Tasks is an open-source task management mod for Enshrouded, built with Kiln.

## Status

Version 0.1.1 introduces framework-independent in-memory task operations. Tasks can be created, edited, completed, reopened, deleted, searched, filtered, and sorted through Core application logic. Runtime classification remains isolated from Kiln APIs, and Kiln TestKit verifies the model and operation rules in an offline harness. It does not yet provide persistence, task scopes, networking channels, commands, or a user interface.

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

The test project verifies the load and runtime-diagnostic foundation. It does not yet test task-management behavior because no such behavior exists. Build, packaging, and in-game verification are documented in [docs/TESTING.md](docs/TESTING.md).

## AI-Assisted Development

Ember Tasks is developed with AI assistance. All framework-specific implementation is checked against the official Kiln documentation before use.

## License

This project is licensed under the [MIT License](LICENSE).
