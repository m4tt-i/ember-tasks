# Testing

## Version 0.0.1 scope

The initial verification target is successful restore, compilation, manifest generation, and package creation.

## Results

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares `side: both` and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

No automated behavior tests are defined for version 0.0.1, so no unit-test suite was run.

## Continuous integration results

The GitHub Actions `Build` workflow completed successfully for commit `7ec8db0527307d160f8827e51179dc19b60dbca3` on 2026-12-16.

- Source checkout, .NET setup, package restore, Release build, and Kiln packaging completed successfully.
- The package upload completed successfully.
- The workflow artifact is named `ember-tasks-package`, is 4,903 bytes, and remains available until 2027-03-16.
- The workflow run is available at https://github.com/m4tt-i/ember-tasks/actions/runs/49891111278.

## Automated checks

GitHub Actions builds the project in Release configuration and runs the Kiln packaging target. The resulting packages are uploaded as workflow artifacts.

## In-game verification

### Dedicated server

A dedicated server test with Kiln 0.2.0-dev.33.8 passed.

- The server staged `ember-tasks.kiln` as version 0.0.1 and removed the previous `ember-tasks-server.kiln` package.
- The mod logged `Ember Tasks 0.0.1 initialized.` during startup.
- Kiln reported that `ember-tasks` loaded successfully in 35.0 ms.
- The server reported three loaded mods, zero failed mods, and zero skipped mods.
- Runtime statistics reported zero faults for Ember Tasks.
- A Kiln client without Ember Tasks joined successfully. Kiln logged that the server mod was missing on that client; this is expected because the manifest declares `clients: none`.

### Local single-player world

A local single-player test with Ember Tasks activated passed. The game recognized and loaded the mod.

### Pending in-game tests

- Locally hosted cooperative world behavior.
- Client-side behavior when the same Ember Tasks package is installed on a client and on a dedicated server.
- Runtime detection and capability behavior, planned for version 0.0.2.

## Manual build command

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```
