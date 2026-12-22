# Story 6924: additional fields live on Connection mapping

Epic 6349 Story S2. Workspace: `docs/feature/story-6924-fields-on-mapping/`. Delivered 2026-12-22 in one slice through
the nwdes route (rigor standard: Sonnet builds, Haiku reviews; M43).

## What shipped

- The additional fields of a connection are edited on Organization, Connection mapping, in the block "Additional fields
  (all levels)" above the levels. They left the connection page.
- Each add, edit and delete saves at once, over a route of its own. A change that moves what units fetch asks first. A
  field that a default, a unit or a write-back uses cannot be deleted, and the message names who uses it.
- Each level sits in its own outlined box, and its settings carry the small label "Defaults".
- Validating a stored connection that already holds more fields than the free tier allows works again (`191f62f09`).

**Commits:** `793bc61b1`, `cb247e109`, `a81327d54` (tests first); `da7fbea82`, `466225cb9`, `74e7114cf`, `bfc936e2d`,
`bf09f50ad`, `d531ea6d7`, `45a52bdb6`, `9873935b0`, `191f62f09` (build); `b9562f7c2`, `d4460cce0`, `338f1ce65`,
`60e290a01`, `2aec90089`, `c60b4cb3d` (kill round and review findings); `e8870789e` (review); `50b3f7982` (examination).
The CI hooks `f06ae0c3e`, `abe0dc8cb` and `a92902fd4` came out of the same push.

## Gates

| Gate | Result |
|---|---|
| Tests | Full backend run at `f2f8f3913`: 19682 passed, 0 failed. Full frontend run: result not recorded. |
| Mutation, backend | 80.56 % of whole files (257 of 319), 86.27 % of the Story's lines (88 of 102). |
| Mutation, frontend | 80.11 % (447 of 558). Not repeated after the kill round, by the maintainer's decision. |
| EXAMINE | E1 and E3 to E7 met. E2 (a fetch from a live tracker) waived. |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M25, M39, M48, M49, M62, M63: followed, see `../epic-6349-shared-settings/evolution.md`. |
| Docs prose | Done in the joint pass: `docs/settings/connectionmapping.md` (Additional fields) and `docs/settings/worktrackingsystems.md` (where they went). |
| Screenshots | Done in `8114ac9f8`: `connectionmapping_additionalfields.png`, `connectionmapping.png`. |
| Demo data | N/A, because the fields of the demo connections did not change, only where they are edited. |
| Website assets | `docs/assets` pictures changed in `8114ac9f8`; the check of the website belongs to the release. |
| Clients (CLI, MCP) | N/A, because the new route is additive and the clients are not a constraint (M53). |
| Context map, `ARCHITECTURE.md` | Updated in this finalize: `AdditionalFieldsAdministrationService`, and the use of Tracker integration's `IConnectionCheck`. |
| Usage-data event | No new event. `WorkTrackingSystemFieldsChanged` (19) moved with the fields and is listed in `docs/settings/usagedata.md`. |
| Expensive tests in the area | Two classes left `HostUsersStillToMove`: `Slice01FieldChangeUpdatesItsOwnersTest` and `Slice01SavesThatStartNothingTest`. `ConnectionFieldChange.Slice02ConnectionsSayWhoUsesThemTest` and `WriteBackMappingForNewAdditionalFieldIntegrationTest` are still on the list; no reason is recorded for them in this feature. |
| Mutation | Gate met on both stacks. `ConnectionAdditionalFieldsController.cs` alone stands at 2 of 9 and was accepted: what is left are texts the page words itself and one unreachable message. |
| E2E | Result not recorded in the workspace. |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`). |

## Knowingly open

- Deleting an unused field is one click with no undo (M48, accepted).
- Additional fields per level wait for the follow-up Epic #6927 (M26).
- "Copy mapping from..." copies the item types only (M63).
