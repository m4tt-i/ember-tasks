# Ember Tasks Library Probe

This internal-only Kiln mod verifies that an independent consumer can import and call Ember Tasks' first Community Library contract.

It depends on Ember Tasks 0.5.1, imports only `ember-tasks:api.capabilities`, and calls the authority-side capability handshake with major version `1`. A successful call writes one log line with the returned bit flags.

The probe has no task model reference, cannot read task data, and cannot mutate any Ember Tasks collection. It is not part of the Ember Tasks release package and must not be published to users.
