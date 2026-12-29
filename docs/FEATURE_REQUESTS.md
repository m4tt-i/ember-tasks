# Feature Requests and Player Feedback

This file collects requests and feedback from players, with the name of whoever suggested them. An entry is not a promise:
what is planned, and in which order, is decided in the [roadmap](ROADMAP.md). The owner's own ideas are in
[FUTURE_IDEAS.md](FUTURE_IDEAS.md).

When a request is implemented, set its status to the version and credit the player in the changelogs, for example
`Suggested by <name> on Nexus Mods`.

| Request | Suggested by | Source | Received | Status |
| --- | --- | --- | --- | --- |
| [Keep ready recipes on the HUD](#keep-ready-recipes-on-the-hud) | LynxKlaw | Nexus Mods comment | 2026-12-29 | Implemented for 0.8.17 and confirmed in the game; not yet published |
| [Total of all noted recipes](#total-of-all-noted-recipes) | LynxKlaw | Nexus Mods comment | 2026-12-29 | Open |

## Keep Ready Recipes on the HUD

**Request:** A pinned recipe should stay on the HUD when all its ingredients are there. Its green colour is enough of a sign.
In 0.8.16 it disappears, so the player has to open F8 to see what the ingredients were gathered for. With `countBaseChests` on,
a recipe can disappear right after it was noted, which looked like a bug.

**Behaviour in 0.8.16:** Intended. A ready recipe flashes, leaves the HUD, and returns when something is missing.

**Solution, approved by the owner on 2026-12-29:** After the flash, a ready recipe folds up to one green line with its name.
It leaves the HUD only when it is ticked off, unpinned, or removed.

## Total of All Noted Recipes

**Request:** A `Total` below the recipes that can be switched on and off and adds up the ingredients of all recipes that are
not ticked off. It should turn green when everything is there but stay on the HUD, and remain useful when the single recipes
are unpinned.

**Reason:** Every recipe is compared with the full stock. If one recipe needs one resin and another needs two, both look
ready with two resin, although three are needed. See also `Recipe Priorities and Reserved Ingredients` in
[FUTURE_IDEAS.md](FUTURE_IDEAS.md).

**Proposal, not yet approved by the owner:** A HUD section with its own eye, off by default, that counts all open recipes of
the player, pinned or not. Shared recipes are left out at first, because other chests can count for them. Ingredients that
accept several items, such as "any wood", get a line of their own, so their stock can overlap with that of a specific item.
