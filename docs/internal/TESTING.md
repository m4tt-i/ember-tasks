# Testing

## Open in-game tests

**This is the only current list of what still has to be confirmed in the game**, as of 2027-01-01 (0.9.0). The version sections below are records: a "Check that" there is open only if it is repeated here. When the owner reports a result, tick the item with date and version, record problems in the version section, and add new points here. Numbers stay the same, so they can be named in a chat; do not reuse them.

Use the packages named in section Q; they include everything from 0.8.26. Sharing tasks as a player who is not an admin (C15, C16) needs 0.8.25 on the server. Everything else works with 0.8.8 or later there.

### Q. 0.9.0, final build

Packages in `bin/Release/`: `ember-tasks-0.9.0.zip` and `ember-tasks-0.9.0-for-kiln-1.0.zip`. The code is that of test.14; the one for Kiln 1.0 is now built with SDK 1.0.5-beta.1. **Automated on 2027-01-01:** 284 passed (Kiln 0.2) and 285 passed (Kiln 1.0), 0 failed, 1 skipped each. **In the game on 2027-01-01:** the owner confirmed Q1. The final package for Kiln 0.2 was not tried itself; its code is that of test.14, which was.

- [x] **Q1** (2027-01-01, 0.9.0) (Kiln 1.0.5-beta.1) The package loads, and tasks, recipes, F8, and the HUD with the key left of `1` work as before.

### P. 0.9.0-test.14, test build

Packages in `bin/Release/`: `ember-tasks-0.9.0-test.14.zip` and `ember-tasks-0.9.0-test.14-for-kiln-1.0.zip`. The one for Kiln 0.2 needs Kiln 0.2.0-dev.33.42 or later on the client and the server. **Automated on 2027-01-01:** 284 passed (Kiln 0.2) and 285 passed (Kiln 1.0), 0 failed, 1 skipped each. **In the game on 2027-01-01:** the owner confirmed P1 to P5. On a server, the sound of a task comes slightly later than that of an own recipe; this is set aside in [NEXT_VERSION.md](NEXT_VERSION.md).

- [x] **P1** (2027-01-01, 0.9.0-test.14) (Kiln 1.0) The setting for Kiln's HUD key is gone, and F2 does nothing on the HUD. The key left of `1` still works with the pointer and with mouse movement.
- [x] **P2** (2027-01-01, 0.9.0-test.14) (Kiln 0.2 and 1.0) On Kiln's settings page, the opacity is there only with the black background, and the sound only while the effects are on.
- [x] **P3** (2027-01-01, 0.9.0-test.14) (Kiln 0.2 and 1.0) With `Show tasks` or `Show recipes` off, the other settings of that group disappear. Turned on again, they return with their earlier values.
- [x] **P4** (2027-01-01, 0.9.0-test.14) (Kiln 1.0) With `Mouse movement (experimental)`, the setting for the wheel disappears.
- [x] **P5** (2027-01-01, 0.9.0-test.14) (Kiln 0.2) The package loads on the client and the server, and tasks, recipes, and the HUD work as before.

### O. 0.9.0-test.12, test build (replaced by test.14)

**Automated on 2027-01-01:** 280 passed (Kiln 0.2) and 281 passed (Kiln 1.0), 0 failed, 1 skipped each. **In the game on 2027-01-01:** the owner confirmed O1 to O4 and asked to remove F2 completely.

- [x] **O1** (2027-01-01, 0.9.0-test.12) After scrolling down and releasing the key, the same entry stays on top, and the recipes show the short form with `+N` and without green ingredients. The sheet keeps its height. Holding the key again shows the long form at the same place.
- [x] **O2** (2027-01-01, 0.9.0-test.12) (Kiln 1.0) By default, the hint `Hold F2 - Mouse` is gone, and F2 does nothing on the HUD.
- [x] **O3** (2027-01-01, 0.9.0-test.12) (Kiln 1.0) With `Also use Kiln's HUD key` on and the mouse pointer chosen, the hint and F2 work as before.
- [x] **O4** (2027-01-01, 0.9.0-test.12) (Kiln 1.0) With that setting on and `Mouse movement (experimental)` chosen, there is no hint, and F2 does nothing on the HUD.

### N. 0.9.0-test.11, test build (replaced by test.12)

**Automated on 2027-01-01:** 277 passed (Kiln 0.2) and 278 passed (Kiln 1.0), 0 failed, 1 skipped each. **In the game on 2027-01-01:** the owner confirmed N1 to N3, M3, and M4. Wishes went into test.12.

- [x] **N1** (2027-01-01, 0.9.0-test.11) When a recipe on the HUD has no space for all ingredients, its `+N` also counts the green ones, with `Per recipe` and `Recipe and total`.
- [x] **N2** (2027-01-01, 0.9.0-test.11) (Kiln 1.0) With `Mouse movement (experimental)`, holding the key left of `1` shows only the highlight and no checkboxes on open entries. The wheel does not scroll the HUD and works in the game as usual. A completed entry still shows its ticked box.
- [x] **N3** (2027-01-01, 0.9.0-test.11) With the pointer, by the key left of `1` or F2, checkboxes appear and the wheel scrolls.

### M. 0.9.0-test.9, test build (replaced by test.12)

**Automated on 2027-01-01:** 278 passed (Kiln 0.2) and 279 passed (Kiln 1.0), 0 failed, 1 skipped each. The owner confirmed M1 and M2 in the game on 2027-01-01.

- [x] **M1** (2027-01-01, 0.9.0-test.9, Kiln 1.0) With `Mouse movement (experimental)`, the camera turns evenly without stopping, and the highlight passes the entries one after the other.
- [x] **M2** (2027-01-01, 0.9.0-test.9) With more on the HUD than fits, holding the key left of `1` or F2 opens the whole list. From then on, every step of the wheel only moves everything up by the uppermost entry, and no entry moves down. Released at the beginning, the overview returns.
- [x] **M3** (2027-01-01, 0.9.0-test.11) If everything fits on the HUD, nothing moves when the key is pressed.
- [x] **M4** (2027-01-01, 0.9.0-test.11) (Kiln 0.2) The setting for mouse movement is gone, and holding the key left of `1` shows the pointer. (Was L4.)

### L. 0.9.0-test.8, test build (replaced by test.9)

**Automated on 2027-01-01:** 278 passed (Kiln 0.2) and 279 passed (Kiln 1.0), 0 failed, 1 skipped each. **In the game on 2027-01-01** (owner):

- **L1** Better than test.7, but jerky, because the camera kept stopping. The owner liked test.5 best. Replaced by M1.
- **L2** Not quite: screenshots showed that the first step unfolded the overview and moved the recipes down; the further steps moved one list. Replaced by M2.
- [x] **L3** (2027-01-01, 0.9.0-test.8) After scrolling, a click ticks off the right task or recipe.
- **L4** Not tested; see M4.

### K. 0.9.0-test.7, test build (replaced by test.8)

**Automated on 2027-01-01:** 276 passed, 0 failed, 1 skipped, for each edition. **In the game on 2027-01-01**, client and server on Kiln 1.0 beta:

- **K1** Failed: no sticking was noticeable, and the camera turned much further than before, so it reached the ground or the sky before the end of the list. Movement during the rest was discarded while the camera kept turning. Replaced by L1.
- [x] **K2** (2027-01-01, 0.9.0-test.7, Kiln 1.0) The HUD keeps its height while scrolled. The owner found it strange that tasks and recipes each scrolled within their own part; see L2.
- [x] **K3** (2027-01-01, 0.9.0-test.7, Kiln 1.0) Ticking off a task or recipe on the HUD plays a sound once, and so does a recipe that becomes ready. With `HUD sounds` off, neither does.

### J. 0.9.0-test.6, test build (replaced by test.7)

Packages in `bin/Release/`: `ember-tasks-0.9.0-test.6.zip` and `ember-tasks-0.9.0-test.6-for-kiln-1.0.zip`. **Automated on 2026-12-31:** 271 passed, 0 failed, 1 skipped, for each edition; the one for Kiln 1.0 was built with SDK 1.0.3-beta.1. **In the game on 2027-01-01:** the owner confirmed every point below. Wishes and one report went into 0.9.0-test.7 (K). The owner reported that the mouse movement of 0.9.0-test.5 works on both Kiln versions, without naming single points, so only J8 and J12 are ticked. J1 to J4 of 0.9.0-test.4 (Shift + mouse wheel) were dropped untested, because the controls changed.

J8 to J13 need `Ticking off on the HUD` on `Mouse movement`.

- [x] **J5** (2027-01-01, 0.9.0-test.6) `Ingredients on the HUD` offers `Recipe and total`: ingredients below each recipe, and from two open recipes on, a list with the total. The other two choices look as before.
- [x] **J6** (2027-01-01, 0.9.0-test.6) Pointing at and clicking the eyes in F8 shows no background, for tasks and recipes.
- [x] **J7** (2027-01-01, 0.9.0-test.6) Noting a recipe from another mod in the crafting menu names it in the notice.
- [x] **J8** (2026-12-31, 0.9.0-test.5, Kiln 0.2 and 1.0) Holding the key left of `1` highlights an entry on the HUD, without a mouse pointer. Moving the mouse up and down highlights the next ones at a comfortable speed.
- [x] **J9** (2027-01-01, 0.9.0-test.6) With more on the HUD than fits, it scrolls along with the highlight, `+N more` stands above and below, the HUD does not grow, and the last entry can be reached.
- [x] **J10** (2027-01-01, 0.9.0-test.6) A left click ticks off exactly the highlighted task or recipe, and a second one reopens it. The character does not attack, and the slot of the action bar does not change.
- [x] **J11** (2027-01-01, 0.9.0-test.6) Walking goes on meanwhile. After the key is released, the mouse, the wheel, and the attack work as before, also after opening a menu or Alt+Tab with the key held.
- [x] **J12** (2026-12-31, 0.9.0-test.5, Kiln 0.2 and 1.0) The camera turns slowly on Kiln 1.0 while the key is held, and at its normal speed afterwards. On Kiln 0.2 it turns as usual. (The owner noticed the difference and rather likes the turning camera.)
- [x] **J13** (2027-01-01, 0.9.0-test.6) The place stays after the key is released and after opening a menu. It moves back only when entries disappear and there would be empty space.
- [x] **J14** (2027-01-01, 0.9.0-test.6) On Kiln 1.0, F2 still shows the pointer and hits the right entry, also after scrolling.
- [x] **J15** (2027-01-01, 0.9.0-test.6) With `Mouse pointer` (default), holding the key left of `1` shows the pointer on both Kiln versions, and a click hits the right entry, also after scrolling.
- [x] **J16** (2027-01-01, 0.9.0-test.6) The wheel scrolls the whole list with either control and with F2, without moving the highlight from entry to entry. With `Scroll the HUD with the wheel` off, it does not.
- [x] **J17** (2027-01-01, 0.9.0-test.6) `New task with Enter` and `Remove completed tasks` turn these functions off and on.
- [x] **J18** (2027-01-01, 0.9.0-test.6) On Kiln 1.0.3-beta.1, the package for 1.0 loads, and tasks, recipes, and the HUD work.

### I. 0.9.0-test.3, test build

Packages in `bin/Release/`: `ember-tasks-0.9.0-test.3.zip` and `ember-tasks-0.9.0-test.3-for-kiln-1.0.zip`. **Automated on 2026-12-31:** 256 passed, 0 failed, 1 skipped, for each edition with its own TestKit. Nothing was seen in the game yet.

Packages:

- [x] **I1** (2026-12-31, 0.9.0-test.3) On Kiln 0.2, the alpha package loads without the earlier warning about a newer Kiln, and the key left of `1` ticks off entries. (The owner confirmed the key in the game. The missing warning was checked in the log of the server on 0.2.0-dev.33.46, not in the log of a client.)
- [x] **I2** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) On Kiln 1.0, the package for 1.0 loads, and F2 ticks off entries as in H1.
- [x] **I3** (2026-12-31, 0.9.0-test.3) On Kiln 1.0, the alpha package loads too, with the key left of `1` instead of F2.
- [x] **I4** (2026-12-31, 0.9.0-test.3) Server on 0.2 with a player on 1.0, and the other way round: server tasks, shared recipes, and chest counts work, if the game lets them join. (Confirmed in both directions.)
- [x] **I5** (2026-12-31, 0.9.0-test.3) After changing from one package to the other, tasks, recipes, pins, and settings are unchanged.

New functions, on either Kiln version:

- [x] **I6** (2026-12-31, 0.9.0-test.3) The recipe of the `Glazier` from Clearspan Glass shows its real name in F8 and on the HUD, in an own world and on a server. Any recipe that another mod adds will do; the owner no longer has Clearspan Glass. (The owner reported the right name in F8 and on the HUD. Only the notice after noting a recipe in the crafting menu still calls it unknown; set aside in [NEXT_VERSION.md](NEXT_VERSION.md).)
- [x] **I7** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) On `-` and `+` of a recipe: a click changes 1, Shift + left click 10, Shift + right click 100, a right click alone nothing. The amount stays between 1 and 999. Also with a shared recipe.
- [x] **I8** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) Enter in F8 starts a new task. Enter saves it and does not start another one. Escape cancels. Clicking a checkbox and then pressing Enter starts a task and does not tick the box again.
- [x] **I9** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) After moving with Tab or the arrow keys, Enter activates the selected entry instead. (A title cannot be opened for renaming this way; that needs a double click. Set aside in [NEXT_VERSION.md](NEXT_VERSION.md).)
- [x] **I10** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) With `Pin new tasks` on, a new task appears on the HUD at once, alone and on a server. With it off, it does not.
- [x] **I11** (2026-12-31, 0.9.0-test.3, client on Kiln 1.0, server on 0.2) `Remove completed (n)` stands below the personal tasks only when some are completed. The first click asks, the second deletes exactly the completed ones; after five seconds or after closing F8 it asks again. Also on a server, and with a shared task, which then disappears for the others.

Settled report:

- [x] **I12** (2026-12-31, 0.9.0-test.3) Sharing a recipe on the server. On 2026-12-31 (client on Kiln 1.0, server on 0.2), the owner got `Go to a base, or choose one under Counted chests.` This is intended outside a base with none chosen (B1). The owner reported later that day that this is settled; the cause was not named.

### H. HUD mouse of Kiln 1.0 (0.9.0-beta.1, test build)

Package: `bin/Release/ember-tasks-0.9.0-beta.1.kiln` or `.zip`. **Result on 2026-12-30:** the owner went through this list in the game and reported that everything works as intended. No individual remarks or logs were recorded.

On Kiln 1.0 (beta):

- [x] **H1** (2026-12-30, 0.9.0-beta.1) Holding F2 shows the mouse pointer, and a click ticks off the right task and the right recipe, also the last one and after the HUD was moved or its text size changed. Releasing F2 returns the mouse to the camera.
- [x] **H2** (2026-12-30, 0.9.0-beta.1) The character can be moved with the keyboard while F2 is held.
- [x] **H3** (2026-12-30, 0.9.0-beta.1) With `Switch to toggle` on Kiln's key page, one press starts and another one ends it.
- [x] **H4** (2026-12-30, 0.9.0-beta.1) Another key chosen for `Use HUD panels` works. The key left of `1` does nothing any more, and Kiln's key page has no pointer key of Ember Tasks.
- [x] **H5** (2026-12-30, 0.9.0-beta.1) The hint that Kiln draws beside the HUD does not cover anything important, and disappears together with the HUD.
- [x] **H6** (2026-12-30, 0.9.0-beta.1) With a controller, LS+RS opens the task window as before and its controls work normally, both with holding and with `Switch to toggle`. After it is closed, the game reacts normally.
- [x] **H7** (2026-12-30, 0.9.0-beta.1) Nothing invisible blocks the mouse when no task or recipe is shown, in menus, and in the task window.

On Kiln 0.2.0-dev, with the same package:

- [x] **H8** (2026-12-30, 0.9.0-beta.1) The mod loads (a warning about a newer Kiln in `kiln.log` is expected), tasks and settings are unchanged, and the key left of `1` ticks off entries as before.

### A. Alone: new in 0.8.12 to 0.8.23

Done on 2026-12-28 with 0.8.11: **A3**, **A4**, **A9**. Replaced by new points: A5 to A8, A10, A12 (by A24), A35 and A36 (by A38 and A39). Done on 2026-12-29 with 0.8.17: **A24**, **A25**, **A26**. Done on 2026-12-29 with 0.8.18: **A27** to **A34**; with 0.8.19: **A37**.

- [ ] **A1** After entering an own world and a server, the HUD fades in together with the game's HUD, not before. (Better with 0.8.14 according to the owner; not yet clear whether it is perfect.) After about a minute at the latest it appears anyway.
- [ ] **A11** With many noted recipes, the upper ones show several missing ingredients instead of one each, and the sheet covers nothing important.
- [ ] **A13** Recipes that are already ready when a world is entered cause neither a flash nor a sound.
- [ ] **A14** An eye moves again each time it is pointed at, also directly after it was clicked and left. An open eye is as dark as a closed one and grows clearly instead of blinking.
- [ ] **A15** After setting and unsetting a pin, it disappears as soon as the pointer leaves the row, without another click.
- [ ] **A16** With a controller, the selected eye, pin, and row still react, and Y ticks the selected task.

- [ ] **A17** The recipes stand directly below the tasks on one sheet without a gap or a visible seam, move up smoothly when a task disappears, and use the sheet alone when no task is pinned.
- [ ] **A18** The HUD is where the task panel was before, also when it had been moved, and `Kiln menu > HUD` offers one Ember Tasks panel that moves both parts.
- [ ] **A38** A shared recipe stays in the own list, its people turn blue and yellow, and it does not appear among the shared recipes too, neither in F8 nor on the HUD. The number and the check mark can still be changed in F8, on the HUD, and with the note key, and are kept after a restart. A refused share changes nothing. (New in 0.8.19.) The client log then says `Shared recipes: 1 in this world` and `mirrored in this player's own list`. With personal recipes turned off in the settings, the recipe appears among the shared ones, as other players see it.
- [ ] **A39** A click on the coloured people makes them dark again and keeps the recipe. Deleting a shared recipe leaves no shared one behind. Below its ingredients, the bases that count for the others can be chosen. (New in 0.8.19.) The client log then says `Shared recipes: none in this world`.
- [ ] **A47** Without headings, the HUD is easy to survey: a thin line between the groups, none above the first one, and the people behind every shared entry. They do not cover titles, `+N`, or shortages, and are recognisable on parchment, black, and at 0 percent opacity. `HUD headings` in the settings brings the headings back. (New in 0.8.25.)
- [ ] **A48** In an own world, the people beside a personal task turn blue and yellow after a click. The task stays in the personal list only, and `World Tasks` has no `+` and is hidden while it is empty. Rename, priority, check mark (also on the HUD), and a restart keep both equal. Clicking again keeps the own task; deleting it leaves no world task behind. (New in 0.8.25.)
- [ ] **A49** The same on the server as an admin. (New in 0.8.25.)
- [ ] **A50** With personal tasks turned off in the settings, own shared tasks appear among the shared ones. (New in 0.8.25.)
- [ ] **A51** With `One list`, recipes that others share show only their names and one ingredient list below them, also after personal recipes were turned off in the settings. (New in 0.8.25.)
- [ ] **A52** `HUD background` offers only parchment and black. The parchment is solid whatever the opacity says; the opacity still changes the black background at once. (New in 0.8.26.)
- [ ] **A54** With reset settings, the HUD is black at 35 percent opacity and readable by day and night. (New in 0.8.26.)
- [ ] **A53** After the update, a chosen parchment stays, and all other settings are unchanged. (New in 0.8.26.)
- [ ] **A23** After a game start, F8 opens in the centre the first time. A moved window stays where it is when it is closed and opened again. (New in 0.8.16.)
- [x] **A40** (2026-12-29, 0.8.23) `HUD background` changes at once between parchment, black, and white. Text, priority marks, and checkboxes are readable on each; missing, ochre, and green are easy to tell apart. Parchment at 80 percent looks as before. (New in 0.8.20.)
- [x] **A41** (2026-12-29, 0.8.23) `HUD text size` changes text and symbols within about a second, with both backgrounds. At 150 percent nothing leaves the sheet or the screen; at 80 percent nothing touches the torn edges. Ticking off with the mouse still hits the right row. (New in 0.8.20.)
- [x] **A42** (2026-12-29, 0.8.23) `HUD background opacity` goes down to 0 for all three. Below 60 percent an outline appears around text and symbols, which stay readable in front of snow, sky, and at night at least with one of the backgrounds. The flash of a completed entry looks right, and the step time does not rise noticeably. (New in 0.8.20.)
- [x] **A43** (2026-12-29, 0.8.23) Below 30 percent opacity, text changes to the game's bold font in light colours with a wide dark outline, for all three backgrounds. At 0 percent it is easy to read in front of snow, sky, and at night; lines still fit, and from 30 percent on, tasks and ingredients are regular again. (New in 0.8.21.)
- [x] **A44** (2026-12-29, 0.8.23) The black and white backgrounds fade out softly at all edges, mostly to the left, without visible seams or lines, also while entries appear and disappear and after the HUD was moved to the left side. All text stands on the solid part. (New in 0.8.22.)
- [x] **A45** (2026-12-29, 0.8.23) Dark ingredient icons, such as metal scrap, are easy to recognise on black and at 0 percent opacity, and their boxes do not distract. The thinner outline is still readable in front of snow. (New in 0.8.22.)
- [x] **A46** (2026-12-29, 0.8.23) The whole HUD uses the game's font on all three backgrounds: headings and recipes bold, tasks and ingredients regular. No text is cut off or overlaps, umlauts are correct, and the texts are centred beside marks and icons. F8 looks as before. (New in 0.8.23.)

### B. Alone: older points

- [ ] **B1** Outside a base that belongs to the player, and with no base chosen, `Share` shows a message asking to go to a base or to choose one. With a chosen base, sharing works from anywhere.
- [ ] **B2** The server settings take effect: `allowBaseChestCounting` off stops chest counting, and `allowChoosingBases` off removes the choice of bases. While connected they are read-only; change them in the launcher or in the file ([known issues](../KNOWN_ISSUES.md)), or in an own world.
- [ ] **B3** More than 100 server tasks are all shown in F8. With about 250, also check whether `Kiln menu > Server > Ember Tasks` still opens.
- [ ] **B4** A short press on Y on a controller ticks or reopens the selected task; holding it for about half a second closes F8 without changing a task; it does nothing on a heading.
- [ ] **B5** LS held, then RS opens F8 in building mode too, and for a player who had changed the F8 key before.
- [ ] **B6** F8 opens at the same large size every time, also after more than five times.
- [ ] **B7** The HUD can be moved, resized, and hidden with `Kiln menu > HUD`, with example tasks while arranging.
- [ ] **B8** On a server, `/todo add`, `list`, `done`, and `delete` work, answer in English, and an open F8 window follows the changes.
- [ ] **B9** On a server with 0.8.7 or older, `Share` does not appear and everything else works.

### C. With a second player on the server

- [ ] **C1** The second player sees a shared recipe within a few seconds, with the same counts, also far from the base.
- [ ] **C2** As a normal player they can tick it off, but not change the crafts or bases of another's recipe, nor remove it.
- [ ] **C3** Hiding it on the HUD, by the eye of the section or the pin of the recipe, applies only to that player.
- [ ] **C4** With `allowPlayersToShareRecipes` off, a normal player sees no `Share`.
- [ ] **C5** A guest without the right to open chests sees only their own items counted.
- [ ] **C6** Neither player sees the other's personal server tasks.
- [ ] **C7** A change to a shared task appears for the other without reopening F8.
- [ ] **C8** A normal player can complete and reopen shared tasks of others, but not edit, reprioritise, or delete them, in F8 and with `/todo shared`. (Creating them in F8 is allowed since 0.8.25, see C15.)
- [ ] **C9** When both tick the same task at almost the same time, the refused player sees a message with the reason.
- [ ] **C10** When one renames a shared task and the other changes its priority, both changes survive.
- [ ] **C11** After reconnecting, a player sees the current tasks and the right controls.
- [ ] **C12** A player without Ember Tasks, and one without Kiln, can join and use `/todo`. The result decides whether `/todo` stays; only then may the Nexus description mention it.
- [ ] **C13** The server's step time stays low with several players in their bases and shared recipes (server log).
- [ ] **C14** When the second player or an administrator ticks off or changes a recipe that the first one shared, the first one's own entry follows within a few seconds. When it is removed for everyone, the own entry stays and its people turn dark. (New in 0.8.19.)
- [ ] **C15** A player who is not an admin can share a task and the other sees it, in both directions. Each can tick off the other's task but not rename, reprioritise, or delete it. (New in 0.8.25; needs it on the server.)
- [ ] **C16** With `allowPlayersToShareTasks` off, only admins can share; tasks shared before can still be changed by their owners. (New in 0.8.25.)

### D. Translated settings (Kiln 0.2.0-dev.33.42 or later)

Kiln itself has tested these texts only outside a running game. Ember Tasks 0.8.16 already contains them, so only Kiln needs the update.

**Result on 2026-12-28 (owner's screenshots):** The in-game settings page shows the names and descriptions of the client settings in German and French, and the visible texts fit. The server settings, Kiln's log, the other languages, and the launcher are not checked. The heading reads `Ember Tasks Client Client`, because the locale files do not name the configuration files yet.

- [ ] **D1** The in-game settings page shows the names and descriptions of both groups of settings in the game's language, long ones fit, and Kiln's log names no keys that match nothing.
- [ ] **D3** The launcher's Configs window shows the same texts in the launcher's language.
- [ ] **D2** All settings from before the update are kept.

## Version 0.8.26 scope

On 2026-12-30, the local Release build, packaging, and tests succeeded: 246 passed, 0 failed, 1 skipped. The tests cover that only the black background can fade out, that a stored `White` becomes black without changing other settings, and that a stored parchment is kept; not the drawing.

**Result on 2026-12-30 (owner):** The tests look good. The single points A52 to A54 were not reported separately and stay open.

## Version 0.8.25 scope

**Partial result on 2026-12-30 (owner's screenshots):** F8 shows the new name and the symbol of two people beside tasks and recipes. The HUD shows a line between tasks and recipes, no headings, and the people behind shared recipes, on black and on solid parchment. A translucent parchment and the white background are hard to read, which led to 0.8.26. Sharing a task, `One list` with recipes of others, and a second player are not shown.

On 2026-12-30, the local Release build, packaging, and tests succeeded: 241 passed, 0 failed, 1 skipped. The tests cover the HUD positions without headings, the rights to share and change tasks, their storage, the connection of own and shared tasks, answers of older servers, and the ingredient list of shared recipes; not the drawing, the F8 controls, or a real network. Open in the game: A47 to A51, C15, C16, and the points of 0.8.24.

## Version 0.8.24 scope

Only the displayed name changed. Open in the game:

- F8 shows the full title `Ember Tasks & Recipes`, and the version note and the close control beside it do not overlap.
- Kiln's Mods, Settings, and Keys pages show the new name; tasks, recipes, settings, and changed keys are still there after the update from 0.8.23.
- The launcher treats 0.8.24 as an update of the installed mod, not as a second mod.

## Version 0.8.23 scope

On 2026-12-29, the local Release build, packaging, and tests succeeded: 227 passed, 0 failed, 1 skipped. The tests cover where the soft edges begin; not the drawing or the fonts. It includes 0.8.20 to 0.8.22, which were never published.

**Result on 2026-12-29 (owner):** Everything fits in the game. A40 to A46 are confirmed.

A40 and the following points were confirmed with 0.8.23.

## Version 0.8.22 scope

On 2026-12-29, the local Release build, packaging, and tests succeeded: 227 passed, 0 failed, 1 skipped. The tests cover where the soft edges begin; not the drawing. It includes 0.8.20 and 0.8.21, which were never published.

**Partial result on 2026-12-29 (owner's screenshot):** On black, the soft edges show no seams, and metal scrap is easy to recognise on its box. The handwriting looked thin beside the game's HUD, which led to 0.8.23. White, 0 percent, and snow are not checked.

A40 and the following points were confirmed with 0.8.23.

## Version 0.8.21 scope

On 2026-12-29, the local Release build, packaging, and tests succeeded: 226 passed, 0 failed, 1 skipped. The tests cover at which opacity the text changes; not the drawing. It includes 0.8.20, which was never published.

**Partial result on 2026-12-29 (owner's screenshot):** In daylight in front of grass, stone, and wood, the bold light text without a background is readable, the lines fit, and white, ochre, and green are easy to tell apart. Dark ingredient icons, such as metal scrap, have no outline and are hard to see. Snow, sky, night, and other text sizes are not checked.

A40 and the following points were confirmed with 0.8.23.

## Version 0.8.20 scope

On 2026-12-29, the local Release build, packaging, and tests succeeded: 225 passed, 0 failed, 1 skipped. The tests cover that tasks and recipes stay inside the panel at other text sizes and when the outline appears; not the drawing, the colours, or the settings page.

The owner tried a first build with `Text only` instead of the plain backgrounds: without a background the HUD was hard to recognise. The current build replaces it.

A40 and the following points were confirmed with 0.8.23.

## Version 0.8.19 scope

Published on 2026-12-29 at the owner's request, before A38, A39, and C14 were fully confirmed. On 2026-12-29, the local Release build, packaging, and tests succeeded: 216 passed, 0 failed, 1 skipped. The tests cover how a noted recipe takes over the state of its shared one and that this survives a restart; not the messages between client and server for it, nor the drawing.

The owner confirmed A37 and saw that a click on the people changes only their colour, as intended; the log lines were added afterwards.

Open: A38 and A39 alone, and C14 with a second player, in [the open in-game tests](#open-in-game-tests).

## Version 0.8.18 scope

On 2026-12-29, the local Release build, packaging, and tests succeeded: 214 passed, 0 failed, 1 skipped. The tests cover the calculation, the layout of the shortages, the priority filter, and that Kiln keeps earlier settings readable in the file; not the drawing, nor the whole takeover at the start of a client.

Check that:

- **A27:** In F8, the symbol of two people stands in the recipe's row left of the pin, not below it. It is pale until the row is pointed at, its tooltip explains it, and a click shares the recipe. Long names wrap before the symbol.
- **A28:** The symbol can be selected and used with a controller.
- **A29:** At the first start with 0.8.18, the choices made before still count: the HUD switch, `Open only`, the eyes, the parchment opacity, and counting chests. They also survive another start after a change.
- **A30:** The settings are grouped into Tasks, Recipes, HUD, and Troubleshooting, in the game and in the launcher, with translated captions and options.
- **A31:** Turning off all tasks, personal tasks, shared tasks, personal recipes, or shared recipes hides them in F8 and on the HUD at once, and turning them on again brings everything back with its pins. With everything off, F8 shows a note. Without personal recipes, `F` pins in the game again.
- **A32:** With priorities off, F8 shows no marks and filters, a chosen filter hides nothing, and the HUD shows a dot before each task.
- **A33:** Two recipes need the same ingredient and the stock is enough for only one: F8 and the HUD show ochre and the common need in brackets, a folded recipe on the HUD shows the icon and the missing number, and the tooltips in F8 explain it. With enough for both, everything turns green. The three colours are easy to tell apart.
- **A34:** With `Ingredients on the HUD` set to one list, the names stand above one list of all open noted recipes. With all pins removed, only the list remains; when everything is there, it folds up to a green line.

**Result on 2026-12-29 (owner):** All confirmed in the game. Wishes: the share symbol should change its colours once a recipe is shared, a shared recipe should not appear twice, and an open circle as in F8 should replace the dot on the HUD while priorities are off. All three were added afterwards, still as 0.8.18, and released at the owner's request before a test in the game. The open circle was confirmed with 0.8.19. The moving was replaced in 0.8.19 before it was seen in the game.

## Version 0.8.17 scope

Published on 2026-12-29. On 2026-12-29, the local Release build, packaging, and tests succeeded: 197 passed, 0 failed, 1 skipped. The tests cover the layout of a folded recipe, not when it folds up or how it is drawn.

Check that:

- **A24:** when the last ingredient arrives, the recipe flashes and a sound plays once; its ingredients fade out and only its green name stays, below the recipes that still miss something; it shows its ingredients again when one is used up;
- **A25:** with `countBaseChests` on, a recipe whose ingredients are all in the chests stays on the HUD after it was noted and after loading the world again;
- **A26:** a ready recipe leaves the HUD when it is ticked off, unpinned, or removed, and nothing jumps under the mouse pointer when it is ticked off.

**Result on 2026-12-29 (owner):** All three confirmed in the game.

## Version 0.8.16 scope

On 2026-12-28, the local Release build, packaging, and tests succeeded: 196 passed, 0 failed, 1 skipped. No test covers the window's position. Open: [A23](#open-in-game-tests). The owner asked for the change without planning to test it.

## Version 0.8.15 scope

In development. On 2026-12-28, the local Release build, packaging, and tests succeeded: 196 passed, 0 failed, 1 skipped. The tests cover the folding, not the drawing.

**Result on 2026-12-28 (owner):** Confirmed: ready recipes are green and folded up in F8 (A22), raising the crafts opens them and brings them back to the HUD, and the HUD fades around a teleport (A2). Also confirmed: the white flash when ticking off (A21), and ticking off on the HUD with the mouse (A19). No second player is available for part C at the moment.

## Version 0.8.14 scope

In development. On 2026-12-28, the local Release build, packaging, and tests succeeded: 193 passed, 0 failed, 1 skipped. The tests cover the decision and its time limit, not what Kiln reports on loading screens. Open: [A1](#open-in-game-tests).

**Result on 2026-12-28 (owner):** The HUD disappears during a teleport, and the start works better. It should fade instead of vanishing at once; this was added afterwards, still as 0.8.14. Recipes were still missing from the HUD on the server (A20). The client log shows why: of 4 noted recipes, 2 had an open eye, and these 2 and all 3 open shared ones counted as ready, so they had left the HUD as designed since 0.8.12. In the own world, recipes that became ready left the HUD about 2.8 seconds later, as intended. The owner confirmed that this explains it, so A20 is closed.

## Version 0.8.13 scope

In development. On 2026-12-28, the local Release build, packaging, and tests succeeded: 188 passed, 0 failed, 1 skipped. New tests cover the common placement, not the drawing. Open: [A17 to A19](#open-in-game-tests).

**Result on 2026-12-28 (owner):** A1 and A2 failed again: the HUD is the first thing to be seen, and it stays during a teleport. On the server no recipes are on the HUD, although everything is switched on; in an own world they are. "The animation" did not change; the owner had ticked entries off, which still caused the golden light as designed. 0.8.14 uses the white flash there too. The server log shows 0.8.13 running without faults. The cause of the missing recipes is not known: a check of the layout with up to 60 recipes found no error. One possible explanation is that all recipes there are ready and therefore left the HUD as intended. The client's Kiln log came later the same day: 0.8.13 ran without faults. The game's HUD parts counted as drawn 0.05 to 1.2 seconds after entering, and nothing changed during the time of the teleport. On the server, at least one open recipe was noted and no chests were counted during the whole visit (`OutsideBase`), so only recipes whose ingredients were all carried could have been ready.

## Version 0.8.12 scope

In development. On 2026-12-28, the local Release build, packaging, and tests succeeded: 181 passed, 0 failed, 1 skipped. The tests cover the layout, the eye's movement, and the timing, not the drawing, the sound, or what Kiln reports on loading screens. Open: [A1, A2, and A11 to A16](#open-in-game-tests).

## Version 0.8.11 scope

**Result on 2026-12-28 (owner):** Confirmed: the HUD never vanishes by itself (A3), returning to the last visited base (A4), and the wiggling pin (A9). The light of ready recipes works. Problems: the HUD is still the first thing to be seen after entering a world (A1) and stays on the black screen of a teleport (A2); with many recipes, each shows only one missing ingredient (A5); a ready recipe stays on the HUD (A6); an eye stops moving after a click until another one is clicked, and the open one should be dark and grow instead of blinking (A7, A8); an unset pin stays visible until the next click (A10). All were changed in 0.8.12. The last two had one cause: a mouse click leaves the selection on the control, which counted as pointing at it.

**Owner on 2026-12-28 (0.8.9 or earlier):** During the loading screen after a teleport to another Flame Altar, only the HUD of Ember Tasks stayed visible; at the start of the game it is the first thing to be seen. 0.8.10 corrected only the first. On the same day, the local Release build, packaging, and tests of the correction succeeded: 180 passed, 0 failed, 1 skipped. The tests cover the decision, not what Kiln reports during a teleport; that the game stops drawing its HUD parts then is an assumption.

## Version 0.8.9 scope

In development. It contains the corrections after the owner's test of 0.8.8 and the new look of F8; the number was raised so that the Kiln Launcher recognises the build as newer. On 2026-12-28, the local Release build, packaging, and tests succeeded: 176 passed, 0 failed, 1 skipped. New tests cover the HUD layout, the delayed light, and the timing of the eye and pin movements, not their drawing. Nothing of it has been seen in the game yet. Results: [0.8.11](#version-0811-scope).

## Version 0.8.8 scope

In development. On 2026-12-28, the local Release build, packaging, and tests succeeded: 168 passed, 0 failed, 1 skipped. New tests check that every setting has a name and description in all languages and that the English description equals the setting's `[Comment]`. Others cover the limits, rights, storage, message size, and HUD order of shared recipes. TestKit has no bases or recipes, so sharing itself, counting, the channel, and the display are untested.

**Result on 2026-12-28 (owner):** The server (Kiln 0.2.0-dev.33.30) loaded 0.8.8 without errors. Confirmed: counting ordinary and Magic chests, unchanged sums after moving items, counts outside and in another base, `countBaseChests`, listing and summing several bases also after a restart, sharing with counts of chests only, and shared recipes after a server restart. Also confirmed from earlier versions: holding `-` and `+`, recipes after a restart, the message at a seed bed, `showRecipes`, readability, `showHudEffects`, the filters, all languages and switching them, local tasks after leaving a server, the update through Kilnwarden, and the launcher's update check. Problems: server settings could not be changed while connected (by design of Kiln, see [known issues](../KNOWN_ISSUES.md)); returning to the last visited base outside a base counted nothing; shared recipes were on the HUD only when ready; ready recipes did not light up. The last three were changed in 0.8.9. The missing light was not reproduced; that it ended behind the closing menu is an assumption.

Still open: [B1, B2, B9, C1 to C5, C13, and D](#open-in-game-tests). The translated settings need Kiln 0.2.0-dev.33.42 or later.

## Version 0.8.7 scope

**Result on 2026-12-28 (owner):** All four languages are shown correctly, without overlaps.

On 2026-12-28, the local Release build, packaging, and tests succeeded: 156 passed, 0 failed, 1 skipped. The [GitHub build](https://github.com/m4tt-i/ember-tasks/actions/runs/52230821315) succeeded too. New tests check that every translation has all keys and placeholders, uses only characters of the bundled fonts, and is chosen for the game's language tag. The width of the headings and the footer was estimated with the bundled fonts. Not yet seen in the game. Check that, with the game set to French, Spanish, Italian, or Portuguese:

- F8, the HUD, the key names, and the server window appear in that language;
- the footer and the headings with their pins do not overlap, also with hidden tasks on a server;
- `/todo` stays English.

## Version 0.8.6 scope

**Result on 2026-12-28 (owner, with 0.8.8):** Counting, moving items, changing bases, and `countBaseChests` work. Still open: [B2, C5, and C13](#open-in-game-tests).

**Result on 2026-12-27 (server log):** The dedicated server (Kiln 0.2.0-dev.33.30) replaced 0.8.4 with 0.8.6 while running and loaded it again after a restart, without errors or faults. All four channels opened, and one Kiln client played for about nine minutes. No chest-counting error was logged and network handling took at most 2.2 ms per step during play after the join, but the server log does not show whether chests were counted.

On 2026-12-27, the local Release build, packaging, and tests succeeded: 141 passed, 0 failed, 1 skipped. New tests cover adding and selecting counts and the message size. TestKit has no bases, so finding and reading chests, the permission check, and the channel are untested. Check that:

- in an own world, a noted recipe counts ordinary and Magic chests of the base; F8 then says that chests are included, and the client's Kiln log contains `Recipes: chests of the base: Counted`;
- on a server with 0.8.6 the same works, also with a second player;
- moving items between the bag and a chest leaves the sum the same after about one second;
- the numbers stay when the player leaves the base, and change to those of another base when the player enters it;
- a player without the right to open chests, for example a guest, sees only their own items;
- `countBaseChests` and `allowBaseChestCounting` switch it off;
- on a server with 0.8.4 or older, only the player's own items count and nothing else changes;
- the server's step time does not rise noticeably with several players in their bases.

## Version 0.8.5 scope

**Result on 2026-12-27 (owner):** Everything seems to work. Individual points were not reported.

On 2026-12-27, the local Release build, packaging, and tests succeeded: 137 passed, 0 failed, 1 skipped. New tests cover the timing of the HUD movement and the separate recipe files, not the drawing or reading recipes on a server. Check that:

- on a server, `F` notes a recipe with plain ingredients and one with an ingredient such as "any wood"; the client's Kiln log then contains a line starting with `Recipes: recipe` that names the source;
- F8 and the HUD show `Server Recipes` there, without the recipes of the player's own worlds, and the earlier list is back in an own world;
- the server list is still there after a restart of the game;
- both HUD panels have the earlier size, the text is readable by day, by night, and in the Shroud, and everything stays inside the torn edges;
- a newly pinned task or noted recipe fades in, and the first one together with its sheet;
- after a completed entry has faded out, the entries below glide up and the sheet shrinks without a jump or a flash;
- ticking off with the pointer key hits the right row, also right after a movement;
- turning off `showHudEffects` makes all changes immediate;
- the opacity slider changes the HUD at once;
- a later update through Kilnwarden is accepted.

## Version 0.8.4 result

**Server log on 2026-12-27:** After the update from 0.5.1 through the Kiln Launcher and a restart, the owner's dedicated server (Kiln 0.2.0-dev.33.30) loaded 0.8.4 without errors or faults, and its three network channels opened. Kilnwarden had refused the same update.

**Owner on 2026-12-27:** Task actions worked on the server. Noting a recipe there failed with the message that it cannot be read, and recipes of the local world were shown on the server. The larger HUD was too large.

## Version 0.8.2 scope

On 2026-12-27, the local Release build, packaging, and tests succeeded: 131 passed, 0 failed, 1 skipped. The [publishing run](https://github.com/m4tt-i/ember-tasks/actions/runs/52164138467) succeeded as well. The packaged `kiln.mod.json` contains the `updates` entry. The game was not tested, because no game code changed. Check that:

- the launcher reports 0.8.2 as up to date after **Check for updates**;
- once a later version is released, the launcher shows a notice with a link to it.

## Version 0.8.1 scope

**Result on 2026-12-27 (owner):** The HUD hides at the flame, all section pins work, and both effects work. At a seed bed, `F` notes only the recipe the station is set to, not the one selected in the game's `change recipe` list; see [known issues](../KNOWN_ISSUES.md). The other points were not reported.

On 2026-12-27, build, packaging, and tests succeeded locally and on [GitHub Actions](https://github.com/m4tt-i/ember-tasks/actions/runs/52126542368): 131 passed, 0 failed, 1 skipped. New tests cover when an effect starts and ends, not its drawing. Not yet seen in the game. Check that:

- `F` at a seed bed notes the recipe chosen there, and the game's own use of the key at such stations, if any, still works;
- without a chosen recipe a message says so, and changing the choice changes what is noted;
- the HUD disappears while talking to the flame and in all other menus, and returns afterwards;
- the construction hammer keeps its ingredients on the HUD when all are there;
- the pin beside a heading hides only this section on the HUD, is still set after a restart, and does not overlap the heading, the hidden count, or `+`;
- a completed task lights up, is struck through, and fades out, also when it is ticked off in F8, on the HUD, or by another player;
- a recipe lights up once when the last ingredient is there, also when it was taken from a chest, but not after loading a world.

## Version 0.8.0 scope

**Result on 2026-12-27 (owner):** Recipes appear in F8 and on the HUD. Reported: the HUD covers the conversation with the flame, seed beds cannot be noted, and a ready recipe shows no ingredients on the HUD (intended, changed in 0.8.1). The other points were not reported.

On 2026-12-27, the local Release build and packaging succeeded without warnings. TestKit reported 123 passed, 0 failed, 1 skipped. The tests cover storage, counting, and the HUD layout, not drawing or keys. Not yet seen in the game. Check that:

- `F` notes a recipe, shows a message above the crafting menu, and raises the crafts when pressed again, without the game pinning it;
- typing an `f` in a search field of the crafting menu, if it has one, does not note a recipe;
- F8 shows the section with icons, names, and counts in line, and nothing overlaps at the end of a row;
- `-` and `+` also work while held, and clicking the name folds the ingredients;
- the HUD block does not cover the game's HUD at its default place, follows the inventory, and turns a ready recipe green;
- the HUD pointer key also ticks recipes off, and works when only recipes are shown;
- recipes are still there after a restart;
- `showRecipes` off hides everything, and `F` pins in the game again;
- all of this works on a server, where `kiln.log` names the recipe with `from game data`.

## Version 0.7.11 prototype scope

On 2026-12-27, the local Release build and packaging succeeded without warnings, and the automated tests passed. Not yet seen in the game. Check that ingredients with alternatives, such as the stone of the construction hammer, are named in the game's language at the workbench and in manual crafting, also right after the game was started.

## Version 0.7.10 prototype scope

**Result on 2026-12-27 (owner):** Recipes and their ingredients are readable. Some alternatives were named in English ("Stone") although the game was German; fixed in 0.7.11. The counts, the key, and the comparison in the log were not reported.

On 2026-12-27, the local Release build and packaging succeeded without warnings, and the automated tests passed. Not yet seen in the game. The points of 0.7.9 apply. In an own world, `kiln.log` also states for each recipe whether the way for joined players gives the same ingredients (`both ways agree`). A test on a server is still needed. Check too that `Code uses SetCursorPos()` no longer appears in the log.

## Version 0.7.9 prototype scope

On 2026-12-27, the local Release build and packaging succeeded without warnings, and the automated tests passed. Reading the recipe data itself is not covered by them and has not been seen in the game. Check that the panel offers to note a recipe, that ingredients and amounts equal those shown by the game, and that ingredients with alternatives have a sensible name and count. If the panel shows a reason in brackets, record it.

## Version 0.7.8 prototype scope

**Result on 2026-12-27 (owner's screenshots):** The panel appeared and reported no problem reading the inventory, but every recipe was reported as unreadable, so nothing could be noted, and the game pinned recipes as usual. The panel covered the game's recipe details and cut off long lines. The log shows a hosted world and the cause: `ContentRegistry.Get must be called on the tick thread`. All 22 ingredient alternatives could be read.


On 2026-12-27, the local Release build and packaging succeeded without warnings, and the automated tests passed. They do not cover the key. Not yet seen in the game. In addition to the points below, check that `F` notes a recipe without the game's pinned-recipe display appearing, that the checkbox allows both, and that `F` works as usual outside the crafting menu.

## Version 0.7.7 prototype scope

On 2026-12-27, the local Release build and packaging succeeded without warnings. TestKit reported 115 passed, 0 failed, 1 skipped. The new tests cover only the counting and the list of noted recipes, not the panel or the key. Not yet seen in the game. Check in an own world and on a dedicated server that:

- the panel appears beside the crafting menu and shows the name and ingredients of the selected recipe;
- the counts match the inventory and follow it within a moment;
- `F` notes the recipe (0.7.7 also pins it in the game; superseded by 0.7.8); a second and third recipe stay noted;
- typing an `f` in a search field of the crafting menu, if it has one, does not note a recipe by accident;
- an ingredient such as "any wood" shows a sensible name and count;
- the frame rate stays the same while the menu is open.

Lines starting with `Crafting prototype:` in the client's `kiln.log` show what could be read.

## Version 0.7.6 scope

**Result on 2026-12-27 (owner):** The German texts in F8 and on the HUD are right. The server window and switching languages were not reported.

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 112 passed, 0 failed, 1 skipped. New tests compare the keys and placeholders of both languages and confirm that `/todo` replies stay English. Not yet seen in the game. With the game set to German, check that:

- F8, its hints, and the HUD are German, no text is cut off or overlaps, and umlauts are correct;
- the key names on Kiln's key page are German, and a changed key is still the chosen one;
- the server window and refused changes on a server are German (the server needs this version too);
- existing task titles are unchanged, and `/todo help` is English;
- after switching the game to English, everything is English again.

## Version 0.7.5 scope

**Result on 2026-12-27 (owner):** Opening and closing with LS+RS works well.

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 110 passed, 0 failed, 1 skipped. Not yet seen in the game. Check that LS+RS opens F8 and stays open when the sticks are let go, that the same combination closes it, that it does not reopen by itself, and that the character does not lock on, sprint, or sneak after closing.

## Version 0.7.4 scope

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 100 passed, 0 failed, 1 skipped. The owner then used it in the game and reported that everything works for now, but that the controller controls still need improvement. No individual points were reported, so these remain open:

- clicking priorities at the bottom of F8 filters all lists, several can be combined, and the dark background of a chosen one is readable;
- `Open only` hides completed tasks and is still set after a restart;
- the hidden count stands beside each heading, also while the section is collapsed, and does not cover the add button;
- a task just ticked off or added stays visible until F8 is opened again;
- the three HUD priority settings take effect at once;
- LS held, then RS opens F8 with a controller, on foot and in building mode; note what the character does because of LS. Also check a player who had already changed the F8 key.

On 2026-12-26, the owner also confirmed that the Ember Tasks icon appears in Kiln's mod list, and that on a server completed tasks are struck through correctly and that renaming by double-click and changing the priority work.

## Version 0.7.3 scope

On 2026-12-26, the owner confirmed that the F8 window of the previous version can be navigated with a controller. For 0.7.3, the local Release build and packaging succeeded without warnings, and TestKit reported 95 passed, 0 failed, 1 skipped. The Y button has not been tried in the game. Check that:

- a short press on Y ticks or reopens the selected task from each control of its row, and never deletes, pins, or reprioritizes it;
- holding Y for about half a second closes the window without changing a task, and the game does not react to the button;
- Y does nothing on a section heading.

## Version 0.7.2 scope

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 92 passed, 0 failed, 1 skipped. Not yet seen in the game. Check that the HUD headings are readable, each task is under the right one (`Personal Tasks`, `World Tasks`, `Shared Tasks`), and a click with the pointer key held still ticks the right task.

## Version 0.7.1 scope

Ticking off pinned tasks on the HUD while a key is held.

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 91 passed, 0 failed, 1 skipped. New tests cover keeping ticked tasks in place and the position of the click areas, not the input handling.

On 2026-12-26, the owner used the pointer in the game. It also works while running, and the character keeps running. Alt+Tab with the key held had no effect. Individual points below were not recorded, and a server session with this version is not confirmed. Checklist:

- holding the key shows the pointer and checkboxes, and releasing it returns the mouse to the camera at once;
- a click ticks the right task, a second click reopens it, and ticked tasks disappear after releasing the key;
- the world is neither blurred nor darkened, and the character reacts normally afterwards, also when the key was pressed while running;
- after Alt+Tab with the key held, the game accepts input again; otherwise `Esc` or the key must end the pointer;
- without pinned tasks, with the HUD switched off, and in game menus the key does nothing;
- on a server, shared tasks can only be ticked off with the completion permission.

## Version 0.7.0 scope

The pin control in F8 and the HUD panel for open pinned tasks.

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 89 passed, 0 failed, 1 skipped. New tests cover storing, removing, and limiting pins, a damaged pin file, a failed save, the selection and order, and the panel layout. They do not cover rendering.

On 2026-12-26, the owner tested 0.7.0 in the game and reported that everything works. Individual points were not recorded. Checklist:

- pinning a task in F8 shows it on the HUD at once, and completing, deleting, or unpinning it removes it;
- (confirmed by the owner on 2026-12-26: the panel overlaps nothing) the panel is readable, does not cover parts of the game's HUD, and disappears in the inventory, map, and Kiln menu;
- the panel can be moved, resized, and hidden with `Kiln menu > HUD`, and the example tasks appear while arranging;
- the `HUD` checkbox in F8, the Kiln setting, and an assigned key show or hide the panel, and the choice survives a restart, also when it was changed on a remote server;
- on a compatible server, pinned shared tasks work without management permission and follow changes by other players;
- pins are still there after a game restart, and only tasks of the current server or world are shown.

## Version 0.6.1 scope

Single-field edits, refusal reasons, the default priority, the personal task limit, a clock set back, and the F8 window size.

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 82 passed, 0 failed, 1 skipped. Not yet seen in the game. Check that:

- F8 opens at the same large size every time, also after opening it more than five times;
- a new task starts with Normal priority in F8, `/todo`, and the server window;
- with two players, a rename and a priority change of the same shared task both survive;
- a refused change shows its specific reason.

## Version 0.6.0 scope

The F8 window uses a parchment picture with transparent edges, its own title row, and a fixed size.

### Automated verification

On 2026-12-26, the local Release build and packaging succeeded without warnings. TestKit reported 75 passed, 0 failed, 1 skipped. The new tests cover the size calculation, title wrapping, and font selection, not the appearance.

### In-game verification

On 2026-12-26, the owner opened the first 0.6.0 build on a compatible server. Screenshots showed transparent edges without a frame, collapsible sections, a scrolling list, and the inline title field. Long titles overlapped the priority marks, and Low and Normal were hard to tell apart; both have since been changed.

Pending for the current build. Check that:

- the torn edges are transparent and no frame, grey box, or outer scroll bar is visible;
- the window can be moved by dragging a free area, and it closes with `x`, `Esc`, and `F8`;
- text, checkboxes, priority marks, and `x` are aligned, readable, and clickable;
- creating, renaming, completing, and deleting tasks still work, including a list long enough to scroll;
- both fonts load, umlauts are correct, and the legend is readable;
- size and sharpness suit the player's display.

## Version 0.5.1 scope

The verification target is the F8 delete control, visible errors, over-long title input, complete server-task lists, and repeated unanswered requests.

### Automated verification

On 2026-12-26, the Release build and package completed with zero warnings and zero errors, and the TestKit suite reported 53 passed, 0 failed, and 1 skipped. New tests cover combining snapshot pages, duplicate tasks, lost access, a server that sends no further tasks, the reply deadline, the title length check, and the logged version. They do not cover F8 rendering or a real client/server connection.

### In-game verification

On 2026-12-26, 0.5.1 loaded on the project owner's dedicated server with Kiln 0.2.0-dev.33.30. The server log recorded nine accepted F8 task actions and no Ember Tasks faults, and the owner reported that everything worked. Individual checklist items were not recorded. Multiple simultaneous players, players without the management permission, and lists with more than 100 tasks are not confirmed. Continue with the [in-game test checklist](#in-game-test-checklist).

## Version 0.5.0 scope

The verification target is the first Ember Tasks Community Library boundary. `ember-tasks:api.capabilities` must accept requested major version `1` on the authoritative server tick and return bit `0` (`1`). It must reject another requested major version. The contract must never disclose tasks, categories, player identities, or mutable task operations.

### Automated verification

- The Ember Tasks 0.5.0 provider builds with Kiln SDK 0.2.0-dev.33.27 without warnings.
- The independently built `Ember Tasks Library Probe` imports the checked-in contract and builds without warnings.
- The generated provider contract exactly matches `contracts/ember-tasks.contract.json`.
- Both package manifests declare `Kiln >= 0.2.0-dev.33.27`; the probe declares an exact dependency on the current Ember Tasks version and the exact member shape.
- Kiln TestKit loads the provider and probe from separate mod folders, then verifies that the probe receives `flags=1` through the real Community Library binding.

### Real-server verification

- On a separate server or local test host with Kiln 0.2.0-dev.33.27 or later, install Ember Tasks 0.5.1 and the internal probe package together.
- Confirm both packages load without an error and the probe logs `Ember Tasks capability contract accepted: flags=1.` once after the authoritative world is active.
- Confirm the probe does not add a player-facing window, command, task, storage file, network channel, or task mutation.
- Remove the probe and restart. Confirm Ember Tasks loads normally and its existing task behavior is unchanged.

The probe is an internal verification package and must not be distributed to players or published on Nexus.

### In-game test checklist

**Status: a first dedicated-server test of 0.5.1 is summarized above; the individual items were not recorded.** What still matters is in [Open in-game tests](#open-in-game-tests); this full list is for a complete run, for example before 1.0. Tick an item only after observing it in the running game. For every failure, note the step, time, and relevant `ember-tasks` log lines, with personal data removed.

#### Preparation

- [ ] Use a separate test world or test server, and back up existing Ember Tasks data and the world.
- [ ] Install Kiln 0.2.0-dev.33.27 or later, using the same build on client and server.
- [ ] Before updating, note a few existing tasks, including one completed task and one with a long title.
- [ ] Install `ember-tasks-0.5.1`. Confirm that it loads without `ember-tasks` errors and that its log lines name version 0.5.1.

#### A. Single-player or local host

- [ ] Existing tasks are still present with the correct title, priority, and completion state.
- [ ] `F8` opens the task window with personal and world tasks. The width stays stable when sections collapse and expand.
- [ ] `+`, a title, and Enter create a task. Escape or Enter on an empty field cancels.
- [ ] Double-clicking a title edits it. Enter saves and Escape cancels.
- [ ] The priority marker cycles Low, Normal, and High. Record whether it appears as `✦` or `?`.
- [ ] A task can be completed and reopened. A long completed title is struck through on every line.
- [ ] The `x` control deletes a personal and a world task immediately. A double-click on it deletes only one task.
- [ ] The priority and `x` controls sit side by side without overlapping the title.
- [ ] A title over 60 characters stays in the field with a length message, both when creating and when editing. It can be saved after shortening.
- [ ] Tasks and changes survive a full game restart.
- [ ] Record the result of `/todo add Test`. The message `Personal tasks require an authenticated player.` is a known limitation, not a new failure.

#### B. Dedicated server with one client

- [ ] `F8` hides local tasks and shows the personal-server and shared-server sections.
- [ ] `/todo add Server test`, `/todo list`, `/todo done Server test`, and `/todo delete Server test` work, and the open `F8` window follows the changes.
- [ ] `Kiln menu > Server > Ember Tasks` opens and shows the same server tasks.
- [ ] An administrator can create, edit, complete, and delete a shared task.
- [ ] With more than 100 personal server tasks, `F8` shows all of them.
- [ ] Server tasks appear after joining without staying on `Loading server tasks...`.
- [x] Server tasks survive a server restart. Confirmed by the owner on 2026-12-26.
- [ ] After disconnecting, the local tasks reappear unchanged.

#### C. Dedicated server with at least two clients

- [ ] Neither player can see the other player's personal server tasks.
- [ ] A shared task change by one player appears for the other without reopening the window.
- [ ] With default permissions, a non-administrator can complete and reopen shared tasks but cannot create, edit, reprioritize, or delete them. Check both `F8` and `/todo shared`.
- [ ] If two players complete the same shared task at almost the same time, the refused player sees a message above the list.
- [ ] After reconnecting, a player sees the current server tasks and correct controls.
- [ ] A player without the Ember Tasks client mod can join and use `/todo`.

#### Result record

| Part | Date | Game version | Kiln version (client / server) | Result | Notes |
| --- | --- | --- | --- | --- | --- |
| A | | | | Not performed | |
| B | | | | Not performed | |
| C | | | | Not performed | |

## Version 0.4.23 scope

The verification target is two small presentation changes: the new-task field hover text must read `Type a task and press Enter.`, and the priority control must render as `✦` rather than an unresolved-glyph placeholder. It must remain clickable and priority-coloured.

### Automated verification

The build validates that the localized hint and glyph compile into the package. Kiln TestKit does not render the game's UI font, so real-client verification remains necessary.

### In-game verification

- Hover an empty new-task field and confirm the exact shorter hint is displayed.
- Confirm the priority button renders as `✦`, not `?` or an empty box.
- Click it through all three priorities and confirm its action and colours are unchanged.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.23.kiln` package declares version `0.4.23` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.22 scope

The verification target is the single-window F8 workflow. The task-detail and task-editor windows must not open. Double-clicking a task title must show an inline title field in that row. Enter and focus loss must save a non-empty edit, while Escape must cancel it. Each editable row must show a compact coloured priority marker at its right edge; each click must cycle Low, Normal, High, then Low again. The title colour must change with the stored priority. Categories remain in stored task data but are intentionally absent from this workflow.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 46 passed, 0 failed, and 1 expected skipped test. The suite verifies the shared task model, validation, persistence, and server authorization foundations. Kiln TestKit does not render native UI placement or simulate pointer double-clicks, focus loss, or custom task-row drawing.

### In-game verification

- In a local world, double-click a personal task title, replace it, then press Enter. Repeat once and click elsewhere. Confirm both changes persist after closing and reopening F8.
- Double-click a title, change it, and press Escape. Confirm the original title remains.
- Click the coloured marker on a local task three times. Confirm the title and marker cycle green Low, yellow Normal, red High, then return to green Low.
- Confirm no task-detail or task-editor window opens from a normal title click, title double-click, or the section `+` control.
- On a compatible dedicated server, repeat the personal-server task checks. As a shared-task administrator, cycle a shared task's priority and confirm the refreshed snapshot shows the new title colour. As a player with only shared-completion permission, confirm no priority marker is available for a shared task.
- Confirm existing tasks still retain their category when subsequently inspected through a supported administrative interface such as `/todo category` or the ServerUi.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.22.kiln` package declares version `0.4.22` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.21 scope

The verification target is the stable filter-free task list. Local and compatible-server views must both omit filter controls. F8 must restore the primary overview width without shrinking after list, connection, or previously opened filter state changes. New and renamed titles allow 60 characters, display at most 35 characters per line, and completed multi-line titles receive one strike-through per line. An empty inline field must close on Enter or when it loses focus after a click elsewhere.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 46 passed, 0 failed, and 1 expected skipped test. The suite verifies the shared title-validation boundary and the compatibility behavior for restored legacy titles. Kiln TestKit does not render native UI placement, focus loss, or custom drawing.

### In-game verification

On 2026-12-20, the project owner confirmed the local-world behavior in a real client:

- The task overview no longer shows filter controls and returns at a stable practical width.
- New titles are bounded to 60 characters, wrap at a maximum of 35 visible characters per line, and completed wrapped titles receive one strike-through per displayed line.
- An empty inline entry closes on Enter or loss of focus without creating a task.
- Inline creation, editing, completion controls, and the docked details window work as expected.

### Remaining compatible-server verification

- Repeat the above checks on a compatible dedicated server with the same package installed on the server and client.
- Confirm the server task sections remain filter-free after connecting and reopening F8, and that personal and permitted shared task actions remain available.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.21.kiln` package declares version `0.4.21` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.20 scope

The verification target is the compact editor's visible action area. Editing a local, personal-server, or permitted shared-server task must show the title field, category, priority, Save changes, and Cancel inside the editor window. The detail window must remain docked below the editor rather than covering its controls.

### Automated verification

The prior automated result remains applicable: 45 passed, 0 failed, and 1 expected skipped test on 2026-12-20. Kiln TestKit does not render native UI placement, so the editor height requires a real-client check.

### In-game verification

- Select a task and use Edit task in a local world and on a compatible Ember Tasks server.
- Confirm the title, category, priority, Save changes, and Cancel are all completely visible.
- Save one category or priority change, then cancel a second edit. Confirm both actions work and the detail window remains below the editor.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.20.kiln` package declares version `0.4.20` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.19 scope

The verification target is task-row alignment after title wrapping. Every checkbox must start at the same section row edge, and each title must use the remaining width beside its own checkbox. Long task titles must wrap naturally without forcing later rows progressively to the right or into single-character columns.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 45 passed, 0 failed, and 1 expected skipped test. Kiln TestKit does not render native UI layout, so row alignment requires a real-client check.

### In-game verification

- Open F8 with several personal and shared server tasks, including titles that need two lines.
- Confirm every checkbox is vertically aligned and every title starts at the same horizontal position beside its checkbox.
- Confirm a longer title wraps only by words and uses the normal available title width rather than one character per line.
- Repeat in a local world and on a compatible Ember Tasks server.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.19.kiln` package declares version `0.4.19` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.18 scope

The verification target is inline task creation. Pressing `+` must place a focused title field directly in the corresponding visible task section rather than open a separate new-task window. Enter must create an open task with the `Other` category and `Low` priority; Escape must remove the unfinished field without creating data. Task details and the compact editor must contain no description display or editable description field.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 45 passed, 0 failed, and 1 expected skipped test. Kiln TestKit does not render native UI windows or simulate focus and Enter handling, so inline behavior requires a real-client check.

### In-game verification

- In a local world, expand Personal Tasks and press `+`. Confirm a focused entry appears below the heading. Type a title, press Enter, and confirm the new task has `Other` and `Low` in its details.
- Repeat for World Tasks in a locally hosted world, then for personal-server and permitted shared-server sections on a compatible dedicated server.
- Press `+`, type some text, and press Escape. Confirm the input disappears and no task is created.
- Confirm no new-task window opens. Select a task, choose Edit task, and confirm the compact editor offers only title, category, priority, category management where available, Save changes, and Cancel.
- Confirm the detail window does not show a Description section.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.18.kiln` package declares version `0.4.18` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.17 scope

The verification target is readable, bounded task titles. The initial 50-character limit was superseded by the shared 60-character limit in version 0.4.21. Titles that exceed the available list width must wrap onto an additional row while remaining selectable and preserving their priority colour, completion control, and completed-title strike-through.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 46 passed, 0 failed, and 1 expected skipped test. The suite verifies the 60-character create limit, the historical restore limit, and editing other fields of an unchanged restored legacy title. Kiln TestKit does not render native UI layout, so visual wrapping requires a real-client check.

### In-game verification

- Create a 60-character title in the local F8 editor, then try a 61-character title. Confirm the input and any chat or Server UI path reject or stop the longer title consistently.
- Create a title close to 60 characters that is wider than the list. Confirm it wraps instead of being clipped, remains clickable, and opens the correct details.
- Complete a wrapped task. Confirm its visible title remains priority-coloured and receives the completed strike-through styling.
- Repeat the wrap and completion checks for personal-server and shared-server tasks on a compatible Ember Tasks server.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.17.kiln` package declares version `0.4.17` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.16 scope

The verification target is the borderless scrollable task-list region. The local-task and compatible-server views must no longer draw the nested child-panel frame or leave child-panel padding before the first task control. The list must remain scrollable and the overview must still size safely beside its docked windows.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passed, 0 failed, and 1 expected skipped test. Kiln TestKit does not render native UI layout, so visual placement requires a real-client check.

### In-game verification

- Open F8 in a local world and on a compatible Ember Tasks server. Confirm there is no rectangular frame around the scrollable task list and the arrows, checkboxes, and task titles begin closer to the primary window's left content edge.
- Confirm long personal, shared, and local task collections still scroll normally.
- With the list empty, collapsed, and expanded, confirm automatic overview sizing stays stable and the docked editor and details windows still open normally.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.16.kiln` package declares version `0.4.16` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.15 scope

The verification target is the compact task-list width and editor-detail visibility. The primary window must use Kiln automatic sizing while its task-list region retains a practical fixed height. Opening a new task with `+` while details are closed must open only the editor. If details are already open, the editor must still dock above them without changing their visibility state.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. Kiln TestKit does not measure client window layout, so automatic-size and visibility behavior requires a real-client check.

### In-game verification

- Open F8 with filters collapsed and expanded. Confirm the primary window's width fits its visible content and its task list remains tall enough to scroll.
- Confirm the primary window remains practically aligned with the combined editor-and-detail stack. Record any unwanted vertical resize so the fixed child height can be adjusted.
- Close the details window, press a section's `+`, and confirm only the editor opens. Cancel it and confirm details remain closed.
- Open details by selecting a task, then press `+`. Confirm the editor docks above the already visible details window.
- Close and reopen the whole layout with F8. Confirm the planned window sizes are restored on opening.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.15.kiln` package declares version `0.4.15` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.14 scope

The verification target is the refined detail window. Its title must appear only in the title row, not again in its content. Local and permitted server task details must offer compact game-look primary edit and destructive delete actions. The editor must use compact primary create or save and secondary cancel actions. When the editor closes, its detail window must remain below at the same dock position rather than moving up beside the overview.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. Kiln TestKit does not render native game-look widgets or client window placement, so visual behavior requires a real-client check.

### In-game verification

- Select a local task and a server task. Confirm the detail-window body starts directly with the selected title or empty-state text, without a second `Task Details` heading.
- Confirm `Edit task` uses the compact gold primary action style and `Delete` uses the compact destructive action style. Confirm the actions still edit or delete only the selected allowed task.
- Open a new or existing task. Confirm `Create task` or `Save changes` is compact primary and `Cancel` is compact secondary.
- Close the editor with Cancel, its X, Escape, or successful submit. Confirm the details window remains in the lower right-side position. Open another editor and confirm it reappears directly above those details.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.14.kiln` package declares version `0.4.14` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.13 scope

The verification target is the three-window task layout. F8 must open a compact task-list window and its task-detail window docked on the right. Opening a new or existing task editor must place the editor at the right-side top and dock task details below it. The editor and details together should have approximately the overview window's height. Closing or submitting the editor must return task details to the overview's right side.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. Kiln TestKit does not render, size, or arrange docked client windows, so this layout requires a real-client check.

### In-game verification

- Press F8 in a local world. Confirm the primary window contains filters and task lists only, with task details in a separate window on its right.
- Open the `+` control for a personal task. Confirm the editor is above the details window, both share the right-side width, and their heights together approximately match the list window.
- Cancel, submit, or close the editor with its X. Confirm details move back beside the task list without leaving an empty gap.
- Repeat with a hosted-world task and, on a compatible server, personal-server and permitted shared-server task creation or editing.
- Move the list window and confirm both docked windows follow. Confirm Escape closes the complete layout and F8 restores the list and details together.
- Verify that a smaller viewport still keeps the windows accessible, including Kiln's automatic alternative-side placement where necessary.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.13.kiln` package declares version `0.4.13` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.12 scope

The verification target is the visual distinction for completed tasks. Every completed local, hosted-world, personal-server, and shared-server task must display a thin line across its title. The line must use the task's existing priority color and must not cover the checkbox, prevent selection, or make completed titles unreadable. Reopening a task must remove the line after the authoritative state refresh.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. Kiln TestKit does not render the client overlay or inspect a selectable row's screen rectangle, so strike-through placement requires a real-client check.

### In-game verification

- In a local world, complete and reopen one task for every priority. Confirm only completed titles are struck through and each line matches the title color.
- On a compatible server, repeat this for a personal server task and, when permitted, a shared server task. Confirm the line remains after the server snapshot refresh and disappears after reopening.
- Click a completed title and confirm its detail panel still opens. Toggle its checkbox and confirm the action still succeeds normally.
- Confirm long titles, selected rows, and the task-list scrollbar remain readable and usable.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.12.kiln` package declares version `0.4.12` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.11 scope

The verification target is Ember Tasks' custom mod icon. Kiln must use the transparent parchment-checklist image instead of the generic Kiln mark in the mod list and the task-window title row. The icon must remain recognizable at the small title-row size.

### Automated verification

On 2026-12-20, `sips` confirmed that `mod-icon.png` is a 256 by 256 PNG with an alpha channel. A package inspection confirmed that the file is included at the package root. Kiln TestKit does not render Kiln's mod list or title-row icon, so visual behavior requires a real-client check.

### In-game verification

- Install `ember-tasks-0.4.11.kiln`, restart the game or reload the mod through Kiln, and confirm the Ember Tasks entry shows the parchment-checklist icon.
- Open F8 and the new-task editor. Confirm both title rows use the same icon rather than the Kiln mark.
- Confirm the icon remains clear at title-row size and has no opaque rectangular background.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.11.kiln` package declares version `0.4.11` and contains only `mod-icon.png`, `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.10 scope

The verification target is task-editor placement and its option captions. Category and Priority must appear as muted descriptive labels, while only their drop-down controls are interactive. Opening a new task editor must dock it to the right of the F8 overview. Kiln keeps the pair together when either docked window is moved or resized, subject to the available viewport. Opening the matching `+` control again while an empty editor is already open must restore that editor beside the overview without discarding entered draft values.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. Kiln TestKit does not render, position, dock, or click the client overlay, so all visual and docking behavior requires a real-client check.

### In-game verification

- Open F8 in a local world and create a new personal task. Confirm the editor opens directly on the right of the overview rather than at an independent remembered position.
- Type a title without submitting it, click the same personal `+` again, and confirm the editor returns to the right side while retaining the title and all other entered values.
- Move the overview window and confirm the docked editor follows it. Resize either window and confirm the pair remains usable and within the viewport.
- Repeat the placement and retained-draft check for hosted-world, personal-server, and permitted shared-server `+` controls.
- Confirm Category and Priority captions are muted text only; their selected values and arrow controls remain usable drop-downs.
- Close, reopen, and move the editor with the normal Kiln controls to confirm no task data changes until `Create task` or `Save changes` is pressed.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.10.kiln` package declares version `0.4.10` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.9 scope

The verification target is the scope-aware task editor. The title bar and scope note must make the storage destination clear before a task is created or edited. The title field must show the native `Task title` placeholder while empty when Kiln's game-look widgets are available. Category and priority must share one visual row, and `Create task` or `Save changes` must remain the primary action beside `Cancel`.

### Automated verification

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --no-restore` completed with zero warnings and zero errors. `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore --no-build` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

Kiln TestKit does not render the client overlay or simulate the game-look widget capability. The editor presentation requires a real-client check.

### In-game verification

- Open F8 in a local world. Create one personal task and, when available, one hosted-world task. Confirm the editor title and scope note correctly distinguish the two destinations.
- Connect to a compatible dedicated server as a player permitted to create personal tasks and, when permitted, shared tasks. Open both `+` controls and confirm the titles and notes distinguish personal-server from shared-server storage.
- Confirm an empty title field displays `Task title` and that the text disappears as soon as typing begins. Confirm the fallback field remains usable if the current Kiln runtime does not provide game-look widgets.
- Confirm `Description (optional)` is displayed immediately above the multiline description field. The current Kiln UI exposes no supported multiline placeholder, so the description remains a real multiline field rather than a simulated overlay.
- Confirm category and priority appear side by side, retain their current values while editing, and save to the expected local or server collection.
- Confirm `Create task` or `Save changes`, `Cancel`, the title-bar X, and Escape retain their expected actions. Confirm no task is created or changed after cancellation.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.9.kiln` package declares version `0.4.9` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.8 scope

The verification target is smooth server-task refresh. After completing or reopening a personal or shared server task through F8, the previous confirmed list must remain visible until the new server-authoritative snapshot replaces it. The connection must still clear the view on disconnect.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### In-game verification

- On a compatible server, repeatedly complete and reopen a personal task and a permitted shared task through F8. Confirm the task list does not disappear, show an empty state, or visibly reload between actions.
- Confirm the server-confirmed status still appears shortly after each click and persists after closing and reopening F8.
- Leave the server and confirm that the remote snapshot still disappears and local tasks return.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.8.kiln` package declares version `0.4.8` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.7 scope

The verification target is the compact round checkbox presentation. Local and remote task rows must retain their existing completion behavior while the checkbox uses a smaller rounded native Kiln frame.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### In-game verification

- Open F8 in a local world and on a compatible remote server. Confirm checkboxes are visibly smaller and round, remain easy to click, and do not overlap task titles.
- Complete and reopen one personal task and, when permitted, one shared task. Confirm the normal refresh and persistence behavior remains unchanged.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.7.kiln` package declares version `0.4.7` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.6 scope

The verification target is the compact task-list presentation and the separate shared-completion permission. Every local and remote task row must show only its checkbox, when permitted, and its color-coded title. Status, category, and written priority remain in the detail panel after selection. On a compatible server, a player with shared-view and shared-completion permission but without shared-management permission may complete or reopen shared tasks, but cannot create, edit, or delete them.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check. The command test verifies that a non-administrator can complete and reopen a shared task but cannot create or delete one.

### In-game verification

- In a local world, confirm every personal and world task row contains no status, category, or priority metadata line. Confirm low, normal, and high titles render green, yellow, and red respectively and that selecting one still shows its status, category, and written priority in the detail panel.
- On a dedicated server, repeat the compact-row check for personal-server and shared-server tasks.
- Join as a non-administrator. Confirm the capability log reports `complete-shared=True; manage-shared=False`, shared checkboxes appear, and the `+`, edit, and delete controls remain absent. Complete and reopen one shared task through F8 and confirm the refreshed state persists.
- Confirm `/todo shared done <title>` and `/todo shared undo <title>` work for that non-administrator, while `/todo shared add <title>` and `/todo shared delete <title>` are refused.
- Open the Kiln Server window as the same player. Confirm it offers completion and reopening for shared tasks but no shared create or delete action.

### In-game result

The project owner verified the compact task rows, priority-title colors, and shared-task completion behavior in a real game session. Shared task completion works for a non-administrator while shared task creation, editing, and deletion remain restricted. The local-host `/todo add` behavior remains intentionally deferred because that server command has no authenticated SteamID64 in that runtime; local personal tasks continue to work through F8.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.6.kiln` package declares version `0.4.6` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.5 scope

The verification target is scope selection by runtime and delayed permission availability. In single-player and locally hosted worlds, F8 must show local personal tasks and hosted-world tasks, never server snapshot sections. On a remote compatible server, the server scopes must remain active and a shared-task administrator must eventually receive shared mutation controls after the capability refresh. A non-administrator must not receive shared mutation controls.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Start a single-player or locally hosted world. Confirm F8 shows personal local tasks and world tasks, and that creating either through the appropriate local UI works.
- Connect to the dedicated server as a shared-task administrator. Confirm the Ember Tasks log eventually reports `manage-shared=True`, then verify shared `+`, checkbox, edit, and delete controls appear.
- Connect as a non-administrator. Confirm the capability log reports `manage-shared=False` and shared tasks remain visible without shared mutation controls.
- Confirm `/todo` remains a server-only interface: in a local world its personal-server command can refuse when no authenticated SteamID64 is available, while local personal tasks remain available through F8.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.5.kiln` package declares version `0.4.5` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.4 scope

The verification target is the connection-time permission refresh and the server task editor. On an administrator account, the F8 window must show shared task controls after the initial snapshot and capability refresh. On a non-administrator account, those controls must remain absent even though shared tasks stay visible. The personal and shared `+` controls must keep the editor open until the player closes it or submits an action.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.4 package on the dedicated test server and Ember Tasks client, then reconnect after the server has loaded the package.
- As a shared-task administrator, confirm `+`, checkboxes, and detail-panel edit/delete controls appear in both the personal and shared sections after opening F8.
- As a non-administrator with shared-view permission, confirm shared tasks remain visible but all shared mutation controls are absent.
- Use `+` in each permitted section and confirm the editor remains visible, creates the task after submission, and closes only after the request is sent or the player closes it.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.4.kiln` package declares version `0.4.4` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.3 scope

The verification target is server-authoritative task actions and refresh propagation. The `F8` window must expose only the actions allowed by the server capability reply and current permission checks. A request must never identify a personal owner. After a successful mutation through the F8 window, `/todo`, or ServerUi, eligible Ember Tasks clients must receive a data-free notice and retrieve a fresh permission-filtered snapshot. Local tasks remain hidden during the compatible connection and must remain unchanged on disk.

### Automated verification

The offline Kiln TestKit harness verifies the versioned mod lifecycle, task-domain validation, storage behavior, command permissions, snapshot paging, and that a persisted personal-server mutation raises the owner-scoped change event. It does not simulate an interactive network pair, Kiln UI rendering, or multi-client propagation.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 43 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.3 package on a dedicated test server and on a Kiln client with Ember Tasks. Create at least one personal and one shared server task before connecting.
- Open `F8`. Confirm personal tasks have `+`, completion checkboxes, and detail-panel edit/delete controls. Confirm shared tasks show the same controls only to an account with `ember-tasks.todo.shared.manage`.
- Create, edit, complete, reopen, and delete one personal task through F8. Confirm each change appears immediately after the refreshed snapshot, persists after reconnecting, and matches `/todo all` and Kiln ServerUi.
- As a shared-task administrator, repeat the actions for a shared task. As a non-administrator, confirm that shared controls are absent and a crafted client request is refused by the server.
- While F8 is open, create or change a task with `/todo` and then with ServerUi. Confirm the F8 window refreshes without reconnecting. With a second Ember Tasks client, confirm shared changes refresh for both clients while personal changes refresh only for the owner.
- Confirm that leaving the server restores unchanged local tasks and that the log contains no Ember Tasks errors or faults.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.3.kiln` package declares version `0.4.3` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.2 scope

The verification target is the unified client task window on a compatible Ember Tasks server. The standard `F8` window must replace local and hosted-world sections with separate read-only personal-server and shared-server snapshot sections. It must clearly show loading, connected, and unavailable states without modifying, moving, or transmitting local tasks. The existing server snapshot protocol remains the sole data source; client-side server mutations are deferred to version 0.4.3.

### Automated verification

The offline Kiln TestKit harness verifies the versioned mod lifecycle and the existing task, storage, permission, and snapshot-paging coverage. It does not render Kiln UI or simulate a connected client/server pair, so the unified client view requires a real-game check.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 42 passing tests, zero failures, and one expected skipped TestKit harness check.

### Remaining in-game verification

- Install the same 0.4.2 package on a dedicated test server and on a Kiln client with Ember Tasks, then join after creating at least one personal and one shared server task.
- Open the standard window with `F8`. A player who previously remapped the binding must reset the Ember Tasks binding in Kiln's key-binding menu before `F8` becomes active.
- Confirm that the window shows `Personal Server Tasks` and permitted `Shared Server Tasks`, can select their details, and contains no local task sections, task creation controls, completion checkboxes, edit controls, or delete controls.
- Confirm that the connection status first reports loading and then read-only server tasks. Check that a server with capability discovery but without the snapshot protocol shows the unavailable state without a client error.
- Leave the compatible server and open the window again. Confirm that the original local tasks return unchanged. Confirm the Ember Tasks log reports no errors or faults during the transition.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.2.kiln` package declares version `0.4.2` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

## Version 0.4.1 scope

The verification target is read-only retrieval of server task snapshots. The server must derive the personal collection owner only from the requester's authenticated player entity and current SteamID64, and must return shared tasks only when shared-view permission is granted. The client must clear any snapshot after disconnecting and ignore a reply that does not match its current request identifier. The normal `Alt+Q` window must remain unchanged in this version.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 42 passing tests, zero failures, and one expected skipped TestKit harness check.

The offline Kiln TestKit harness does not simulate a client/server network pair. The added unit tests cover snapshot field mapping and bounded paging, while a real connection must verify the network exchange itself.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.1.kiln` package declares version `0.4.1` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- Install the same 0.4.1 package on a dedicated test server and a Kiln client, then join after creating a personal and a shared task through `/todo` or ServerUi.
- Confirm the client log contains `Ember Tasks received a server task snapshot: personal=<count>, shared=<count>.` with the expected counts and no Ember Tasks errors or faults.
- Join with an account that lacks shared-view permission and confirm the log reports `shared=0`; its snapshot must not expose shared task titles or descriptions.
- Leave the server and reconnect. Confirm that one fresh snapshot is reported for the new connection and no old task view persists.

## Version 0.4.0 scope

The verification target is optional compatible-server discovery only. When a client and server both run Ember Tasks with protocol version `1`, the client may receive capability flags derived from its authenticated server-side permissions. A server without Ember Tasks, a server with another protocol version, or a disconnected session must leave no discovery reply. This version must not retrieve tasks, alter the `Alt+Q` task view, or transmit local task data.

### Automated verification

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 40 passing tests, zero failures, and one expected skipped TestKit harness check.

Kiln TestKit's offline harness does not simulate a client/server network pair. The test run verifies the versioned mod lifecycle only; a real connected-client test remains required for the protocol handshake.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.4.0.kiln` package declares version `0.4.0` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- Install the same 0.4.0 package on a dedicated test server and a Kiln client, then join and confirm the client log contains `Ember Tasks discovered a compatible server.` without Ember Tasks errors or faults.
- Repeat with a server without Ember Tasks and with a client that lacks Ember Tasks. Both situations must remain usable and must not require either side to install the mod.
- Join with an account that lacks shared management permission and confirm discovery does not grant any server operation. Capability responses are not yet shown in `Alt+Q`; server authority remains exercised through `/todo` and ServerUi.

### Recorded client-server discovery test

On 2026-12-20, the project owner reported a successful 0.4.0 client connection to a compatible dedicated server. The client log showed both `Ember Tasks discovered a compatible server.` and the transition to `remote-client` with `connected-kiln-server=True`. Ember Tasks reported no faults during the observed session. This confirms the initial compatible-server handshake, not task retrieval or mixed-version behavior.

## Version 0.3.7 scope

The verification target is the Kiln ServerUi window for server-owned tasks. A player with Kiln but without the Ember Tasks client mod must be able to find the `Ember Tasks` entry under `Kiln menu > Server` after joining a compatible server. The window must isolate personal server tasks by verified player identity, expose shared tasks according to permissions, and revalidate every submitted action on the server.

### Automated verification

Kiln TestKit verifies mod loading and the versioned runtime diagnostic, but it does not simulate the interactive ServerUi transport or a real client menu. The server-window behavior therefore requires a dedicated-server and Kiln-client check.

On 2026-12-20, `dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore` completed with 40 passing tests, zero failures, and one expected skipped TestKit harness check.

### Local build and package result

On 2026-12-20, `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore` completed with zero warnings and zero errors. The inspected `ember-tasks-0.3.7.kiln` package declares version `0.3.7` and contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.

### Remaining in-game verification

- On a dedicated server with Ember Tasks, join using Kiln without the Ember Tasks client mod and open `Kiln menu > Server > Ember Tasks`.
- Create, complete, reopen, and delete a personal server task. Rejoin the server and verify the task collection persisted for that player only.
- As a non-administrator, verify shared tasks can be viewed but shared controls are absent. As an administrator, create, complete, reopen, and delete a shared task.
- Confirm a player without the personal or shared-view permission cannot see or submit to the window.
- Confirm server logs show no Ember Tasks errors or faults during the interactions.

### Recorded server-window test

The project owner reported a successful real server-window test on 2026-12-20. The `Ember Tasks` entry opened through the Kiln server menu on the dedicated-server connection. The remaining checklist above records the explicit permission and client-installation cases that should be repeated when additional test accounts are available.

## Version 0.3.3 scope

The verification target is the client task-window redesign. Personal and locally hosted world tasks must remain in separate sections; selecting either must show the correct detail panel and route its actions to the correct storage scope. The separate task editor must create and edit only in the scope that opened it. Escape must close both the overview and editor windows without changing task data.

### Automated verification

The existing Kiln TestKit mod-load test verifies the mod lifecycle only. Kiln TestKit does not simulate the client overlay, interactive keyboard input, or rendering for this window; those checks require a real client.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- Open the window with `Alt+Q`, select personal and hosted-world tasks, and verify the matching details appear on the right.
- Create and edit tasks through each `New task` button and confirm they remain in their intended scope after restarting.
- Verify high, normal, and low priority rows remain readable without relying only on their background accents.
- Verify Escape closes the overview and the separate task editor without changing task data.

## Version 0.3.2 scope

The verification target is safe title-based chat selection. Task listings must not expose GUIDs. A case-insensitive title search must change a task only when it returns exactly one matching task; a multiple-match response must leave every task unchanged. The edit, category, and priority commands must parse their task search and new value through the documented ` | ` separator.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- The command test verifies GUID-free task lists, title-based completion, title-based editing, category and priority changes, safe multiple-match refusal, personal-task isolation, and shared-task permissions.
- The test run reported forty passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- On a dedicated test server, create similarly named tasks and verify that an ambiguous title search changes nothing and displays helpful matches.
- Verify title-based personal and shared task operations with a vanilla client.
- Kiln's official live suggestion callback supplies one word at a time; it is not used for full multi-word task titles in this version.

## Version 0.3.1 scope

The verification target is command authentication and permission boundaries. `/todo` must derive a personal collection only from the authenticated command source, use the source's SteamID64, and reject shared-task mutation without the shared-management permission. Chat commands remain the only player-facing server interface in this version.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, category, configuration, server identity, PlayerData isolation, command permission, and mod-load tests passed.
- The command test verifies personal task creation and listing for an authenticated player, that a second player cannot view the first player's task, that a non-administrator cannot create a shared task, and that an administrator can create one which another player can view.
- The test run reported forty passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.3.1`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The generated package was inspected successfully after the build.

### Remaining in-game verification

- On a dedicated test server, run `/todo help`, create and edit personal tasks, then restart the server and verify persistence.
- Join with a non-administrator and verify `/todo shared list` works while `/todo shared add <title>` is refused.
- Test the same commands with a vanilla client and confirm ordinary chat output and command replies remain usable.

## Version 0.3.0 scope

The verification target is the durable server-side storage boundary. Personal server tasks are stored in Kiln `PlayerData` under the verified SteamID64 of their owner and current world. Shared tasks remain in the existing `WorldData` collection. Neither collection reads client-local files, and no command, ServerUi, client network protocol, or player-facing permission operation exists in this version.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, category, configuration, server identity, PlayerData isolation, and mod-load tests passed.
- The PlayerData test stores a personal task for one SteamID64 and verifies that another SteamID64 receives an empty, separate collection.
- The test run reported thirty-nine passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Pending dedicated-server verification

- Install the 0.3.0 package on a dedicated test server and verify a clean load with no Ember Tasks errors.
- Create a personal server task through `/todo`, restart the server, and verify that it remains available only to the same Steam account.
- Verify that shared world tasks remain after a dedicated-server restart and do not expose personal PlayerData.

Version 0.3.0 itself had no user-facing server operation; version 0.3.1 now provides `/todo` so these real-server checks can be performed.

## Version 0.2.3 scope

The verification target is safe custom-category storage. Schema-one documents must map every prior numeric built-in category to its permanent identifier, while schema-two documents keep custom category identifiers and names in their owning local or hosted-world scope. Renaming must preserve the identifier used by tasks; deletion must fail while a task still references the category. This version does not add remote-server category access or synchronization.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Task, storage, configuration, and mod-load tests passed.
- Migration, custom-category persistence, rename stability, deletion protection, duplicate-name validation, and failed-write recovery are covered by automated tests.
- The test run reported thirty-six passed tests, zero failures, and one expected skipped KilnTestSuite placeholder.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack --no-restore
```

- The generated manifest declares version `0.2.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- The package archive was inspected successfully after the build.

### In-game verification

On 2026-12-19, the project owner verified version 0.2.3 in a real client:

- A local custom category can be created, assigned to a task, and retained after restarting the game.
- Renaming a custom category updates the existing task display without losing its category reference.
- A custom category that still has a task cannot be deleted; it can be deleted after the task is reassigned or removed.
- Hosted-world categories remain separate from private local categories and persist with their hosted world.

## Version 0.2.2 scope

The verification target is the client-window behavior when hosted-world storage is unavailable. The UI must hide the hosted-world selector in the main menu and on a joined client, while preserving the selector and world-task behavior for a locally hosted world. This version does not add network communication or modify stored task documents.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Existing task, persistence, configuration, and mod-load tests passed with the 0.2.2 UI lifecycle.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### In-game verification

The project owner connected a client with Ember Tasks 0.2.2 to a dedicated server started with `KILN_DISABLE=1`, so the server ran without Kiln or Ember Tasks. Local tasks remained usable.

### Remaining in-game verification

- In a locally hosted world, open the window and verify that `Local tasks` and `World tasks` remain selectable.
- Leave that hosted world and verify that the selector disappears without changing private local tasks.

## Version 0.2.1 scope

The verification target is the separation between private local tasks and host-world tasks. `WorldTaskService` activates only from Kiln's `WorldLoadedEvent`, accesses `WorldData` only on the server tick, and exposes immutable task snapshots to the client window. Remote clients must never receive a world-task view or local task data.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Existing task, persistence, configuration, and mod-load tests passed with the 0.2.1 lifecycle registration.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.1`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### In-game verification

The project owner verified the following scenarios with version 0.2.1 on 2026-12-19:

- A locally hosted world can select `World tasks`, create tasks, and retain them when that world is reopened.
- A second world has a separate world-task collection while private local tasks remain unchanged.
- Leaving a hosted world for a dedicated server falls back to `Local tasks`.
- A connected client can see `World tasks` in the scope selector but cannot select or modify it.
- The dedicated-server test did not receive or synchronize local task data.

`World tasks` remains visible but unavailable for a connected client so the scope boundary is explicit. It will become selectable only when later server-side access and synchronization work exists.

## Version 0.2.0 scope

The verification target is the client-only local task window integration. The window reads local task snapshots, posts mutations to the client main thread, and uses the existing local persistence path. Rendering, input, Kiln key-binding conflict behavior, and local file placement require a real client test.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- A storage-coordinator test verified that a failed write restores the last successfully persisted task snapshot.
- Existing model, operation, storage, configuration, and mod-load tests also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-nine passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.2.0`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### Pending verification

- The owner verified the window, task actions, and `Alt+Q` remapping in a real client.
- Restart the client and verify local task persistence, one-backup behavior, and remembered window placement when testing future changes.
- Confirm that a connected dedicated server receives no local task data.

## Version 0.1.3 scope

The verification target is separated Kiln configuration registration, the runtime-diagnostic switch defaults, and English locale packaging. Configuration-file editing and locale lookup require a real Kiln runtime and are not represented by the offline harness.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Two configuration test cases verified the default runtime-diagnostic setting for the client and server models.
- The existing mod-load test verified that both Kiln configuration registrations succeed in Kiln TestKit's offline harness.
- Twenty-six existing tests also passed; one generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-eight passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.1.3`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The `.kiln` package contains only `kiln.mod.json`, `EmberTasks.dll`, and `locales/en.json`.
- Package integrity verification passed for the `.kiln` archive.

### Pending verification

- In-game client and dedicated-server tests that edit `EnableRuntimeDiagnostics` and confirm the matching logs change.
- In-game locale lookup and English fallback behavior after visible Ember Tasks text exists.

## Version 0.1.2 scope

The verification target is the durable storage foundation. Local task documents use schema version 1, preserve task validation during restore, replace files safely, and retain one previous document as a fixed backup. Kiln world storage is limited to a capability- and readiness-guarded adapter because no in-game task entry point exists yet.

### Automated test result

On 2026-12-19, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Six storage test cases verified local round trips, one-backup retention, corrupt-data protection, unsupported-schema protection, safe coordinator activation, and overwrite prevention after an invalid load.
- Ten task-model test cases, nine task-operation test cases, and one mod-load test also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty-six passed tests, zero failures, and one expected skip.

### Local build and package result

On 2026-12-19, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

- The generated manifest declares version `0.1.2`, `side: both`, `clients: none`, `apiVersion: 0.2.64`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.

### Pending verification

- Real-world verification of the `WorldData` adapter on a dedicated server and a locally hosted world.
- In-game task creation and local-file behavior. Version 0.1.2 has no user-facing entry point and therefore creates no task data during normal gameplay.

## Version 0.0.2 scope

The verification target is successful restore, compilation, manifest generation, package creation, and runtime diagnostic logging.

## Version 0.0.3 scope

The verification target is the architectural separation, Kiln TestKit loading, runtime diagnostic logging, manifest license metadata, compilation, and package creation. No task-management behavior exists or is tested in this version.

### Automated test result

On 2026-12-17, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

- One test loaded Ember Tasks through Kiln TestKit's offline harness and verified the 0.0.3 runtime diagnostic.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported zero failures.

### Local build and package result

On 2026-12-17, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.0.3`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

## Version 0.1.1 scope

The verification target is framework-independent in-memory task operations. Persistence, scope, ownership, permissions, networking, commands, and user interfaces are outside this version.

### Automated test result

On 2026-12-18, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Nine task-operation test cases verified creation, editing, no-op edits, completion, reopening, deletion, queries, events, and timestamp ordering.
- Ten task-model test cases and one existing mod-load test also passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported twenty passed tests and zero failures.

### Pending verification

- In-game verification after the version update. The in-memory task operations have no user-facing entry point yet.

### Continuous integration follow-up

The first GitHub Actions run for version 0.1.1 failed during package restore because the test-project restore did not explicitly select the project NuGet configuration. Build, test, and package steps were skipped.

The workflow now restores the test project with `NuGet.Config`. On 2026-12-19, the corrected three-step CI sequence was reproduced with a fresh temporary package cache:

```sh
dotnet restore tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configfile NuGet.Config
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

The local reproduction restored both projects, built and packaged successfully with zero warnings and zero errors, and reported twenty passed tests with one expected skip.

GitHub Actions run `50481694767` completed successfully on 2026-12-19. Package restore, Release build and packaging, automated tests, and package upload all succeeded. The `ember-tasks-package` artifact is 24,205 bytes and is available until 2027-03-19.

### Local build and package result

On 2026-12-18, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.1.1`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

### Pending verification

- In-game verification after the diagnostic-only refactoring.

## Version 0.1.0 scope

The verification target is the framework-independent task model and its validation. Task operations, persistence, scope, networking, and user interfaces are outside this version.

### Automated test result

On 2026-12-18, the following command passed:

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release --no-restore
```

- Ten task-model test cases verified identifiers, initial metadata, UTC timestamp normalization, text limits, and enum validation.
- One existing mod-load test passed.
- One generated KilnTestSuite placeholder was skipped because the mod does not yet define an in-server `[KilnTest]` method.
- The test run reported eleven passed tests and zero failures.

### Pending verification

- GitHub Actions verification for version 0.1.0.
- In-game verification after the version update. The task model itself has no in-game behavior to observe.

### Local build and package result

On 2026-12-18, the following command passed with zero compiler warnings and zero errors:

```sh
dotnet build EmberTasks.csproj --configuration Release --no-restore --target:KilnPack
```

- The generated manifest declares version `0.1.0`, `side: both`, `clients: none`, and `license: MIT`.
- The official Kiln manifest validator reported zero errors, zero warnings, and zero informational findings.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

## Local build and package results

### Version 0.0.2

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares version `0.0.2`, `side: both`, and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

### Version 0.0.1

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares `side: both` and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

No automated behavior tests are defined for version 0.0.1, so no unit-test suite was run.

## Continuous integration results

The GitHub Actions `Build` workflow completed successfully for commit `7ec8db0527307d160f8827e51179dc19b60dbca3` on 2026-12-16.

- Source checkout, .NET setup, package restore, Release build, and Kiln packaging completed successfully.
- The package upload completed successfully.
- The workflow artifact is named `ember-tasks-package`, is 4,903 bytes, and remains available until 2027-03-16.
- The workflow run is available at https://github.com/m4tt-i/ember-tasks/actions/runs/49891111278.

## Automated checks

GitHub Actions builds the project in Release configuration and runs the Kiln packaging target. The resulting packages are uploaded as workflow artifacts.

## In-game verification for version 0.0.1

### Dedicated server

A dedicated server test with Kiln 0.2.0-dev.33.8 passed.

- The server staged `ember-tasks.kiln` as version 0.0.1 and removed the previous `ember-tasks-server.kiln` package.
- The mod logged `Ember Tasks 0.0.1 initialized.` during startup.
- Kiln reported that `ember-tasks` loaded successfully in 35.0 ms.
- The server reported three loaded mods, zero failed mods, and zero skipped mods.
- Runtime statistics reported zero faults for Ember Tasks.
- A Kiln client without Ember Tasks joined successfully. Kiln logged that the server mod was missing on that client; this is expected because the manifest declares `clients: none`.

### Local single-player world

A local single-player test with Ember Tasks activated passed. The game recognized and loaded the mod.

### Pending in-game tests

- Locally hosted cooperative world behavior.
- Client-side behavior when the same Ember Tasks package is installed on a client and on a dedicated server.
- Runtime detection and capability behavior, planned for version 0.0.2.

## In-game verification for version 0.0.2

### Dedicated server

A dedicated server test with Kiln 0.2.0-dev.33.8 passed.

- The server loaded Ember Tasks 0.0.2 without errors.
- The diagnostic reported `dedicated-server`, an available network transport, and no connection to an upstream Kiln server.
- Kiln reported three loaded mods, zero failed mods, and zero skipped mods.
- Runtime statistics reported zero faults for Ember Tasks.

### Client connected to the dedicated server

A client test with the same Ember Tasks 0.0.2 package activated passed.

- The client loaded Ember Tasks in the main menu and reported the `client` runtime context.
- After joining the dedicated server, the client reported `remote-client`, `in-game=True`, an available network transport, and a connected Kiln server.
- The dedicated server handshake reported one client mod and no Ember Tasks mismatch warning.
- Runtime statistics reported zero faults on both client and server.

### Local single-player world

A local single-player test with Ember Tasks 0.0.2 activated passed. The diagnostic reported `local-host` with `in-game=True`.

### Pending in-game tests

- Locally hosted cooperative-world behavior.
- Shutdown diagnostic logging.
- A runtime where the required client or network service is unavailable.

## Manual build command

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```
