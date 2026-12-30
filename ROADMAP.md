# Development Roadmap

This file records what each version implemented. Current priorities are in [docs/ROADMAP.md](docs/ROADMAP.md), test evidence is in [docs/internal/TESTING.md](docs/internal/TESTING.md), and all changes are in [CHANGELOG.md](CHANGELOG.md). Items marked as superseded refer to a feature that no longer exists in that form and need no further work.

**State on 2026-12-27:** Version 0.8.2 is published on GitHub and Nexus Mods. Tests with several simultaneous players are still missing.

## Version 0.0.1 - Project Initialization

| Item | Status |
| --- | --- |
| Verify current Kiln runtime and SDK versions | Complete |
| Configure Visual Studio Code prerequisites | Complete |
| Verify required .NET SDK | Complete |
| Configure local Git identity and GitHub remote | Complete |
| Create a separate development branch | Complete; later promoted to `main` after verification |
| Initialize the new project | Complete |
| Configure the MIT License | Complete |
| Create initial documentation | Complete |
| Configure `.gitignore` and `.editorconfig` | Complete |
| Create a minimal Kiln mod entry point | Complete |
| Configure a universal manifest | Complete |
| Implement basic startup logging | Complete |
| Complete a local build | Complete |
| Generate and validate a local mod package | Complete |
| Configure GitHub Actions | Complete; remote build, packaging, and artifact upload succeeded |
| Verify mod loading in supported environments | Dedicated server and local single-player verified; connected Ember Tasks client verified in version 0.0.2; cooperative host pending |

## Version 0.0.2 - Runtime Detection

| Item | Status |
| --- | --- |
| Investigate supported runtime environments | Complete |
| Detect game-client runtime | Complete; verified in the client main menu and on a remote connection |
| Detect dedicated-server runtime | Complete; verified on a dedicated server |
| Detect local-host runtime | Complete; verified in a local single-player world |
| Detect remote-client runtime | Complete; verified while connected to a dedicated server |
| Check client and network service availability | Complete; verified on client and dedicated server |
| Handle unavailable services safely | Implemented; explicit unavailable-service test pending |
| Implement startup and shutdown diagnostics | Startup verified; shutdown test pending |

No task management functionality is planned before version 0.1.0.

## Version 0.0.3 - Architectural Foundation

| Item | Status |
| --- | --- |
| Establish the initial modular directory structure | Complete; `Core`, `Kiln`, and `tests` now have explicit responsibilities |
| Separate framework-independent logic from Kiln-specific code | Complete; runtime classification is in Core and Kiln observation is in an adapter |
| Establish client and server responsibilities | Complete; boundaries are documented without enabling task features |
| Establish configuration handling | Complete; client and server configuration conventions are documented; no persisted configuration exists yet |
| Establish logging conventions | Complete; lifecycle and runtime diagnostics are documented as state-transition logs |
| Introduce the automated testing environment | Complete; Kiln TestKit load and diagnostic verification added |
| Document architectural decisions | Complete; see `docs/ARCHITECTURE.md` |

No task management functionality is planned before version 0.1.0.

## Version 0.1.0 - Task Models

| Item | Status |
| --- | --- |
| Implement the foundational task model | Complete; `EmberTask` is a validated, framework-independent model |
| Implement stable task identifiers | Complete; non-empty GUID-backed `EmberTaskId` values |
| Implement task titles and descriptions | Complete; title and optional description validation with documented limits |
| Implement task categories | Complete; initial built-in categories |
| Implement task priorities | Complete; low, normal, and high priorities |
| Implement task status | Complete; open, in-progress, completed, cancelled, and archived status values |
| Implement creation and modification timestamps | Complete; initial timestamps are normalized to UTC |
| Implement task validation | Complete; text and enum validation are centralized in Core |
| Add unit tests for task models | Complete; validation, metadata, and identifier rules are covered by automated tests |

Task operations, persistence, task scopes, and user-facing features remain deferred to later roadmap versions.

## Version 0.1.1 - Task Operations

| Item | Status |
| --- | --- |
| Create tasks | Complete; `TaskManager` creates validated in-memory tasks |
| Edit tasks | Complete; editable fields preserve task identity and creation time |
| Complete tasks | Complete; open and in-progress tasks can transition to completed |
| Reopen tasks | Complete; completed tasks can transition to open |
| Delete tasks | Complete; tasks are removed from the in-memory collection |
| Search tasks | Complete; title and description searches are case-insensitive |
| Filter tasks | Complete; category, priority, and status filters are supported |
| Sort tasks | Complete; created time, modified time, title, and priority sort fields are supported |
| Implement task-related application events | Complete; collection changes raise typed change events |
| Add unit tests for task operations | Complete; operations, transitions, queries, timestamps, and events are covered |

Task data is in-memory only. Persistence, task scopes, ownership, permissions, and user-facing access remain deferred.

## Version 0.1.2 - Data Persistence

| Item | Status |
| --- | --- |
| Define versioned storage schemas | Complete; schema version 2 stores stable category identifiers and custom category definitions while retaining an explicit version-1 migration |
| Implement local task storage | Complete; local JSON storage accepts a runtime-provided local data directory |
| Implement server-side storage adapters | Complete; a Kiln `WorldData` adapter is guarded by the `kiln.saves` capability |
| Implement world-specific storage | Complete; the world adapter uses one private key in Kiln's per-world data |
| Validate stored data | Complete; stored identifiers, text, category definitions, priorities, statuses, timestamps, and duplicate identifiers are rejected safely |
| Implement safe write operations | Complete; local writes use a same-directory temporary file and replacement |
| Handle corrupted data safely | Complete; malformed or unsupported documents remain untouched and do not enable writes |
| Establish backup and recovery mechanisms | Complete; local storage keeps one replaceable backup that can be read without changing the current document |
| Establish a migration strategy | Complete; schema version 1 maps its numeric built-in categories explicitly to version 2 identifiers, while unknown schemas remain preserved |

No current in-game feature creates tasks or chooses a storage scope. Local-file behavior is covered by automated tests. The Kiln world adapter compiles with capability checks but still requires real-world verification.

## Version 0.1.3 - Configuration and Localization

| Item | Status |
| --- | --- |
| Implement client configuration | Complete; Kiln registers an isolated client configuration for runtime diagnostics |
| Implement server configuration | Complete; Kiln registers an isolated server configuration for runtime diagnostics |
| Validate configuration values | Complete; Kiln generates type-aware schemas for the boolean configuration values |
| Establish localization resources | Complete; the package ships a standard Kiln `locales` folder |
| Implement English as the default language | Complete; `locales/en.json` defines the initial English resource keys |
| Prepare support for additional languages | Complete; future language files use the same keys and Kiln falls back to English for missing translations |

Only runtime diagnostics are configurable in this version. Task behavior, UI preferences, permissions, and synchronization settings remain deferred until those features exist.

## Version 0.2.0 - Client Interface

| Item | Status |
| --- | --- |
| Implement a basic client-side task window | Complete; a local Ember Tasks window uses Kiln's Player UI style |
| Implement a configurable keyboard shortcut | Complete; `Alt+Q` is registered through Kiln key bindings and can be remapped or removed by the player |
| Verify potential keyboard shortcut conflicts | Complete; Kiln owns conflict detection and remapping for the registered binding |
| Display local tasks | Complete; the window reads client-local task snapshots only |
| Create and edit tasks through the interface | Complete; the editor validates the same task draft rules as Core |
| Complete and delete tasks through the interface | Complete; completed tasks can also be reopened |
| Implement categories and priorities | Complete; the editor and list expose the initial built-in values |
| Implement search, filters and sorting | Complete; title and description search, metadata filters, and all Core sort fields are available |
| Persist interface settings | Complete; Kiln remembers the window placement and the key binding; local task changes persist through the existing local store |

The owner verified the local-task window and key-binding remapping in a real client. The UI deliberately does not display, send, or modify server-owned tasks.

## Version 0.2.1 - Standalone Compatibility

| Item | Status |
| --- | --- |
| Verify single-player compatibility | Complete; the owner verified local and hosted-world tasks in a real single-player world |
| Verify compatibility with unmodified multiplayer servers | Complete for local tasks; an Ember Tasks client keeps local tasks private without a server mod |
| Verify compatibility with Kiln-enabled servers | Complete for local tasks; the 0.2.0 client and Kiln server connection reported the matching mod without task synchronization |
| Handle transitions between worlds and servers | Complete in implementation; host world shutdown withdraws the world scope and the client falls back to local tasks |
| Maintain local tasks independently of server connections | Complete; local storage remains separate from all world storage paths |
| Implement world-specific task scopes | Complete in implementation; the host's world tasks use Kiln `WorldData` after `WorldLoadedEvent` |
| Prevent unauthorized transmission of local data | Complete; this version defines no Ember Tasks network channel and local storage is never read by world storage |

The owner verified world-task persistence, separate world collections, and the fallback to private local tasks after leaving a hosted world. The 0.2.2 UI update hides the world scope completely when it is unavailable. Server-side access and synchronization remain intentionally deferred. The agreed future remote-server display policy is documented in `docs/ARCHITECTURE.md`.

## Version 0.2.2 - Client Improvements

| Item | Status |
| --- | --- |
| Improve interface usability | Complete; unavailable world-task controls are hidden instead of presented as a disabled choice |
| Add configurable display preferences | Complete; HUD visibility since version 0.7.0, HUD priorities and hiding completed tasks since version 0.7.4 |
| Add custom categories | Complete in version 0.2.3; custom categories use scope-owned storage and stable task references |
| Implement task import and export | Deferred; import and export require an explicit format, conflict policy, and privacy review |
| Improve accessibility | Deferred; broader accessibility work needs a dedicated interaction review and real-client evaluation |
| Evaluate client performance | Complete for this change; the window performs no file I/O or world-data access during rendering |

When no hosted world is active, the window presents only private local tasks. The world-task selector appears after hosted-world storage becomes available and disappears again when that world stops.

## Version 0.2.3 - Custom Categories

| Item | Status |
| --- | --- |
| Replace fixed category values with stable identifiers | Complete; tasks store permanent identifiers while names remain editable metadata |
| Migrate schema-one task documents | Complete; legacy numeric category values map explicitly to the original built-in identifiers |
| Store custom categories per task scope | Complete; local JSON and hosted-world `WorldData` persist custom definitions with their matching task collection |
| Create and rename categories in the client window | Complete in implementation; built-in categories remain permanent |
| Prevent category deletion while tasks use it | Complete; deletion is rejected until every referencing task is reassigned or removed |
| Validate category identifiers, names, and scope ownership | Complete; invalid, duplicate, and missing category references are rejected without overwriting storage |
| Add automated migration and category tests | Complete; migration, persistence, naming, deletion, and failed-write recovery are covered |
| Verify custom categories in a real client | Complete; the owner verified creation, assignment, renaming, deletion protection, persistence, and local/hosted-world separation |

Custom categories are never transferred between scopes. Private categories stay in client-local data; hosted-world categories stay only in that world. Version 0.2.3 does not add remote-server access, synchronization, player ownership, or import/export.

## Version 0.3.0 - Server Task Management

| Item | Status |
| --- | --- |
| Implement personal server-side tasks | Complete in implementation; one collection is opened only for its verified SteamID64 owner |
| Implement shared server-side tasks | Complete in implementation; the existing world task collection is the shared collection for its world |
| Associate personal tasks with verified player identities | Complete in implementation; `ServerTaskOwner` validates the non-zero SteamID64 supplied by a future Kiln command or server-window context |
| Implement server-owned task storage | Complete in implementation; personal collections use Kiln `PlayerData` and never local client files |
| Implement world-owned task storage | Complete; the existing guarded `WorldData` collection remains the shared world collection |
| Verify persistence across server restarts | Complete; confirmed by the owner on 2026-12-26 |
| Investigate migration from the legacy 0.3.0 release | Complete; the legacy task book uses incompatible numeric identifiers and unversioned fields, so this release does not import it automatically |

Version 0.3.0 intentionally exposes no chat commands, server windows, network protocol, or permissions UI. Those entry points follow in versions 0.3.1 through 0.3.8, where every player-triggered operation validates the authenticated caller and the applicable Kiln permission node.

## Version 0.3.1 - Chat Commands

| Item | Status |
| --- | --- |
| Implement the `/todo` command namespace | Complete; the server registers one permission-aware `/todo` command |
| Display personal tasks | Complete; `/todo list` shows open tasks and `/todo all` includes completed tasks |
| Display shared tasks | Complete; `/todo shared list` and `/todo shared all` read the shared world collection |
| Create tasks | Complete; `add` creates personal tasks, while shared creation requires shared-task administrator permission |
| Edit tasks | Complete; `edit`, `category`, and `priority` mutate only the selected scope |
| Complete and reopen tasks | Complete; `done` and `undo` enforce the task lifecycle rules |
| Delete tasks | Complete; `delete` removes only from the selected scope |
| Implement search and filtering | Deferred; chat search and filtering need a concise command syntax beyond the initial safe operation set |
| Implement categories and priorities | Complete; built-in categories and low, normal, and high priority are supported by commands |
| Implement command help | Complete; `/todo help` describes the available syntax |
| Verify vanilla client compatibility | Pending; requires a real dedicated-server test with a non-Kiln client |

Personal commands require an authenticated player and operate only on that player's SteamID64 collection. Shared-task viewing is allowed for everyone; shared-task changes require the `ember-tasks.todo.shared.manage` node, which defaults to server administrators. Server operators can inspect or change the default nodes in Kiln's `permissions.json`.

## Version 0.3.2 - Title-Based Chat Selection

| Item | Status |
| --- | --- |
| Hide technical task identifiers from chat output | Complete; task lists show only status, title, priority, and category |
| Select tasks by title search | Complete; commands use case-insensitive title matching |
| Prevent ambiguous task mutations | Complete; multiple matches are listed and no task changes |
| Support title selection for edit, category, and priority | Complete; the search and new value are separated by ` | ` |
| Investigate live task completion | Deferred; Kiln's official live suggestion callback supplies one word rather than a full multi-word task title |
| Verify title selection on a dedicated server | Pending; requires a real-server test with similar task titles |

Task GUIDs remain the internal stable identifiers and are never accepted or displayed by the chat command. A title search must identify exactly one task before a server mutation can proceed.

## Version 0.3.3 - Client Task Window Redesign

| Item | Status |
| --- | --- |
| Show separate personal and locally hosted world task sections | Complete in implementation; the world section appears only when its guarded view is available |
| Show details for the selected task | Complete in implementation; the right panel displays title, status, priority, category, and description |
| Add priority-dependent visual accents | Complete in implementation; written priority remains visible for accessibility |
| Move task creation and editing into a separate window | Complete in implementation; the task's selected scope determines its storage route |
| Close task windows with Escape | Complete in implementation through Kiln's captured `UiKey.Escape` input |
| Verify interactive behavior in a real client | Superseded; the task editor and detail windows were removed in version 0.4.22 |

## Version 0.3.4 - Client Window Refinement

| Item | Status |
| --- | --- |
| Make filter controls collapsible | Complete in implementation; filters use Kiln's native collapsing header and begin closed |
| Make task sections independently collapsible | Complete in implementation; personal and hosted-world sections have separate native disclosure headers |
| Use compact task creation controls | Complete in implementation; each section header has a small `+` button that opens the matching task editor |
| Remove section task counts | Complete in implementation; section headers do not display task counts |
| Verify interactive behavior in a real client | Superseded; version 0.6.0 replaced this layout with the parchment window |

The refinement affects presentation only. Filters, task storage, and the existing client/server thread routing are unchanged. Its first real-client check found that the full-width task-section headers intercepted clicks on the compact creation buttons; version 0.3.5 corrects that interaction defect.

## Version 0.3.5 - Client Task Creation Fix

| Item | Status |
| --- | --- |
| Give each task-section expansion control and creation control separate click targets | Complete in implementation; sections use tree-node controls and a distinct compact `+` button |
| Verify task creation in a real client | Superseded; version 0.4.18 replaced the editor with inline creation |

The task-section tree control preserves the expected disclosure arrow but does not occupy the creation button's click area. No task data or routing changes.

## Version 0.3.6 - Task List Interaction

| Item | Status |
| --- | --- |
| Add direct completion and reopening controls to task rows | Complete in implementation; each checkbox queues the existing complete or reopen operation in its matching scope |
| Remove redundant open-status text from task rows | Complete in implementation; status remains available in the selected-task detail panel |
| Add color-coded, written priority labels | Complete in implementation; low, normal, and high labels are green, yellow, and red while retaining their text |
| Verify interactive behavior and color readability in a real client | Complete; covered by the version 0.4.6 session on 2026-12-20 |

The checkboxes do not bypass validation or persistence; they route through the same existing local or hosted-world operations as the previous detail-panel controls.

## Version 0.3.7 - Server Windows

| Item | Status |
| --- | --- |
| Implement Kiln ServerUi windows | Complete in implementation; the window registers only when `ui.server_windows` is available |
| Display personal server-side tasks | Complete in implementation; the server derives the collection owner only from `ServerUiViewer.SteamId` |
| Display shared tasks | Complete in implementation; the shared collection is visible only with the shared-view permission |
| Implement task management through server windows | Complete for creating, completing, reopening, and deleting; title/category/priority editing remains chat-only for now |
| Ensure chat commands and server windows use the same application logic | Complete; both adapters use the same task managers, storage services, and centralized permission nodes |
| Implement permission-dependent interface elements | Complete in implementation; shared controls appear only with shared-management permission and every submit rechecks it |
| Verify compatibility with players using Kiln without Ember Tasks | Pending; requires a real dedicated-server and Kiln-client check |

The selected task's stable identifier travels only as an opaque choice value and is validated on the server; it is not displayed. The first server window supports up to 64 selectable tasks per collection, while its table can display up to 256; `/todo` remains available for every task and for title, category, and priority editing.

## Version 0.3.8 - Permission Management

| Item | Status |
| --- | --- |
| Integrate Kiln's permission system for chat commands | Complete in version 0.3.1 |
| Define personal-task, shared-view, and shared-management permissions | Complete in version 0.3.1 |
| Implement authenticated personal-task ownership validation | Complete in version 0.3.1 |
| Implement administrator privileges for shared-task changes | Complete in version 0.3.1 |
| Validate permissions for every chat operation | Complete in version 0.3.1 |
| Test unauthorized shared-task access in Kiln TestKit | Complete in version 0.3.1 |
| Design configuration or UI for server operators to manage Ember Tasks-specific permissions | Planned |

Remote-server task sections are intentionally absent. They depend on the later compatible-server discovery and synchronization protocol.

---

# Phase 5 - Universal Mod and Multiplayer Synchronization

## Version 0.4.0 - Compatible Server Discovery

| Item | Status |
| --- | --- |
| Establish a versioned Ember Tasks networking protocol | Complete; the optional `ember-tasks:capabilities` channel uses protocol version `1` |
| Detect a compatible server | Complete; the client sends a discovery request only after Kiln reports that the matching channel reaches the server |
| Negotiate protocol compatibility | Complete for the initial exact protocol version; another channel version cannot exchange messages |
| Discover player-specific capabilities | Complete; the server replies with permission-derived personal, shared-view, and shared-management capability flags |
| Keep communication optional | Complete; the channel is non-required and unavailable or mismatched servers leave no state |
| Validate incoming messages and retain server authority | Complete; the server checks the protocol version and authenticated sender, then derives permissions itself |
| Handle disconnects and incompatible versions gracefully | Complete in implementation; replies are cleared on disconnect and incompatible channels cannot communicate |

No task data, task identifiers, categories, local tasks, or client-supplied ownership data are sent in this version. Server task retrieval begins in version 0.4.1; the normal `F8` integration is implemented in version 0.4.2.

## Version 0.4.1 - Server Task Retrieval

| Item | Status |
| --- | --- |
| Retrieve personal server-owned tasks | Complete in implementation; the server derives the owner from the authenticated player record and current SteamID64 |
| Retrieve shared server-owned tasks | Complete in implementation; the server checks shared-view permission and current world availability for every request |
| Keep local and server-owned tasks separate | Complete; the snapshot protocol has no local-task or local-category fields |
| Handle connection loss and reconnection | Complete in implementation; disconnect clears the snapshot and a new matching channel sends a new request |
| Prevent duplicate requests and stale views | Complete in implementation; each ready connection sends one opaque request identifier and accepts only its matching reply |

Snapshots are read-only and bounded by exact encoded-message size. The initial client request retrieves the first page from each permitted scope; later client UI work can request further pages when necessary. The normal `F8` window is integrated in version 0.4.2.

## Version 0.4.2 - Unified Client Task Window

| Item | Status |
| --- | --- |
| Display server-owned tasks in the standard task window | Complete in implementation; snapshot sections replace local scopes on a compatible connection |
| Identify personal-server and shared-server ownership | Complete; the window has separate section headers; the former selected-detail display was intentionally removed in version 0.4.22 |
| Hide local tasks on a compatible server | Complete; local and hosted-world sections are not rendered while discovery or task retrieval is active |
| Display connection and synchronization status | Complete in implementation; the window distinguishes loading, connected read-only, and unavailable task snapshots |
| Handle unavailable server functionality gracefully | Complete; local tasks remain available without a compatible server, while a compatible server without the snapshot protocol shows an explicit unavailable state |
| Restore `F8` as the default task-window binding | Complete; existing player remaps remain preserved by Kiln |

The snapshot protocol's first page is sufficient for the current client view. Server task actions and refresh notifications are implemented in version 0.4.3.

## Version 0.4.3 - Server Actions and Updates

| Item | Status |
| --- | --- |
| Create server-side tasks through the advanced client interface | Complete in implementation; permitted personal and shared sections expose inline creation controls |
| Synchronize task modifications | Complete in implementation; edits are sent as server-validated actions and trigger a fresh authorized snapshot |
| Synchronize task completion | Complete in implementation; permitted checkboxes request server-side completion or reopening and refresh the view |
| Synchronize task deletion | Complete across the protocol, chat commands, and ServerUi; the former F8 detail action was intentionally removed in version 0.4.22 |
| Implement change notifications | Complete in implementation; successful client, chat, and ServerUi mutations send data-free notices to eligible Ember Tasks clients |
| Ensure feature parity across appropriate interfaces | Complete across protocol, chat, and ServerUi; version 0.4.22 deliberately narrows F8 to inline creation, completion, title editing, and permitted priority cycling while chat and ServerUi retain administrative operations |

The optional `ember-tasks:task-actions` protocol carries one requested operation and editable values to the server. The server derives personal ownership and permissions only from Kiln's authenticated player record. It sends no task data in its update notice; the client refreshes through its separate permission-filtered snapshot protocol. The in-game interaction and multi-client propagation require real-server verification.

## Version 0.4.4 - Connection and Permission Hotfix

| Item | Status |
| --- | --- |
| Refresh server capabilities after the first task snapshot | Complete in implementation; the client requests current permissions again after accepting a snapshot |
| Keep the server task editor open after a permitted action control opens it | Complete in implementation; server editor state is retained while the compatible-server view is active |
| Preserve the universal compatibility test milestone | Complete; the broader verification milestone is continued as version 0.4.5 |

This corrective package provides a newer SemVer package for Kiln deployment without claiming that the broader compatibility test plan is complete.

## Version 0.4.5 - Runtime Scope and Permission Hotfix

| Item | Status |
| --- | --- |
| Keep local-host task scopes out of the remote server-task view | Complete in implementation; only `Client.IsRemote` enables remote server sections |
| Refresh delayed remote server permissions | Complete in implementation; the client requests capability updates while the compatible remote connection is active |
| Keep the compatibility-test milestone separate | Complete; broader verification remains a later roadmap milestone |

This corrective package repairs runtime scope selection and delayed permission discovery without claiming that the broader compatibility test plan is complete.

## Version 0.4.6 - Shared Completion and Task List Refinement

| Item | Status |
| --- | --- |
| Simplify local and remote task rows | Complete in implementation; each row now shows only its completion control, when permitted, and the task title |
| Show priority through the task-title color | Complete in implementation; low, normal, and high titles use green, yellow, and red, with a compact priority-cycle marker added in version 0.4.22 |
| Remove list-row status and category metadata | Complete; version 0.4.22 also intentionally removes category display from the former selected-detail workflow |
| Separate shared completion from shared administration | Complete in implementation; the new completion permission defaults to everyone while shared management remains administrator-only |
| Recheck shared completion server-side | Complete in implementation; chat, ServerUi, and network actions authorize completion and reopening independently from create, edit, and delete |
| Verify interactive behavior in a real client and server | Complete; verified by the owner on 2026-12-20, including a non-administrator completing shared tasks |

Local-host personal chat commands remain deferred. They need a dedicated local-storage command route and must not fabricate a server player identity.

## Version 0.4.7 - Compact Completion Controls

| Item | Status |
| --- | --- |
| Reduce completion-checkbox visual size | Complete in implementation; the native checkbox uses a local compact frame padding |
| Round completion-checkbox frames | Complete in implementation; the native checkbox uses a local frame-rounding style value |
| Preserve checkbox interaction and authorization | Complete in implementation; the native Kiln checkbox and existing completion routes remain unchanged |
| Verify visual size, shape, and clickability in a real client | Superseded; version 0.6.0 draws its own ink checkboxes |

## Version 0.4.8 - Smooth Server Snapshot Refresh

| Item | Status |
| --- | --- |
| Retain the last confirmed server-task snapshot during a refresh | Complete in implementation; only an initial request starts without a visible snapshot |
| Replace retained data only after a matching server reply | Complete in implementation; request identifiers continue to reject stale replies |
| Clear the view on disconnect | Complete; disconnect behavior remains unchanged |
| Verify smooth task completion in a real client | Pending; requires the checks recorded in `docs/internal/TESTING.md` |

## Version 0.4.9 - Task Editor Refinement and Universal Compatibility Testing

| Item | Status |
| --- | --- |
| Identify every editor scope in the window title and a short explanatory note | Complete in implementation; local, hosted-world, personal-server, and shared-server destinations use distinct English text |
| Use Kiln's game-look title placeholder where available | Complete in implementation; `TextBox` is used only when `UiWidgets.Available`, with the previous labeled text field retained as a fallback |
| Place category and priority controls side by side | Complete in implementation; the controls share one two-column editor row |
| Use primary create or save and secondary cancel actions | Complete in implementation; the game-look widget path uses Kiln's primary and secondary button styles, with the existing plain-button fallback |
| Verify the refined editor in every supported scope | Superseded; the task editor and detail windows were removed in version 0.4.22 |
| Test standalone, single-player, hosted, dedicated, and mixed-client compatibility | Partly complete; single-player and a dedicated server with one connected client are verified. Several simultaneous players, vanilla clients, Kiln clients without Ember Tasks, and mixed environments have not been tested |

## Version 0.4.10 - Task Editor Docking Refinement

| Item | Status |
| --- | --- |
| Render category and priority captions as muted labels | Complete in implementation; the editor no longer uses interactive-looking table headers for those labels |
| Dock the editor to the overview window's right side | Complete in implementation; the overview opts in to Kiln window docking and the editor requests `DockSide.Right` whenever it opens |
| Preserve a matching new-task draft when its `+` control is used again | Complete in implementation; reopening preserves entered fields and requests the right-side dock again |
| Verify right-side placement, movement, and draft preservation in a real client | Superseded; the task editor and detail windows were removed in version 0.4.22 |

## Version 0.4.11 - Mod Icon

| Item | Status |
| --- | --- |
| Add a distinct Ember Tasks icon | Complete in implementation; the package includes a transparent 256 by 256 parchment-checklist icon rather than the generic Kiln mark |
| Package the icon with the mod | Complete in implementation; `mod-icon.png` is present at the package root |
| Verify the icon in Kiln | Complete; confirmed by the owner on 2026-12-26. The `F8` window has had its own title row since version 0.6.0 |

## Version 0.4.12 - Completed Task Presentation

| Item | Status |
| --- | --- |
| Strike through completed task titles | Complete in implementation; local and server task titles receive a thin priority-colored line after their selectable row is drawn |
| Preserve completion controls and task selection | Complete in implementation; the line is visual only and does not change existing checkbox, selection, or server-action routing |
| Verify the strike-through in a real client | Complete; verified locally on 2026-12-20 and on a server on 2026-12-26 |

## Version 0.4.13 - Docked Task Layout

| Item | Status |
| --- | --- |
| Reduce the overview to the task-list area | Complete in implementation; filters and task sections remain in the compact primary window while details move out |
| Dock task details beside the overview | Complete in implementation; details normally dock at the overview's right edge |
| Stack the editor above task details | Complete in implementation; an open editor docks right of the overview and details dock directly below it |
| Restore the compact detail position after closing the editor | Complete in implementation; editor closure re-docks details beside the overview |
| Verify the docked layout in a real client | Complete for a local world on 2026-12-20; the separate windows were removed in version 0.4.22 |

## Version 0.4.14 - Detail Action and Placement Refinement

| Item | Status |
| --- | --- |
| Remove the duplicate detail heading | Complete in implementation; the window title row remains the only `Task Details` heading |
| Use compact game-look detail actions | Complete in implementation; edit, delete, create, save, and cancel use the matching compact action styles where widgets are available |
| Keep details below a closed editor | Complete in implementation; closing the editor leaves details at its lower dock position for the next editor opening |
| Verify actions and persistent detail placement in a real client | Superseded; the task editor and detail windows were removed in version 0.4.22 |

## Version 0.4.23 - UI Hint and Priority Glyph Refinement

| Item | Status |
| --- | --- |
| Shorten the inline new-task hover hint | Complete in implementation; it now reads `Type a task and press Enter.` |
| Use a distinct priority glyph | Complete in implementation; the priority-cycle control now uses `✦` and retains its priority colour and tooltip |
| Verify the glyph in the installed game font | Superseded; version 0.6.0 draws priority marks instead of a glyph |

## Version 0.4.22 - Inline Editing and Priority Control

| Item | Status |
| --- | --- |
| Remove F8 task-detail and task-editor windows | Complete; the task list is the only client window in the normal task workflow |
| Edit task titles directly in the task list | Complete in implementation; a double-click opens an inline title field, Enter or focus loss saves, and Escape cancels |
| Retain existing category data while removing category controls | Complete; categories remain persisted and are forwarded unchanged by title and priority updates |
| Add compact task-row priority control | Complete in implementation; its coloured marker cycles Low, Normal, and High for permitted local and server tasks |
| Preserve server authorization for priority changes | Complete; shared controls appear only with the existing shared-task management capability, while the server continues to authorize every request |
| Verify inline editing and priority cycling in a real client | Complete; confirmed by the owner on a server on 2026-12-26 |

## Version 0.4.21 - Stable Task List and Wrapped Titles

| Item | Status |
| --- | --- |
| Remove local filter controls | Complete in implementation; the local list now matches the intentionally filter-free compatible-server view |
| Stabilize primary task-list width | Complete in implementation; the window uses a fixed 560-unit width restored whenever F8 opens it |
| Increase the title limit and bound visible title lines | Complete in implementation; new and renamed titles allow 60 characters while visible lines contain no more than 35 characters |
| Cancel empty inline entries on Enter or focus loss | Complete in implementation |
| Draw completed-title strike-through per visible line | Complete in implementation |
| Verify width, inline cancellation, wrapping, and per-line strike-through in a real client | Superseded; version 0.6.0 replaced this layout with the parchment window |

## Version 0.4.20 - Editor Height Fix

| Item | Status |
| --- | --- |
| Restore safe editor height after removing description controls | Complete in implementation; title, category, priority, save, and cancel controls fit inside the editor window |
| Preserve the detail window's lower dock position | Complete in implementation; it still docks beneath the editor |
| Verify editor actions in a real client | Superseded; the task editor and detail windows were removed in version 0.4.22 |

## Version 0.4.19 - Wrapped Row Alignment Fix

| Item | Status |
| --- | --- |
| Restore the list-row origin after wrapped title rendering | Complete in implementation; each following checkbox starts at the section's left row edge rather than at the previous title position |
| Preserve the available width for long titles | Complete in implementation; wrapping now uses the full title area for every task row |
| Verify local and server title alignment in a real client | Superseded; version 0.6.0 replaced this layout with the parchment window |

## Version 0.4.18 - Inline Task Creation

| Item | Status |
| --- | --- |
| Create a task directly beneath its selected list section | Complete in implementation; the local, hosted-world, personal-server, and shared-server `+` controls show an inline entry instead of a new-task window |
| Apply sensible defaults to inline tasks | Complete in implementation; Enter creates `Other` / `Low` tasks and Escape cancels the unfinished entry |
| Remove description entry and display from the UI | Complete in implementation; existing stored descriptions remain preserved without being presented or changed |
| Retain a compact editor for later task adjustments | Complete in implementation; title, category, and priority remain editable from the detail action |
| Verify inline creation and cancellation in a real client | Local-world verification complete on 2026-12-20; a final compatible dedicated-server regression check remains recorded in `docs/internal/TESTING.md` |

## Version 0.4.17 - Readable Task Titles

| Item | Status |
| --- | --- |
| Limit newly created and renamed task titles to 60 characters | Superseded by version 0.4.21; the shared Core validation applies to local UI, server UI, and chat commands |
| Wrap list titles that exceed the available task-list width | Complete in implementation; selectable task rows use Kiln's wrapped-text API while preserving checkbox and row interactions |
| Preserve existing stored titles | Complete in implementation; restore accepts the earlier 120-character limit and unchanged legacy titles can still have other fields edited |
| Verify wrapped titles and the new limit in a real client | Superseded by the 0.4.21 local-world verification; the remaining compatible dedicated-server regression check is recorded in `docs/internal/TESTING.md` |

## Version 0.4.16 - Borderless Task List

| Item | Status |
| --- | --- |
| Remove the nested task-list frame and inset padding | Complete in implementation; local and server task lists retain their scroll regions without a visible child-panel frame |
| Align task rows with the primary window content edge | Complete in implementation; the child region uses no internal window padding |
| Preserve scrolling for long task lists | Complete in implementation; the existing fixed-height child regions remain in place |
| Verify borderless list width and scrolling in a real client | Superseded; version 0.6.0 replaced this layout with the parchment window |

## Version 0.4.15 - Compact Automatic Width

| Item | Status |
| --- | --- |
| Use Kiln automatic sizing for the overview width | Superseded by version 0.4.21; automatic sizing could shrink the task list too far, so the overview now has a stable fixed width |
| Preserve a practical task-list height | Complete in implementation; local and server list children have a fixed 540-unit height |
| Keep details closed when `+` opens an editor | Complete in implementation; the editor docks existing details below itself but does not show hidden details |
| Verify width, height, and detail visibility in a real client | Superseded; version 0.6.0 replaced this layout with the parchment window |

## Version 0.5.0 - Community Library Foundation (removed in 0.8.7)

| Item | Status |
| --- | --- |
| Adopt a Kiln baseline that supports service-using Community Library providers | Complete; SDK, TestKit, and the manifest require Kiln 0.2.0-dev.33.27 or later |
| Define a versioned public integration contract | Complete; `ember-tasks:api.capabilities` is version 1.0.0 |
| Expose a read-only capability handshake | Complete; an authority-side `u32` query confirms contract major version 1 |
| Preserve task privacy and server authority | Complete; the contract exposes no tasks, identities, or mutations |
| Build an independent internal consumer | Complete; `tests/EmberTasks.LibraryProbe` imports only the generated contract |
| Verify provider and consumer package construction and binding | Complete; both packages build without warnings, their contract shapes match, and Kiln TestKit verifies the successful separate-mod call |
| Verify the provider and probe in a real Kiln server | Dropped with the removal in 0.8.7 |
| Design task data and mutation contracts | Deferred; these require privacy, permission, and multiplayer synchronization decisions |

The initial Community Library surface is intentionally too small to let another mod observe or change any task. It establishes a stable, versioned integration boundary before wider APIs are considered.

## Version 0.5.1 - Task List and Synchronization Fixes

| Item | Status |
| --- | --- |
| Delete tasks directly in `F8` | Complete; deletion happens without a confirmation, as requested by the owner |
| Show refusals and failed changes above the list | Complete |
| Keep titles that are too long in the input field | Complete |
| Load every page of long server-task lists | Complete in implementation; not tested with more than 100 real tasks |
| Repeat requests that receive no reply | Complete in implementation |
| Verify on a dedicated server | Complete with one player on 2026-12-26 |

## Version 0.6.0 - Parchment Window

| Item | Status |
| --- | --- |
| Show `F8` as a parchment sheet with its own title row | Complete; seen by the owner on a compatible server |
| Bundle fitting fonts under the SIL Open Font License | Complete |
| Show priorities as one to three coloured marks | Complete |
| Wrap titles at the measured width | Complete |

## Version 0.6.1 - Reliable Changes

| Item | Status |
| --- | --- |
| Change title and priority independently | Complete in implementation; the case with two players is not tested in the game |
| Name the actual reason for a refused change | Complete in implementation |
| Limit personal server tasks to 200 per player | Complete in implementation; larger existing lists are kept |
| Use Normal as the default priority everywhere | Complete |
| Keep the window size when `F8` is opened again | Complete in implementation |

## Version 0.7.0 - HUD for Pinned Tasks

| Item | Status |
| --- | --- |
| Pin tasks and show up to five of them on the HUD | Complete; tested by the owner in the game |
| Move, resize, and hide the panel | Complete; uses Kiln's own HUD page |
| Show or hide the HUD from `F8`, the settings, or a key | Complete |
| Avoid overlaps with the game's interface | Complete; the owner confirmed on 2026-12-26 that the HUD overlaps nothing |
| Display task progress and objectives | Planned; tasks have no progress values yet |

## Version 0.7.1 - HUD Pointer

| Item | Status |
| --- | --- |
| Tick off pinned tasks with the mouse while a key is held | Complete; tested by the owner in the game |

## Version 0.7.2 - Grouped HUD

| Item | Status |
| --- | --- |
| Group pinned tasks by personal, world, and shared lists | Complete; used by the owner as part of version 0.7.4 |

## Version 0.7.3 - Controller Actions

| Item | Status |
| --- | --- |
| Complete a task with Y and close the window by holding Y | Complete; used by the owner as part of version 0.7.4 |

## Version 0.7.4 - Filters

| Item | Status |
| --- | --- |
| Filter `F8` by priority and hide completed tasks | Complete; used by the owner in the game |
| Choose the priorities shown on the HUD | Complete |
| Open `F8` with both sticks on a controller | Complete; the owner asked for the improvement in version 0.7.5 |
| Publish on Nexus Mods | Complete on 2026-12-26 |

## Version 0.7.5 - Controller Improvement (part of 0.8.1)

| Item | Status |
| --- | --- |
| Close `F8` with the combination that opens it | Complete; confirmed by the owner in the game |

## Version 0.7.6 - German Translation (part of 0.8.1)

| Item | Status |
| --- | --- |
| Translate the window, HUD, key names, and server window | Complete; F8 and HUD confirmed by the owner in the game |
| Answer each player on a server in their own language | Complete in implementation; not yet confirmed on a real server |
| Translate `/todo` | Not planned; the owner wants it to stay English |

## Versions 0.7.7 to 0.7.11 - Recipe Prototype (completed)

| Item | Status |
| --- | --- |
| Read recipes and own stock | Confirmed by the owner in an own world; a server is untested |
| Note several recipes with `F` without pinning them in the game | Confirmed by the owner in the game |
| Show ingredients beside the crafting menu | Replaced in 0.8.0 by the F8 section and the HUD block |

## Version 0.8.0 - Recipes (part of 0.8.1)

| Item | Status |
| --- | --- |
| Save noted recipes and raise the number of crafts with `F` | Complete in implementation; not yet confirmed in the game |
| Show recipes, icons, and own stock in F8 and on the HUD | Works in the game according to the owner; improved in 0.8.1 |
| Turn recipes off in the settings | Complete in implementation; not yet confirmed in the game |
| Count chests | See version 0.8.6 |

## Version 0.8.1 - Recipe Improvements (published on 2026-12-27)

| Item | Status |
| --- | --- |
| Note recipes at seed beds and other production stations | Partial: only the active recipe; Kiln does not report the one selected in the `change recipe` list |
| Show or hide whole sections on the HUD | Confirmed by the owner in the game |
| Light up completed tasks and ready recipes on the HUD | Confirmed by the owner in the game |
| Hide the HUD at the flame altar and on similar screens | Confirmed by the owner at the flame |

## Version 0.8.2 - Update Notices (published on 2026-12-27)

| Item | Status |
| --- | --- |
| Name the GitHub repository for the launcher's update check | Complete; a notice can only be seen once a version after 0.8.2 is released |
| Create the GitHub release in the publishing workflow | Complete |

## Version 0.8.5 - Parchment HUD and Server Recipes (includes the local versions 0.8.3 and 0.8.4)

| Item | Status |
| --- | --- |
| Show the HUD panels on translucent parchment with the fonts of the F8 window | Confirmed by the owner in the game (0.8.5) |
| Remove the unused Community Library, which blocks updates through Kilnwarden | Complete in implementation; an update through Kilnwarden is untested |
| Enlarge the HUD, and a little more with a controller | Dropped: the owner tried it in 0.8.4 and preferred the earlier size |
| Setting for opacity, and an explanation for every setting | Confirmed by the owner in the game (0.8.5) |
| Note recipes on a server | Failed in 0.8.4; confirmed by the owner in 0.8.5 |
| Keep a separate recipe list for every server | Confirmed by the owner in the game (0.8.5) |
| Fade in new HUD entries and let the others glide | Confirmed by the owner in the game (0.8.5) |

## Version 0.8.6 - Chests of the Base

| Item | Status |
| --- | --- |
| Count the chests of the current or last visited base for noted recipes | Complete in implementation; not yet confirmed in the game |
| Settings for the player and the server | Complete in implementation; not yet confirmed in the game |

## Version 0.8.7 - More Languages (published on 2026-12-28)

| Item | Status |
| --- | --- |
| French, Spanish, Italian, and Brazilian Portuguese | Complete in implementation; not checked by native speakers or in the game |
| Polish, Turkish, and languages with other scripts | Not planned yet: the bundled fonts lack characters, so headings or the whole window would use the game's font |

## Versions 0.8.8 to 0.8.16 - Shared Recipes, Counted Bases, and a Tidier Window (in development)

| Item | Status |
| --- | --- |
| Translate the names and descriptions of all settings | Texts and tests complete; visible from Kiln 0.2.0-dev.33.42 on; German and French seen in the game by the owner |
| Share recipes as shared tasks: all players by default, limited by a server setting | Sharing and counting confirmed by the owner alone on a server; a second player and the server setting are untested |
| Choose which bases count, for the player's own and for shared recipes, with a server setting | Confirmed by the owner; the server setting is untested |
| Eyes instead of pins at the headings of F8, pins only where needed, small movements | Seen by the owner; corrections of 0.8.12 not yet seen in the game |
| Hide the HUD while the game hides its own, for example after a teleport or at the start | Failed in the game with 0.8.11; second attempt in 0.8.12 not yet seen |
| Keep shared recipes on the HUD when space is short | Works; more ingredients per recipe since 0.8.12, not yet seen in the game |
| Recipes docked below the tasks on one HUD sheet | Complete in implementation (0.8.13); not yet seen in the game |
| Flash, sound, and leaving the HUD for a ready recipe | Complete in implementation (0.8.12); not yet seen in the game |

## Version 0.8.17 - Ready Recipes Stay on the HUD (published on 2026-12-29)

| Item | Status |
| --- | --- |
| Keep a ready recipe on the HUD as one green line (suggested by LynxKlaw) | Confirmed by the owner in the game |

## Version 0.8.18 - Need of All Recipes and Tidier Settings (2026-12-29)

| Item | Status |
| --- | --- |
| Share a recipe with a symbol in its row instead of a word below it (owner's wish) | Confirmed by the owner in the game |
| Group the client settings and remove those that F8 covers (owner's wish) | Confirmed by the owner in the game |
| Turn off tasks, recipes, single kinds of them, or priorities (owner's wish) | Confirmed by the owner in the game |
| Show the need of all noted recipes by brackets and colours (suggested by LynxKlaw) | Confirmed by the owner in the game |
| One ingredient list as a second view of the HUD (suggested by LynxKlaw) | Confirmed by the owner in the game |
| Move a recipe when it is shared, with coloured people and a way back (owner's wish) | Complete in implementation; not yet seen in the game |

## Planned Next

The order of the versions is in the [roadmap overview](docs/ROADMAP.md).

| Version | Item |
| --- | --- |
| Now, with Kiln 0.2.0-dev.33.42 | Finish checking the translated settings, including the launcher ([D1 to D3](docs/internal/TESTING.md#open-in-game-tests)) |
| 0.8.19, published on 2026-12-29 | Mirror a shared recipe in the player's own list instead of moving it, so that the coloured people mark it there (owner's wish) |
| 0.8, next | Count only certain places, such as the harvest chests, in one or several bases (owner's idea, first for the owner's server). Chests have a position, so an area can select them; whether zones made in Kilnwarden can be read through `Gameplay.Zones` is not confirmed. Areas of our own are the alternative |
