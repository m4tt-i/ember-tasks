# Übergabe

Stand: 24.12.2026. Einstieg: [AGENTS.md](../AGENTS.md); weitere Details nur aufgabenbezogen laden.

- **Repository:** `development/` ist die Git-Wurzel; `main`, Remote `m4tt-i/ember-tasks`. Vor der 0.5.0-Arbeit war `9df61b0` (0.4.23) der letzte beobachtete gepushte Commit. Git-Status und Remote-Stand vor Arbeit erneut prüfen. Kein pauschales Push- oder Release-Mandat.
- **Arbeitsstand:** 0.5.0 war am 24.12.2026 bei Erstellung dieser Übergabe lokal uncommitted; der tatsächliche Stand nach zwischenzeitlichen Commits und Pushes ist per Git zu prüfen. `docs/FUTURE_IDEAS.md` war zuvor unversioniert und ist bewusst erhalten.
- **0.5.0:** Kiln SDK/TestKit/Runtime mindestens `0.2.0-dev.33.27`; authority-only Community-Library-Handshake und separate interne Probe; keine Taskdaten oder Schreibzugriffe. [API](API.md), [Kiln](KILN.md).
- **Verifikation:** Am 22.12.2026 lokaler Build/Paket erfolgreich; TestKit 47 bestanden, 0 fehlgeschlagen, 1 übersprungen; Probe rief den Provider in getrennten TestKit-Modordnern erfolgreich auf. Echtes Spiel/Server mit 0.5.0 und Mehrspieler-Synchronisation sind für diese Version nicht bestätigt. [Testprotokoll](TESTING.md).
- **Nächste Schritte:** 0.5.0 auf separater Testwelt bzw. Testserver mit passendem Kiln prüfen, bestehende Daten/UI/Chat und optional Probe-Log `flags=1` verifizieren; Ergebnisse dokumentieren. Weitere API erst nach Privacy-/Berechtigungsentwurf; keine Veröffentlichung ohne Freigabe.
- **Veröffentlichung:** Nutzer berichtete über Nexus-Präsenz; konkrete veröffentlichte Paketversion und GitHub-Release-Status sind hier nicht unabhängig verifiziert. Nexus: `https://www.nexusmods.com/enshrouded/mods/550`. Keine Release-Annahme aus lokalen Artefakten ableiten.
- **Arbeitsumgebung:** Alter Legacy-Ordner und das separate Projekt Ember Flow wurden laut Nutzer gelöscht. Die übergeordnete historische Roadmap liegt außerhalb des Repositories; [docs/ROADMAP.md](ROADMAP.md) enthält die tragenden Ziele innerhalb des Repos. Frühere Referenzen auf Legacy sind historisch.
- **Übernahmegrenze:** Eine entfernte neue Sitzung kann ausschließlich Informationen des gepushten Stands übernehmen; bei Aktualisierung dieses Dokuments tatsächlichen Git- und Prüfstand erneut abgleichen.
