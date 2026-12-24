# Entscheidungsprotokoll

Datierungen beschreiben belegte Commit- bzw. Gesprächsstände, keine nachträglich erfundenen Entscheidungszeitpunkte.

- **16.–19.12.2026:** Neuentwicklung als universelle Mod; Core von Kiln-Adaptern trennen. Lokale Daten bleiben privat, Serverdaten gehören der jeweiligen Welt bzw. authentifizierten Spielern. Lokales JSON mit genau einer ersetzbaren Sicherung; inkonsistente Dokumente nicht überschreiben.
- **19.12.2026:** Auf kompatiblen Servern lokale PC-Aufgaben ausblenden; persönliche Serveraufgaben bleiben sinnvoll und servergebunden. Auf Servern ohne Mod bleiben lokale Aufgaben verfügbar. GUIDs bleiben intern; `/todo` sucht Titel eindeutig statt lange IDs einzugeben.
- **20.12.2026:** Gemeinsame Aufgaben dürfen mit Berechtigung durch normale Spieler erledigt/wieder geöffnet werden; Verwaltung bleibt standardmäßig Admins vorbehalten. Server prüft jede Aktion. Snapshot-Refresh behält letzte bestätigte Ansicht, um Flackern zu verringern.
- **20.12.2026:** Automatische Fensterbreite und separate Detail-/Editorfenster wurden zugunsten stabiler Breite und direkter Listenbedienung aufgegeben. Titel per Doppelklick, neue Aufgaben inline, Priorität per Marker. Kategorien/Beschreibungen bleiben im Datenmodell erhalten; UI-Ausblendung ist keine Datenmigration.
- **22.12.2026:** 0.5.0 als kleiner Community-Library-Handshake ohne Taskdaten oder Mutation; separater Probe-Consumer. SDK 33.8 blockierte Provider mit Kiln-Services; nach Nutzerfreigabe Wechsel zu 33.27. API-Erweiterung benötigt gesonderten Scope-/Berechtigungsentwurf und reale Tests.
- **24.12.2026:** Nutzer entfernte Legacy und Ember Flow lokal. Frühere GitHub-Legacy-Referenzen wurden laut Gespräch entfernt; aktuelle entfernte Historie nicht unabhängig geprüft. Agentenwissen gehört ins eigentliche Git-Repository; Dokumentation auf Deutsch, Code und Konfiguration auf Englisch.

Ausführliche zeitliche Änderungen: [CHANGELOG.md](../CHANGELOG.md); Testbelege: [TESTING.md](TESTING.md).
