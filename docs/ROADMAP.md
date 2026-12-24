# Roadmap: Überblick

Diese Datei ist der kompakte, im Repository verfügbare Planungseinstieg. Historischer Fortschritt und frühere Versionen: [ROADMAP.md](../ROADMAP.md). Detailnachweise: [TESTING.md](TESTING.md). Eine lokale ältere Gesamt-Roadmap außerhalb des Repos ist kein Bestandteil eines frischen Klons.

## Umgesetzt, aber nicht überall abschließend getestet

Aufgabenmodell, lokale und welt-/spielergebundene Persistenz, `/todo`, UI mit Inline-Erstellung/Bearbeitung, Prioritäten und Checkboxen, getrennte Serverrechte sowie optionale Netzwerk-Synchronisation sind implementiert. Lokale Nutzung, Serverladen und einzelne Admin-/Nicht-Admin-Aktionen wurden früher praktisch geprüft; siehe Testprotokoll für exakte Version und Umfang. 0.5.0 ergänzt lokal einen reinen API-Handshake; siehe [Übergabe](HANDOVER.md).

## Prioritäten und offene Entscheidungen

1. 0.5.0 real testen und Mehrspieler-Tests mit mindestens zwei Clients, Privatsphäre, Berechtigungen, Reconnect und Serverneustart nachholen. Tests dürfen parallel zur nicht riskanten Entwicklung organisiert werden.
2. Community-Library schrittweise weiterentwickeln: lesende Shared-Task-API und Test-Consumer sind Vorschläge, keine beschlossenen oder implementierten Funktionen. Vorher Scope, Autorisierung, Versionierung, Lebensdauer und Fehlerverhalten festlegen; Schreibzugriffe separat prüfen.
3. Optionales HUD für angeheftete Aufgaben planen; konkrete Bedienung und Zeitpunkt offen. Mehrsprachigkeit entsprechend Spielsprache ist erwünscht, Kiln-Unterstützung zuvor prüfen.
4. Erweiterte Aufgaben und strukturierte Fortschrittsziele erforschen; freie Texte nicht automatisch als Inventarauftrag interpretieren. Vorschläge und offene Semantik: [FUTURE_IDEAS.md](FUTURE_IDEAS.md).

Langfristige Vision, ohne Implementierungsversprechen: optionale Extensions und Community Libraries, Projekte, Gameplay- und Weltintegration, Inventar-/Basislogistik und Spieler-Verträge. Import/Export, Barrierefreiheit, Design und Anzeigeoptionen benötigen gesonderte Priorisierung. Die frühere Gesamtplanung ordnete 0.5.1 einem Extension-System zu; ob stattdessen zunächst eine Lese-API kommt, ist nicht entschieden.
