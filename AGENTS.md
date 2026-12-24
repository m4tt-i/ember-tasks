# Arbeitsanweisungen für KI-Agenten

## Einstieg

Das Repository ist dieses Verzeichnis, nicht dessen Elternordner. Vor jeder Aufgabe `docs/HANDOVER.md` und die für die Aufgabe relevanten Dateien lesen: Architektur `docs/ARCHITECTURE.md`, Planung `docs/ROADMAP.md`, Entscheidungen `docs/DECISIONS.md`, Probleme `docs/KNOWN_ISSUES.md`, Kiln `docs/KILN.md`, Einrichtung `docs/DEVELOPMENT.md`, Tests `docs/TESTING.md`, Schnittstelle `docs/API.md`. Vor Änderungen Git-Status prüfen; vorhandene Änderungen respektieren. Bei Widersprüchen aktuelle Anforderungen des Nutzers und überprüfbaren Code vor historischen Dokumenten berücksichtigen; Widersprüche kenntlich machen.

## Zusammenarbeit und Geltungsbereich

- Mit Matthias auf Deutsch, verständlich und schrittweise kommunizieren. Dokumentation ist Deutsch; Quellcode, Bezeichner, Kommentare, Konfiguration, Logs, Commits und spielseitige Standardtexte bleiben Englisch. Diese Sprachregel für Dokumentation ersetzt die frühere Englisch-only-Regel.
- Ausschließlich Ember Tasks bearbeiten. Andere Projekte und ein eventuell wieder vorhandenes Legacy-Projekt bleiben unangetastet, sofern nicht ausdrücklich anders beauftragt. Legacy ist nicht Bestandteil des Repositories und wurde lokal entfernt.
- Kleine, nachvollziehbare Änderungen; bestehende Architektur und Daten respektieren. Vor größeren Architekturänderungen, Push und Veröffentlichung ausdrückliche Freigabe einholen. Freigaben gelten nur im erteilten Umfang.
- Keine Zugangsdaten, privaten Logdaten oder unnötigen Buildartefakte dokumentieren oder committen. Keine Dateien oder Daten ohne klare Zustimmung löschen oder überschreiben.

## Entwicklung

- `Core` bleibt möglichst Kiln-unabhängig; Kiln-spezifische Adapter gehören nach `Kiln`. `.editorconfig` einhalten; sprechende Namen, explizite Validierung und einfache Lösungen bevorzugen. Bestehende Englisch-XML-Dokumentation öffentlicher APIs beibehalten.
- Spieler ohne Client-Mod dürfen serverseitig nicht ausgeschlossen werden. Server validiert Identität, Besitz, Berechtigungen und alle Client-Eingaben. Lokale Tasks bleiben lokal; auf kompatiblen Servern werden sie zugunsten servergebundener Tasks ausgeblendet.
- Speicherung, Migration und Backups rückwärtskompatibel und fehlersicher behandeln. Keine Daten oder Rechte durch neue Integrationen implizit freigeben. Änderungen angemessen bauen und testen; echte Spieltests niemals aus Build oder TestKit ableiten.
- Für Kiln-Aufgaben den offiziellen Skill `kiln-modding` verwenden, falls verfügbar, und den Kiln-MCP konsultieren: `kiln_api` für Signaturen, `kiln_search`/`kiln_examples` für Vorgehen, `kiln_versions` für Kompatibilität, `kiln_schema`/`kiln_validate` für Manifeständerungen. Bei fehlender Funktion offizielle Kiln-Dokumentation nutzen und Einschränkung benennen; keine API erfinden oder mit fragilen Zugriffen umgehen. Siehe `docs/KILN.md`.

## Dokumentationspflicht

Dokumentationspflege gehört zu jeder relevanten Änderung und benötigt keine gesonderte Aufforderung. Betroffene Dokumente eigenständig aktualisieren, insbesondere `docs/HANDOVER.md` kurz und aktuell halten. Bestätigte Fakten, Annahmen, Pläne und tatsächlich getestete Zustände unterscheiden. Fehlendes Wissen als offen kennzeichnen, nicht erfinden. Doppelte Informationen vermeiden und verlinken; `CHANGELOG.md` und `docs/TESTING.md` bei Bedarf aktualisieren.
