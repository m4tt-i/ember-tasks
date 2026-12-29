# Feature Requests and Player Feedback

This file collects requests and feedback from players, with the name of whoever suggested them. An entry is not a promise:
what is planned, and in which order, is decided in the [roadmap](ROADMAP.md). The owner's own ideas are in
[FUTURE_IDEAS.md](FUTURE_IDEAS.md).

When a request is implemented, set its status to the version and credit the player in the changelogs, for example
`Suggested by <name> on Nexus Mods`.

| Request | Suggested by | Source | Received | Status |
| --- | --- | --- | --- | --- |
| [Keep ready recipes on the HUD](#keep-ready-recipes-on-the-hud) | LynxKlaw | Nexus Mods comment | 2026-12-29 | Published in 0.8.17 |
| [Total of all noted recipes](#total-of-all-noted-recipes) | LynxKlaw | Nexus Mods comment | 2026-12-29 | Implemented for 0.8.18 and confirmed in the game; not yet published |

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

**Solution, approved by the owner on 2026-12-29 for 0.8.18:** No list of its own; the need of all open recipes of the player,
pinned or not, becomes part of the existing ingredient lists.

- An ingredient that several recipes need shows the need of all of them in brackets, such as `2 / 1 (3)`, in F8 and on the HUD.
- Three colours in F8 and on the HUD, explained by tooltips in F8: dark while it is not enough for the recipe, ochre when it
  is enough for the recipe but not for all, green when it is enough for all.
- A recipe that is ready by itself still folds up on the HUD. While it is not enough for all, its line is ochre and shows the
  icon of the ingredient and how many are missing, so that the HUD stays small.
- A setting switches the HUD to one combined ingredient list below the names of the pinned recipes. With all pins removed,
  only the list remains. The default stays one list per recipe.

Shared recipes stay as they are, because other chests can count for them. Ingredients that accept several items, such as "any
wood", are added up apart from specific items, so their stock can overlap.
