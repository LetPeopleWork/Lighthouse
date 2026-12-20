# Story 6922: Active Work on any level

Delivered 2026-12-20 (one slice, the last Story of Epic 6455 "Levels, as many as needed"). On a unit page of any level,
the Active Work column tells which items are being worked on: an item is active when some Team has a work item in
progress anywhere below it, at any depth. The tooltip names the Teams the reader may see, in the configured words of
the level; an item active only through Teams the reader may not see shows active without names. The whole-candidate
review was accepted at `d116bd65c` with no findings; EXAMINE accepted E1 to E6 under the maintainer's observation-gap waiver (D9): no admitted probe runs the app.

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| S1 (#6922) | The walk below each item reuses the one any-depth walk; the list answer gains `activeThroughUnreadableTeams` (reference ids only); the tooltip speaks the level's item word and the Team word, with readable links in both themes; the active-work rows of a host test moved to the port | `f4559aa93`, `67df11f0f`, `4e8c01e8a`, `337a16c81`, `c4e0e7b72`, `aa01d4ecb` |

Decisions D1 to D9 and host rulings H1, H2 in `docs/feature/story-6922-active-work-on-any-level/feature-delta.md`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited: D1 (today's sentences, configured words), D2/D4 (hidden Teams: active, no names, only reference ids travel), D3 (the Team decides at any depth), D5 (no usage-data event), D6 (sketch; the hidden rule on level 2 too), D7 (thorough), D8 (tooltip links in the tooltip's text colour, underlined), D9 (end-of-day wrap-up; the by-eye contrast check skipped by the maintainer). The candidate review checked D1-D4, D6, D8, H1 and found no departure. |
| Docs prose | Deferred to the joint 6455+6349 docs pass (maintainer 2026-12-20): the Active Work column on upper units' item lists. |
| Screenshots | Deferred to the joint 6455+6349 finalize (maintainer 2026-12-20). |
| Demo data | N/A, because the demo already holds Teams with work in progress under level-2 items; the Three Levels scenario of feature B shows a level-3 unit whose items now read active through them. |
| Website assets | N/A, because no asset under `docs/assets/` changed (screenshots deferred). |
| Clients (CLI, MCP) | N/A, because no client reads the list's `activeWork` (`git grep` over lighthouse-clients finds none); the new field is additive. |
| Context map, `ARCHITECTURE.md` | N/A, because no new concept, event or edge: Work Items reading Forecasting Contracts is an existing edge (DESIGN, checked by the candidate review). |
| Usage-data event | N/A (D5): the indicator is passive. |
| Expensive tests in the area | `Slice04OneListPerOwnerScenarios` lost its active-work rows to the port-level oracle; it stays on `HostUsersStillToMove` because its other rows compare against HTTP routes and refusals. |
| Mutation | Done: backend 93.33 % and frontend 91.18 % on changed lines (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

Found by the pre-push gates after EXAMINE: the walk read an item's work directly, which the rule that only Work Items, Forecasting
and the Teams' metrics read it refuses (`OnlyOwnersReadFeatureWorkArchUnitTest`); fixed in `aa01d4ecb` with the same Team ids
through `Feature.LeafUnitIdsOf`, verified by 2319 tests (every architecture test, the oracle, the list tests, DI). The
craft's architecture run had named only three of the architecture classes.

## Knowingly open

- The contrast of the tooltip links was not checked by eye (maintainer chose to skip it); the tests compare the link colour with the tooltip's text colour.
- A walk that loops synchronously would leave a thread spinning after the oracle's 20 s guard fails (oracle review finding 4, accepted).
