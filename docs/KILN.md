# Kiln und Agentenwerkzeuge

## Projektstand

Lokaler 0.5.0-Stand: `Kiln.Sdk` und `Kiln.TestKit` `0.2.0-dev.33.27`, .NET 10; Manifest `apiVersion` 0.2.64 und explizite Runtime-Abhängigkeit `>=0.2.0-dev.33.27`. Der SDK-Build meldet API 0.2.73; API-Mindestversion und Runtime-Abhängigkeit sind unterschiedliche Angaben. Letzter Commit 0.4.23 verwendete SDK 33.8. Verlässliche Quellen sind `EmberTasks.csproj`, `kiln.mod.json`, `NuGet.Config` und Testprojekt.

Verwendete Dienste: Blocks, Chat, Client, Network, Permissions, Players, Saves und Ui; zusätzlicher `Context.Libraries`-Handshake. Einzelheiten und Grenzen: [ARCHITECTURE.md](ARCHITECTURE.md), [API.md](API.md). `side=both`, `clients=none`; der Provider arbeitet autoritativ auf dem Server-Tick, nicht als Netzwerk-RPC.

## Offizielle Hilfe und MCP

- [Kiln-Agentenressourcen](https://frostdev.io/kiln/agents), [Wiki](https://frostdev.io/kiln/wiki), [Quellcode](https://github.com/frostdev-ops/kiln).
- Hosted-MCP: `https://frostdev.io/kiln/mcp` (Streamable HTTP, dokumentationsorientiert, kein lokaler Dateizugriff). Claude-Code-Beispiel: `claude mcp add --transport http kiln https://frostdev.io/kiln/mcp`. Lokale Alternative mit installiertem CLI: `kiln mcp`; Konfiguration ist agentenspezifisch. Der optionale offizielle Skill `kiln-modding` muss für den verwendeten Agenten installiert sein; nicht jeder Agent hat Zugriff auf Codex- oder Claude-Einstellungen.
- Vor API-Code Signaturen und Mindestversion mit `kiln_api`, Anleitung mit `kiln_search`/`kiln_examples`, Versionsbereiche mit `kiln_versions`/Release Notes und Manifest mit `kiln_validate` prüfen. Bei nicht verfügbarem MCP offizielle Dokumentation konsultieren und Fallback festhalten. Sensible Logs redigieren.

## Updates

Neue Kiln-Releases prüfen, aber nicht automatisch übernehmen. SDK, TestKit, Feed, Manifest-Mindestversion, Kompatibilität und Testumgebungen gemeinsam betrachten; Änderungen anhand offizieller Release Notes bewerten. SDK 33.8 verweigerte den Provider mit Services; 33.27 erlaubt ihn bei explizitem Runtime-Minimum. Vor Erhöhung Nutzerfreigabe einholen und danach Builds, Tests und reale Client-/Serverprüfung dokumentieren.
