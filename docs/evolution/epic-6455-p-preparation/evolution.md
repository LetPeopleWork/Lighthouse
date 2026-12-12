# Epic 6455 feature P — Preparation for levels

Delivered 2026-12-12. Stories A1 #6846, P1 #6847, P2 #6848 and P3 #6849 of Epic 6455 (levels, as many as needed).
Workspace: `docs/feature/epic-6455-p-preparation/`. Design: `docs/feature/epic-6455-deeper-hierarchies/design/`.

## What was delivered

Mostly behavior-free preparation; the one visible change is that addresses and answers name a level by its number.

- **S1, A1 #6846. A level is named by its number.** The API, the Organization pages, the Connection mapping, the
  upgrade notes and the data freshness settings say `1` for the Teams and `2` for the level above, never the words
  Team and Portfolio. An unknown level answers 404, as before. (`fbce61ef3`..`ffb219bba`)
- **S2, P1 #6847. Throughput and the forecast sample are values of their own**, and the forecast window, its rules
  and the throughput status move to Forecasting. Forecasts and charts show the same numbers. (`55fc71f5c`..`249df308a`)
- **S3, P2 #6848. Team and Portfolio settings are read from the module that owns them**: leaf capacity and forecast
  fingerprint from Forecasting, the default size guess from Work Items. Writers still also write the old columns;
  A2 ends that. (`0ede02142`..`c5a726abc`)
- **S4, P3 #6849. Stored rows say the level of their unit**: the four daily snapshot tables, permissions, group
  rules, API key permissions, refresh logs and type loss notices carry a `LevelId`, filled for old rows by the
  migration on SQLite and Postgres. (`7f3b59438`..`d28b34c2d`)

## What was learnt

- **The compare probes had a built-in default base**, the base of the Story each was written for. The second
  examination left the base out, compared four weeks of other work against the candidate, and judged the forecasts
  a product violation. The probes now refuse to run without a base (`3d660d6fb`).
- **`HistoricalSchemaPatch` needs every table a new column lands on**, with the migration that adds the table, or
  older-schema tests fail with "no such table". The first full gate of S4 caught it (`ee045d916`).
- **Mutation runs go through `/mutation-testing`.** Three improvised Stryker runs failed on host-starting test
  classes; a class-name filter fixed it. `perTest` gives the same survivors as `perTestInIsolation` at a third of the
  time, so it is now the skill's default (`dca28e1f0`).
- **An oracle edited after its approval refuses the candidate close** (OracleChanged), even for a test-only fix. The
  S3 oracle was approved again before the candidate review passed.
- **A sleeping ServiceNow developer instance** stops the ServiceNow E2E wizard and hangs Verify Backend. It is now a
  rule in `docs/ci-learnings.md`.

## EXAMINE

Two examinations; the maintainer skipped the third.

- First (`ab21bad53`): E4 met, the forecast, refresh, deliveries, access and platform answers identical against the
  feature's own base `fdb219382`, and the metrics answers different only by the new `LevelId` column. E1–E3 and
  E5–E7 not examined.
- Second (`88afabea8`): rejected, against old default bases (see above).
- The maintainer waived E6 and E7 as observation gaps (`4008399c0`). E1, E2, E3 and E5 cannot be waived while not
  examined; they rest on the oracles `LevelsWireContractTest`, `levelNumbers.test.ts` and
  `SettingsAreReadFromTheirOwnerTest`, the reviews and the full test suites.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: `docs/settings/refresh.md` says each value names its level by number in `levelId` (S1). No other page describes a changed thing. |
| Screenshots | N/A, because no page looks different: the Organization and data freshness pages still show the configured words, only the values behind them changed. |
| Demo data | Done in S3: `DemoDataService` writes the settings to their owning modules too (`DemoDataServiceTest`). The level numbers come with the migration. |
| Website assets | N/A, because no asset in `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A for this feature: the clients call none of the changed routes (Organization, Connection mapping, upgrade notes, data freshness). The Epic's client major version comes with D3. |
| Context map, `ARCHITECTURE.md` | Done in S2 (`477abfd3d`): ADR-270 and `ARCHITECTURE.md` §4 place the forecast window, its rules and the throughput status in Forecasting. S1, S3 and S4 add no context, edge or term. |
| Usage-data event | N/A, because the feature adds no user action (DEVOPS of the Epic: "P, A and B3 bring no new action"). |
| Mutation | Done per slice (`mutation/results.md`): S1 90.38 % backend, 98.72 % frontend; S2 85.40 % after the kill round; S3 77.42 % on the narrowed set with the survivors on unchanged lines accepted; S4 92 % on the changed lines (74.19 % over the files). |
| Release notes | N/A; written at /release. |
