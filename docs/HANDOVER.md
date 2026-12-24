# Handover

As of 2026-12-24. Start with [AGENTS.md](../AGENTS.md); load further details only as a task requires.

- **Repository:** `development/` is the Git root; branch `main`, remote `m4tt-i/ember-tasks`. Recheck the Git status and remote state before working. There is no blanket approval to push or release.
- **Working state:** 0.5.0 was committed and pushed as `36b91d8`; a later documentation-only commit converted all documentation to English and added the in-game test checklist.
- **0.5.0:** Kiln SDK/TestKit/runtime `0.2.0-dev.33.27` or later; authority-only Community Library handshake and a separate internal probe; no task data or write access. [API](API.md), [Kiln](KILN.md).
- **Verification:** On 2026-12-22, the local build and packaging succeeded; TestKit reported 47 passed, 0 failed, 1 skipped; the probe called the provider successfully from separate TestKit mod folders. The GitHub Actions `Build` workflow [succeeded for `36b91d8`](https://github.com/m4tt-i/ember-tasks/actions/runs/51577292388) on 2026-12-24. The real game, a real server, and multiplayer synchronization are not confirmed for 0.5.0. [Test log](TESTING.md).
- **Next steps:** Work through the [0.5.0 in-game test checklist](TESTING.md#in-game-test-checklist) on a separate test world or test server and record the results. Extend the API only after a privacy and permission design; do not publish without approval.
- **Publication:** The user reported a Nexus presence; the published package version and GitHub release status have not been independently verified here. Nexus: `https://www.nexusmods.com/enshrouded/mods/550`. Do not infer a release from local artifacts.
- **Working environment:** According to the user, the separate Ember Flow project was deleted. The historical roadmap in the parent folder is outside the repository; [docs/ROADMAP.md](ROADMAP.md) contains the main goals within the repository.
- **Handover limits:** A new remote session can only pick up information from the pushed state. When updating this document, compare it with the actual Git and verification state again.
