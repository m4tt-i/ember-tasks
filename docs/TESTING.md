# Testing

## Version 0.0.1 scope

The initial verification target is successful restore, compilation, manifest generation, and package creation.

## Results

On 2026-12-16, the following local checks passed:

- `dotnet build EmberTasks.csproj --configuration Release --target:KilnPack` completed with zero compiler warnings and zero errors.
- The generated manifest declares `side: both` and `clients: none`.
- The `.kiln` package contains only `kiln.mod.json` and `EmberTasks.dll`.
- Integrity checks passed for both the `.kiln` package and its release ZIP.

No automated behavior tests are defined for version 0.0.1, so no unit-test suite was run. The GitHub Actions workflow has been configured but has not run remotely because the branch has not been pushed.

## Automated checks

GitHub Actions builds the project in Release configuration and runs the Kiln packaging target. The resulting packages are uploaded as workflow artifacts.

## In-game verification

No in-game test has been performed for version 0.0.1. A supported Kiln test server is required before load behavior can be verified.

## Manual build command

```sh
dotnet build EmberTasks.csproj --configuration Release --target:KilnPack
```
