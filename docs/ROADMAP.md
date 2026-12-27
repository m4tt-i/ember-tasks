# Roadmap Overview

This file is the compact planning entry point available in the repository. Historical progress and earlier versions: [ROADMAP.md](../ROADMAP.md). Detailed evidence: [TESTING.md](TESTING.md). An older local master roadmap outside the repository is not part of a fresh clone.

## Implemented, but not conclusively tested everywhere

The task model, local and world-/player-bound persistence, `/todo`, a UI with inline creation and editing, priorities and checkboxes, separate server permissions, and optional network synchronization are implemented. Local use, server loading, and individual admin/non-admin actions were tested in practice earlier; see the test log for the exact version and scope. 0.5.0 adds only an API handshake; 0.6.0 to 0.7.4 add the parchment window, the HUD for pinned tasks, filters, and first controller support; see the [handover](HANDOVER.md).

## Priorities and open decisions

The owner approved this order on 2026-12-26. Ember Tasks stays a fast and simple task list.

| Version | Content |
| --- | --- |
| 0.7.x | Confirm 0.7.5 and the German translation (0.7.6) in the game; text entry with a controller; tests with at least two players, covering privacy, permissions, and reconnecting |
| 0.8 | Collection tasks with automatic progress in the window and on the HUD, starting with the player's own inventory ([concept](FUTURE_IDEAS.md)) |
| 0.9 | One level of subtasks, recurring tasks, taking on a shared task |
| 0.10 | Map markers for tasks, boss and crafting objectives |
| 1.0 | Tested, stable, with an installation guide |

Open decisions: whether progress may decrease when items are used up, and how several players contribute to a shared collection task. Free text is never interpreted as an objective.

Parked until players or mod authors ask for them: projects and Kanban views, custom fields, logistics, contracts with rewards, guilds and community features, web access, Discord commands, import and export, and an interface that lets other mods change tasks. The first extension of the interface would be reading shared tasks, after a privacy and permission design.
