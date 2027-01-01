# Changelog

## 0.9.0-test.12 - test build, not published

### Added

- On Kiln 1.0, the client setting `hudControl` chooses what holding the key left of `1` (`^` on a German keyboard) does. `Pointer` (default, and the only way on Kiln 0.2) shows a mouse pointer to click entries on the HUD, as before. `MouseMovement` is experimental and shows none: moving the mouse up or down highlights one task or recipe after the other, the HUD scrolls when the highlight reaches its edge, and a left click ticks it off or reopens it. No checkboxes appear, and the wheel stays with the game. Walking goes on meanwhile, and the camera turns with the mouse at a quarter of its speed.
- While a pointer is shown for the HUD, with that key or, on Kiln 1.0, with the shared HUD key, the mouse wheel scrolls the whole list of tasks and recipes. While playing, the HUD shows an overview of the most important entries as before. If that leaves something out, holding the key opens one continuous list of tasks and recipes at the same height: every list appears once, every recipe shows all its ingredients, and one note above and one below count the hidden entries. When the key is released, the overview returns at the place that was scrolled to, with few lines for each recipe and without complete ingredients. The place stays until the player scrolls again. The client setting `scrollHudWithWheel` (default on) turns this off.
- A sound plays when a task or recipe on the HUD is completed, as for a ready recipe before. The client setting `playHudSounds` (default on) turns both off.
- The client settings `newTaskWithEnter` and `offerRemoveCompleted` (both default on) turn off starting a task with Enter and the line `Remove completed` in F8.
- `Both` for the client setting `hudIngredients` shows the ingredients below each recipe and, from the second open recipe on, a list with the total below them. LynxKlaw asked for this on Nexus Mods.
- In F8, holding Shift changes the amount of a recipe by 10 with a left click and by 100 with a right click on `-` and `+`. The key can be changed on Kiln's key page. LynxKlaw asked for faster changes on Nexus Mods.
- Enter starts a new personal task while F8 is open and no title is being entered. After moving through the window with Tab or the arrow keys, Enter activates the selected entry as before.
- The client setting `pinNewTasks` (default off) pins every task created in F8 at once, also on a server.
- `Remove completed` below the personal tasks deletes all completed ones of that section after a second click, including those a filter hides. Of tasks the player shares, the shared ones are deleted too, if the player may change them. This cannot be undone.

### Changed

- There are two packages from the same code: `ember-tasks-<version>.zip` for Kiln 0.2, built with SDK 0.2.0-dev.33.27, and `ember-tasks-<version>-for-kiln-1.0.zip`, built with SDK 1.0.3-beta.1. The former contains no code for Kiln 1.0 at all; the latter requires Kiln 1.0.1-beta.1. Mod id, version, data, and network channels are the same.
- On Kiln 1.0, the client setting `useSharedHudKey` (default off) lets the HUD also be clicked with Kiln's shared HUD key (F2 by default), which works for the panels of all participating mods. The keyboard keeps controlling the character meanwhile. The key, and whether it is held or pressed once, are chosen under `Use HUD panels` on Kiln's key page. Kiln then shows a hint with the key beside the HUD, which a mod cannot hide or change. The setting has no effect with `MouseMovement`.

- The `+N` beside a recipe on the HUD counts all ingredients that are left out for lack of space, including those the player already has. Before, it counted only missing ones.

### Fixed

- Recipes from other mods, such as the `Glazier` of Clearspan Glass, are named after what they make instead of `Unknown item` in F8 and on the HUD. The notice after noting such a recipe in the crafting menu waits up to a second for the name.
- The eyes in F8 no longer show a background when they are pointed at.

## 0.8.26 - 2026-12-30

### Changed

- New installations show the HUD on the black background at 35 percent opacity instead of the parchment at 80 percent. Stored values are kept.
- The parchment on the HUD is always solid, because its dark ink is hard to read when the world shines through. `hudParchmentOpacity` now applies only to the black background and keeps its name, so that chosen values are kept. Players who had faded out the parchment see it solid again and can choose `Black` instead.

### Removed

- The white HUD background (`White`), which was hard to read when it was translucent. Kiln replaces a stored `White` with the default, black; all other settings are kept.

## 0.8.25 - 2026-12-30

### Added

- Personal tasks can be shared in F8 with the symbol of two people, in the same way as recipes. The own task stays in the player's list and mirrors the shared one; the others see it among the shared tasks, or the world tasks of a hosted world. Title, priority, and check mark apply to everyone. Another click stops sharing and keeps the own task; deleting the own task removes the shared one too, if the player may change it. The connection is stored on the player's computer (`own-shared-tasks.json`). A description is not shared.
- The server setting `allowPlayersToShareTasks` (default on) lets every player share up to 50 tasks and change or remove only the own ones. Before, only players with `ember-tasks.todo.shared.manage` could create shared tasks; they still may change all of them. The server stores who shared a task under a world key of its own and never sends it. This needs 0.8.25 on the server; on an older one, only managers can share.
- The client setting `showHudHeadings` (default off) brings the headings on the HUD back.

### Changed

- The HUD shows no headings by default. A thin line separates personal tasks, shared tasks, own recipes, and shared recipes, and two small people mark every entry that everyone sees.
- F8 no longer has a `+` beside world and shared tasks, and hides these sections while they are empty. `/todo shared` and the server window still create shared tasks for those who manage them.

### Fixed

- `One list` for the ingredients on the HUD now also applies to recipes that others share. They get a list of their own, because the server counts their chests separately. If the recipes count different bases, the list shows the largest count instead of adding them, so that no chest counts twice. Only shared recipes on the HUD are included.

## 0.8.24 - test build, never published

### Changed

- The mod is called Ember Tasks & Recipes, because the recipes are now as important as the tasks. Only the displayed name changed: the mod id `ember-tasks`, file names, settings, key bindings, stored data, and network channels stay the same, so updates and existing data keep working. Log lines and the descriptions of permissions keep the short name.

## 0.8.23 - 2026-12-29

### Changed

- The whole HUD uses the game's own font on every background: bold for headings and recipes, regular for tasks and ingredients, and all bold below 30 percent opacity. F8 keeps its handwriting.
- The left edge of the black and white backgrounds fades out over a longer distance and begins earlier, below the marks.

## 0.8.22 - test build, never published

### Changed

- The black and white HUD backgrounds have soft edges that fade out, mostly to the left, instead of a hard rectangle (`icons/soft-sheet.png`).
- Ingredient icons on the HUD stand on a small grey box when the background is black or faint, so that dark items can be recognised.
- The outline of the bold text below 30 percent opacity is thinner, and its shadow wider and softer. The round checkboxes are nearly clear inside.

## 0.8.21 - test build, never published

### Changed

- Below 30 percent HUD background opacity, all three backgrounds use the game's own bold font in light colours with a wide dark outline and a shadow, so that the text is readable without a background. From 30 percent on, the handwriting and the colours of the chosen background stay.

## 0.8.20 - test build, never published

### Added

- The client setting `hudBackground` shows the HUD on parchment (`Parchment`, the default) or on a plain background: `Black` with light text or `White` with dark text.
- The client setting `hudTextSize` (80 to 150 percent) changes the size of text and symbols on the HUD. The width of the panel stays the same; larger text wraps earlier and leaves space for fewer recipes. Suggested by falloutbott on Nexus Mods.

### Changed

- `hudParchmentOpacity` applies to every background and goes down to 0 instead of 30 percent, which hides the background. Below 60 percent, text and symbols get an outline and a shadow that grow stronger as the background fades. The key keeps its name, so that chosen values are kept. Suggested by falloutbott on Nexus Mods.

## 0.8.19 - 2026-12-29

### Changed

- A recipe the player shares stays in the player's own list, with the two people in blue and yellow, and mirrors the shared one. The number of crafts and the check mark apply to everyone, whoever changes them. The player sees it only there, not among the shared recipes too. A click on the coloured people ends the sharing and keeps the recipe; deleting it also removes the shared one. If someone else removes the shared one, the player's own stays.
- The own entry counts the player's items and chests as before; the shared one counts the chests of its bases, which can be chosen below the own entry.
- `noted-recipes.json` remembers the shared recipe of an entry (`SharedId`). Older versions ignore it. Recipes shared with 0.8.18 stay among the shared ones and can still be taken back.
- The client log shows every change of the shared recipes in the current world (`Shared recipes:`), and which of them are mirrored in the player's own list.

## 0.8.18 - 2026-12-29

### Added

- Ingredients show what all open noted recipes need together, in brackets and only where several recipes need the same one, such as `2 / 1 (3)`. Recipes count whether they are pinned or not. Before, two recipes could both look ready although the stock was enough for only one. Suggested by LynxKlaw on Nexus Mods.
- Three colours in F8 and on the HUD: dark while it is not enough for the recipe, ochre when it is enough for the recipe but not for all, green when it is enough for all. Tooltips in F8 explain them. On the HUD, a folded recipe in ochre shows the icon of up to two missing ingredients and how many are missing. In F8 such a recipe stays open. Shared recipes are not part of it, because other chests can count for them.
- The client setting `hudIngredients` shows the ingredients of all open noted recipes in one list on the HUD (`OneList`) instead of below each recipe (`PerRecipe`, the default). With all pins removed, only the list remains. At most six names stand above it.
- Client settings that turn off all tasks (`showTasks`), only personal ones (`showPersonalTasks`), only world and shared ones (`showSharedTasks`), only personal recipes (`showPersonalRecipes`), or only shared recipes (`showSharedRecipes`). They only hide; everything is kept.
- The client setting `usePriorities` turns priorities off: their marks in F8 and on the HUD, their filters, and the order on the HUD. The priorities are kept.

### Changed

- Sharing a recipe moves it to the shared recipes instead of copying it. It leaves the player's own list only after the server confirmed it. Everywhere in F8, shared recipes show the two people in blue and yellow; whoever shared one on this computer can click them to take it back. The mod remembers this in `own-shared-recipes.json`, so recipes shared with earlier versions can only be removed.
- The client settings are grouped into the categories `tasks`, `recipes`, `hud`, and `troubleshooting`.
- What F8 can switch itself is no longer a setting: the HUD, `Open only`, and the eyes of the four sections. These choices are stored in `display-choices.json` in the mod's data folder.
- Earlier values of moved settings and of these switches are taken over once at the first start. The old entries stay in the configuration file as unknown keys.

- In F8, a symbol of two people replaces the word `Share` and stands in the recipe's row, left of the pin, instead of below it. It is pale until the row is pointed at or selected with a controller, and its tooltip names and explains it. It is now also there while the recipe is folded up.

### Removed

- The client settings `showLowPriorityOnHud`, `showNormalPriorityOnHud`, and `showHighPriorityOnHud`. Pinned tasks they had hidden appear on the HUD again; the pin of a task removes it.

## 0.8.17 - 2026-12-29

### Changed

- A ready recipe stays on the HUD until it is ticked off, unpinned, or removed. After the flash it folds up to one line with its green name and stands below the recipes of its section that still miss something. It opens again when something is missing. Before, it left the HUD, with counted chests often right after it was noted. Suggested by LynxKlaw on Nexus Mods.

## 0.8.16 - 2026-12-28

Versions 0.8.8 to 0.8.15 were test builds and were never published. Their changes are part of this version.

### Added

- Shared recipes: `Share` beside a noted recipe in F8 offers it to everyone in the world. All players see the same ingredients with what the chests of its bases hold; what players carry is not counted. The recipe lights up when everything is there.
- `Counted chests` in F8 lets the player choose up to eight bases whose chests count for the noted recipes, also from far away. Without a choice, the current or last visited base counts as before. A shared recipe starts with this choice, and whoever may change it can choose other bases. Bases appear with the name of their Flame Altar.
- The server setting `allowChoosingBases` (on by default) turns the choice of bases off.
- Whoever shared a recipe, and players who manage shared tasks, can change the number of crafts and remove it. Everyone who may complete shared tasks can tick it off.
- The server setting `allowPlayersToShareRecipes` (on by default) lets every player share; turned off, only players who manage shared tasks can. The client setting `showSharedRecipesOnHud` and a pin per recipe control the HUD.
- The optional channel `ember-tasks:shared-recipes` (v1). A client sends only the recipe's identifier and the number of crafts; the server reads the ingredients itself and checks the bases. It also lists the bases for players who may open chests. `ember-tasks:base-stock` stays at v1 with an optional list of bases. At most 50 recipes per world and 20 per player.

### Changed

- The recipes stand directly below the pinned tasks on the same sheet of the HUD and move up when tasks disappear. There is one panel to move, scale, or hide in `Kiln menu > HUD` instead of two; it keeps the place of the task panel, and the former place of the recipe panel is no longer used.
- An eye directly behind each heading in F8 replaces the pin that showed or hid the section on the HUD: open while the section is shown, closed while it is hidden. Under the mouse pointer or a controller's selection, an open eye grows and opens wide, and a closed one peeks. A pin wiggles when it is pointed at or clicked. The pins of a hidden section are pale, and an unset pin appears only in the row under the mouse pointer or selected with a controller.
- When the recipes do not all fit on the HUD, complete ingredients are left out first, then missing ones beyond a limit; `+2` beside the name counts those. Space that is left shows further ingredients of the upper recipes, and recipes have more space (340 to 460 instead of 268 units). Before, a whole recipe was left out, so that a shared recipe below long ones of the player appeared only once it was ready.

- Ticking off a task or a recipe causes the same white flash as a ready recipe, without the sound, instead of the golden light of before.
- A recipe whose ingredients are complete flashes white beyond the edge of the sheet, plays the game's own notice sound, and then leaves the HUD. In F8 its name turns green and it folds up; a click shows the ingredients. It returns to the HUD and opens again when something is missing. It is not ticked off by itself. `showHudEffects` turns the flash and the sound off.

### Fixed

- The HUD is meant to disappear while the game hides its own, for example on the loading screen after a teleport, and to wait for it in a new world. The mod asks Kiln whether the game draws its vitals, hotbar, or compass (`Ui.GameHud`), whether it shows a screen without any interface, whether the player's character exists, and whether the game calls the player ready for gameplay; where Kiln cannot tell, the HUD is shown, at the latest after one minute. The first three checks failed in the game; the last one, added in 0.8.14, works. The HUD fades out and in instead of vanishing and reappearing at once, unless `showHudEffects` is off. With `enableRuntimeDiagnostics`, changes are written to the log, and so are the numbers that decide which recipes are on the HUD.
- The F8 window opens in the centre of the screen the first time after each game start. Adapting its size kept the upper left corner in place and pushed it aside. Until the game is closed, it then stays where the player moved it.
- The light of a completed task or a ready recipe waits a moment when the change happened behind a menu, such as an open chest. It could be over before the HUD was visible again.
- Going back from chosen bases to the current or last visited one while outside a base counts the last visited one again. The client remembers it until the world is left.

## 0.8.7 - 2026-12-28

Versions 0.8.3 to 0.8.6 existed only as local test builds and were never published. Their changes are part of this version.

### Added

- French, Spanish, Italian, and Brazilian Portuguese translations. They were made with AI and have not been checked by native speakers. A Spanish or Portuguese file serves every region of that language.
- Noted recipes count the chests of the base the player is in, or was in last, together with the player's own items. After joining, the server must run this version too; otherwise only the player's own items count, as before.
- The server answers through the new optional channel `ember-tasks:base-stock` (v1). It counts only the requested items, finds the base from the authenticated player, and requires the game's right to open inventories.
- The client setting `countBaseChests` and the server setting `allowBaseChestCounting`, both on by default, switch this off.
- The client setting `hudParchmentOpacity` (30 to 100 percent, 80 by default) sets how solid the HUD's parchment is.
- Every server has its own list of noted recipes, shown as `Server Recipes`. It is stored on the player's computer in `noted-recipes-server-<hash>.json`; nothing is sent to the server. The existing `noted-recipes.json` stays the list of the player's own worlds.
- New entries on the HUD fade in, and the others glide to their places when an entry appears or disappears. The setting `showHudEffects` turns this off as well.
- Every setting has an explanation on Kiln's settings page. It is in English, because Kiln offers no translation for it.

### Changed

- The HUD panels for tasks and recipes look like the F8 window: a translucent parchment sheet, the same handwritten fonts, and dark ink.
- After joining a server, recipes are read from Kiln's registry of the client world instead of the game's raw data, which is now only the fallback. An ingredient category that cannot be read no longer prevents noting a recipe.

### Fixed

- Noting a recipe on a server failed with `This recipe cannot be read here`.
- A failed attempt to read a recipe is repeated with the next key press instead of being remembered until the world is left.
- The note about hidden tasks could cover a long section heading; it is now shortened to the number when space is short.
- A completed entry could flash up once more right before it disappeared.

### Removed

- The Community Library contract `ember-tasks:api.capabilities`, its generated contract file, and the internal probe mod. No known mod uses it, and Kiln refuses to update mods with a library while a server runs (`LibraryUpdateUnsupported` in Kilnwarden). The installed version still has it, so the update to 0.8.7 must be done once through the Kiln Launcher or by hand with a server restart.

## 0.8.2 - 2026-12-27

### Added

- The manifest names the GitHub repository in `updates`, so that the Kiln launcher can show when a newer version is released. The launcher only shows a notice with a link; it downloads nothing by itself. Versions before 0.8.2 do not have this entry.
- The publishing workflow creates the GitHub release with the same ZIP that it uploads to Nexus Mods.

## 0.8.1 - 2026-12-27

### Added

- `F` also notes the recipe that a production station such as a seed bed is set to. The game keeps receiving the key there.
- A pin beside each section heading in F8 shows or hides personal tasks, world tasks, or recipes on the HUD. The pins of single entries are kept.
- Tasks that are completed while shown on the HUD light up, are struck through, and fade out. A recipe lights up when its last ingredient is there. The client setting `showHudEffects` turns this off.

### Changed

- A recipe that is ready keeps its ingredients on the HUD, in green, unless space is short.

### Fixed

- The HUD stayed in front of some of the game's screens, such as the flame altar. It is now shown only while playing or chatting.

### Known limits

- At production stations only the active recipe can be noted, because Kiln does not report the one selected in the game's `change recipe` list.
- Recipes were tested in the game only in a self-hosted world, not after joining a server.

## 0.8.0 - Unreleased

### Added

- Recipes: `F` in a crafting menu notes the selected recipe, and every further press raises the number of crafts. Several recipes can be noted and are kept after a restart in the client-local `noted-recipes.json`.
- A collapsible `Recipes` section in F8 lists the ingredients with the game's own icons and the player's stock. The number of crafts can be changed, and a recipe can be ticked off, deleted, and shown on or removed from the HUD.
- A separate HUD block shows the noted recipes and what is still missing. It can be moved on Kiln's HUD page, and recipes can be ticked off with the HUD pointer key.
- The client setting `showRecipes` turns recipes off completely. `F` then always reaches the game.

### Changed

- The prototype's panel beside the crafting menu and its option to also pin in the game are gone. A short message confirms a noted recipe. The game's own button still pins.

### Known limits

- Only the player's own inventory is counted, not chests. A recipe is not ticked off automatically.
- Recipes belong to this computer, not to a world or server, and are never sent to a server.

## 0.7.11 - Unreleased prototype

### Fixed

- Some recipe and ingredient names stayed English with the game set to German. Kiln answers in English until the game's texts are loaded, and the prototype kept that first answer. Names are now looked up whenever they are shown.

## 0.7.10 - Unreleased prototype

### Fixed

- While hosting a world, recipes are read from Kiln's recipe registry on the world's own thread. The log of 0.7.8 showed that asking on the client's thread was refused. After joining another world, the game's loaded data is used as in 0.7.9.
- The task list in F8 no longer causes a Dear ImGui warning about its size in `kiln.log`.

## 0.7.9 - Unreleased prototype

### Changed

- The panel no longer repeats the ingredients of the selected recipe, which the game already shows. It starts on the left and wraps long texts.

### Fixed

- Recipes could not be read in the game with 0.7.8. They now come from the game's loaded data instead of the world's recipe registry. If reading fails, the panel shows the reason.

## 0.7.8 - Unreleased prototype

### Changed

- Noting a recipe with `F` no longer pins it in the game, so the game's own pinned-recipe display does not appear. `Also pin in the game` in the panel restores the former behaviour until the game is closed. Outside a readable recipe in the crafting menu, the game always receives the key.

## 0.7.7 - Unreleased prototype

### Added

- Prototype for recipe tasks: a panel beside the game's crafting menu compares the ingredients of the selected recipe with the player's own items. `F` notes the recipe and is still passed on to the game, which pins it. Several recipes can be noted, each with a number of crafts.

### Known limits

- Noted recipes are not saved, are no tasks yet, and do not appear in F8 or on the HUD. Only the player's own inventory is counted, not chests.
- Not intended for publication. Reading recipes after joining someone else's world is undocumented and must be tried.

## 0.7.6 - Unreleased

### Added

- German translation of the F8 window, the HUD, the key names, and the server window. It follows the game's language; other languages show English.
- A server answers each player in the language of that player's game, for refused changes in F8 and in the server window.

### Known limits

- `/todo` commands and their replies stay English on purpose. Task titles are never translated.
- Kiln builds the names on its settings page from the setting itself, so they stay English. The name of the HUD panel on Kiln's HUD page follows the language only from the next mod load.

## 0.7.5 - Unreleased

### Changed

- The controller combination that opens the F8 window also closes it, by default both sticks. It closes when the buttons are let go. Holding Y still works. A combination chosen by the player is followed too, unless its last button is A, B, Y, or the d-pad, which have a use in the window.

## 0.7.4 - 2026-12-26

### Added

- The priorities at the bottom of the F8 window are filters. Click one or several to show only their tasks; without a choice, all are shown. The choice lasts until the game is closed.
- `Open only` hides completed tasks. The choice is saved.
- Each list heading shows how many of its tasks are hidden.
- The mod's Kiln settings choose which priorities the HUD shows.
- Pressing both sticks on a controller (hold the left one, then press the right one) opens the F8 window. The combination can be changed in Kiln's key bindings.

### Behaviour

- A task that is ticked off, changed, or newly added stays visible until the filter changes or the window is opened again.

## 0.7.3 - Unreleased

### Added

- In the F8 window, Y on a controller completes or reopens the selected task, whichever control of its row is selected. Holding Y closes the window.

## 0.7.2 - Unreleased

### Changed

- The HUD groups pinned tasks under `Personal Tasks` and `World Tasks`, or `Shared Tasks` on a server. These headings replace the `Ember Tasks` title and the key hint. It still shows the five most important tasks of all lists.

## 0.7.1 - 2026-12-26

### Added

- Hold the key left of `1` (`^` on a German keyboard) while playing to show the mouse pointer and tick off pinned tasks on the HUD. A second click reopens a task; ticked tasks leave the HUD when the key is released. The key can be changed in Kiln's key bindings.
- A refused change on the HUD shows its reason as a short message.

### Known limits

- While the key is held, new mouse and keyboard input goes to Kiln instead of the game. A character that is already running keeps running.

## 0.7.0 - Unreleased

### Added

- A HUD panel shows open pinned tasks while playing. The pin beside a task's priority marks in F8 adds or removes it.
- The panel shows up to five tasks, highest priority first, and counts the rest. It is hidden when nothing is pinned and while a game menu or the Kiln menu is open.
- Players can move, resize, or hide the panel on Kiln's own HUD page (`Kiln menu > HUD`).
- The `HUD` checkbox at the bottom of F8 shows or hides the panel. The same setting is in the mod's Kiln settings, and `Show or hide pinned tasks` can be assigned to a key.

### Compatibility

- Pins are stored only on the player's computer in `pinned-tasks.json`. Task data, permissions, and network messages are unchanged, so pinning needs no new server version. The 500 most recent pins are remembered.

## 0.6.1 - Unreleased

### Changed

- New tasks start with Normal priority everywhere. F8 used Low before, while `/todo` and the server window used Normal.
- A player can keep up to 200 personal tasks per server, including completed ones. Larger existing lists stay complete and editable; only adding is refused. Shared, world, and local tasks have no such limit.

### Fixed

- Changing a priority no longer overwrites a title that another player has just changed, and renaming no longer resets a priority. On a remote server this needs 0.6.1 on both sides.
- F8, `/todo`, and the server window name the actual reason when a change is refused, for example a missing task, an invalid title, or a failed save.
- Tasks can be changed while the system clock is behind their last modification. The modification time then stays unchanged.
- F8 no longer resets the parchment window to an old, smaller size each time it opens.

### Compatibility

- Stored data and channel versions are unchanged. Action requests have an optional `EditedField` value that older servers ignore.

## 0.6.0 - Unreleased

### Changed

- The F8 window is a parchment sheet with torn, transparent edges instead of Kiln's framed window. It has its own title row, a fixed size that grows on tall screens, and can no longer be resized.
- Headings use the Almendra font and text uses Fondamento, both bundled under the SIL Open Font License. Titles with characters they lack keep the game's font.
- Task titles use ink colours. One to three marks show the priority: one blue mark for Low, two ochre marks for Normal, three red marks for High. A legend at the bottom explains them.
- Titles wrap at the measured width instead of after 35 characters, so they no longer run into the priority marks.
- Completion checkboxes are drawn in ink.
- The delete control is faint until the pointer is over its row. It still deletes without a confirmation.

### Compatibility

- Stored data, network channels, and the minimum Kiln version are unchanged. The remembered position of the older F8 window is not reused.

## 0.5.1 - 2026-12-26

### Added

- A small `x` control at the end of each editable F8 task row deletes the task immediately, without a confirmation. Shared server tasks show it only to players with the management permission. A second delete click within half a second is ignored, so a double-click cannot also delete the next row.

### Fixed

- Private local tasks can be deleted again; 0.4.22 had removed the only control for this.
- F8 now shows refusals sent by the server and failed changes to world tasks. Errors appear above the task list.
- Titles over 60 characters stay in the input field with a length message instead of being refused and lost. Unchanged older titles remain valid.
- F8 loads every page of long server-task lists instead of only the first.
- Snapshot and permission requests that receive no reply within five seconds are sent again instead of blocking until disconnect.
- Log messages show the actual mod version instead of `0.4.8`.

### Compatibility

- Network channel versions and stored data formats are unchanged from 0.5.0.
- Kiln does not hot-reload or remove mods that provide a Community Library while the server runs. Installing this or a later version requires a server restart, and only one Ember Tasks package may remain in the mods folder.

## 0.5.0 - Unreleased

### Added

- The first Ember Tasks Community Library contract, `ember-tasks:api.capabilities` version 1.0.0.
- An internal, separately built `Ember Tasks Library Probe` consumer that imports and calls the contract without accessing task state.
- A Kiln TestKit integration test that starts the provider and probe as separate mod folders and verifies the successful contract call.

### Changed

- Raised the Kiln SDK, TestKit, and minimum runtime baseline to 0.2.0-dev.33.27, which permits Community Library providers to use Ember Tasks' existing Kiln services.

### Security and compatibility

- The public contract exposes no tasks, categories, player identities, or mutation operations.
- Clients and dedicated servers running Ember Tasks 0.5.0 require Kiln 0.2.0-dev.33.27 or later.

All notable changes to Ember Tasks are documented in this file.

## 0.4.23 - Unreleased

### Changed

- Shortened the inline new-task hover hint to `Type a task and press Enter.`.
- Replaced the priority control glyph with `✦` so its compact action is more distinct from an unresolved-glyph placeholder.

## 0.4.22 - Unreleased

### Changed

- Removed the separate task-detail and task-editor windows from the F8 task view. Double-click a task title to edit that title directly in its list row; Enter or losing focus saves it, while Escape cancels the edit.
- Removed categories from the normal F8 workflow. Existing local and server category values remain stored and are preserved by title or priority changes for future use.
- Added a compact priority marker at the end of each editable task row. Clicking it cycles Low, Normal, and High while the title continues to use the corresponding green, yellow, or red color.
- Shared-server priority changes remain restricted to players with shared-task management permission; players who only have shared completion permission see no priority control.

## 0.4.21 - Unreleased

### Changed

- Removed the local task-list filter controls so the local and compatible-server views present the same focused task-list interface.
- Replaced unstable automatic overview sizing with a stable 560-unit task-list width that is restored whenever F8 opens the layout.
- Raised the new and renamed title limit to 60 characters and display-wrap titles at 35 characters per visible line.

### Fixed

- Cancel an empty inline task entry when Enter is pressed or it loses focus after a click elsewhere.
- Draw a separate strike-through line for every wrapped title line instead of one line between two rows of text.

## 0.4.20 - Unreleased

### Fixed

- Restored a safe editor height after description fields were removed, so category, priority, Save changes, and Cancel remain visible. The detail window continues to dock beneath the editor.

## 0.4.19 - Unreleased

### Fixed

- Restored the left origin of each task row after wrapped title rendering. Checkboxes and titles no longer progressively shift right, and long titles retain the full row width available to their section.

## 0.4.18 - Unreleased

### Changed

- Replaced the separate new-task window with inline title entry under the selected personal, world, personal-server, or shared-server section.
- New inline tasks are created with the `Other` category and `Low` priority after Enter; Escape cancels the unfinished entry.
- Removed description fields and description display from the task UI. Existing stored descriptions remain preserved but are no longer shown or changed by the UI.
- Reduced the edit window height because it now contains only title, category, priority, category management, and save or cancel actions.

## 0.4.17 - Unreleased

### Changed

- Limited newly created and renamed task titles to 50 characters across the local UI, server UI, and server commands.
- Wrapped long task titles in local and compatible-server lists while preserving full-row selection, priority colouring, completion controls, and completed-title strike-through styling.
- Kept task documents written by earlier versions readable: existing titles up to the previous 120-character limit can load and remain unchanged while their other fields are edited.

## 0.4.16 - Unreleased

### Changed

- Removed the visual frame and inner padding from the scrollable local and server task-list regions. The lists remain scrollable while task rows align directly with the primary window's content edge and gain more visible width.

## 0.4.15 - Unreleased

### Changed

- Enabled Kiln's automatic sizing for the compact task-list window and retained a fixed-height task-list region so its visible height remains close to the docked editor-and-detail layout.
- Stopped task details from opening solely because a `+` control opens the task editor; details are docked below the editor only when they are already visible.

## 0.4.14 - Unreleased

### Changed

- Removed the duplicate `Task Details` heading from the detail window body.
- Replaced detail actions with compact game-look buttons: primary `Edit task`, destructive `Delete`, and compact primary or secondary editor actions.
- Kept the detail window in its lower dock position after the task editor closes, so a later editor opens above it in the same place.

## 0.4.13 - Unreleased

### Changed

- Split the task view into a compact task-list window, a docked task editor above it, and a docked detail window below the editor.
- Reduced the task-list width and editor size so the editor and detail windows together match the overview window's height.

## 0.4.12 - Unreleased

### Changed

- Draw a priority-colored strike through the title of every completed local or server task while retaining its selectable row and completion control.

## 0.4.11 - Unreleased

### Added

- Added Ember Tasks' own transparent parchment-checklist icon for Kiln and the in-game window title row.

## 0.4.10 - Unreleased

### Changed

- Rendered the Category and Priority captions as muted labels rather than interactive-looking table headers.
- Docked the task editor to the right side of the main task window whenever it opens. Reopening an already-open matching new-task editor through its `+` control keeps its entered values and restores the editor beside the overview.

## 0.4.9 - Unreleased

### Changed

- Refined the task editor into a more compact, scope-aware form. Its title now identifies the task scope, and a short note explains whether the task is local, hosted-world, personal-server, or shared-server data.
- Replaced the redundant title label with Kiln's native disappearing `Task title` placeholder where game-look widgets are available. Older compatible UI runtimes retain the previous labeled text field.
- Placed category and priority controls side by side, reduced the description field height, and replaced the editor's secondary close button with a clear `Cancel` action alongside the primary create or save action.

## 0.4.8 - Unreleased

### Fixed

- Kept the last confirmed server-task snapshot visible while a refreshed snapshot is requested after a task action. The F8 server-task list no longer clears and visibly reloads between completion changes.

## 0.4.7 - Unreleased

### Changed

- Made direct-completion checkboxes compact and round in local and remote task lists while retaining Kiln's native checkbox interaction.

## 0.4.6 - Unreleased

### Changed

- Simplified every task-list row to its completion checkbox and one color-coded task title. Status, category, and written priority remain in the selected-task detail panel.
- Added the `ember-tasks.todo.shared.complete` permission. It defaults to everyone and permits only completing or reopening shared tasks; creation, editing, and deletion remain restricted to `ember-tasks.todo.shared.manage`, which defaults to server administrators.
- Extended the compatible-server capability reply so the client can distinguish shared completion permission from shared administration permission.

### Security

- The server validates shared completion permission separately for every chat, ServerUi, and client-network completion or reopening request. The client permission display is never trusted as authorization.

## 0.4.5 - Unreleased

### Fixed

- Kept single-player and locally hosted worlds in their local personal-task and world-task view. Only a remotely hosted Ember Tasks server now switches the F8 window to server task scopes.
- Re-requested remote server capabilities while a compatible connection is active, so shared task controls can appear after the server has finished establishing a player's administrative permissions.
- Logged capability changes without task or player data to make permission-state diagnosis possible from the Ember Tasks log.

## 0.4.4 - Unreleased

### Fixed

- Added a follow-up capability request after every accepted server task snapshot. The F8 window now receives the current shared-management permission after connection setup before deciding whether to show shared task controls.
- Fixed the server task editor closing immediately after opening it from the personal or shared `+` control.

## 0.4.3 - Unreleased

### Added

- Added an optional `ember-tasks:task-actions` protocol for client requests to create, edit, complete, reopen, and delete permitted server tasks through the `F8` window.
- Added compact server-section creation controls, permitted completion checkboxes, and selected-task edit and deletion controls to the standard client window.
- Added server-side change notices. Successful actions through the client window, `/todo`, or Kiln ServerUi prompt eligible Ember Tasks clients to retrieve a fresh permission-filtered snapshot.

### Security

- Every client action is validated on the server against the authenticated player, current personal-task ownership, scope permission, current world availability, task identifier, and task model rules.
- Change notices contain no task titles, descriptions, ownership, categories, or snapshots. Each receiving client requests its own authorized view afterwards.

### Fixed

- Refreshed the client capability reply after each accepted snapshot so the F8 controls reflect permissions that become available during connection setup.

### Not included

- Server custom-category management, assignments, task comments, pagination controls, and client support for servers that do not expose the matching action channel remain later work.

## 0.4.2 - Unreleased

### Added

- Added compatible-server task sections to the standard client task window.
- Added separate personal-server and shared-server section headers, selected-task details, and explicit connection or loading status.
- Added a read-only server-task state; no server task action is exposed through the client window in this version.
- Changed the default task-window binding from `Alt+Q` to `F8`.

### Changed

- The task window now hides local and locally hosted world tasks while a compatible Ember Tasks server is connecting or connected.
- Local tasks become visible again when no compatible server connection remains. They are never moved, merged, or transmitted.

### Compatibility

- Existing player-selected key bindings remain unchanged by Kiln. Reset the Ember Tasks binding in Kiln's key-binding menu to adopt the new `F8` default.

### Not included

- Server task creation, editing, completion, deletion, page loading, and change notifications through the client window remain planned for version 0.4.3.

## 0.4.1 - Unreleased

### Added

- Added a separate optional network channel for bounded, read-only server task snapshots.
- Added retrieval of personal server tasks only through the authenticated sender's current SteamID64 and personal-task permission.
- Added retrieval of shared server tasks only for players with the shared-view permission.
- Added request identifiers, disconnect cleanup, and one request per ready connection to reject stale replies and avoid duplicate initial requests.
- Added bounded task pages with exact JSON-size accounting, so a large description cannot make a snapshot reply exceed the channel budget.
- Added automated coverage for task snapshot mapping and paging behavior.

### Security

- The client sends no task data, ownership, permission, or category information.
- The server rechecks identity, permissions, world availability, request version, request identifier, and page offsets for every snapshot request.
- Stable task identifiers travel only as opaque protocol values for a later client view; they are not displayed to players.

### Not included

- The `Alt+Q` window does not display server task snapshots yet. Server task mutation, synchronization notifications, and local-task hiding remain later milestones.

## 0.4.0 - Unreleased

### Added

- Added an optional, versioned Kiln network channel for compatible Ember Tasks server discovery.
- Added a server capability reply derived from the authenticated sender's existing personal, shared-view, and shared-management permissions.
- Added connection and response state handling so a disconnected, missing, or incompatible server leaves no stale capability state.
- Added a client diagnostic confirming that a compatible server responded, without logging task or player data.
- Added source-generated JSON metadata for the discovery messages to avoid reflection-cache delays during Kiln hot reloads.

### Security

- The server ignores discovery requests without the current protocol version or an authenticated player entity.
- Capability replies derive permissions only from Kiln's server-side authenticated player identity. The client supplies no owner, permission, or task data.
- The discovery channel is optional and limited to small control messages.

### Not included

- Server task retrieval, task synchronization, server actions through `Alt+Q`, and any transmission of local tasks or categories are not included.

## 0.3.7 - Unreleased

### Added

- Added an optional Kiln ServerUi window for personal server tasks and shared server tasks.
- Added server-side task creation, completion, reopening, and deletion through that window.
- Added ServerUi-specific permission and ownership validation for every submitted action.

### Changed

- Centralized the existing server permission-node definitions so chat commands and ServerUi use the same nodes.

### Not included

- Remote Ember Tasks client synchronization, server task editing, custom server categories, and assignments are not included.

## 0.3.6 - Unreleased

### Changed

- Added direct task-completion checkboxes to personal and hosted-world task rows.
- Removed the redundant open-status text from task-row metadata.
- Displayed low, normal, and high priority text in green, yellow, and red respectively while retaining written priority labels.
- Removed the duplicate complete/reopen action from the selected-task detail panel.

## 0.3.5 - Unreleased

### Fixed

- Replaced the full-width task-section headers with separate tree controls so each compact `+` button receives its own click.

## 0.3.4 - Unreleased

### Changed

- Made the filter controls collapsible, closed by default, so task lists receive the window's primary vertical space.
- Made personal and hosted-world task sections independently collapsible with native Kiln disclosure arrows.
- Replaced prominent task-creation buttons with a compact `+` button in each section header.
- Removed task-count labels from section headers.

## 0.3.3 - Unreleased

### Changed

- Redesigned the client task window as a personal/world task overview with a selected-task detail panel.
- Added priority-dependent task-row accents while preserving text-based priority information.
- Moved task creation and editing into a separate client window.
- Added Escape-to-close behavior for the task overview and task editor windows.

### Not included

- The client window still shows only local tasks and locally hosted world tasks. Remote server tasks require the later synchronization protocol.

## 0.3.2 - Unreleased

### Changed

- Server chat commands now select tasks through case-insensitive title searches instead of exposing GUID task identifiers.
- Task listings show status, title, priority, and category without technical identifiers.
- Edit, category, and priority commands use ` | ` to separate a task-title search from the new value.

### Safety

- A title search changes a task only when it has exactly one match. Multiple matches return a short list and make no change.

### Not included

- Kiln's live completion API accepts one-word suggestions; full multi-word task-title completion therefore remains deferred until a suitable typed command grammar is designed.

## 0.3.1 - Unreleased

### Added

- The `/todo` server chat command for personal task listing, creation, editing, completion, reopening, deletion, built-in category changes, and priority changes.
- The `/todo shared` command group for the shared world collection.
- Kiln permission nodes for personal task access, shared task viewing, and shared task management.
- Automated command coverage that verifies personal task isolation and refusal of shared-task mutation by a non-administrator.

### Security

- Personal commands require an authenticated player and use only that command source's SteamID64 collection.
- Shared task viewing defaults to everyone; shared mutation defaults to server administrators through `ember-tasks.todo.shared.manage`.

### Not included

- Chat search and filters, custom category administration through chat, ServerUi windows, remote client synchronization, assignments, or permission-management UI.

## 0.3.0 - Unreleased

### Added

- A server-owned personal task storage foundation using Kiln `PlayerData`, isolated by verified SteamID64 and current world.
- A server-side personal task service that opens and mutates only the collection selected by its server identity.
- Explicit lifecycle ownership for personal server task collections after `WorldLoadedEvent` and before server shutdown.
- Automated coverage for Steam identity validation and PlayerData isolation between two server players.

### Changed

- The existing world task collection is now documented as the shared task collection for its hosted or dedicated world.

### Not included

- Chat commands, ServerUi windows, player-facing permissions, remote client synchronization, assignments, or legacy 0.3.0 data import.

## 0.2.3 - Unreleased

### Added

- Scope-owned custom task categories that can be created and renamed in the client window.
- Stable category identifiers, so renaming a custom category never changes existing task references.
- Custom category persistence in both private local storage and hosted-world storage.
- Automatic schema-one migration from the original numeric built-in category values to stable identifiers.
- Validation that prevents duplicate names, invalid stored categories, built-in category edits, and deletion while tasks still reference a custom category.
- Automated tests for migration, category persistence, rename stability, deletion protection, and failed category writes.

### Not included

- Remote-server categories, task assignment, ownership, permissions, synchronization, import, or export.

### Verified

- The project owner verified custom-category creation, assignment, renaming, deletion protection, persistence, and local/hosted-world separation in a real client.

## 0.2.2 - Unreleased

### Changed

- The hosted-world task selector is now shown only while a hosted world has safely loaded its task storage.
- Connected clients, dedicated-server sessions, and the main menu show only private local tasks instead of an unavailable world-task option.
- Leaving a hosted world silently returns the window to the local task collection.

### Deferred

- Custom categories, import and export, additional display preferences, and broader accessibility work require separate user-data and interaction designs.

## 0.2.1 - Unreleased

### Added

- A task-scope selector for the client window with private local tasks and hosted-world tasks.
- Host-world task storage through Kiln `WorldData`, activated only after `WorldLoadedEvent` confirms that the current world's data is ready.
- Server-tick ownership for world-task operations and immutable snapshots for the client UI.
- Safe fallback to local tasks when a hosted world stops or when world storage is unavailable.

### Not included

- World-task access for clients joined to another host or dedicated server.
- Network messages, server discovery, task synchronization, permissions, or any transfer of local task data.

## 0.2.0 - Unreleased

### Added

- A client-only local task window with the default `Alt+Q` key binding.
- Local task creation, editing, completion, reopening, deletion, search, category and priority filters, status filters, and sorting.
- English localized labels for the task window, task metadata, actions, filters, and errors.
- Client-main-thread task mutation and file persistence, while the render thread reads task snapshots only.
- Rollback to the last successfully persisted snapshot when a local write fails.

### Not included

- In-game client verification of the visible window and key binding.
- Server-owned tasks, world-task interaction through the UI, chat commands, permissions, networking, or synchronization.

## 0.1.3 - Unreleased

### Added

- Separate Kiln client and server configuration registrations.
- An independently configurable runtime-diagnostic switch for the client and server scopes.
- An English `locales/en.json` resource as the default locale and fallback basis for future translations.
- Kiln package configuration that ships locale resources without including source files or test output.
- Automated tests for client and server configuration defaults.

### Not included

- Configurable task behavior, user-interface preferences, server permissions, or synchronization policy.
- Additional translations or in-game verification of configuration-file editing and locale lookup.

## 0.1.2 - Unreleased

### Added

- Versioned schema-one task storage documents with validation during restore.
- Local JSON task storage with atomic replacement and one replaceable backup copy.
- Safe local recovery access that reads the backup without modifying current task data.
- Protection against malformed, duplicate, invalid, and unsupported-schema task documents.
- A storage coordinator that enables writes only after a safe load result.
- A Kiln `WorldData` storage adapter guarded by `kiln.saves` capability and readiness checks.
- Automated tests for task persistence, backup retention, malformed data, unsupported schemas, and overwrite protection.

### Not included

- A user interface, commands, or another entry point that creates or selects a task-storage scope.
- Personal server task ownership, permissions, player data, networking, synchronization, or automatic transfer of local tasks.
- In-game verification of world persistence.

## 0.1.1 - Unreleased

### Added

- In-memory task creation, editing, completion, reopening, and deletion.
- Search, filter, and sort queries for task collections.
- Task change events for creation, editing, completion, reopening, and deletion.
- Validation for task-operation inputs and monotonic modification timestamps.
- Automated tests for task operations, queries, transitions, and events.

### Changed

- GitHub Actions explicitly uses the trusted project NuGet configuration when restoring the test project.

### Not included

- Persistent storage, task scopes, ownership, permissions, networking, commands, or user interfaces.

## 0.1.0 - Unreleased

### Added

- Framework-independent task model with stable task identifiers.
- Validated task titles and optional descriptions.
- Initial task categories, priorities, and lifecycle statuses.
- UTC creation and modification timestamps for newly created task models.
- Automated unit tests for task model validation and metadata.

### Not included

- Task operations, persistence, task scopes, synchronization, commands, or user interfaces.

## 0.0.3 - Unreleased

### Added

- Initial separation between framework-independent runtime classification and Kiln-specific runtime detection.
- Initial architecture, configuration, and logging conventions.
- Kiln TestKit project generated from the official Kiln unit-test template.
- Automated load and runtime-diagnostic verification.
- MIT license metadata in the generated Kiln manifest.

### Changed

- GitHub Actions restores and runs the automated test project before publishing package artifacts.

## 0.0.2 - Unreleased

### Added

- Runtime diagnostics for client, dedicated-server, local-host, and remote-client contexts.
- Capability-aware logging for Kiln client and network services.
- Shutdown logging.

### Verified

- Runtime detection on a dedicated server, a remote client, and a local single-player host.
- Client-server mod handshake with matching Ember Tasks 0.0.2 packages.

## 0.0.1 - Unreleased

### Added

- Initial standalone development repository and rewrite branch.
- Minimal universal Kiln mod entry point.
- Startup logging.
- Build, packaging, editor, and continuous-integration configuration.
- Initial English project documentation and MIT license.
- Verified local Release build and Kiln package integrity.
- Verified mod loading on a dedicated server and in a local single-player world.

### Not included

- Task management functionality.
- Data storage or migration.
- Client-server networking.
- User interfaces or chat commands.
