# Development

> **Current state 0.5.0:** The sections up to the historical reference replace differing version statements further below; the historical guide is preserved.

## Setup and verification

Work in the repository root `development/`. `global.json` requires .NET SDK 10.0.405 with `latestFeature`; Git, the Kiln SDK/TestKit of both editions below, and a compatible Kiln client or test server are required. The project-specific NuGet configurations obtain `Kiln.*` from the official versioned feed and other packages from nuget.org. The Kiln VSIX and C# Dev Kit are helpful VS Code extensions, not runtime requirements. If necessary, open projects with different Kiln SDKs in separate editor windows.

```sh
dotnet restore tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configfile NuGet.Config
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
dotnet test tests/EmberTasks.Tests/EmberTasks.Tests.csproj --configuration Release
```

### Two packages from one code

These commands build the package for Kiln 0.2. Repeat all three with `-p:KilnEdition=1` for Kiln 1.0; both can run at the same time, because each edition has its own `bin` and `obj` folders.

| | Kiln 0.2 (alpha) | Kiln 1.0 |
|---|---|---|
| Package | `ember-tasks-<version>` | `ember-tasks-<version>-for-kiln-1.0` |
| SDK and TestKit | 0.2.0-dev.33.42 | 1.0.5-beta.1 |
| Manifest | `kiln.mod.json` | `kiln1/kiln.mod.json` |

- Put code that needs Kiln 1.0 between `#if KILN_1` and `#endif`. If it is missing, the build for Kiln 0.2 fails, so the mistake cannot reach a player.
- For a new version, change `EmberTasks.csproj` and both manifests. `PackageTests` fails if the manifests differ in anything else than the Kiln version and the update file.
- The manifest for Kiln 0.2 requires 0.2.0-dev.33.42 and `apiVersion` 0.2.82, because `[ShowWhen]` on settings exists only since then.

The packages are in `bin/Release/`: `.kiln` for Kiln and `.zip` as the distribution archive. Client: add the ZIP or `.kiln` in the Kiln Launcher. Dedicated test server: extract the ZIP and place the contained `.kiln` in `kiln/mods`; do not extract the `.kiln`. Use a separate test server instead of a production world, and back up your own data.

Diagnosis: filter the Kiln log for `ember-tasks`; record client and server logs separately, along with the version, time, and steps. Remove personal data before sharing. Check VS Code problems and NuGet output; for SDK conflicts, see [KNOWN_ISSUES.md](KNOWN_ISSUES.md). A build or TestKit run does not prove visual or multiplayer functionality.

## Git, CI, and publication

Check `git status --short --branch` and preserve changes made by others. GitHub Actions `.github/workflows/build.yml` restores packages, builds, tests, and uploads artifacts on push/PR; the latest confirmed run is recorded in [HANDOVER.md](internal/HANDOVER.md). Push or publish only with user approval. Before a release, check the version, changelog, minimum Kiln version, real test results, package contents, and absence of secrets; create a tag/release only after approval. The publishing workflow creates both the Nexus file and the GitHub release.

### Publishing to Nexus Mods and GitHub

`.github/workflows/publish-nexus.yml` runs only when started by hand on GitHub: **Actions > Publish > Run workflow**. It uses the version from `kiln.mod.json` and that version's section in `NEXUS_CHANGELOG.md`, so update both first. `NEXUS_CHANGELOG.md` holds short notes for players; `CHANGELOG.md` stays the complete technical history.

1. Run it with **publish** off. This builds, tests, and checks the API key, the file ID, and that the version is new, without publishing anything.
2. After project-owner approval, run it again with **publish** on. It uploads the file to Nexus Mods and then creates the GitHub release `v<version>` with the same ZIPs and the notes from `NEXUS_CHANGELOG.md`.
3. Check the file, changelog, and review status on the mod page, and the [GitHub release](https://github.com/m4tt-i/ember-tasks/releases).

Nexus Mods gets two files, `Ember Tasks and Recipes - Kiln 0.2 (Alpha)` and `Ember Tasks and Recipes - Kiln 1.0 (Beta)`. The owner created the second one by hand on 2027-01-01 with 0.9.0-test.14, because the upload action can only add versions to an existing file; its ID belongs into `NEXUS_KILN1_FILE_ID` in the workflow, which refuses to publish on Nexus Mods without it. The names contain no ampersand, because file names there may contain only letters, digits, spaces, and `_'().-`; an ampersand is refused with error 422.

With **github_only** also on, the workflow skips Nexus Mods and creates only the GitHub release. A later run for Nexus Mods leaves an existing release of that version unchanged.

The Kiln launcher finds new versions through the GitHub release: `updates` in `kiln.mod.json` names the repository and the ZIP. The SDK properties `KilnUpdates...` have no effect here, because this project keeps its own `kiln.mod.json`. The tag must be `v<version>`, the ZIPs must keep the names in the manifests, and drafts and pre-releases do not count. The package for Kiln 0.2 keeps the name `ember-tasks-<version>.zip`, because versions up to 0.8.26 look for it. Do not use `kiln publish`: its `kiln-release.json` can name only one ZIP, and the players of the other one would get no notice (KilnBot, 2026-12-31). The launcher checks on **Check for updates** or, if the player turns it on, daily; it never downloads a version by itself.

If a push of larger files over HTTPS stops with `HTTP 401`, repeat it with `git -c http.postBuffer=20971520 push origin main`. This worked for 0.7.1.

#### Publishing on Kiln Nexus

[Kiln Nexus](https://kiln.nexus/mods/ember-tasks) is the mod page of the Kiln team and not related to Nexus Mods. Since 2027-01-01, the workflow **Publish** ends with it, unless **kiln_nexus** is off: a trial run tests the token, and a real one publishes the package for Kiln 1.0. `.github/workflows/publish-kiln-nexus.yml` can also be started alone (**Actions > Publish on Kiln Nexus > Run workflow**). It uploads the package of an existing GitHub release, so that must come first. The notes come from `NEXUS_CHANGELOG.md`.

1. **check** tests only whether the token works. It creates nothing, and the version does not matter.
2. **draft** uploads the version, but it stays hidden until the owner publishes it on the site.
3. **publish** uploads it, and the site makes it public after its own checks. Needs project-owner approval.

From 0.9.0 on, **Publish** uploads only the package for Kiln 1.0. **package** in the single workflow also offers the one for Kiln 0.2. Publish that only with care: the launcher knows one current version of a mod, the one in the channel `release` or otherwise `beta` (Kiln source 1.0.5-beta.1, `feed.rs`), so the package for Kiln 0.2 could be offered to everyone. Whether the site accepts the same version number twice is not known yet; **draft** shows it without risk. The channel is `beta` by default, as for 0.8.26.

**Experimental:** On 2026-12-31, **check** succeeded on GitHub ([run](https://github.com/m4tt-i/ember-tasks/actions/runs/52932177166)); and on 2027-01-01, **publish** uploaded 0.9.0 ([run](https://github.com/m4tt-i/ember-tasks/actions/runs/53123698795)). The token page documents the header `Authorization: Bearer` and the permissions, but not the upload. `.github/scripts/upload-kiln-nexus.sh` therefore repeats the calls of the site's own upload page, so it can stop working when the site changes.

The token is stored only as the repository secret `KILN_NEXUS_TOKEN`. It is created and renewed on `https://kiln.nexus/me/tokens`, can expire, and needs `versions:write` and `projects:read`, for **publish** also `versions:publish`. **check** does not test `versions:publish`, which the token of 2026-12-31 has according to the owner.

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
