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
  Today every recipe counts the full stock, so two recipes can both look ready although it is enough for only one.
- A warning before reserved items are used for something else would intervene in the game's crafting. That goes beyond a
  task list and would rather be a mod of its own. Whether Kiln offers a suitable event has not been examined in depth.

## A HUD That Appears When It Is Needed

Owner's idea of 2026-12-28, nothing implemented. The HUD can disturb when it grows large. A key that shows and hides it
exists already (`ember-tasks.toggle-hud`), but has no key by default. Proposal for a setting with two modes:

- `Always`, as today.
- `Automatic`: the HUD stays hidden and fades in for some seconds when it has something to say: an item of a noted recipe
  was picked up, a recipe became ready, a task changed, or a chest or crafting menu was closed. The pointer key would show
  it as long as it is held.

## Tidier Settings and Switches for Whole Parts

Owner's wish of 2026-12-29 for 0.8.18 or later, nothing implemented.

**Wishes**

- Group the settings into categories, in the game and in the launcher.
- Remove settings for things that can be done in the F8 window or on the HUD itself.
- Remove the three priority settings. Instead, one switch turns priorities off altogether: the marks in F8 and on the HUD,
  and the filters in F8.
- Switch off all tasks, or only personal or only shared ones, for players who need only the recipes. The same for recipes.

**Proposed client settings**

| Category | Settings |
| --- | --- |
| Tasks | All tasks, personal tasks, world and shared tasks, priorities |
| Recipes | All recipes (exists as `showRecipes`), personal recipes, shared recipes, count base chests (exists) |
| HUD | Effects, parchment opacity (both exist) |
| Troubleshooting | Extra log lines (exists) |

Nine settings would go, because F8 already has a control for them or a pin per task is enough: `showPinnedTasksHud`,
`showOpenTasksOnly`, the four `show...OnHud` settings of the sections, and the three priority settings.

**What Kiln offers** (documentation of 0.2.0-dev.33.42, checked on 2026-12-29, not tried out)

- A nested class in the configuration is a section with a caption in the settings form. Captions can be translated with
  `config.<section>.name`.
- `[ShowWhen]` could hide the single switches while all tasks are off, and `[Collapsed]` closes a section at first. Both need
  0.2.0-dev.33.42, but the mod requires only 0.2.0-dev.33.27. The categories do not need them.

**To take care of**

- F8 saves its own switches and eyes through these settings today. They need another file on the player's computer first, or
  they would be forgotten after every start.
- A setting that moves into a section gets a new path. Kiln keeps the old entry as an unknown key but does not carry its
  value over, so the mod must do that once.
- A part that is switched off is only hidden. Its tasks, recipes, and pins are kept.
- Priorities that are switched off stay stored with the tasks. A priority filter that is still active must not hide tasks.
- With personal recipes off, `F` belongs to the game again. Shared ones can still be seen and ticked off, but not shared,
  because sharing starts from a noted recipe.
- With everything off, F8 needs a short note that says where the parts can be switched on.
- These switches count only for the player. Whether a server may switch parts off for everyone is open.
