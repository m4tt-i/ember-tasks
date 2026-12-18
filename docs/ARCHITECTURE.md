# Architecture

## Current scope

Version 0.1.1 contains a minimal Kiln mod entry point, runtime diagnostics, framework-independent task data models, and in-memory task operations. It does not persist data, change game state, open network channels, or provide a user interface.

The generated manifest declares `side: both`, `clients: none`, Kiln API version `0.2.64`, and the SPDX license expression `MIT`. This preserves the universal deployment direction while allowing players without Ember Tasks to join a server that runs the mod.

## Module boundaries

| Area | Responsibility | Kiln dependency |
| --- | --- | --- |
| `Core/Runtime` | Classifies runtime facts and formats diagnostic text. | None |
| `Core/Tasks` | Defines validated task data, identifiers, categories, priorities, statuses, timestamps, operations, queries, and change events. | None |
| `Kiln/Runtime` | Reads Kiln services after availability checks and translates their facts for Core. | Kiln APIs |
| `Kiln/EmberTasksMod.cs` | Owns the Kiln lifecycle and client tick subscription. | Kiln APIs |
| `tests/EmberTasks.Tests` | Loads the mod in Kiln TestKit's offline harness. | Kiln TestKit |

Future application logic belongs in `Core` unless it must directly access a Kiln API. Client, server, storage, networking, and public API modules will be introduced only when their roadmap milestones require them.

## Client and server responsibilities

The current version only observes execution context. A dedicated server, local host, remote client, client main menu, and generic server runtime are classified without enabling different task features. `TaskManager` is an in-memory application service with no owner or scope. Future server-owned data and permissions must remain server-side; future local client data must remain separate until an explicit synchronization feature exists.

## Configuration convention

Version 0.1.0 introduces no persisted configuration because no configurable behavior exists yet. When configuration is introduced, client preferences and server policy must use separate models and storage. Configuration loading, validation, migrations, and persistence are deferred to the roadmap milestone that implements them.

## Logging convention

- Use English messages.
- Prefix Ember Tasks messages with the mod name and version when the message identifies a lifecycle or runtime transition.
- Log state transitions once instead of on every tick.
- Do not log task content, player data, local file paths, credentials, or tokens.
- Keep framework-specific diagnostics in the Kiln layer.

## Testing boundary

Kiln TestKit verifies loading and diagnostic behavior without a running game. It does not verify client rendering, local hosting, networking, or dedicated-server behavior in a real Enshrouded process. Those checks remain documented separately as in-game tests.
