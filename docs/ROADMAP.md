# Roadmap Overview

This file is the compact planning entry point available in the repository. Historical progress and earlier versions: [ROADMAP.md](../ROADMAP.md). Detailed evidence: [TESTING.md](TESTING.md). An older local master roadmap outside the repository is not part of a fresh clone.

## Implemented, but not conclusively tested everywhere

The task model, local and world-/player-bound persistence, `/todo`, a UI with inline creation and editing, priorities and checkboxes, separate server permissions, and optional network synchronization are implemented. Local use, server loading, and individual admin/non-admin actions were tested in practice earlier; see the test log for the exact version and scope. 0.5.0 adds only an API handshake; 0.6.0 to 0.7.4 add the parchment window, the HUD for pinned tasks, filters, and first controller support; see the [handover](HANDOVER.md).

## Priorities and open decisions

The owner approved this order on 2026-12-26 and the steps from 0.8.10 on 2026-12-28. Ember Tasks stays a fast and simple task list.

| Version | Content |
| --- | --- |
| 0.8.18, in development | Share symbol in the recipe row (implemented, to be confirmed in the game). Planned next: first tidier settings and switches for whole parts of the mod ([concept](FUTURE_IDEAS.md#tidier-settings-and-switches-for-whole-parts)), then the need of all noted recipes within the ingredient lists, and a combined list as a second view of the HUD ([request](FEATURE_REQUESTS.md#total-of-all-noted-recipes)). Either may move to a later version |
| 0.8.17 (published) | Ready recipes stay on the HUD (player request); confirmed in the game |
| 0.8.16 (published) | Corrections from the owner's tests and the remaining design points of the F8 window; confirm the shared recipes, the counted bases, and the tidier window in the game, then publish after the owner's approval |
| 0.8, next | Count only certain places, such as the harvest chests: an administrator stands there and sets a name and a radius; first for the owner's server |
| 0.8, last | Collection tasks with automatic progress in the window and on the HUD, independent of a recipe ([concept](FUTURE_IDEAS.md)). Counting the bag and chests exists since 0.8.7 |
| Before 0.9 | Tests with at least two players, covering privacy, permissions, and reconnecting, because taking on tasks builds on them; text entry with a controller |
| 0.9 | One level of subtasks, recurring tasks, taking on a shared task |
| 0.10 | Map markers for tasks, boss and crafting objectives |
| 1.0 | Tested, stable, with an installation guide |

Open decisions: whether progress may decrease when items are used up, and how several players contribute to a shared collection task. Free text is never interpreted as an objective.

Requests from players, with their names for the credits, are collected in [FEATURE_REQUESTS.md](FEATURE_REQUESTS.md).

Parked until players or mod authors ask for them: projects and Kanban views, custom fields, logistics, contracts with rewards, guilds and community features, web access, Discord commands, import and export, and an interface that lets other mods change tasks. The first extension of the interface would be reading shared tasks, after a privacy and permission design.
