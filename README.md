# Ember Tasks & Recipes

Ember Tasks & Recipes is an open-source mod for tasks and noted recipes in Enshrouded, built with Kiln. Up to version 0.8.23 it was called Ember Tasks; the mod id is still `ember-tasks`, and this documentation often uses the short name.

Download: [Nexus Mods](https://www.nexusmods.com/enshrouded/mods/550) or [GitHub releases](https://github.com/m4tt-i/ember-tasks/releases). All changes are in the [changelog](CHANGELOG.md).

## Features

- **Tasks:** Keep a private to-do list on your computer, share tasks with everyone in a world you host, and keep personal and shared tasks on a server with Ember Tasks. Press `F8` to open the list.
- **Recipes:** Press `F` in a crafting menu to note a recipe. The list shows its ingredients and what you and the chests of your base have.
- **Several recipes at once:** Brackets and colours show whether the stock is enough for one recipe or for all of them. A setting shows everything in one shopping list.
- **Sharing:** Click the two people next to a task or recipe to share it with everyone in the world. It stays in your own list, the others see it among their shared tasks or recipes, and changes apply to everyone. Click again to stop sharing.
- **HUD:** Pinned tasks and recipes stay on the screen while you play.
- **Only what you need:** Turn off tasks, recipes, single kinds of them, or priorities. Nothing is deleted.

Not yet tested with several players at once.

## Details

Private local tasks are available everywhere; `World tasks` appear only in a world the player hosts, and only when there are any to show. Its focused task-list window is a fixed-size parchment sheet with torn edges, a scrollable list area, and independently collapsible personal and world task sections. Clicking `Low`, `Normal`, or `High` at the bottom shows only the chosen priorities, and `Open only` hides completed tasks; each heading then shows how many tasks are hidden. New task titles are limited to 60 characters and wrapped to the width of the sheet. `Enter` starts a new personal task, and `Remove completed` below the personal tasks deletes the completed ones after a second click. Compact round completion checkboxes, ink-coloured titles, and a separate strike-through on every completed title line keep long tasks readable. Pressing the `+` beside the personal tasks creates an inline title field in that section rather than opening a separate new-task window. Press Enter to create the task with the `Other` category and `Normal` priority; Escape, or leaving the field empty, cancels it. A title that is too long stays in the field with a message until it is shortened. Double-click an existing title to edit it directly in the list; Enter or clicking elsewhere saves it and Escape cancels it. One to three marks at the end of each editable row show its priority; clicking them cycles it through Low, Normal, and High, and the `x` beside it deletes the task immediately without a confirmation. The pin beside the marks shows an open task on a small panel while playing, on a translucent black background or on parchment; the `HUD` checkbox at the bottom, a setting, or an assignable key shows or hides it, and the panel can be moved, resized, or hidden with `Kiln menu > HUD`. Holding the key left of `1` shows the mouse pointer for ticking off entries on the panel, and the wheel scrolls it. On Kiln 1.0, the experimental setting `Mouse movement` shows no pointer: moving the mouse up or down highlights an entry, and a left click ticks it off. Pins are stored only on the player's computer. Categories and descriptions are intentionally absent from the F8 UI; existing stored values are preserved but not displayed or changed. A Kiln player connected to a remotely hosted server running Ember Tasks can also open the `Ember Tasks` entry in `Kiln menu > Server` to manage personal server tasks and, when permitted, shared server tasks. The server window does not require the Ember Tasks client mod. Press `F8` to open the task window, or use `/todo help` for chat commands. A compatible remote-server connection hides local tasks in that window and shows personal-server and shared-server sections. Players may complete or reopen shared tasks when granted the completion permission. In F8, every player may share own tasks with the symbol of two people and change or remove those; changing the shared tasks of others remains an administrator action. Every accepted server change refreshes connected Ember Tasks clients without clearing the last confirmed list first. Local tasks and categories are never transmitted to a server and return after leaving it.

Ember Tasks currently offers no interface for other mods. See [docs/API.md](docs/API.md).

Pressing `F` in a crafting menu notes the selected recipe instead of pinning it in the game; pressing it again raises the number of crafts. In F8, `-` and `+` change it by 1, by 10 with Shift and a left click, and by 100 with Shift and a right click. At a production station such as a seed bed, `F` notes the active recipe. Noted recipes are stored only on the player's computer unless the player shares them, with a separate `Server Recipes` list for every server, and appear with their ingredients and the available stock in the `Recipes` section of F8 and on the HUD, directly below the pinned tasks. The chests of the base the player is in, or was in last, are counted too; on a server this needs Ember Tasks there, and `allowBaseChestCounting` turns it off. The eye behind each section heading shows or hides that section on the HUD, and completed tasks light up there. A recipe with all its ingredients flashes, plays a sound, and then stays on the HUD as one line until it is ticked off, unpinned, or removed. If several noted recipes need the same ingredient, the need of all of them stands in brackets; ochre means that the stock is enough for the recipe but not for all, green that it is enough for all. The setting `hudIngredients` shows one common ingredient list on the HUD instead, and other settings turn off tasks, recipes, single kinds of them, or priorities. A shared recipe is stored in the world; sharing one on a server needs Ember Tasks there, and `allowPlayersToShareRecipes` limits it to administrators when turned off. The player who shared it sees it in the own list, where the player's items and chests count; for the others, only the chests of the chosen bases count. The client settings `showRecipes`, `countBaseChests`, and `showHudEffects` turn recipes, chest counting, and effects off.

The interface is available in English, German, French, Spanish, Italian, and Brazilian Portuguese and follows the game's language. The translations were made with AI; corrections are welcome. `/todo` commands are English, and task titles are shown exactly as entered.

The default binding is `F8`, or both sticks on a controller: hold the left one, then press the right one. The same combination closes the window. In the window, Y completes or reopens the selected task, and holding Y closes the window as well. Kiln preserves a player's existing key choice, so a player who previously remapped Ember Tasks must use Kiln's key-binding menu to reset the binding to the new default.

The bundled fonts [Almendra](assets/fonts/Almendra-OFL.txt) and [Fondamento](assets/fonts/Fondamento-OFL.txt) are licensed under the SIL Open Font License 1.1, separately from the MIT-licensed mod.

The package includes Ember Tasks' own transparent parchment-checklist icon for Kiln and the parchment picture for the F8 window. The parchment picture was generated with ChatGPT and then edited.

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

The title search is case-insensitive and must find exactly one task. If several titles match, the command lists them and changes nothing; use a more specific word or phrase. Prefix the same commands with `/todo shared` for shared tasks. `ember-tasks.todo.shared.complete` defaults to everyone and permits only `done` and `undo`; `ember-tasks.todo.shared.manage` defaults to server administrators and is required for shared creation, editing, category or priority changes, and deletion with these commands and in the server window. In F8, every player may share own tasks and change those, unless `allowPlayersToShareTasks` is off. `/todo help` lists the in-game syntax.

## Requirements

- .NET SDK 10.0.405 or a compatible later feature-band SDK.
- Kiln runtime 0.2.0-dev.33.27 or later for the package `ember-tasks-<version>`, or 1.0.1-beta.1 or later for `ember-tasks-<version>-for-kiln-1.0`.
- Kiln SDK 0.2.0-dev.33.27 and 1.0.3-beta.1, which the build downloads.

Use the same Kiln runtime build on the client and dedicated server for multiplayer testing. Ember Tasks requires Kiln 0.2.0-dev.33.27 or later.

## Build

Create the packages for Kiln 0.2 and Kiln 1.0 with:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack -p:KilnEdition=1
```

Each command creates a `.kiln` package and a release ZIP in `bin/Release`; those for Kiln 1.0 end in `-for-kiln-1.0`.

Run the available automated tests with:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release -p:KilnEdition=1
```

## Testing

The test project verifies task models, category migration and validation, in-memory operations, local file persistence, PlayerData isolation, permission-checked command behavior, backup behavior, corrupt-data protection, failed-write recovery, configuration defaults, and the runtime diagnostic foundation. Real-game verification is required for dedicated-server commands and persistence, custom-category controls, hosted-world storage, and client rendering. Build, packaging, and in-game verification are documented in [docs/internal/TESTING.md](docs/internal/TESTING.md).

## AI-Assisted Development

Ember Tasks is developed with AI assistance. All framework-specific implementation is checked against the official Kiln documentation before use.

## License

This project is licensed under the [MIT License](LICENSE).
