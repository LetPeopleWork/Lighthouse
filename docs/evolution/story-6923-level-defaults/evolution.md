# Story 6923: shared defaults live on Connection mapping, by level

Epic 6349 Story S1. Workspace: `docs/feature/story-6923-level-defaults/`. Delivered 2026-12-22 in three slices through
the nwdes route (rigor thorough: Opus builds, Sonnet reviews; M43).

## What shipped

- **S1:** a connection holds its shared defaults per level, in the table `ConnectionLevelDefaults`. A start-up step fills
  the table once from the former defaults, and nobody's value changes. It fills only a connection that has no level row
  yet, so a level added later starts empty.
- **S2:** a System Admin edits the defaults of each level on Organization, Connection mapping. Every level offers Parent
  sources and Estimation. The level right above the Teams also offers the Dependency, Size Estimate and Feature Owner
  field. A change that moves what units fetch asks first.
- **S3:** the defaults box left the connection page. The unit pages say "Level default: ...".
- **Found and fixed on the way:** saving the connection page no longer writes outdated defaults back (`463b9045c`). The
  question before an update speaks in the level's own words and gives no number (`d9c4e53da`).

**Commits:** `1421f427e`, `302502d4e` (S1); `9acaa1d5c`, `9ce4b435e`, `617beb644`, `e6012cf55`, `8f40c4be5` (S2);
`1e8905a7d`, `3e1bfa023` (S3); `6da4d1d42`, `426acafa4`, `1a9d388da`, `b492de462`, `463b9045c`, `0c3d150e4`, `6e05224a6`,
`8b354f90b`, `322db384f`, `d9c4e53da` (tests, fixes and mutation); `f990f2403` (examination).

## Gates

| Gate | Result |
|---|---|
| Tests | S1: build with 0 warnings, 66 of 66 acceptance tests, 16490 of 16490 fast tests. Candidate review: 534 backend and 616 frontend tests of the area. Full `dotnet test`, full `pnpm test` and E2E numbers: not recorded. |
| Mutation, backend | 81.80 % of whole files (472 of 577), 85.33 % of the changed lines (192 of 225), all runs together. |
| Mutation, frontend | 60.54 % in the first run, 88.82 % after the kill round. |
| EXAMINE | E1 and E2 met. E3 and E4 are observation gaps, waived by the maintainer (2026-12-21). |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1, M5, M8, M20, M23, M25, M27, M29, M33, M35, M36, M37, M62: see the table in `../epic-6349-shared-settings/evolution.md`. Two departures there touch this Story: M20 in the docs, and M37 in the wording of the update question. |
| Docs prose | Done in the joint pass (`b94eb640c`, `4a0239962`, `0873047c8`): `docs/settings/connectionmapping.md`, `docs/teams/edit.md`, `docs/portfolios/edit.md`. The pages still write "Connection default" for the unit's choice, see "Knowingly open". |
| Screenshots | Done in `8114ac9f8`: `connectionmapping.png`, `connection-defaults.png`, `team_estimation_connection_default.png`, `parent_sources.png`. |
| Demo data | Done without a change: demo connections get their level rows from the same start-up step. |
| Website assets | `docs/assets` pictures changed in `8114ac9f8`; the website reads them from `main`. The check of the website itself belongs to the release. |
| Clients (CLI, MCP) | N/A, because the clients are not a constraint (M53). The old connection members stay in the API for one release. |
| Context map, `ARCHITECTURE.md` | Updated in this finalize: glossary row "Level default", the table `ConnectionLevelDefaults`, `SharedSettingCatalogue`. |
| Usage-data event | No new event (M36). `ParentSourcesSavedWithSeveralEntries` (25) moved to the level defaults and is listed in `docs/settings/usagedata.md`. |
| Expensive tests in the area | One move: the rows about a field in use went to the service port (`AFieldInUseCannotBeRemovedTest`). No class left `HostUsersStillToMove`; each class that stays has its reason in the Epic's `feature-delta.md`, "Test move-down (story-6923)". |
| Mutation | Gate met on both stacks. One backend scope alone (the level-defaults files) stays at 79.25 %, one mutant below the gate, and was accepted: 12 of its 22 survivors are null guards, 5 are log lines and 5 are equivalent. |
| E2E | The specs drive the defaults from Connection mapping (`426acafa4`); the run's result is not recorded in the workspace. |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`). |

## Knowingly open

- The docs pages still say "Connection default" where the page says "Level default" (M20).
- The former default columns and the three old members of the connection API are still written and served. Story #6937
  drops them one release later (M44).
- When several replicas start together after the upgrade, one may restart once (M35, accepted).
- Closed Items Cutoff and more settings per level wait for the follow-up Epic #6927 (M26).
