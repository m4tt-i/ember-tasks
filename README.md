# Ember Tasks

Ember Tasks is an open-source task management mod for Enshrouded, built with Kiln.

## Status

Version 0.3.6 keeps private local tasks available everywhere and shows `World tasks` only while the player hosts a world. Its client window has collapsible filters and independently collapsible personal and world task sections, direct completion checkboxes, readable priority colors, a selected-task detail panel, a separate task editor, and Escape-to-close behavior. Each task section has a compact `+` button with its own click target to create a task in that scope. It also provides server chat commands for personal and shared server tasks, selected by title instead of exposed identifiers. Press `Alt+Q` to open the current client window, or use `/todo help` on a server running Ember Tasks. Tasks can use built-in or custom categories; custom categories are stored only in their matching local or hosted-world scope. The mod never transfers local task data or categories to a server. Server windows and remote client synchronization are not included.

## Server commands

Players can manage only their own personal server tasks:

```text
/todo list
/todo all
/todo add <title>
/todo done|undo|delete <title search>
/todo edit <title search> | <new title>
/todo category <title search> | <built-in-category>
/todo priority <title search> | <low|normal|high>
```

The title search is case-insensitive and must find exactly one task. If several titles match, the command lists them and changes nothing; use a more specific word or phrase. Prefix the same commands with `/todo shared` for shared tasks. Shared task changes require the Kiln permission node `ember-tasks.todo.shared.manage`, which defaults to server administrators. `/todo help` lists the in-game syntax.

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

The test project verifies task models, category migration and validation, in-memory operations, local file persistence, PlayerData isolation, permission-checked command behavior, backup behavior, corrupt-data protection, failed-write recovery, configuration defaults, and the runtime diagnostic foundation. Real-game verification is required for dedicated-server commands and persistence, custom-category controls, hosted-world storage, and client rendering. Build, packaging, and in-game verification are documented in [docs/TESTING.md](docs/TESTING.md).

## AI-Assisted Development

Ember Tasks is developed with AI assistance. All framework-specific implementation is checked against the official Kiln documentation before use.

## License

This project is licensed under the [MIT License](LICENSE).
