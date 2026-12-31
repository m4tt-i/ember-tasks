# Future Ideas

This document records product ideas that may be explored later. It is not a release plan, does not promise implementation,
and does not replace the versioned roadmap.

## Tracked Collection Objectives

Ember Tasks could eventually support tasks whose progress is derived from an explicit game-state source rather than
manually checked by the player. A first example is a collection objective:

```text
Gather Stone: 349 / 500
```

The task must not infer this meaning from a free-form title such as `Gather 500 stones`. Free-form titles remain manual
tasks because language, spelling, translations, and item ambiguity make automatic interpretation unreliable.

Instead, tracked objectives would use explicit structured data:

```text
Task kind: CollectItems
Item: Stone
Target amount: 500
Progress source: PlayerInventory
```

The visible title can remain player-friendly and localized while the tracked item uses a stable game identifier internally.

## Proposed Creation Flow

The existing `+` control should continue to create a fast, simple manual task through an inline title field.

A separate secondary action could later offer a guided tracked-task flow without requiring users to learn a command
syntax. The initial flow could ask for:

1. Task kind, for example `Collect items`.
2. An item selected from a searchable game-item picker.
3. A target quantity.
4. A progress source.

The first supported progress source should be the player's own inventory. Later choices may include an explicitly chosen
base storage, shared player contributions, or other gameplay sources when their authorization and performance rules are
clear.

Natural-language recognition may later suggest a tracked objective after a player types a title, but it must always ask
for confirmation and must never silently convert a manual task.

## Scope and Authority

Progress calculations must follow the task's storage scope:

- A local personal task may read only the local player's inventory.
- A personal server task must be calculated authoritatively by the server for its authenticated owner.
- A shared server task requires an explicit server-defined rule for which players or storage sources contribute.
- Local data must never be transmitted to create or advance a server task without explicit user intent.

Other mods must not gain the ability to inspect private inventories or modify progress merely by being installed. Any future
public integration API must keep the same scope, ownership, permission, and server-authority rules.

## Base Storage Progress

Base storage is a later and more complex source. The initial interpretation should be limited to the game's official base
crafting storage. Counting every physical container inside a base should remain optional because it needs clear rules for
which containers count and must use cached or periodic reads rather than continuous scans.

Open product decisions include:

- Whether removing resources decreases progress or only collected resources count.
- How a shared objective combines contributions from multiple players.
- How a player or server administrator selects the relevant base.
- Whether storage from linked bases, production stations, or non-chest containers contributes.

## Presentation

Tracked tasks should show progress in the task list and retain the normal priority and completion presentation. A later,
optional HUD widget could show a small number of pinned tracked tasks while playing. The full task-management workflow
should remain in the F8 window.

## Preconditions for Exploration

Before implementation, verify the current Kiln inventory, base-storage, item-display-name, and client/server capability
APIs against the target Kiln runtime. Begin with a small player-inventory prototype, measure its cost in a real game, and
add dedicated-server and multiplayer tests before supporting shared or base-wide progress.

## Recognising Farm Work

Owner's idea of 2026-12-28 for the recurring tasks of 0.9: a task such as `Water the fields` ticks itself off once it is
done. A first look at the Kiln documentation (mod API 0.2.81), nothing tried:

- No API was found that says whether a crop or its soil is watered, or that reports watering.
- `Items.Fuel.Read` gives the water in a watering can. A falling level near planted crops could be a hint, but it does not
  tell what the water hit, so it must not tick off a task on its own.
- `Crops.All` and `CropStageEvent` (mod API 0.2.50, server or hosted world only) list planted crops and report each new
  growth stage, including the last, usually ripe one. A task `Harvest the fields` could therefore reappear when crops of an
  area are ripe. Named areas, the next step of 0.8, would say which field is meant.
- Recognising watering itself needs a feature request to the Kiln team.

## Recipe Priorities and Reserved Ingredients

Owner's idea of 2026-12-28, nothing implemented:

- Priorities for noted recipes, as for tasks. The more important recipe would stand higher on the HUD and show more of its
  ingredients.
- Reserving by calculation: when several recipes need the same item, the stock would count for the more important one first.
  Since 0.8.18 the need of all recipes is shown in brackets and by colour, but the stock is not divided among them.
- A warning before reserved items are used for something else would intervene in the game's crafting. That goes beyond a
  task list and would rather be a mod of its own. Whether Kiln offers a suitable event has not been examined in depth.

## A HUD That Appears When It Is Needed

Owner's idea of 2026-12-28, nothing implemented. The HUD can disturb when it grows large. A key that shows and hides it
exists already (`ember-tasks.toggle-hud`), but has no key by default. Proposal for a setting with two modes:

- `Always`, as today.
- `Automatic`: the HUD stays hidden and fades in for some seconds when it has something to say: an item of a noted recipe
  was picked up, a recipe became ready, a task changed, or a chest or crafting menu was closed. The pointer key would show
  it as long as it is held.

## A HUD With Depth

**Idea of the owner on 2026-12-31, undecided:** While `^` is held, the camera turns with the mouse. This reminded the owner of
Borderlands, whose menus seem to stand in the room. A HUD with a 3D effect would give the moving camera a purpose.

- **Simple version:** The HUD shifts a little against the movement of the camera and glides back. Ember Tasks places all parts
  itself, so this needs no new function of Kiln.
- **Full version:** The sheet is tilted in perspective.
- **Several panels around the player** (owner, 2026-12-31): While the key is held, panels stand side by side, for example tasks,
  recipes, and shared entries. Turning left or right brings the next one into view, and up and down chooses an entry as today.
  Kiln reports the compass heading of the camera, so flat panels could slide past like this. Not tried. It would need the
  normal camera speed to the sides, and a way to see which panels exist beside the visible one.
- **From Kiln's documentation (not tried):** Pictures can be drawn tilted (`RenderDraw.ImageQuad`); nothing similar was found
  for text. Mods can read and hide the parts of the game's own HUD, but no way was found to move them, so an effect for the
  whole HUD would need a new function of Kiln, and would belong in a mod of its own.
- **Open:** Only while the key is held or always, a switch to turn it off (moving displays make some players feel sick), and
  whether the idea still fits if Kiln can hold the camera still one day.

## Recipes as a Mod of Their Own

**Not pursued:** On 2026-12-30, the owner decided to keep the recipes here and to rename the mod to Ember Tasks & Recipes
([decision](DECISIONS.md)). The considerations below are kept in case the question comes up again.

- **For it:** The recipes are about 3,900 of 13,200 lines and keep growing. Players who look for a crafting helper do not
  expect one in a task mod. Each mod could be released without the other.
- **Against it:** The window, the HUD sheet, the parchment style, the fonts, the settings, and the translations are shared.
  They would have to be copied and maintained twice, and two HUD panels would have to avoid each other. The chest counting and
  sharing need the mod on the server too, so server owners would install two mods. Two pages also need two sets of texts.
- **Open:** Noted recipes, shared recipes in `WorldData`, settings, and key bindings would have to move to the new mod without
  loss. Whether one mod may read another's data in Kiln is not checked.
- **Preparation without a decision:** Keep the calculation and storage in `Core/Crafting` and the game access in
  `Kiln/Crafting` free of task logic. Recipes only is already possible with the setting that turns tasks off.
- **Signs that it is time:** Players ask for the recipes alone, or features for recipes no longer fit into the F8 window.
