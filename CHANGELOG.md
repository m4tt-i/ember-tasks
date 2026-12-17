# Changelog

All notable changes to Ember Tasks are documented in this file.

## 0.0.3 - Unreleased

### Added

- Initial separation between framework-independent runtime classification and Kiln-specific runtime detection.
- Initial architecture, configuration, and logging conventions.
- Kiln TestKit project generated from the official Kiln unit-test template.
- Automated load and runtime-diagnostic verification.
- MIT license metadata in the generated Kiln manifest.

### Changed

- GitHub Actions restores and runs the automated test project before publishing package artifacts.

## 0.0.2 - Unreleased

### Added

- Runtime diagnostics for client, dedicated-server, local-host, and remote-client contexts.
- Capability-aware logging for Kiln client and network services.
- Shutdown logging.

### Verified

- Runtime detection on a dedicated server, a remote client, and a local single-player host.
- Client-server mod handshake with matching Ember Tasks 0.0.2 packages.

## 0.0.1 - Unreleased

### Added

- Initial standalone development repository and rewrite branch.
- Minimal universal Kiln mod entry point.
- Startup logging.
- Build, packaging, editor, and continuous-integration configuration.
- Initial English project documentation and MIT license.
- Verified local Release build and Kiln package integrity.
- Verified mod loading on a dedicated server and in a local single-player world.

### Not included

- Task management functionality.
- Data storage or migration.
- Client-server networking.
- User interfaces or chat commands.
