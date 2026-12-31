# Roadmap Overview

This file is the compact planning entry point available in the repository. Historical progress and earlier versions: [ROADMAP.md](../ROADMAP.md). Detailed evidence: [TESTING.md](internal/TESTING.md). An older local master roadmap outside the repository is not part of a fresh clone.

## Implemented, but not conclusively tested everywhere

The task model, local and world-/player-bound persistence, `/todo`, a UI with inline creation and editing, priorities and checkboxes, separate server permissions, and optional network synchronization are implemented. Local use, server loading, and individual admin/non-admin actions were tested in practice earlier; see the test log for the exact version and scope. 0.5.0 adds only an API handshake; 0.6.0 to 0.7.4 add the parchment window, the HUD for pinned tasks, filters, and first controller support; see the [handover](internal/HANDOVER.md).

## Priorities and open decisions

The owner approved this order on 2026-12-26 and the steps from 0.8.10 on 2026-12-28. Ember Tasks stays a fast and simple task list.

| Version | Content |
| --- | --- |
| 0.9.0, in test as 0.9.0-test.6 | HUD mouse of Kiln 1.0, a package for each Kiln version, faster recipe amounts, Enter for a new task, removing completed tasks, pinning new tasks, names of recipes from other mods, and choosing and ticking off on the HUD without a pointer (confirmed in the game); scrolling the HUD with the wheel, settings for the new functions, and ingredients per recipe with their total (implemented, not yet seen in the game) |
| 0.8.23, published on 2026-12-29 (includes 0.8.20 to 0.8.22) | Black or white HUD background, opacity down to 0, and an adjustable HUD text size (player requests, implemented and confirmed in the game) |
| 0.8.19, published on 2026-12-29 | A shared recipe is mirrored in the player's own list (implemented); finish confirming it in the game |
| 0.8.18, published on 2026-12-29 | Share symbol in the recipe row, settings in categories, switches for whole parts of the mod, and the need of all noted recipes with one ingredient list as a second view of the HUD (all implemented) |
| 0.8.17 (published) | Ready recipes stay on the HUD (player request); confirmed in the game |
| 0.8.16 (published) | Corrections from the owner's tests and the remaining design points of the F8 window; confirm the shared recipes, the counted bases, and the tidier window in the game, then publish after the owner's approval |
| 0.8, next | Count only certain places, such as the harvest chests: an administrator stands there and sets a name and a radius; first for the owner's server |
| 0.8, last | Collection tasks with automatic progress in the window and on the HUD, independent of a recipe ([concept](internal/FUTURE_IDEAS.md)). Counting the bag and chests exists since 0.8.7 |
| Before 0.9 | Tests with at least two players, covering privacy, permissions, and reconnecting, because taking on tasks builds on them; text entry with a controller |
| After 0.9.0 | One level of subtasks, recurring tasks, taking on a shared task |
| 0.10 | Map markers for tasks, boss and crafting objectives |
| 1.0 | Tested, stable, with an installation guide |

Open decision: how several players contribute to a shared collection task. Progress may decrease when items are used up ([draft](internal/NEXT_VERSION.md)). Free text is never interpreted as an objective.

Requests from players, with their names for the credits, are collected in [FEATURE_REQUESTS.md](FEATURE_REQUESTS.md).

Parked until players or mod authors ask for them: projects and Kanban views, custom fields, logistics, contracts with rewards, guilds and community features, web access, Discord commands, import and export, and an interface that lets other mods change tasks. The first extension of the interface would be reading shared tasks, after a privacy and permission design.
