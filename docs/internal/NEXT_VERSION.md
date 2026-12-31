# Next Version

Changes the owner has set aside for the next version. This is a short list; details belong in the linked documents.
Undecided ideas are in [FUTURE_IDEAS.md](FUTURE_IDEAS.md), and the order up to 1.0 is in [ROADMAP.md](../ROADMAP.md).

**Ask first:** An entry here is a reminder, not an approval. Before work on a new version starts, show the owner this list and
ask which entries to include. Implement only those that the owner confirms then.

**Pushing:** Since 2026-12-30, changes to this file alone may be committed and pushed to `main` without asking each time. This
does not cover code, other documents, or publishing.

After a release, remove what it contains; the [changelog](../../CHANGELOG.md) records it. Entries that were not chosen stay.

## Order

Agreed with the owner on 2026-12-30. These entries do not all belong in one version, and each version is still confirmed first.

0.9.0 (in test as 0.9.0-test.3) contains the finished HUD mouse and the small entries except undo. After that:

1. Scrolling the HUD together with showing the ingredients per recipe and as a list (decided on 2026-12-31), text entry with a
   controller, and undo.
2. Collection tasks with the item search, and noting the recipe of an ingredient. They need the text entry for controllers
   and fill the HUD further.
3. Last: taking on a shared task and short notices, after tests with at least two players. Can move up if someone can help.

## Set Aside

- [ ] **No background behind the eyes in F8** (2026-12-31, found while testing 0.9.0-test.3): pointing at the eye of the tasks
  or the recipes in the F8 window shows a background behind it. It must go; only the eye itself should react.
- [ ] **Collection tasks with progress** (2026-12-30), such as `Stone 349 / 500`. Draft for a first, small version; nothing is
  implemented or tried. [Earlier considerations](FUTURE_IDEAS.md#tracked-collection-objectives).
  - Looks like a normal task row with an item icon and a counter, in F8 and on the HUD, like an ingredient of a recipe.
  - Created with the existing `+`: a small item button beside the title opens a search and asks for the amount. Whoever
    ignores it creates a plain task as before.
  - The search offers only items that someone in the world has already found (decided by the owner on 2026-12-30).
  - Counts like recipes: the bag, and the chests of the base if that is switched on. Personal tasks only at first.
  - Turns green when the amount is reached; the player ticks it off.
  - The number shows the current stock, so it goes down again when items are used up (decided by the owner on 2026-12-30).
  - **Kiln, from the documentation:** `UiItemPicker` is a ready item search with a `Filter` (experimental, `KILNX033`). The
    game records found items as knowledge under the item's id, and `LocalJournal` (since 0.2.0-dev.33.17) reads the client's
    copy, also on a joined server, for the player or the world. Which value means "found" must be checked in a prototype.
- [ ] **Text entry with a controller** (2026-12-30): create and rename tasks without a keyboard. Nothing is implemented or tried.
  - **Kiln, from its source:** `UiLetterBoard` (experimental, `KILNX033`) is a ready board of letters that is drawn into a
    window, with X to delete, Y for a space, LT for capitals, Start to finish, and B to cancel. A keyboard can type into it too.
  - It would open instead of `DrawInlineTaskTitleField` when the title is entered with a controller. Mouse and keyboard stay as
    they are.
  - **Limit:** the board has only A to Z, 0 to 9, and `. , ! ?`, so no umlauts or accents.
    Its `Text` can be set from outside, so a row of our own buttons could add the special letters of the player's language.
    Whether a controller reaches that row well must be tried.
  - Also needed for the item search of the collection tasks.
- [ ] **Remove everything completed** (2026-12-31, missed again by the owner while testing 0.9.0-test.3): `Remove completed`, planned for 0.9.0 for personal tasks only, should cover
  everything, so ticked-off recipes too. Only recipes the player ticked off by hand count, not those that are merely ready
  (green). Open: one control for all or one for each section, and what happens to entries that others share.
- [ ] **Name of a recipe from another mod in the notice** (2026-12-31, found while testing 0.9.0-test.3): when such a recipe is
  noted in the crafting menu, the notice calls it unknown, while F8 and the HUD show the right name. Likely cause, not yet
  confirmed: the name is read in the background (`GetOutput` in `Kiln/Crafting/RecipeReader.cs`) and is not there yet when the
  notice appears. The owner decided that this can wait until after 0.9.0, like the eyes above.
- [ ] **Rename a task with the keyboard** (2026-12-31, found while testing 0.9.0-test.3): after moving to a title with Tab or the
  arrow keys, Enter should open it for renaming. Today that needs a double click with the mouse.
- [ ] **Undo deleting** (2026-12-30): `x` deletes at once. For a few seconds, a line at the bottom of F8 offers to undo it.
  Own tasks first; a task on a server or a shared one must be restored by the server.
  It should cover `Remove completed` of 0.9.0 too. Not chosen for 0.9.0 on 2026-12-31.
- [ ] **Scroll the HUD without the mouse pointer** (2026-12-30): the HUD shows at most five tasks and as many recipes as fit;
  the rest is only counted (`+3 more`). Proposal, nothing is implemented or tried:
  - Owner's idea of 2026-12-31: `Shift` + mouse wheel "or something like that" instead of the `Ctrl` below.
  - `Ctrl` + mouse wheel moves through tasks and recipes as one list; the size of the HUD stays the same. Both directions are
    key bindings, so players can change them.
  - The count of hidden entries stands above or below, and the HUD returns to the top after about ten seconds.
  - **Kiln, from the documentation:** key bindings accept `Ctrl+WheelUp` and `Ctrl+WheelDown` and keep a taken press from the
    game. When everything fits, the press should be left to the game.
  - **Check:** whether the game or other mods use this combination, and players who crouch with `Ctrl`.
- [ ] **Take on a shared task** (2026-12-30, "I'll do it"): a player takes on a shared task, and everyone sees the name. It is
  planned for 0.9 in the [roadmap](../ROADMAP.md), after tests with at least two players. The server must store and check who
  took a task on. Open: whether several players may take on the same task, and what happens when someone leaves for good.
- [ ] **Short notices** (2026-12-30): a message such as `Anna completed "Gather wood"` appears briefly when someone else
  completes, shares, or takes on a shared task. Can be turned off. Several changes at once must not flood the screen.
- [ ] **Note the recipe of an ingredient** (2026-12-30): a click on a missing ingredient that can be crafted, such as nails,
  notes its recipe in the amount that is missing.
  - Owner's idea: connect it with the item search of the collection tasks. After an item is chosen there, F8 could offer
    `Collect` or, if it can be crafted, `Note recipe`. Both ways need the same step: finding the recipes that make an item.
  - Open: several recipes for one item, recipes the player has not unlocked, and whether Kiln offers what is needed.

## Player Feedback to Decide

From a comment by LynxKlaw on Nexus Mods (2026-12-30), who likes the folded recipes, the colours, and the ingredient list.
Nothing here is decided. If one is implemented, credit the player in the changelogs.

- [ ] **Fade the parchment again:** the player used it at 50 percent and misses the setting. Wish: one opacity for both
  backgrounds, or one for each. This conflicts with the [decision of 2026-12-30](DECISIONS.md) to keep the parchment solid,
  because its dark ink was hard to read in front of the world.
- [ ] **Ingredients per recipe and the combined list together:** the player confirmed on 2026-12-30 what was meant by subtotals
  and a grand total: a detailed view with the ingredients below each recipe, and the total of all recipes below them, "just as a
  way to see what's going toward what and their grand totals". Shortened example from the player:

  ```text
  5x Flame Altar
    15/25 Stone
  1x Axe
    4/4 Twigs
    15/1 Stone
    0/1 String

  Ingredients
    15/26 Stone
    4/4 Twigs
    0/1 String
  ```

  - Proposal: a third choice, such as `Both`, for the setting `Ingredients on the HUD`, which offers only one or the other today.
    The default stays.
  - **Decided on 2026-12-31:** fine as an option, but only together with scrolling the HUD.
  - Open: whether the total in brackets at each recipe is left out in this view, because the list below already shows it.
