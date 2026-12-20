# Development Roadmap

## Version 0.0.1 - Project Initialization

| Item | Status |
| --- | --- |
| Verify current Kiln runtime and SDK versions | Complete |
| Configure Visual Studio Code prerequisites | Complete |
| Verify required .NET SDK | Complete |
| Configure local Git identity and GitHub remote | Complete |
| Preserve the legacy project as read-only reference material | Complete |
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
| Add configurable display preferences | Deferred; no preference is added without a defined player-facing behavior |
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
| Verify persistence across server restarts | Pending; automated PlayerData persistence is covered, but a real dedicated-server restart remains required |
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
| Verify interactive behavior in a real client | Pending; automated tests cover composition but do not simulate interactive overlay input |

## Version 0.3.4 - Client Window Refinement

| Item | Status |
| --- | --- |
| Make filter controls collapsible | Complete in implementation; filters use Kiln's native collapsing header and begin closed |
| Make task sections independently collapsible | Complete in implementation; personal and hosted-world sections have separate native disclosure headers |
| Use compact task creation controls | Complete in implementation; each section header has a small `+` button that opens the matching task editor |
| Remove section task counts | Complete in implementation; section headers do not display task counts |
| Verify interactive behavior in a real client | Pending; Kiln TestKit does not render or click the client overlay |

The refinement affects presentation only. Filters, task storage, and the existing client/server thread routing are unchanged. Its first real-client check found that the full-width task-section headers intercepted clicks on the compact creation buttons; version 0.3.5 corrects that interaction defect.

## Version 0.3.5 - Client Task Creation Fix

| Item | Status |
| --- | --- |
| Give each task-section expansion control and creation control separate click targets | Complete in implementation; sections use tree-node controls and a distinct compact `+` button |
| Verify task creation in a real client | Pending; a player must confirm that `+` opens the matching editor without toggling its section |

The task-section tree control preserves the expected disclosure arrow but does not occupy the creation button's click area. No task data or routing changes.

## Version 0.3.6 - Task List Interaction

| Item | Status |
| --- | --- |
| Add direct completion and reopening controls to task rows | Complete in implementation; each checkbox queues the existing complete or reopen operation in its matching scope |
| Remove redundant open-status text from task rows | Complete in implementation; status remains available in the selected-task detail panel |
| Add color-coded, written priority labels | Complete in implementation; low, normal, and high labels are green, yellow, and red while retaining their text |
| Verify interactive behavior and color readability in a real client | Pending; Kiln TestKit does not render or click the client overlay |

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
| Display server-owned tasks in the standard task window | Complete in implementation; read-only snapshot sections replace local scopes on a compatible connection |
| Identify personal-server and shared-server ownership | Complete; the window has separate section headers and retains scope-aware selected details |
| Hide local tasks on a compatible server | Complete; local and hosted-world sections are not rendered while discovery or task retrieval is active |
| Display connection and synchronization status | Complete in implementation; the window distinguishes loading, connected read-only, and unavailable task snapshots |
| Handle unavailable server functionality gracefully | Complete; local tasks remain available without a compatible server, while a compatible server without the snapshot protocol shows an explicit unavailable state |
| Restore `F8` as the default task-window binding | Complete; existing player remaps remain preserved by Kiln |

The snapshot protocol's first page is sufficient for the current client view. Server task actions and refresh notifications are implemented in version 0.4.3.

## Version 0.4.3 - Server Actions and Updates

| Item | Status |
| --- | --- |
| Create server-side tasks through the advanced client interface | Complete in implementation; permitted personal and shared sections expose compact creation controls and the existing task editor |
| Synchronize task modifications | Complete in implementation; edits are sent as server-validated actions and trigger a fresh authorized snapshot |
| Synchronize task completion | Complete in implementation; permitted checkboxes request server-side completion or reopening and refresh the view |
| Synchronize task deletion | Complete in implementation; permitted detail actions request server-side deletion and refresh the view |
| Implement change notifications | Complete in implementation; successful client, chat, and ServerUi mutations send data-free notices to eligible Ember Tasks clients |
| Ensure feature parity across appropriate interfaces | Complete for create, complete, reopen, and delete; client title, description, category, and priority edits are available while chat retains its title-search syntax |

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
| Show priority through the task-title color | Complete in implementation; low, normal, and high titles use green, yellow, and red while written priority remains in task details |
| Remove list-row status and category metadata | Complete in implementation; status and category remain in the selected-task detail panel |
| Separate shared completion from shared administration | Complete in implementation; the new completion permission defaults to everyone while shared management remains administrator-only |
| Recheck shared completion server-side | Complete in implementation; chat, ServerUi, and network actions authorize completion and reopening independently from create, edit, and delete |
| Verify interactive behavior in a real client and server | Pending; requires the dedicated-server checks recorded in `docs/TESTING.md` |

Local-host personal chat commands remain deferred. They need a dedicated local-storage command route and must not fabricate a server player identity.

## Version 0.4.7 - Compact Completion Controls

| Item | Status |
| --- | --- |
| Reduce completion-checkbox visual size | Complete in implementation; the native checkbox uses a local compact frame padding |
| Round completion-checkbox frames | Complete in implementation; the native checkbox uses a local frame-rounding style value |
| Preserve checkbox interaction and authorization | Complete in implementation; the native Kiln checkbox and existing completion routes remain unchanged |
| Verify visual size, shape, and clickability in a real client | Pending; requires the checks recorded in `docs/TESTING.md` |

## Version 0.4.8 - Smooth Server Snapshot Refresh

| Item | Status |
| --- | --- |
| Retain the last confirmed server-task snapshot during a refresh | Complete in implementation; only an initial request starts without a visible snapshot |
| Replace retained data only after a matching server reply | Complete in implementation; request identifiers continue to reject stale replies |
| Clear the view on disconnect | Complete; disconnect behavior remains unchanged |
| Verify smooth task completion in a real client | Pending; requires the checks recorded in `docs/TESTING.md` |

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
