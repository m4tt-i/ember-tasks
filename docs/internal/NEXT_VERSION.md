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

0.9.0 (published on 2027-01-01) contains the small entries except undo, and, moved forward by the owner
on 2026-12-31, scrolling the HUD and the ingredients per recipe together with their total. After that:

1. Text entry with a controller, and undo.
2. Collection tasks with the item search, and noting the recipe of an ingredient. They need the text entry for controllers
   and fill the HUD further.
3. Last: taking on a shared task and short notices, after tests with at least two players. Can move up if someone can help.

## Set Aside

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
- [ ] **Rename a task with the keyboard** (2026-12-31, found while testing 0.9.0-test.3): after moving to a title with Tab or the
  arrow keys, Enter should open it for renaming. Today that needs a double click with the mouse.
- [ ] **Own settings page in the Kiln menu** (2027-01-01): a page in the look of Ember Tasks, for after 0.9.0. A gear in the F8
  window could open it with a click. Nothing is implemented or tried.
  - **Kiln, from the documentation:** `Ui.AddMenuSection` adds up to two pages of a mod to the left side of the Kiln menu, and
    `Ui.OpenMenuSection` opens one (experimental, `KILNX033`). The mod draws the content itself; the frame stays Kiln's.
  - Switches, sliders, and the use with a controller would be our own work. The automatic page stays beside it, and Kiln advises
    against replacing it, so the own page needs a clear benefit, such as a preview of the HUD.
  - The automatic page already hides settings without an effect; the own one can use `ConfigFile.IsUsed` for the same.
- [ ] **Undo deleting** (2026-12-30): `x` deletes at once. For a few seconds, a line at the bottom of F8 offers to undo it.
  Own tasks first; a task on a server or a shared one must be restored by the server.
  It should cover `Remove completed` of 0.9.0 too. Not chosen for 0.9.0 on 2026-12-31.
- [ ] **Take on a shared task** (2026-12-30, "I'll do it"): a player takes on a shared task, and everyone sees the name. It is
  planned for 0.9 in the [roadmap](../ROADMAP.md), after tests with at least two players. The server must store and check who
  took a task on. Open: whether several players may take on the same task, and what happens when someone leaves for good.
- [ ] **Short notices** (2026-12-30): a message such as `Anna completed "Gather wood"` appears briefly when someone else
  completes, shares, or takes on a shared task. Can be turned off. Several changes at once must not flood the screen.
- [ ] **Sound and notice for entries that are not pinned** (2027-01-01): the sound for a completed task or recipe should also play
  when the entry is not pinned, together with a notification on the screen. Nothing is implemented or tried.
  - Today the HUD plays the sound, so only entries shown there are heard.
  - The notification appears either only for entries that are not pinned, or always. This could be a setting, with an off choice.
  - Open: where the notification appears, which Kiln service fits, and whether a recipe that is merely ready (green) counts too.
  - Belongs together with the short notices above: one kind of notification for both, and the same limit against flooding.
- [ ] **Tick off server tasks at once** (2027-01-01, noticed by the owner with 0.9.0-test.14): on a server, the check mark, light,
  and sound of a task come slightly later than those of an own recipe. They should come with the click, in F8 and on the HUD.
  - Cause, from the code: the change goes to the server, its notice comes back, and only then is the list requested. These are
    two round trips; a shared recipe needs one, and an own recipe none. The delay was not measured.
  - The client would show the new state at once and take it back, with the reason, if the server refuses or does not answer.
  - Fits together with the sound for entries that are not pinned.
- [ ] **Store noted recipes on the server** (2027-01-01, owner's question): like the personal tasks, so that the list is the same on
  another computer and is part of the server's backup. Nothing is decided.
  - There is no technical obstacle. Recipes were planned per computer on 2026-12-27; no reason is recorded. Lists are already
    separate for each server.
  - Keep the copy on the computer: it reacts at once, and it is needed on servers without the mod or with an older version.
  - Open: which side wins after changes on two computers, moving existing lists without losing any, a limit for each player, and
    that the server's owner could then read the lists.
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
