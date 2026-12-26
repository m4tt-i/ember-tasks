# Handover

As of 2026-12-26. Start with [AGENTS.md](../AGENTS.md); load further details only as a task requires.

- **Repository:** `development/` is the Git root; branch `main`, remote `m4tt-i/ember-tasks`. Recheck the Git status and remote state before working. There is no blanket approval to push or release.
- **Working state:** 0.7.4 (including 0.7.2 and 0.7.3) is committed to `main`. 0.7.1 is the last version confirmed on Nexus Mods; there is no confirmed GitHub release.
- **0.7.4:** Priority and `Open only` filters in F8 (`Core/Tasks/TaskListFilter.cs`), HUD priority settings (`Kiln/Runtime/ClientSettings.cs`), and LS+RS on a controller opens F8. The owner reported that it works in the game for now. [Test points](TESTING.md#version-074-scope).
- **0.7.3:** Y on a controller ticks the selected task in F8; holding it closes the window.
- **0.7.2:** The HUD groups pinned tasks by list.
- **0.7.1:** Tick off pinned tasks on the HUD with the mouse while a key is held. The owner used it in the game. [Test points](TESTING.md#version-071-scope).
- **0.7.0:** HUD panel for pinned tasks (`Kiln/Ui/PinnedTasksHud.cs`, `Core/Storage/PinnedTaskStore.cs`). The owner tested it in the game successfully.
- **0.6.1:** Single-field edits, specific refusal reasons, Normal as the default priority, tolerance for a clock set back, and a limit of 200 personal tasks per player and server. [Changelog](../CHANGELOG.md).
- **0.6.0:** Parchment appearance for F8 (`Kiln/Ui/ParchmentStyle.cs`, `icons/parchment.png`, supplied by the owner). The owner confirmed the first version in the game on a compatible server. A follow-up added bundled fonts, new priority colours, a legend, and measured wrapping.
- **0.5.1:** F8 delete control without confirmation, visible errors, protected over-long titles, complete server-task lists, repeated unanswered requests, and the correct version in logs. [Changelog](../CHANGELOG.md).
- **0.5.0:** Kiln SDK/TestKit/runtime `0.2.0-dev.33.27` or later; authority-only Community Library handshake and a separate internal probe; no task data or write access. [API](API.md), [Kiln](KILN.md).
- **Verification:** On 2026-12-26, the 0.7.1 build and packaging succeeded locally and on [GitHub Actions](https://github.com/m4tt-i/ember-tasks/actions/runs/51964018703); TestKit reported 91 passed, 0 failed, 1 skipped. GitHub Actions [succeeded for 0.5.1](https://github.com/m4tt-i/ember-tasks/actions/runs/51950957532); the `Build` workflow [succeeded for 0.5.0](https://github.com/m4tt-i/ember-tasks/actions/runs/51577292388). A first session on the owner's dedicated server succeeded; multiple simultaneous players are not confirmed. [Test log](TESTING.md).
- **Next steps:** Improve the controller controls; the owner has not yet named the specific problems. Work through the [in-game test checklist](TESTING.md#in-game-test-checklist) on a separate test world or test server and record the results. Extend the API only after a privacy and permission design; do not publish without approval.
- **Publication:** On 2026-12-26, the public [Nexus page](https://www.nexusmods.com/enshrouded/mods/550) was updated to version 0.7.1 through the manually started [Nexus workflow](DEVELOPMENT.md#publishing-to-nexus-mods) ([run](https://github.com/m4tt-i/ember-tasks/actions/runs/51964135838)). Each upload needs the owner's approval. The GitHub release status has not been verified. Do not infer a release from local artifacts.
- **Working environment:** According to the user, the separate Ember Flow project was deleted. The historical roadmap in the parent folder is outside the repository; [docs/ROADMAP.md](ROADMAP.md) contains the main goals within the repository.
- **Handover limits:** A new remote session can only pick up information from the pushed state. When updating this document, compare it with the actual Git and verification state again.
