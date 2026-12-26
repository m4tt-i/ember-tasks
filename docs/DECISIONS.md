# Decision Log

Dates describe states evidenced by commits or conversations, not decision times invented afterwards.

- **2026-12-16 to 2026-12-19:** Redevelop as a universal mod; separate Core from Kiln adapters. Local data stays private, and server data belongs to the respective world or authenticated players. Use local JSON with exactly one replaceable backup; do not overwrite inconsistent documents.
- **2026-12-19:** Hide local PC tasks on compatible servers; personal server tasks remain useful and server-bound. Local tasks remain available on servers without the mod. GUIDs stay internal; `/todo` finds unique titles instead of requiring long IDs.
- **2026-12-20:** Regular players with permission may complete and reopen shared tasks; management remains reserved for admins by default. The server checks every action. A snapshot refresh keeps the last confirmed view to reduce flickering.
- **2026-12-20:** Automatic window width and separate detail/editor windows were dropped in favor of a stable width and direct list interaction: double-click for titles, inline entry for new tasks, and a marker for priority. Categories and descriptions remain in the data model; hiding them in the UI is not a data migration.
- **2026-12-22:** Introduce 0.5.0 as a small Community Library handshake without task data or mutation, plus a separate probe consumer. SDK 33.8 blocked providers with Kiln services; moved to 33.27 after user approval. API extensions require a separate scope/permission design and real tests.
- **2026-12-24:** The user removed Ember Flow locally. Agent knowledge belongs in the actual Git repository. Documentation was initially set to German, with code and configuration in English.
- **2026-12-24 (supersedes the documentation language above):** All files, including documentation, are written in English; conversation with the project owner is in German. The existing German documents were translated.
- **2026-12-26:** The F8 delete control works without a confirmation, as requested by the project owner. The server window keeps its existing confirmation.
- **2026-12-26:** The owner chose a parchment look for F8 and supplied the picture. The window has a fixed size because stretching would distort the torn edges. The HUD follows later.
- **2026-12-26:** The owner approved Normal as the default priority and a limit of 200 personal server tasks per player. Existing larger lists are never cut.
- **2026-12-26:** Pins belong to the player's computer, not to a task. This keeps the server protocol unchanged and lets players pin shared tasks they may not edit. Kiln's own HUD page handles moving and resizing, so Ember Tasks has no separate settings for it.
- **2026-12-26:** The owner asked for a direct way to show or hide the HUD: a checkbox in F8, backed by a client setting, and a key without a default.
- **2026-12-26:** The owner confirmed that the parchment picture was generated with ChatGPT. The README states this.
- **2026-12-26:** The owner chose holding `^` over key-only controls for ticking off tasks on the HUD. The binding is `Backquote`, the key left of `1` on every layout, which the consulted key lists for the game do not mention.
- **2026-12-26:** With a controller, the HUD only displays pinned tasks. The pointer key therefore has no default controller button.
- **2026-12-26 (supersedes the earlier F8 design without filters):** The owner asked for filters in F8. The priority names at the bottom double as filter buttons, so no further control row is needed. Filtered lists keep a changed task until F8 is reopened, so that a mistake can be corrected.
- **2026-12-26:** LS+RS is the default controller combination for opening F8. The [1.0 controls list](https://allthings.how/enshrouded-1-0-controls-and-default-keybinds/) assigns every single button and does not list this pair. A held button still reaches the game, so LB (removes building pieces), RB (item wheel), and RT (attack, building) were ruled out.

Detailed changes over time: [CHANGELOG.md](../CHANGELOG.md); test evidence: [TESTING.md](TESTING.md).
