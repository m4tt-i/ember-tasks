# Testing

## Version 0.4.8 scope

The verification target is smooth server-task refresh. After completing or reopening a personal or shared server task through F8, the previous confirmed list must remain visible until the new server-authoritative snapshot replaces it. The connection must still clear the view on disconnect.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### In-game verification

- On a compatible server, repeatedly complete and reopen a personal task and a permitted shared task through F8. Confirm the task list does not disappear, show an empty state, or visibly reload between actions.
- Confirm the server-confirmed status still appears shortly after each click and persists after closing and reopening F8.
- Leave the server and confirm that the remote snapshot still disappears and local tasks return.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.8.kiln` package declares version `0.4.8` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.7 scope

The verification target is the compact round checkbox presentation. Local and remote task rows must retain their existing completion behavior while the checkbox uses a smaller rounded native Kiln frame.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### In-game verification

- Open F8 in a local world and on a compatible remote server. Confirm checkboxes are visibly smaller and round, remain easy to click, and do not overlap task titles.
- Complete and reopen one personal task and, when permitted, one shared task. Confirm the normal refresh and persistence behavior remains unchanged.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.7.kiln` package declares version `0.4.7` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.6 scope

The verification target is the compact task-list presentation and the separate shared-completion permission. Every local and remote task row must show only its checkbox, when permitted, and its color-coded title. Status, category, and written priority remain in the detail panel after selection. On a compatible server, a player with shared-view and shared-completion permission but without shared-management permission may complete or reopen shared tasks, but cannot create, edit, or delete them.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check. The command test verifies that a non-administrator can complete and reopen a shared task but cannot create or delete one.

### In-game verification

- In a local world, confirm every personal and world task row contains no status, category, or priority metadata line. Confirm low, normal, and high titles render green, yellow, and red respectively and that selecting one still shows its status, category, and written priority in the detail panel.
- On a dedicated server, repeat the compact-row check for personal-server and shared-server tasks.
- Join as a non-administrator. Confirm the capability log reports `complete-shared=True; manage-shared=False`, shared checkboxes appear, and the `+`, edit, and delete controls remain absent. Complete and reopen one shared task through F8 and confirm the refreshed state persists.
- Confirm `/todo shared done <title>` and `/todo shared undo <title>` work for that non-administrator, while `/todo shared add <title>` and `/todo shared delete <title>` are refused.
- Open the Kiln Server window as the same player. Confirm it offers completion and reopening for shared tasks but no shared create or delete action.

### In-game result

The project owner verified the compact task rows, priority-title colors, and shared-task completion behavior in a real game session. Shared task completion works for a non-administrator while shared task creation, editing, and deletion remain restricted. The local-host `/todo add` behavior remains intentionally deferred because that server command has no authenticated SteamID64 in that runtime; local personal tasks continue to work through F8.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.6.kiln` package declares version `0.4.6` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.5 scope

The verification target is scope selection by runtime and delayed permission availability. In single-player and locally hosted worlds, F8 must show local personal tasks and hosted-world tasks, never server snapshot sections. On a remote compatible server, the server scopes must remain active and a shared-task administrator must eventually receive shared mutation controls after the capability refresh. A non-administrator must not receive shared mutation controls.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Start a single-player or locally hosted world. Confirm F8 shows personal local tasks and world tasks, and that creating either through the appropriate local UI works.
- Connect to the dedicated server as a shared-task administrator. Confirm the Ember Tasks log eventually reports `manage-shared=True`, then verify shared `+`, checkbox, edit, and delete controls appear.
- Connect as a non-administrator. Confirm the capability log reports `manage-shared=False` and shared tasks remain visible without shared mutation controls.
- Confirm `/todo` remains a server-only interface: in a local world its personal-server command can refuse when no authenticated SteamID64 is available, while local personal tasks remain available through F8.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.5.kiln` package declares version `0.4.5` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.4 scope

The verification target is the connection-time permission refresh and the server task editor. On an administrator account, the F8 window must show shared task controls after the initial snapshot and capability refresh. On a non-administrator account, those controls must remain absent even though shared tasks stay visible. The personal and shared `+` controls must keep the editor open until the player closes it or submits an action.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.4 package on the dedicated test server and Ember Tasks client, then reconnect after the server has loaded the package.
- As a shared-task administrator, confirm `+`, checkboxes, and detail-panel edit/delete controls appear in both the personal and shared sections after opening F8.
- As a non-administrator with shared-view permission, confirm shared tasks remain visible but all shared mutation controls are absent.
- Use `+` in each permitted section and confirm the editor remains visible, creates the task after submission, and closes only after the request is sent or the player closes it.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.4.kiln` package declares version `0.4.4` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.3 scope

The verification target is server-authoritative task actions and refresh propagation. The `F8` window must expose only the actions allowed by the server capability reply and current permission checks. A request must never identify a personal owner. After a successful mutation through the F8 window, `/todo`, or ServerUi, eligible Ember Tasks clients must receive a data-free notice and retrieve a fresh permission-filtered snapshot. Local tasks remain hidden during the compatible connection and must remain unchanged on disk.

### Automated verification

The offline Kiln TestKit harness verifies the versioned mod lifecycle, task-domain validation, storage behavior, command permissions, snapshot paging, and that a persisted personal-server mutation raises the owner-scoped change event. It does not simulate an interactive network pair, Kiln UI rendering, or multi-client propagation.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.3 package on a dedicated test server and on a Kiln client with Ember Tasks. Create at least one personal and one shared server task before connecting.
- Open `F8`. Confirm personal tasks have `+`, completion checkboxes, and detail-panel edit/delete controls. Confirm shared tasks show the same controls only to an account with `ember-tasks.todo.shared.manage`.
- Create, edit, complete, reopen, and delete one personal task through F8. Confirm each change appears immediately after the refreshed snapshot, persists after reconnecting, and matches `/todo all` and Kiln ServerUi.
- As a shared-task administrator, repeat the actions for a shared task. As a non-administrator, confirm that shared controls are absent and a crafted client request is refused by the server.
- While F8 is open, create or change a task with `/todo` and then with ServerUi. Confirm the F8 window refreshes without reconnecting. With a second Ember Tasks client, confirm shared changes refresh for both clients while personal changes refresh only for the owner.
- Confirm that leaving the server restores unchanged local tasks and that the log contains no Ember Tasks errors or faults.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.3.kiln` package declares version `0.4.3` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.2 scope

The verification target is the unified client task window on a compatible Ember Tasks server. The standard `F8` window must replace local and hosted-world sections with separate read-only personal-server and shared-server snapshot sections. It must clearly show loading, connected, and unavailable states without modifying, moving, or transmitting local tasks. The existing server snapshot protocol remains the sole data source; client-side server mutations are deferred to version 0.4.3.

### Automated verification

The offline Kiln TestKit harness verifies the versioned mod lifecycle and the existing task, storage, permission, and snapshot-paging coverage. It does not render Kiln UI or simulate a connected client/server pair, so the unified client view requires a real-game check.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 42 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.2 package on a dedicated test server and on a Kiln client with Ember Tasks, then join after creating at least one personal and one shared server task.
- Open the standard window with `F8`. A player who previously remapped the binding must reset the Ember Tasks binding in Kiln's key-binding menu before `F8` becomes active.
- Confirm that the window shows `Personal Server Tasks` and permitted `Shared Server Tasks`, can select their details, and contains no local task sections, task creation controls, completion checkboxes, edit controls, or delete controls.
- Confirm that the connection status first reports loading and then read-only server tasks. Check that a server with capability discovery but without the snapshot protocol shows the unavailable state without a client error.
- Leave the compatible server and open the window again. Confirm that the original local tasks return unchanged. Confirm the Ember Tasks log reports no errors or faults during the transition.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.2.kiln` package declares version `0.4.2` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.1 scope

The verification target is read-only retrieval of server task snapshots. The server must derive the personal collection owner only from the requester's authenticated player entity and current SteamID64, and must return shared tasks only when shared-view permission is granted. The client must clear any snapshot after disconnecting and ignore a reply that does not match its current request identifier. The normal `Alt+Q` window must remain unchanged in this version.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 42 passing tests, zero failures, and one expected skipped TestKit harness check.

The offline Kiln TestKit harness does not simulate a client/server network pair. The added unit tests cover snapshot field mapping and bounded paging, while a real connection must verify the network exchange itself.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.1.kiln` package declares version `0.4.1` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- Install the same 0.4.1 package on a dedicated test server and a Kiln client, then join after creating a personal and a shared task through `/todo` or ServerUi.
- Confirm the client log contains `Ember Tasks received a server task snapshot: personal=<count>, shared=<count>.` with the expected counts and no Ember Tasks errors or faults.
- Join with an account that lacks shared-view permission and confirm the log reports `shared=0`; its snapshot must not expose shared task titles or descriptions.
- Leave the server and reconnect. Confirm that one fresh snapshot is reported for the new connection and no old task view persists.

## Version 0.4.0 scope

The verification target is optional compatible-server discovery only. When a client and server both run Ember Tasks with protocol version `1`, the client may receive capability flags derived from its authenticated server-side permissions. A server without Ember Tasks, a server with another protocol version, or a disconnected session must leave no discovery reply. This version must not retrieve tasks, alter the `Alt+Q` task view, or transmit local task data.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 40 passing tests, zero failures, and one expected skipped TestKit harness check.

Kiln TestKit's offline harness does not simulate a client/server network pair. The test run verifies the versioned mod lifecycle only; a real connected-client test remains required for the protocol handshake.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.0.kiln` package declares version `0.4.0` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- Install the same 0.4.0 package on a dedicated test server and a Kiln client, then join and confirm the client log contains `Ember Tasks discovered a compatible server.` without Ember Tasks errors or faults.
- Repeat with a server without Ember Tasks and with a client that lacks Ember Tasks. Both situations must remain usable and must not require either side to install the mod.
- Join with an account that lacks shared management permission and confirm discovery does not grant any server operation. Capability responses are not yet shown in `Alt+Q`; server authority remains exercised through `/todo` and ServerUi.

### Recorded client-server discovery test

On 2026-12-20, the project owner reported a successful 0.4.0 client connection to a compatible dedicated server. The client log showed both `Ember Tasks discovered a compatible server.` and the transition to `remote-client` with `connected-kiln-server=True`. Ember Tasks reported no faults during the observed session. This confirms the initial compatible-server handshake, not task retrieval or mixed-version behavior.

## Version 0.3.7 scope

The verification target is the Kiln ServerUi window for server-owned tasks. A player with Kiln but without the Ember Tasks client mod must be able to find the `Ember Tasks` entry under `Kiln menu > Server` after joining a compatible server. The window must isolate personal server tasks by verified player identity, expose shared tasks according to permissions, and revalidate every submitted action on the server.

### Automated verification

Kiln TestKit verifies mod loading and the versioned runtime diagnostic, but it does not simulate the interactive ServerUi transport or a real client menu. The server-window behavior therefore requires a dedicated-server and Kiln-client check.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 40 passing tests, zero failures, and one expected skipped TestKit harness check.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.3.7.kiln` package declares version `0.3.7` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- On a dedicated server with Ember Tasks, join using Kiln without the Ember Tasks client mod and open `Kiln menu > Server > Ember Tasks`.
- Create, complete, reopen, and delete a personal server task. Rejoin the server and verify the task collection persisted for that player only.
- As a non-administrator, verify shared tasks can be viewed but shared controls are absent. As an administrator, create, complete, reopen, and delete a shared task.
- Confirm a player without the personal or shared-view permission cannot see or submit to the window.
- Confirm server logs show no Ember Tasks errors or faults during the interactions.

### Recorded server-window test

The project owner reported a successful real server-window test on 2026-12-20. The `Ember Tasks` entry opened through the Kiln server menu on the dedicated-server connection. The remaining checklist above records the explicit permission and client-installation cases that should be repeated when additional test accounts are available.

## Version 0.3.3 scope

The verification target is the client task-window redesign. Personal and locally hosted world tasks must remain in separate sections; selecting either must show the correct detail panel and route its actions to the correct storage scope. The separate task editor must create and edit only in the scope that opened it. Escape must close both the overview and editor windows without changing task data.

### Automated verification

The existing Kiln TestKit mod-load test verifies the mod lifecycle only. Kiln TestKit does not simulate the client overlay, interactive keyboard input, or rendering for this window; those checks require a real client.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- Open the window with `Alt+Q`, select personal and hosted-world tasks, and verify the matching details appear on the right.
- Create and edit tasks through each `New task` button and confirm they remain in their intended scope after restarting.
- Verify high, normal, and low priority rows remain readable without relying only on their background accents.
- Verify Escape closes the overview and the separate task editor without changing task data.

## Version 0.3.2 scope

The verification target is safe title-based chat selection. Task listings must not expose GUIDs. A case-insensitive title search must change a task only when it returns exactly one matching task; a multiple-match response must leave every task unchanged. The edit, category, and priority commands must parse their task search and new value through the documented ` | ` separator.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- The command test verifies GUID-free task lists, title-based completion, title-based editing, category and priority changes, safe multiple-match refusal, personal-task isolation, and shared-task permissions.
- The test run reported forty passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- On a dedicated test server, create similarly named tasks and verify that an ambiguous title search changes nothing and displays helpful matches.
- Verify title-based personal and shared task operations with a vanilla client.
- Kiln's official live suggestion callback supplies one word at a time; it is not used for full multi-word task titles in this version.

## Version 0.3.1 scope

The verification target is command authentication and permission boundaries. `/todo` must derive a personal collection only from the authenticated command source, use the source's SteamID64, and reject shared-task mutation without the shared-management permission. Chat commands remain the only player-facing server interface in this version.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, category, configuration, server identity, PlayerData isolation, command permission, and mod-load tests passed.
- The command test verifies personal task creation and listing for an authenticated player, that a second player cannot view the first player's task, that a non-administrator cannot create a shared task, and that an administrator can create one which another player can view.
- The test run reported forty passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.1`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- On a dedicated test server, run `/todo help`, create and edit personal tasks, then restart the server and verify persistence.
- Join with a non-administrator and verify `/todo shared list` works while `/todo shared add <title>` is refused.
- Test the same commands with a vanilla client and confirm ordinary chat output and command replies remain usable.

## Version 0.3.0 scope

The verification target is the durable server-side storage boundary. Personal server tasks are stored in Kiln `PlayerData` under the verified SteamID64 of their owner and current world. Shared tasks remain in the existing `WorldData` collection. Neither collection reads client-local files, and no command, ServerUi, client network protocol, or player-facing permission operation exists in this version.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, category, configuration, server identity, PlayerData isolation, and mod-load tests passed.
- The PlayerData test stores a personal task for one SteamID64 and verifies that another SteamID64 receives an empty, separate collection.
- The test run reported thirty-nine passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Pending dedicated-server verification

- Install the 0.3.0 package on a dedicated test server and verify a clean load with no Ember Tasks errors.
- Create a personal server task through `/todo`, restart the server, and verify that it remains available only to the same Steam account.
- Verify that shared world tasks remain after a dedicated-server restart and do not expose personal PlayerData.

Version 0.3.0 itself had no user-facing server operation; version 0.3.1 now provides `/todo` so these real-server checks can be performed.

## Version 0.2.3 scope

The verification target is safe custom-category storage. Schema-one documents must map every prior numeric built-in category to its permanent identifier, while schema-two documents keep custom category identifiers and names in their owning local or hosted-world scope. Renaming must preserve the identifier used by tasks; deletion must fail while a task still references the category. This version does not add remote-server category access or synchronization.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, configuration, and mod-load tests passed.
- Migration, custom-category persistence, rename stability, deletion protection, duplicate-name validation, and failed-write recovery are covered by automated tests.
- The test run reported thirty-six passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.2.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The package archive was inspected successfully after the build.

### In-game verification

On 2026-12-19, the project owner verified version 0.2.3 in a real client:

- A local custom category can be created, assigned to a task, and retained after restarting the game.
- Renaming a custom category updates the existing task display without losing its category reference.
- A custom category that still has a task cannot be deleted; it can be deleted after the task is reassigned or removed.
- Hosted-world categories remain separate from private local categories and persist with their hosted world.

## Version 0.2.2 scope

The verification target is the client-window behavior when hosted-world storage is unavailable. The UI must hide the hosted-world selector in the main menu and on a joined client, while preserving the selector and world-task behavior for a locally hosted world. This version does not add network communication or modify stored task documents.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Existing task, persistence, configuration, and mod-load tests passed with the 0.2.2 UI lifecycle.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### In-game verification

The project owner connected a client with Ember Tasks 0.2.2 to a dedicated server started with `KILN_DISABLE=1`, so the server ran without Kiln or Ember Tasks. Local tasks remained usable.

### Remaining in-game verification

- In a locally hosted world, open the window and verify that `Local tasks` and `World tasks` remain selectable.
- Leave that hosted world and verify that the selector disappears without changing private local tasks.

## Version 0.2.1 scope

The verification target is the separation between private local tasks and host-world tasks. `WorldTaskService` activates only from Kiln's `WorldLoadedEvent`, accesses `WorldData` only on the server tick, and exposes immutable task snapshots to the client window. Remote clients must never receive a world-task view or local task data.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Existing task, persistence, configuration, and mod-load tests passed with the 0.2.1 lifecycle registration.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.1`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### In-game verification

The project owner verified the following scenarios with version 0.2.1 on 2026-12-19:

- A locally hosted world can select `World tasks`, create tasks, and retain them when that world is reopened.
- A second world has a separate world-task collection while private local tasks remain unchanged.
- Leaving a hosted world for a dedicated server falls back to `Local tasks`.
- A connected client can see `World tasks` in the scope selector but cannot select or modify it.
- The dedicated-server test did not receive or synchronize local task data.

`World tasks` remains visible but unavailable for a connected client so the scope boundary is explicit. It will become selectable only when later server-side access and synchronization work exists.

## Version 0.2.0 scope

The verification target is the client-only local task window integration. The window reads local task snapshots, posts mutations to the client main thread, and uses the existing local persistence path. Rendering, input, Kiln key-binding conflict behavior, and local file placement require a real client test.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- A storage-coordinator test verified that a failed write restores the last successfully persisted task snapshot.
- Existing model, operation, storage, configuration, and mod-load tests also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.0`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### Pending verification

- The owner verified the window, task actions, and `Alt+Q` remapping in a real client.
- Restart the client and verify local task persistence, one-backup behavior, and remembered window placement when testing future changes.
- Confirm that a connected dedicated server receives no local task data.

## Version 0.1.3 scope

The verification target is separated Kiln configuration registration, the runtime-diagnostic switch defaults, and English locale packaging. Configuration-file editing and locale lookup require a real Kiln runtime and are not represented by the offline harness.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Two configuration test cases verified the default runtime-diagnostic setting for the client and server models.
- The existing mod-load test verified that both Kiln configuration registrations succeed in Kiln TestKit's offline harness.
- Twenty-six existing tests also passed; one generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-eight passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.1.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### Pending verification

- In-game client and dedicated-server tests that edit `EnableRuntimeDiagnostics` and confirm the matching logs change.
- In-game locale lookup and English fallback behavior after visible Ember Tasks text exists.

## Version 0.1.2 scope

The verification target is the durable storage foundation. Local task documents use schema version 1, preserve task validation during restore, replace files safely, and retain one previous document as a fixed backup. Kiln world storage is limited to a capability- and readiness-guarded adapter because no in-game task entry point exists yet.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Six storage test cases verified local round trips, one-backup retention, corrupt-data protection, unsupported-schema protection, safe coordinator activation, and overwrite prevention after an invalid load.
- Ten task-model test cases, nine task-operation test cases, and one mod-load test also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-six passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.1.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.

### Pending verification

- Real-world verification of the `WorldData` adapter on a dedicated server and a locally hosted world.
- In-game task creation and local-file behavior. Version 0.1.2 has no user-facing entry point and therefore creates no task data during normal gameplay.

## Version 0.0.2 scope

The verification target is successful restore, compilation, manifest generation, package creation, and runtime diagnostic logging.

## Version 0.0.3 scope

The verification target is the architectural separation, Kiln TestKit loading, runtime diagnostic logging, manifest license metadata, compilation, and package creation. No task-management behavior exists or is tested in this version.

### Automated test result

On 2026-12-17, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

- One test loaded Ember Tasks through Kiln TestKit's offline harness and verified the 0.0.3 runtime diagnostic.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported zero failures.

### Local build and package result

On 2026-12-17, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.0.3`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

## Version 0.1.1 scope

The verification target is framework-independent in-memory task operations. Persistence, scope, ownership, permissions, networking, commands, and user interfaces are outside this version.

### Automated test result

On 2026-12-18, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Nine task-operation test cases verified creation, editing, no-op edits, completion, reopening, deletion, queries, events, and timestamp ordering.
- Ten task-model test cases and one existing mod-load test also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty passed tests and zero failures.

### Pending verification

- In-game verification after the version update. The in-memory task operations have no user-facing entry point yet.

### Continuous integration follow-up

The first GitHub Actions run for version 0.1.1 failed during package restore because the test-project restore did not explicitly select the project NuGet configuration. Build, test, and package steps were skipped.

The workflow now restores the test project with `NuGet.Config`. On 2026-12-19, the corrected three-step CI sequence was reproduced with a fresh temporary package cache:

```sh
dotnet restore tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configfile NuGet.Config
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

The local reproduction restored both projects, built and packaged successfully with zero warnings and zero errors, and reported twenty passed tests with one expected skip.

GitHub Actions run `50481694767` completed successfully on 2026-12-19. Package restore, Release build and packaging, automated tests, and package upload all succeeded. The `ember-tasks-package` artifact is 24,205 bytes and is available until 2027-03-19.

### Local build and package result

On 2026-12-18, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.1.1`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

### Pending verification

- In-game verification after the diagnostic-only refactoring.

## Version 0.1.0 scope

The verification target is the framework-independent task model and its validation. Task operations, persistence, scope, networking, and user interfaces are outside this version.

### Automated test result

On 2026-12-18, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Ten task-model test cases verified identifiers, initial metadata, UTC timestamp normalization, text limits, and enum validation.
- One existing mod-load test passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported eleven passed tests and zero failures.

### Pending verification

- GitHub Actions verification for version 0.1.0.
- In-game verification after the version update. The task model itself has no in-game behavior to observe.

### Local build and package result

On 2026-12-18, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.1.0`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

## Local build and package results

### Version 0.0.2

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares version `0.0.2`, `side: both`, and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

### Version 0.0.1

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares `side: both` and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

No automated behavior tests are defined for version 0.0.1, so no unit-test suite was run.

## Continuous integration results

The GitHub Actions `Build` workflow completed successfully for commit `7ec8db0527307d160f8827e51179dc19b60dbca3` on 2026-12-16.

- Source checkout, .NET setup, package restore, Release build, and Kiln packaging completed successfully.
- The package upload completed successfully.
- The workflow artifact is named `ember-tasks-package`, is 4,903 bytes, and remains available until 2027-03-16.
- The workflow run is available at https://github.com/m4tt-i/ember-tasks/actions/runs/49891111278.

## Automated checks

GitHub Actions builds the project in Release configuration and runs the Kiln packaging target. The resulting packages are uploaded as workflow artifacts.

## In-game verification for version 0.0.1

### Dedicated server

A dedicated server test with Kiln 0.2.0-dev.33.8 passed.

- The server staged `ember-tasks.kiln` as version 0.0.1 and removed the previous `ember-tasks-server.kiln` package.
- The mod logged `Ember Tasks 0.0.1 initialized.` during startup.
- Kiln reported that `ember-tasks` loaded successfully in 35.0 ms.
- The server reported three loaded mods, zero failed mods, and zero skipped mods.
- Runtime statistics reported zero faults for Ember Tasks.
- A Kiln client without Ember Tasks joined successfully. Kiln logged that the server mod was missing on that client; this is expected because the manifest declares `clients: none`.

### Local single-player world

A local single-player test with Ember Tasks activated passed. The game recognized and loaded the mod.

### Pending in-game tests

- Locally hosted cooperative world behavior.
- Client-side behavior when the same Ember Tasks package is installed on a client and on a dedicated server.
- Runtime detection and capability behavior, planned for version 0.0.2.

## In-game verification for version 0.0.2

### Dedicated server

A dedicated server test with Kiln 0.2.0-dev.33.8 passed.

- The server loaded Ember Tasks 0.0.2 without errors.
- The diagnostic reported `dedicated-server`, an available network transport, and no connection to an upstream Kiln server.
- Kiln reported three loaded mods, zero failed mods, and zero skipped mods.
- Runtime statistics reported zero faults for Ember Tasks.

### Client connected to the dedicated server

A client test with the same Ember Tasks 0.0.2 package activated passed.

- The client loaded Ember Tasks in the main menu and reported the `client` runtime context.
- After joining the dedicated server, the client reported `remote-client`, `in-game=True`, an available network transport, and a connected Kiln server.
- The dedicated server handshake reported one client mod and no Ember Tasks mismatch warning.
- Runtime statistics reported zero faults on both client and server.

### Local single-player world

A local single-player test with Ember Tasks 0.0.2 activated passed. The diagnostic reported `local-host` with `in-game=True`.

### Pending in-game tests

- Locally hosted cooperative-world behavior.
- Shutdown diagnostic logging.
- A runtime where the required client or network service is unavailable.

## Manual build command

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```
