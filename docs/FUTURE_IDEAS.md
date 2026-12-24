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
