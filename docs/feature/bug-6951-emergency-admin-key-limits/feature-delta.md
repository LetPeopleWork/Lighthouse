# Bug 6951: a limited API key of an Emergency Admin has full admin rights

Part of a set about API keys, in this order: #6951, #6955, #6921, #6757. Each is its own nwdes feature.

## Maintainer decisions (2026-12-23)

- The bugs go straight through `/nw-bugfix`; only Story #6757 runs the waves.
- The limits of a key always apply. The emergency admin's own sign-in keeps full rights (from the Bug).
- Rigor: `thorough` for #6951, #6955 and #6757 (Opus writes, Sonnet reviews); `standard` for #6921.
- Each bug is pushed when all gates, the review and EXAMINE pass, without asking again.
- #6955: a limited key may list and delete only keys within its own rights, the same rule as for creating one.
- #6921: UI as sketched; the key list also names units above the Portfolio level.
- #6757: old keys are upgraded on first successful use; the list marks the ones not used since the update.

## Design note

`CanManageRbacAsync` answered yes for a configured emergency subject before the key's limits were read. The emergency
role now counts as the owner's own System Admin role, and the key's limits apply to the result as they do for every
other owner. Only skipping the early answer for limited keys would be wrong: an emergency admin often has no stored
role, so their limited key would lose the rights its limits name.

- Hexagonal: one application service of Access changes. No port, adapter, table, migration or external call changes.
- Context map: Access only. No new term, no domain event. ADR-270 and `ARCHITECTURE.md` stay as they are.
- UI: none. Usage data: N/A, because this closes a security hole and is nothing a user chooses to use.
- Host-starting tests of this subject: none to move; the subject is tested at the service port and at unit level.

## Release note

A limited key of an Emergency Admin that is used for more than its limits today stops working for that.
