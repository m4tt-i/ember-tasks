# Public API

Ember Tasks currently offers no interface for other mods.

Versions 0.5.0 to 0.8.2 published the Kiln Community Library contract `ember-tasks:api.capabilities` 1.0.0. It only confirmed that Ember Tasks was present and gave no access to tasks. Version 0.8.7 removed it: no known mod used it, and Kiln refuses to replace mods that provide a library while a server runs.

A new interface can follow when a mod author needs one. Reading tasks requires a privacy and permission design first. Any change to tasks requires explicit server authorization and its own multiplayer tests. The removed contract is in the Git history before 0.8.7.
