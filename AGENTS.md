# Instructions for AI Agents

## Getting started

The repository is this directory, not its parent folder. Before every task, read `docs/internal/HANDOVER.md` and the files relevant to the task: architecture `docs/ARCHITECTURE.md`, planning `docs/ROADMAP.md`, decisions `docs/internal/DECISIONS.md`, changes set aside for the next version `docs/internal/NEXT_VERSION.md` (ask the owner which to include before starting a version), issues `docs/KNOWN_ISSUES.md`, Kiln `docs/KILN.md`, setup `docs/DEVELOPMENT.md`, tests `docs/internal/TESTING.md`, public interface `docs/API.md`. Check the Git status before making changes and respect existing changes. When sources conflict, give the user's current requirements and verifiable code precedence over historical documents, and point out the conflict.

## Collaboration and scope

- Communicate with Matthias in German, clearly and step by step. Write all files in English, including documentation, source code, identifiers, comments, configuration, logs, commit messages, and default in-game text. This rule replaces the earlier German documentation rule.
- Work only on Ember Tasks. Leave other projects untouched unless explicitly instructed otherwise.
- Make small, traceable changes; respect the existing architecture and data. Obtain explicit approval before major architectural changes, pushes, and publication. Approvals apply only to the scope in which they were given.
- Never implement entries of `docs/internal/NEXT_VERSION.md` or saved ideas without confirmation from Matthias.
- Do not document or commit credentials, private log data, or unnecessary build artifacts. Do not delete or overwrite files or data without clear consent.

## Development

- Keep `Core` as independent of Kiln as possible; Kiln-specific adapters belong in `Kiln`. Follow `.editorconfig`; prefer descriptive names, explicit validation, and simple solutions. Maintain the existing English XML documentation of public APIs.
- The server must not exclude players who do not have the client mod. The server validates identity, ownership, permissions, and all client input. Local tasks stay local; on compatible servers they are hidden in favor of server-owned tasks.
- Keep storage, migration, and backups backward compatible and fail-safe. Never implicitly expose data or grant permissions through new integrations. Build and test changes appropriately; never infer real in-game test results from a build or TestKit.
- For Kiln tasks, use the official `kiln-modding` skill if available and consult the Kiln MCP server: `kiln_api` for signatures, `kiln_search`/`kiln_examples` for guidance, `kiln_versions` for compatibility, and `kiln_schema`/`kiln_validate` for manifest changes. If these tools are unavailable, use the official Kiln documentation. If Kiln lacks a feature, state the limitation; do not invent APIs or work around it with fragile access. See `docs/KILN.md`.

## Documentation duty

Maintaining documentation is part of every relevant change and needs no separate request. Update affected documents independently, and in particular keep `docs/internal/HANDOVER.md` short and current. Distinguish between confirmed facts, assumptions, plans, and states that were actually tested. Mark missing knowledge as open instead of inventing it. Avoid duplicating information; link to it instead. Update `CHANGELOG.md` and `docs/internal/TESTING.md` when needed.
