# Development

## Required tools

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
