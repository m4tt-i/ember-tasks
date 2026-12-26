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

Detailed changes over time: [CHANGELOG.md](../CHANGELOG.md); test evidence: [TESTING.md](TESTING.md).
