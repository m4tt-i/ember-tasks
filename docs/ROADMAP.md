# Roadmap Overview

This file is the compact planning entry point available in the repository. Historical progress and earlier versions: [ROADMAP.md](../ROADMAP.md). Detailed evidence: [TESTING.md](TESTING.md). An older local master roadmap outside the repository is not part of a fresh clone.

## Implemented, but not conclusively tested everywhere

The task model, local and world-/player-bound persistence, `/todo`, a UI with inline creation and editing, priorities and checkboxes, separate server permissions, and optional network synchronization are implemented. Local use, server loading, and individual admin/non-admin actions were tested in practice earlier; see the test log for the exact version and scope. 0.5.0 adds only an API handshake; see the [handover](HANDOVER.md).

## Priorities and open decisions

1. Test 0.5.0 in the real game and catch up on multiplayer tests with at least two clients, covering privacy, permissions, reconnecting, and a server restart. Testing may be organized in parallel with low-risk development.
2. Develop the Community Library step by step. A read-only shared-task API and a test consumer are proposals, not agreed or implemented features. First define scope, authorization, versioning, lifetime, and error behavior; review write access separately.
3. Plan an optional HUD for pinned tasks; its exact interaction and timing are open. Multiple languages following the game language are desired; check Kiln support first.
4. Explore advanced tasks and structured progress objectives; do not automatically interpret free text as an inventory objective. Proposals and open semantics: [FUTURE_IDEAS.md](FUTURE_IDEAS.md).

Long-term vision, without a promise of implementation: optional extensions and Community Libraries, projects, gameplay and world integration, inventory/base logistics, and player contracts. Import/export, accessibility, design, and display options need separate prioritization. The earlier master plan assigned an extension system to 0.5.1; whether a read API should come first is undecided.
