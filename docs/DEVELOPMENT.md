# Development

> **Current state 0.5.0:** The sections up to the historical reference replace differing version statements further below; the historical guide is preserved.

## Setup and verification

Work in the repository root `development/`. `global.json` requires .NET SDK 10.0.405 with `latestFeature`; Git, Kiln SDK/TestKit 1.0.1-beta.1, and a compatible Kiln client or test server are required. The project-specific NuGet configurations obtain `Kiln.*` from the official versioned feed and other packages from nuget.org. The Kiln VSIX and C# Dev Kit are helpful VS Code extensions, not runtime requirements. If necessary, open projects with different Kiln SDKs in separate editor windows.

```sh
dotnet restore tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configfile NuGet.Config
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

The packages are in `bin/Release/`: `.kiln` for Kiln and `.zip` as the distribution archive. Client: add the ZIP or `.kiln` in the Kiln Launcher. Dedicated test server: extract the ZIP and place the contained `.kiln` in `kiln/mods`; do not extract the `.kiln`. Use a separate test server instead of a production world, and back up your own data.

Diagnosis: filter the Kiln log for `ember-tasks`; record client and server logs separately, along with the version, time, and steps. Remove personal data before sharing. Check VS Code problems and NuGet output; for SDK conflicts, see [KNOWN_ISSUES.md](KNOWN_ISSUES.md). A build or TestKit run does not prove visual or multiplayer functionality.

## Git, CI, and publication

Check `git status --short --branch` and preserve changes made by others. GitHub Actions `.github/workflows/build.yml` restores packages, builds, tests, and uploads artifacts on push/PR; the latest confirmed run is recorded in [HANDOVER.md](internal/HANDOVER.md). Push or publish only with user approval. Before a release, check the version, changelog, minimum Kiln version, real test results, package contents, and absence of secrets; create a tag/release only after approval. The publishing workflow creates both the Nexus file and the GitHub release.

### Publishing to Nexus Mods and GitHub

`.github/workflows/publish-nexus.yml` runs only when started by hand on GitHub: **Actions > Publish > Run workflow**. It uses the version from `kiln.mod.json` and that version's section in `NEXUS_CHANGELOG.md`, so update both first. `NEXUS_CHANGELOG.md` holds short notes for players; `CHANGELOG.md` stays the complete technical history.

1. Run it with **publish** off. This builds, tests, and checks the API key, the file ID, and that the version is new, without publishing anything.
2. After project-owner approval, run it again with **publish** on. It uploads the file to Nexus Mods and then creates the GitHub release `v<version>` with the same ZIP and the notes from `NEXUS_CHANGELOG.md`.
3. Check the file, changelog, and review status on the mod page, and the [GitHub release](https://github.com/m4tt-i/ember-tasks/releases).

The file on Nexus Mods is called `Ember Tasks and Recipes`, because file names there may contain only letters, digits, spaces, and `_'().-`; an ampersand is refused with error 422.

With **github_only** also on, the workflow skips Nexus Mods and creates only the GitHub release. A later run for Nexus Mods leaves an existing release of that version unchanged.

The Kiln launcher finds new versions through the GitHub release: `updates` in `kiln.mod.json` names the repository and the ZIP. The SDK properties `KilnUpdates...` have no effect here, because this project keeps its own `kiln.mod.json`. The tag must be `v<version>`, the ZIP must keep its name `ember-tasks-<version>.zip`, and drafts and pre-releases do not count. The launcher checks on **Check for updates** or, if the player turns it on, daily; it never downloads a version by itself.

If a push of larger files over HTTPS stops with `HTTP 401`, repeat it with `git -c http.postBuffer=20971520 push origin main`. This worked for 0.7.1.

#### Updating the page description

`NEXUS_DESCRIPTION.txt` holds the complete Nexus page description in BBCode. The page loads its section banners and the sharing icon from `docs/images/nexus` on the `main` branch, so push them before the description and do not move or rename them. Screenshots are uploaded to the gallery of the Nexus page by hand. Edit this file instead of the page: the next run replaces the whole description. `.github/workflows/update-nexus-description.yml` also runs only when started by hand. With **publish** off, it shows the differences and saves the current description as the artifact `previous-nexus-description` (kept for 90 days). After project-owner approval, run it with **publish** on, then check the page. The Nexus endpoint (`PATCH /mods/{id}`) is marked experimental; the first real run on 2026-12-27 succeeded ([run](https://github.com/m4tt-i/ember-tasks/actions/runs/52114053811)).

Pictures are embedded with `[img]` and must already be in the page's gallery, because the Nexus API offers no picture upload. Removing a picture from the gallery may break it in the description.

The API key is stored only as the repository secret `NEXUSMODS_API_KEY`. The mod and file IDs in the workflow are public identifiers.

## Historical reference: 0.4.21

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

Active development happens on `main`. Pushing changes, creating releases, and publishing packages require project-owner approval.
