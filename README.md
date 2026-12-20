# Ember Tasks

Ember Tasks is an open-source task management mod for Enshrouded, built with Kiln.

## Status

Version 0.4.8 keeps private local tasks available everywhere and shows `World tasks` only while the player hosts a world. Its client window has collapsible filters and independently collapsible personal and world task sections, compact round completion checkboxes, color-coded task titles, a selected-task detail panel, a separate task editor, and Escape-to-close behavior. A Kiln player connected to a remotely hosted server running Ember Tasks can also open the `Ember Tasks` entry in `Kiln menu > Server` to manage personal server tasks and, when permitted, shared server tasks. The server window does not require the Ember Tasks client mod. Press `F8` to open the task window, or use `/todo help` for chat commands. A compatible remote-server connection hides local tasks in that window and shows personal-server and shared-server sections. Players may complete or reopen shared tasks when granted the completion permission; creating, editing, and deleting shared tasks remain administrator actions. Every accepted server change refreshes connected Ember Tasks clients without clearing the last confirmed list first. Local tasks and categories are never transmitted and return after leaving the server.

The default binding is `F8`. Kiln preserves a player's existing key choice, so a player who previously remapped Ember Tasks must use Kiln's key-binding menu to reset the binding to the new default.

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

The title search is case-insensitive and must find exactly one task. If several titles match, the command lists them and changes nothing; use a more specific word or phrase. Prefix the same commands with `/todo shared` for shared tasks. `ember-tasks.todo.shared.complete` defaults to everyone and permits only `done` and `undo`; `ember-tasks.todo.shared.manage` defaults to server administrators and is required for shared creation, editing, category or priority changes, and deletion. `/todo help` lists the in-game syntax.

## Requirements

- .NET SDK 10.0.405 or a compatible later feature-band SDK.
- Kiln runtime 0.2.0-dev.33.8 or a compatible later runtime.
- Kiln SDK 0.2.0-dev.33.8.

Use the same Kiln runtime build on the client and dedicated server for multiplayer testing. The SDK is the build-time dependency and may remain on the compatible 0.2.0-dev.33.8 API baseline until Ember Tasks adopts a newer API.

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
