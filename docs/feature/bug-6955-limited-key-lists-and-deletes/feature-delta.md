# Bug 6955: a limited API key lists and deletes all of its owner's keys

Second of a set about API keys: #6951, #6955, #6921, #6757. Each is its own nwdes feature.

## Maintainer decisions (2026-12-23)

- A limited key may list and delete only keys within its own rights, the same rule as for creating one.
- Rigor: `thorough` (Opus writes, Sonnet reviews).
- The bug is pushed when all gates, the review and EXAMINE pass, without asking again.

## Design note (taken in AFK mode, following "the same rule as for creating one")

- One rule decides all three: a limited key may handle a key when that key has limits and each limit is one the calling
  key could give out itself. Creating already asks this in `ApiKeyController.CreateApiKey`; the rule moves to one place
  that create, list and delete share.
- A key without limits is outside every limited key's rights, also for a key limited to System Admin and also while RBAC
  is off, because creating one is refused in those cases too.
- Deleting a key outside the rights answers 404, as deleting another person's key does today, and says nothing more.
- The person's own sign-in and a key without limits are unchanged.
- Hexagonal: the HTTP adapter and the Access application layer change. No table, migration or external call.
- Context map: Access only. No new term, no domain event. ADR-270 and `ARCHITECTURE.md` stay as they are.
- UI: none; the settings page uses the person's own sign-in. Usage data: N/A, because it closes a security hole.
- Host-starting tests of this subject: none to move at the start (`ApiKeyControllerTest` and `ApiKeysAtThePortTest` start
  no host); the crafter checks again.

## Release note

A limited API key can only see and delete API keys within its own rights. A script that manages other keys with a
limited key may need a key without scopes.
