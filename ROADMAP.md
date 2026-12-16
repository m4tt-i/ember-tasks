# Development Roadmap

## Version 0.0.1 - Project Initialization

| Item | Status |
| --- | --- |
| Verify current Kiln runtime and SDK versions | Complete |
| Configure Visual Studio Code prerequisites | Complete |
| Verify required .NET SDK | Complete |
| Configure local Git identity and GitHub remote | Complete |
| Preserve the legacy project as read-only reference material | Complete |
| Create a separate development branch | Complete; later promoted to `main` after verification |
| Initialize the new project | Complete |
| Configure the MIT License | Complete |
| Create initial documentation | Complete |
| Configure `.gitignore` and `.editorconfig` | Complete |
| Create a minimal Kiln mod entry point | Complete |
| Configure a universal manifest | Complete |
| Implement basic startup logging | Complete |
| Complete a local build | Complete |
| Generate and validate a local mod package | Complete |
| Configure GitHub Actions | Complete; remote build, packaging, and artifact upload succeeded |
| Verify mod loading in supported environments | Dedicated server and local single-player verified; connected Ember Tasks client verified in version 0.0.2; cooperative host pending |

## Version 0.0.2 - Runtime Detection

| Item | Status |
| --- | --- |
| Investigate supported runtime environments | Complete |
| Detect game-client runtime | Complete; verified in the client main menu and on a remote connection |
| Detect dedicated-server runtime | Complete; verified on a dedicated server |
| Detect local-host runtime | Complete; verified in a local single-player world |
| Detect remote-client runtime | Complete; verified while connected to a dedicated server |
| Check client and network service availability | Complete; verified on client and dedicated server |
| Handle unavailable services safely | Implemented; explicit unavailable-service test pending |
| Implement startup and shutdown diagnostics | Startup verified; shutdown test pending |

No task management functionality is planned before version 0.1.0.
