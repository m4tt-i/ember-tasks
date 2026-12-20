# Architecture

## Current scope

Version 0.4.8 contains a client task window with collapsible filters and personal and locally hosted-world task sections, compact round completion checkboxes, color-coded task titles, a selected-task detail panel, a separate task editor, scope-owned custom categories, server-owned personal task storage, shared world task storage, permission-checked server chat commands, and a Kiln ServerUi window for server-owned tasks. On a compatible remote-server connection, the same window displays personal-server and shared-server snapshots instead of local tasks and exposes only the actions allowed by the server's existing permissions.

The generated manifest declares `side: both`, `clients: none`, Kiln API version `0.2.64`, and the SPDX license expression `MIT`. This preserves the universal deployment direction while allowing players without Ember Tasks to join a server that runs the mod.

## Module boundaries

| Area | Responsibility | Kiln dependency |
| --- | --- | --- |
| `Core/Runtime` | Classifies runtime facts and formats diagnostic text. | None |
| `Core/Tasks` | Defines validated task data, identifiers, categories, priorities, statuses, timestamps, operations, queries, and change events. | None |
| `Core/Storage` | Defines the versioned storage document, validation, local JSON storage, fixed backup behavior, and scope-neutral coordination. | None |
| `Configuration` | Defines independently registered client and server configuration models. | Kiln config registration at the composition boundary |
| `Kiln/Runtime` | Reads Kiln services after availability checks and translates their facts for Core. | Kiln APIs |
| `Kiln/Storage` | Adapts world-owned task storage to Kiln `WorldData` and publishes immutable world-task snapshots after safe loading. | Kiln Saves API |
| `Kiln/Commands` | Adapts authenticated chat commands to personal and shared server task operations with explicit permission checks. | Kiln Chat and Permissions APIs |
| `Kiln/Networking` | Discovers a compatible server and retrieves bounded, permission-derived server-task snapshots without transmitting local data. | Kiln Network and Players APIs |
| `Kiln/Ui` | Connects the client window, remappable key binding, and local/hosted-world scope selector to Core behavior. | Kiln UI and Client APIs |
| `Kiln/EmberTasksMod.cs` | Owns the Kiln lifecycle, client tick subscription, and hosted-world activation. | Kiln APIs |
| `locales` | Ships English text resources for Kiln locale lookup and future translation files. | Kiln locale loader |
| `tests/EmberTasks.Tests` | Loads the mod in Kiln TestKit's offline harness. | Kiln TestKit |

Future application logic belongs in `Core` unless it must directly access a Kiln API. Client, server, storage, networking, and public API modules will be introduced only when their roadmap milestones require them.

## Storage boundaries and responsibilities

`TaskManager` remains an in-memory application service with no owner or scope. `TaskCategoryCatalog` owns the custom categories for one scope and always exposes the permanent built-in categories. A task stores a stable `TaskCategoryId`; category names are separate metadata so renaming cannot change task references. `TaskPersistenceCoordinator` connects exactly one manager and one category catalog to exactly one storage adapter; it never chooses a scope or transfers data between adapters. If a write fails, it restores both tasks and categories to the last successfully persisted snapshot before rethrowing the failure.

`LocalTaskStorage` accepts a caller-provided local data directory and writes `local-tasks.json` there. Before replacing an existing document, it copies that document to the fixed `local-tasks.json.backup` path. No accumulating backup history is created. A malformed document or an unsupported schema returns an invalid load result and remains unchanged; the coordinator will not enable later writes for that result.

`WorldTaskStorage` keeps shared world tasks and world-owned custom categories under a single private `WorldData` key. It has no local fallback: if `kiln.saves` is unavailable or Kiln has not finished loading world data, it reports that state instead of mixing world and local task data. Kiln owns the durable world sidecar and its consistent world backups. `WorldTaskService` activates this storage only from `WorldLoadedEvent` on the server tick, then publishes immutable snapshots for the client UI.

`PersonalServerTaskStorage` stores one personal collection under a private `PlayerData` key. Kiln keys that data by SteamID64 and current world, so the same player receives a separate server-owned collection in another world and no client-local data is involved. `ServerTaskOwner` rejects an empty identity. `PersonalServerTaskService` owns loaded collections after `WorldLoadedEvent` and disposes them before server shutdown.

`TodoCommands` is the first player-facing server adapter. It derives a personal-task owner only from `CommandContext.Source.SteamId`, refuses a source that is not an authenticated player, and never accepts an owner identifier as a command argument. It keeps stable task GUIDs internal: commands use a case-insensitive title search and mutate a task only when that search has exactly one match. Kiln permission nodes protect every scope: `ember-tasks.todo.personal`, `ember-tasks.todo.shared.view`, and `ember-tasks.todo.shared.complete` default to everyone; `ember-tasks.todo.shared.manage` defaults to administrators. Shared completion and reopening require only the completion node, while shared creation, editing, and deletion require management. The command handler does not open any network channel and works for vanilla players through ordinary chat.

`LocalTasksWindow` is initialized only when the current process has a Kiln client UI. It owns one `TaskManager` and one `TaskCategoryCatalog` connected to `LocalTaskStorage(Context.DataDirectory)`. Rendering reads immutable snapshots; local button actions are posted to the client main thread, while host-world actions are posted to the server tick through `Context.Scheduler`. The overview begins with a collapsed filter header and shows personal tasks and, only when available, locally hosted world tasks in independently collapsible sections. Task sections use compact tree controls so their `+` button has a separate click target and opens the editor for the matching scope. Each task row has a compact round checkbox and a single color-coded title; status, category, and written priority stay in the selected-task detail panel. On a compatible server connection, the window hides those local scopes and instead shows separate personal-server and shared-server snapshot sections, their details, and a connection state. When the matching action channel and permission allow it, compact `+` controls, completion checkboxes, and detail-panel editing or deletion submit an untrusted action request. Shared completion uses a separate server-derived capability from shared management, so a player can complete or reopen a shared task without receiving task-administration controls. The server validates every request, changes only its own collection, then sends a data-free update notice so every eligible client refreshes its own authorized snapshot. The category editor can create and rename custom categories, but cannot alter built-in categories or delete a category still referenced by a task. Server-category management remains unavailable in the client. The default `F8` binding is registered through Kiln and can be remapped, reset, or removed through Kiln's key-binding UI; a prior player remap remains authoritative. Escape closes either task window through Kiln's captured UI input. The windows remember their placement through Kiln.

`ServerTasksWindow` registers only when Kiln reports the `ui.server_windows` capability. It appears under `Kiln menu > Server` for a player whose verified server identity has personal-task or shared-task-view permission. The page reads only the server-owned collection belonging to that verified SteamID64 and, independently, the shared world collection. The server rebuilds an open page after every submission and every ten seconds. Every submission rechecks the viewer's permissions, personal ownership, current world availability, task identifier, and the underlying `TaskManager` operation. The opaque selected-task value is not displayed as an identifier. The server window never accesses local client task data.

`ServerCapabilityNetwork` opens an optional `ember-tasks:capabilities` channel at protocol version `2` only when `kiln.net` is available. A client sends one small discovery request after the matching channel becomes ready. The server rejects a mismatched request version or missing authenticated player and otherwise replies with capability booleans computed from the server's existing Kiln permission checks, including the distinct shared-completion and shared-management permissions. Channel version mismatch or a server without Ember Tasks produces no reply and leaves the client in the explicit `NoCompatibleServer` state. Disconnects clear the reply. The protocol deliberately has no task identifiers, titles, categories, task content, local data, or client-provided owner information.

`ServerTaskSnapshotNetwork` uses a separate optional `ember-tasks:task-snapshot` channel, so the discovery protocol remains stable. After its matching channel becomes ready, a client sends exactly one request with a new opaque request identifier and zero offsets. The server validates the request version, identifier, offsets, authenticated player entity, current permissions, and world availability for every request. Personal tasks come only from the SteamID64 read from Kiln's current player record for that entity; shared tasks require the shared-view permission. The server returns bounded pages from each permitted scope and measures their actual JSON encoding before adding each task. A reply is accepted only from the server and only when its identifier matches the current connection's request. A refresh retains the last accepted snapshot until its replacement arrives, while disconnecting clears the view and request identifier. Local tasks, local categories, client-supplied ownership, and client-supplied task data are never transmitted.

`ServerTaskActionNetwork` uses a third optional channel, `ember-tasks:task-actions`, so existing discovery and snapshot message layouts stay stable. A request contains an operation, its target scope, an opaque task identifier when needed, and editable task fields. The server ignores invalid protocol values, derives the personal collection only from the authenticated sender's current SteamID64, checks the relevant permission on every request, and uses the existing storage services to validate and persist the change. The service events also cover changes made through chat commands and ServerUi. A successful mutation sends only a protocol notice to eligible Ember Tasks clients: the owner for a personal collection, and players with shared-view permission for the shared collection. Each notified client requests a new snapshot; no task content is broadcast directly.

In a locally hosted or single-player world, `/todo` remains a server command and cannot create a personal server task unless Kiln supplies an authenticated SteamID64. The F8 window remains the supported local personal-task path. A future local-host command adapter may route this command to local storage, but it must not infer or fabricate a server identity.

A dedicated server does not initialize the task window. A local host can select the hosted-world scope after the world has loaded. A joined client, including one connected to a dedicated server, sees only private local tasks because the unavailable hosted-world scope is hidden. No local task is sent to a host or dedicated server. Personal server tasks, player ownership, permissions, and synchronization remain later work.

## Deferred remote-server display policy

When a remote Ember Tasks server later advertises that server tasks are available, the connected client's primary task window will hide private local tasks and show only tasks owned by that server. This keeps an active server session focused on its personal and shared server tasks.

The policy does not delete, move, merge, or transmit local tasks. They remain in client-local storage and become visible again when the player leaves the compatible server, connects to a server without Ember Tasks task capability, or plays offline. A locally hosted or single-player world continues to expose local and hosted-world scopes.

This policy depends on the future compatible-server discovery and capability protocol. It must not be inferred merely from a generic Kiln connection or implemented before server-owned task storage and permission validation exist.

## Schema and migration policy

The current durable document has schema version `2`. Version `1` stored the original category enum number; version `2` stores each task's stable category identifier plus custom category definitions. The migration maps every version-one numeric value explicitly to its original permanent built-in identifier. The same document format is used independently for local storage, shared `WorldData`, and personal `PlayerData`. Every stored task and custom category is validated before storage is enabled. A task that references a missing category, a duplicate custom category, an attempt to redefine a built-in category, or an unknown schema is preserved and rejected rather than guessed or overwritten. Future releases must add an explicit migration from each supported earlier schema before accepting it.

## Configuration convention

`EmberTasksClientConfiguration` and `EmberTasksServerConfiguration` are registered separately with Kiln as client and server configurations. Kiln owns their files below its configuration directory and generates schemas from their public properties. Version 0.1.3 exposes only `EnableRuntimeDiagnostics`; it controls the existing runtime and unload diagnostic messages in the matching scope. Future settings must be added only when their behavior exists, must remain in the appropriate scope, and must use a migration when a persisted meaning changes.

## Localization convention

`locales/en.json` is the required English source of truth. New visible text must use stable, descriptive keys there before optional translation files are added. Kiln resolves a player's language and falls back to English when a locale or key is missing. Version 0.3.0 uses these keys for visible task-window labels, built-in category names, scope choice, category controls, and actions. Custom category names are player-created data and are not localization keys.

## Logging convention

- Use English messages.
- Prefix Ember Tasks messages with the mod name and version when the message identifies a lifecycle or runtime transition.
- Log state transitions once instead of on every tick.
- Do not log task content, player data, local file paths, credentials, or tokens.
- Keep framework-specific diagnostics in the Kiln layer.

## Testing boundary

Kiln TestKit verifies loading and diagnostic behavior without a running game. It does not verify client rendering, local hosting, networking, or dedicated-server behavior in a real Enshrouded process. Those checks remain documented separately as in-game tests.
