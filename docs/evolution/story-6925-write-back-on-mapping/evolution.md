# Story 6925: write-back lives on Connection mapping

Epic 6349 Story S3. Workspace: `docs/feature/story-6925-write-back-on-mapping/`. Delivered 2026-12-22 in two slices
through the nwdes route (rigor standard: Sonnet builds, Haiku reviews; M43).

## What shipped

- **S1:** write-back is edited on Organization, Connection mapping, under the Teams' level and the level right above it,
  after their defaults. It left the connection page. The block, its dialog and its messages all say "write-back". The
  block shows only where the tracker can take a write-back (`a8b42188c`).
- **S2:** only units on the Teams' level and on the level right above it write back. Units further up write nothing back
  through the mappings. Publishing the forecast of a Delivery is unchanged.
- Without Premium, mappings left over from a Premium time can be deleted, but not added or changed.

**Commits:** `9bd472ff6` (tests first); `8f46653c0`, `6b8a30178`, `c159f621f`, `37e3d501e`, `71cbbd29b`, `1d1aaf1f7`,
`aed13d1eb`, `8cc329cfc`, `587db8c2b`, `c224b55c6`, `a8b42188c` (S1); `88f6f7d34`, `7e85a478b`, `d8024847c`,
`cab40bc8d`, `84b5834ab`, `500d06568` (S2); `9e755330d` (mutation); `0c41bd094`, `8b7880759` (review); `d8a8a2fcc`
(examination); `b473aba56` (Sonar finding).

## Gates

| Gate | Result |
|---|---|
| Tests | S1: 5999 of 6002 affected frontend tests passed; the other 3 failed under load and passed when run alone. S2: one line of the architecture lists was missing, was added, and the class passed again. Numbers of a full backend and a full frontend run: not recorded. |
| Mutation, backend | S1: 72.45 % of whole files (305 of 421), 86.30 % of the changed lines (63 of 73). S2: 94.94 % (75 of 79), all 8 mutants on changed lines killed. |
| Mutation, frontend | S1: 78.86 % (347 of 440) in the first run, below the gate. The kill round was done by hand and no second run was made, so there is no new score. S2: N/A, because no frontend file changed. |
| EXAMINE | E2 met. E1, E3, E5 and E7 to E11 are observation gaps, waived on the maintainer's permission (2026-12-22, M49) and partly seen over the API. E4 and E6 were dropped because later decisions replaced them (`41851154f`). |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M32, M34, M40, M45, M49, M50, M51, M64, M67: followed, see `../epic-6349-shared-settings/evolution.md`. |
| Docs prose | Done in the joint pass: `docs/settings/connectionmapping.md` (Write-back, Without Premium), `docs/settings/worktrackingsystems.md`. The pages no longer say "Data Sync Mappings"; old release notes keep the word. |
| Screenshots | Done in `8114ac9f8`: `connectionmapping_writeback.png`. |
| Demo data | N/A, because no demo connection writes back to a tracker. |
| Website assets | `docs/assets` pictures changed in `8114ac9f8`; the check of the website belongs to the release. |
| Clients (CLI, MCP) | N/A, because the new route is additive and the clients are not a constraint (M53). |
| Context map, `ARCHITECTURE.md` | Updated in this finalize: `WriteBackMappingsAdministrationService`, and that units further up write nothing back. |
| Usage-data event | N/A (DV12), because write-back moved as it is and no event counted it before. |
| Expensive tests in the area | One host row about resolving without writing was dropped (`84b5834ab`). No class left `HostUsersStillToMove`. `QuietWriteBack.Slice01WriteBackCollectionTest` and `Slice04QuietWriteBackTest` stay; their move is not planned in this feature. |
| Mutation | Backend met on the changed lines. Frontend: 78.86 % measured, 1.14 points below the gate, survivors closed by hand; no score proves the gate. |
| E2E | Result not recorded in the workspace. |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`). |

## Knowingly open

- The frontend has no measured mutation score at or above 80 %.
- Write-back on the levels further up waits for the follow-up Epic #6927 (M26, M34).
