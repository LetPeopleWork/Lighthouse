# Epic 6455, reports and roles fixes

Delivered 2026-12-19. A fix feature of Epic 6455 "Levels, as many as needed", run between S4 and S5 of feature C (DL67).
It repairs what the check of a level-3 unit found in S2 to S4: reports, roles and the Delivery grid assumed two levels.
The whole-candidate review was accepted at `c7475d012` after the forecast fix `fe6f9d980` (`a47a2d43f`). EXAMINE accepted 12 of 12 expectations (`b243990c1`), on a second
run through the declared test commands after the first found no running instance.

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| F1 | A report owner carries its level; the app reads and opens reports by level and number; level-aware report and note routes (`/levels/{level}/units/{n}/reports`); the old Team and Portfolio routes stay for older clients (W17, W18, DL70) | `99fbdf047`, `733474191`, `bae3cb9d2`, `4ad48184d` |
| F2 | The bulk report wizard has one owner group per level, highest level first, each with Select all; the report lists and the bulk result show no owner icon (DL62, DL71) | `4ee018870`, `09b285091`, `2580cfd5c` |
| F3 | The Access notice says "access to everything" on every level (DL63) | `6ca16fc14`, `5b72ea01a` |
| F4 | The Delivery grid on any level: its words follow the level, its chance comes from the child items on level x-1, it has no Team column; the stored per-item list of a Delivery holds the items of every level (W21, W22, DL68, DL72) | `432e52ceb`, `47aaa627f`, `0ab8e7733`, `39bdbec5b` |
| Close-out fix | A Team's refresh clears the forecast of its upper units on their own level; the forecast controller finds an upper unit by its own level | `fe6f9d980`, `c7475d012` |

Mutation: per slice in `docs/feature/epic-6455-f-reports-roles-fixes/mutation/results.md`, and the close-out section of `docs/feature/epic-6455-c-everything-a-unit-has/mutation/results.md`.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done in the same finalize commit as feature C: `docs/reports/reports.md` (owner column and bulk owner step per level), `docs/settings/rbac.md` ("access to everything"), `docs/portfolios/detail.md` (the Delivery grid: level words, no Team column, chance from child items). |
| Screenshots | Deferred to the end of Epic 6455. Affected: the bulk owner step (`report_bulk_owners.png`) and the Access notice (`rbac_systemwiderules_notice.png`). |
| Demo data | N/A, because the fixes change no data shape the demo shows. |
| Website assets | N/A, because the two images above are deferred with the screenshots. |
| Clients (CLI, MCP) | N/A, because E4 checked the CLI and MCP against three levels on `origin/main` `79f03df0d` and no code was needed (lane E, commit `d1061e69b`, not yet on main). The new report routes only add paths. |
| Context map, `ARCHITECTURE.md` | N/A, no change needed: no new context, edge, event or glossary term. The report owner as a unit (level and number) is already in ADR-270 from feature C. |
| Usage-data event | N/A, because no feature became usable that is not covered by an existing event; `docs/settings/usagedata.md` is unchanged. |
| Expensive tests in the area | F4 touched `DeliveriesControllerIntegrationTest`, which asserts likelihoods through a web host; the stored-list and chance rows moved to unit level (`cf781ee03`, `39bdbec5b`). `HostUsersStillToMove` gained no line. |
| Mutation | Done: F1 backend changed lines 100 % (whole files 69.05 %, compile-error mutants excluded), frontend 83.78 %; F2 frontend 95.16 %; F3 frontend 87.50 %; F4 backend 81.13 %, frontend 80.43 %; close-out backend 84.47 %. |
| Release notes | N/A; written at /release. |
| Maintainer decisions | Audited against DL62, DL63, DL68, DL70, DL71 and DL72. All followed: owner step per level with its footer and ceiling (DL62), the notice words (DL63), no Team column (DL68), the level-aware routes with the old ones kept (DL70), no owner icons (DL71), the stored per-item list on every level (DL72). |

## Knowingly open

- The report migration `NameReportOwnersByUnit` has a `Down` that re-adds a level-2 check and would fail on stored level-3 reports. It matters for rollback only (expand-only policy).
- F1 frontend: 18 accepted survivors, F4 frontend: 18 accepted survivors, listed in the mutation results.
- The DL14 renames and the question about Deliveries and Reports on a frozen unit are listed in `../epic-6455-c-everything-a-unit-has/evolution.md`.
