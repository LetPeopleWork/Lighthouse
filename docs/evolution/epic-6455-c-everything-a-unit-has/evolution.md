# Epic 6455, feature C: everything a unit has

Delivered 2026-12-19 (slices S1 to S5 of Epic 6455 "Levels, as many as needed", Stories 6853, 6854, 6855, 6856 and 6857).
Feature C makes a unit on any level above the Teams hold everything a Portfolio holds. The whole-candidate review was
accepted at `53a4ebf60` (`0f93d2427`); EXAMINE accepted 13 of 13 expectations (`b243990c1`). The reports and roles fixes found while checking S2 to S4 shipped as their own
feature, see `../epic-6455-f-reports-roles-fixes/evolution.md`.

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| S1 (#6853) | Flow metrics and their history of a unit on any level, in the words of its level; a refresh also clears the metrics of the units above; every size title and hover names the unit's own items | `3764a6885`, `0168ddb08`, `0d7dbaeda`, `8c2734fb7`, `afe07073c`, `06b8340cb` |
| S2 (#6854) | Access, reports and API keys on any level: a role, a report owner and an API key scope each name a unit (level and number); the Access tab, the scope picker and the view-everything switch work on every level | `635163ea0`, `52888d6d8`, `dd1fc90dc`, `f3993ee16`, `d7431ea96`, `95c18bcad`; the Story 6920 fixes (units below and children of an upper item) `59fda43bb`, `0dad83ddc`, `894263f65` |
| S3 (#6855) | Deliveries by hand on any level: the Deliveries tab and the Overview chips, the history walk across several levels | `7ec3ad62e`, `22fdbebf8`, `3fc5ef097` |
| S4 (#6856) | Deliveries by rule and from a tracker on any level; the rule and source answers name a unit, not a Portfolio; a Delivery with no chance still reads as cannot forecast | `d58bdd697`, `7e999d2a7`, `9383892d7` |
| S5 (#6857) | Free tier by level position: above level 2, the units of a level are frozen without Premium (open and delete only), by the place of the level, never by its number; the Levels box says so and calls its fields Name and Item name, with helper text under the singular fields only | `987ae3d00`, `f423df363`, `0e554916d`, `59e5cd9a3`; gate fixes `37bba337c`, `a31be15dd`, `cff527075`; helper text `e5516f729` |
| Close-out | A Team's refresh clears the forecast of its upper units on their own level (found by the candidate review, shipped with the fix feature) | `fe6f9d980`, `c7475d012` |

Decisions DL44 to DL61 and DL73, DL74 in `docs/feature/epic-6455-deeper-hierarchies/feature-delta.md`.

Mutation: per slice in `docs/feature/epic-6455-c-everything-a-unit-has/mutation/results.md`, and its "Close-out" section.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: `docs/settings/terminology.md` (Name and Item name, the frozen levels and their notice), `docs/licensing/licensing.md` (frozen levels), `docs/concepts/concepts.md`, `docs/portfolios/detail.md` (everything a unit has on every level, the Delivery grid), `docs/settings/rbac.md` and `docs/settings/apikeys.md` (a scope names a unit on any level, "access to everything"), `docs/reports/reports.md` (owner per level). The finalize commit carries them. |
| Screenshots | Deferred to the end of Epic 6455 (maintainer), together with those of feature B and the fix feature. |
| Demo data | N/A, because the in-app Three Levels scenario of feature B already shows a third level with Deliveries, reports and roles; no new demo shape is needed. |
| Website assets | N/A, because no asset the website hot-links changes before the screenshots run. |
| Clients (CLI, MCP) | N/A, because E4 checked the CLI and MCP against three levels on `origin/main` `79f03df0d` and no code was needed (lane E, commit `d1061e69b`, not yet on main). |
| Context map, `ARCHITECTURE.md` | Done in the finalize commit. `UnitItemsRefreshed` was already in ADR-270 and `ARCHITECTURE.md`. Added: the "Organisation set-up → Licensing" edge (`UnitsHeldOn`), the glossary row Frozen level (free tier by position), and the Licensing line of `ARCHITECTURE.md` §4. `UpperUnitDeliveryView` is a view name inside Promises, not a context term: no change needed. |
| Usage-data event | N/A, because feature C adds no event: `UsageDataEventName` and `docs/settings/usagedata.md` did not change, and the existing events (tab openings, level add, rename and remove) already cover every level. |
| Expensive tests in the area | Done: `HostUsersStillToMove` lost 26 lines in C and none was added (candidate review R3). The Reports and Access classes that DL61 left for the test lane stay on the list; their move runs in lane T. |
| Mutation | Done: every slice at 80 % or more on each stack it changed. Backend: S1 92.6 %, S2 Access 89.7 %, S2 Reports 100 %, S3 88.6 %, S4 85.0 %, S5 91.1 %; frontend: S1 96.5 %, S2 93.2 %, S3 81.3 %, S4 100 %, S5 90.7 %. Close-out (backend) 84.5 %, `OrganisationStructureQuery` 100 % after a kill round. |
| Release notes | N/A; written at /release. |
| Maintainer decisions | Audited against DL44 to DL61, DL73 and DL74. The candidate review checked DL13, DL14, DL26, DL44, DL47, DL48, DL73 and DL74 and found them held. Departure: DL14 (see below). DL44 (the freeze stands) is pinned by `FreeTierByPositionTest` for settings, refresh, read, delete and level add and remove. DL47, DL48 and DL74 match `LevelNamesDialog.tsx` (Name and Item name, helper text under the singular fields only). DL73 matches the notice text in `LevelsBox.tsx`. |

## Knowingly open

- DL14 renames still open (deferred by the maintainer, timing open): `PortfolioMetricsView` (frontend) and `PortfolioMetricsController`, the Team and Portfolio report controllers (`PortfolioReportsController`, `TeamReportsController` and their note controllers), `PortfolioRepository`, `GetPortfolioIdsForTeam`, the `ApiKeysSettings` chips "Team Admin" and "Portfolio Admin" and its "Portfolio #n" fallback. The line of the feature delta that defers them conflicts with the text of DL14; the candidate review recorded this as non-blocking.
- Open question for the maintainer: does adding a Delivery or a Report to a frozen unit count as changing it? Today it is allowed and no test pins it either way (`FreeTierByPositionTest` pins settings, refresh, read, delete and level add and remove only).
- Legacy `UnitId.ForPortfolio` uses remain in `UpperUnitCollectionEndpoints`, `UpperUnitEndpoints` and `DemoController`.
- Lane E (`d1061e69b`) with the client check is not on main yet.
- The old owner columns of reports and role scopes stay filled for older clients; the contract step is collected as a follow-up item for the Epic 6455 finalize (DL66).
- DD27 from feature B (write-back by level) is still a known gap for Epic #6349.
