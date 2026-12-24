# Development

> **Aktueller Stand 0.5.0:** Dieser deutschsprachige Abschnitt ersetzt abweichende Versions- und Legacy-Aussagen weiter unten; die historische Anleitung bleibt erhalten.

## Einrichtung und Prüfung

Im Repository-Stamm `development/` arbeiten. `global.json` verlangt .NET SDK 10.0.405 mit `latestFeature`; Git, Kiln SDK/TestKit 0.2.0-dev.33.27 und ein kompatibler Kiln-Client bzw. Testserver sind erforderlich. Die projektspezifischen NuGet-Konfigurationen beziehen `Kiln.*` aus dem offiziellen versionierten Feed und übrige Pakete von nuget.org. Kiln-VSIX und C# Dev Kit sind hilfreiche VS-Code-Erweiterungen, keine Laufzeitvoraussetzung. Unterschiedliche Kiln-SDK-Projekte nötigenfalls in getrennten Editorfenstern öffnen.

```sh
dotnet restore tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configfile NuGet.Config
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

Die Pakete liegen unter `bin/Release/`: `.kiln` für Kiln und `.zip` als Distributionsarchiv. Client: ZIP oder `.kiln` im Kiln Launcher hinzufügen. Dedizierter Testserver: ZIP entpacken und enthaltenes `.kiln` nach `kiln/mods` legen; `.kiln` nicht entpacken. Separater Testserver statt produktiver Welt; eigene Daten sichern. Für die interne Probe siehe `tests/EmberTasks.LibraryProbe/README.md` und [TESTING.md](TESTING.md).

Diagnose: Kiln-Log nach `ember-tasks` filtern; Client- und Serverlog sowie Version, Zeitpunkt und Schritte getrennt erfassen. Persönliche Daten vor Weitergabe entfernen. VS-Code-Probleme und NuGet-Ausgabe prüfen; bei SDK-Konflikten [KNOWN_ISSUES.md](KNOWN_ISSUES.md). Build/TestKit beweisen keine visuelle oder Multiplayer-Funktion.

## Git, CI und Veröffentlichung

`git status --short --branch` prüfen und fremde Änderungen erhalten. GitHub Actions `.github/workflows/build.yml` stellt Pakete wieder her, baut, testet und lädt Artefakte bei Push/PR hoch; neuester 0.5.0-CI-Lauf ist nicht bestätigt. Nur mit Nutzerfreigabe pushen oder veröffentlichen. Vor Release Version, Changelog, Mindest-Kiln, echte Testresultate, Paketinhalt und fehlende Geheimnisse prüfen; Tag/Release erst nach Freigabe anlegen. Nexus-ZIP und GitHub-Release sind getrennte Veröffentlichungen.

## Historische Referenz: 0.4.21

- .NET SDK 10.
- Git.
- Visual Studio Code with C# Dev Kit and the Kiln VS Code extension.
- A Kiln runtime compatible with the project's Kiln SDK API baseline.

Version 0.4.21 builds with Kiln SDK 0.2.0-dev.33.8 and targets its 0.2.64 API baseline. Use the same compatible Kiln runtime build on the client and dedicated server when testing multiplayer behavior. Its package feed is configured in `NuGet.Config`.

## Build

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

The project uses `global.json` to select the expected .NET SDK feature band.

## Automated tests

The `tests/EmberTasks.Tests` project uses Kiln TestKit with the same Kiln MDK version as the mod. It loads Ember Tasks through Kiln's offline harness; it does not replace in-game verification.

```sh
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

## Local development server

Deployment, hot reload, and in-game testing require a supported Kiln test server. Do not use a production server for development. This repository does not contain a server path or local deployment configuration, because those paths are machine-specific and must not be committed.

## Git workflow

Active development happens on `main`. The former legacy GitHub branch, tag, and release were intentionally removed; the local `legacy-v0.3.0/` reference remains read-only and is outside this development repository. Pushing changes, creating releases, and publishing packages require project-owner approval.
