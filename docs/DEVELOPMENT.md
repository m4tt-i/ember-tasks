# Development

## Required tools

- .NET SDK 10.
- Git.
- Visual Studio Code with C# Dev Kit and the Kiln VS Code extension.
- A Kiln runtime and SDK with the same version.

Version 0.0.1 uses Kiln 0.2.0-dev.33.8. Its package feed is configured in `NuGet.Config`.

## Build

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```

The project uses `global.json` to select the expected .NET SDK feature band.

## Local development server

Deployment, hot reload, and in-game testing require a supported Kiln test server. Do not use a production server for development. This repository does not contain a server path or local deployment configuration, because those paths are machine-specific and must not be committed.

## Git workflow

Development happens on the `rewrite/0.0.1` branch. Existing historical releases remain on `main` and are not modified. Pushing branches, creating releases, and publishing packages require project-owner approval.
