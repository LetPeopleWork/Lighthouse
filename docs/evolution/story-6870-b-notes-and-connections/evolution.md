# Story 6870 B — Notes and connections

Feature B of three for ADO #6870 (A, B, C). Workspace: `docs/feature/story-6870-b-notes-and-connections/`; decisions and design:
`docs/feature/story-6870-owner-writes-outside-modules/feature-delta.md`.

## What was delivered

Backend only, behaviour-free, with no migration. The list of writers that sit in no module went from 10 lines to 6.

- **B1.** Promises writes the notes of a Delivery. The notes controller no longer holds the database context, and a new rule
  forbids that for every API type.
- **B2.** A connection merges its own settings on a save, and Tracker integration builds the demo connection.

## What was learnt

- The old tests did not see the order of the checks on a note, nor the demo connection as a whole. Both first test reviews found
  that by breaking the code on purpose. The tests pin both now.
- The notes controller took the database context in its constructor, so 47 stored types counted as reached by the web API. Without
  it, `KernelCatalogue` names 171 types that the web API reaches.
- The rule on the adapters of other modules also caught Promises' own adapters. It now leaves out Promises only, with a made-up
  offender as proof.
- Every examine command that compares answers between two versions had stopped working: it pinned a random number service that is
  gone. They work again, take a note through its life, and say why a capture failed. The first examination could not see the notes
  or the migrations, so `ef-model-unchanged` now also lists migration files changed since a version.
- The commands that compare two versions build both, and the default limit of 60 seconds cut that off. They have 30 minutes now.
- The examiner's architecture command ran without the five live-tracker exclusions. With them it took about 3 minutes instead of
  10 to 12. That is the likely cause of the slow runs, not a proven one. `CLAUDE.md` now asks for them in every backend filter.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M5: settled with feature A. M6: done in B2. M7: the four lines stay. M8: this push. |
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | The demo connection is built in another place with the same settings; `DemoDataFactoryTest` compares all 18. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done with B1. B2 changed no context and no edge. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Expensive tests in the area | `WriteBackMappingForNewAdditionalFieldIntegrationTest` moved off the web host. `ArchivedDeliveryWriteRefusalIntegrationTest` lost its four rows on notes and keeps the others, so it stays on `HostUsersStillToMove`. |
| Mutation | Backend 86.65 % (305 of 352); 39 of 41 on the changed lines. Frontend N/A, because no frontend file changed. |
| Final review | Accepted, no findings. It also served as the slice review of B2. |
| EXAMINE | Accepted in the third round, 7 of 7 met, nothing waived. The first two could not see the notes compared with the old version. That comparison shows all 48 Delivery answers the same, notes included. |
| Full backend tests | 19,947 passed, 2 skipped, 0 failed. Run before the last rebases, after which the solution was built again without a warning. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Two of the six lines go with feature C. Four stay on purpose.
- No test sees where the merge stands between the refusals and the commit of a connection save. Nothing in between reads what it
  writes, so a user cannot notice.
- No test reads the merged settings back from a database; the save tests use a store that is not a database.
- An archive between the check and the write of a note still lets the note through, as before.
