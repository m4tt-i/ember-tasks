# Kiln and Agent Tools

## Project state

Since 0.9.0-test.3, two packages are built from the same code, with `Kiln.Sdk` and `Kiln.TestKit` 0.2.0-dev.33.27 and 1.0.2-beta.1; see [DEVELOPMENT.md](DEVELOPMENT.md#two-packages-from-one-code). 0.5.0 state: `Kiln.Sdk` and `Kiln.TestKit` `0.2.0-dev.33.27`, .NET 10; manifest `apiVersion` 0.2.64 and an explicit runtime dependency `>=0.2.0-dev.33.27`. The SDK build reports API 0.2.73; the minimum API version and the runtime dependency are different declarations. Version 0.4.23 used SDK 33.8. The authoritative sources are `EmberTasks.csproj`, `kiln.mod.json`, `NuGet.Config`, and the test project.

Services used: Blocks, Chat, Client, Network, Permissions, Players, Saves, and Ui. Details and limits: [ARCHITECTURE.md](ARCHITECTURE.md), [API.md](API.md). `side=both`, `clients=none`; the provider works authoritatively on the server tick, not as a network RPC.

## Official help and MCP

- [Kiln agent resources](https://frostdev.io/kiln/agents), [wiki](https://frostdev.io/kiln/wiki), [source code](https://github.com/frostdev-ops/kiln).
- Hosted MCP: `https://frostdev.io/kiln/mcp` (Streamable HTTP, documentation-oriented, no local file access). Claude Code example: `claude mcp add --transport http kiln https://frostdev.io/kiln/mcp`. Local alternative with the CLI installed: `kiln mcp`; configuration is agent-specific. The optional official `kiln-modding` skill must be installed for the agent in use; not every agent can access Codex or Claude settings.
- Before writing API code, check signatures and minimum versions with `kiln_api`, guidance with `kiln_search`/`kiln_examples`, version ranges with `kiln_versions`/release notes, and the manifest with `kiln_validate`. If MCP is unavailable, consult the official documentation and record the fallback. Redact sensitive logs.

## Updates

Check new Kiln releases, but do not adopt them automatically. Consider the SDK, TestKit, feed, manifest minimum version, compatibility, and test environments together; assess changes using the official release notes. SDK 33.8 rejected the provider with services; 33.27 allows it with an explicit runtime minimum. Obtain user approval before raising the version, then document builds, tests, and real client/server verification.
