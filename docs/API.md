# Public API

## Version 0.5.0

Ember Tasks publishes one deliberately small Kiln Community Library contract:

| Contract | Version | Purpose |
| --- | --- | --- |
| `ember-tasks:api.capabilities` | 1.0.0 | Confirms that the stable Ember Tasks community-library surface is available in the current authoritative world. |

The contract accepts the requested major contract version as an unsigned integer. Consumers pass `1`; the provider returns a bit mask. Bit `0` (`1`) confirms that this read-only capability handshake is available. Any other requested major version is rejected.

The contract is authority-only, world-scoped, and runs on the server tick. Community-library calls stay within one Kiln process; they do not send data across the network and do not install a dependency automatically.

The generated consumer contract is tracked at [`contracts/ember-tasks.contract.json`](../contracts/ember-tasks.contract.json). The generated consumer reference is `Kiln.Contracts.Ember_2Dtasks.Api.Capabilities`.

### Explicitly not exposed

- Local tasks or local categories
- Personal server-task data or player identities
- Shared-task contents or task identifiers
- Task creation, editing, completion, deletion, or permission changes

This first contract is an integration boundary and compatibility handshake, not a general task API. Future read APIs require a privacy and permission design. Any write API requires explicit server authorization and separate real multiplayer verification.

### Consumer requirements

A consumer must declare Ember Tasks as a direct package dependency, reference the contract JSON with `KilnLibraryReference`, and declare only the exact member it uses in `libraries.uses`. It must run on Kiln 0.2.0-dev.33.27 or later.
