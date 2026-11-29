# Epic 6474 feature A — Teams and Portfolios become units on levels

Delivered 2026-11-29. Feature A of four of Epic 6474 "One structure": DISCUSS slices 01, 02, 03, 04 and 07, ADO Stories
6483 to 6489 (all Closed). Pushed as `fa045eb95`; CI run 46289852412 green.
Workspace: `docs/feature/epic-6474-a-units-on-levels/` (nwdes feature `epic-6474-a-units-on-levels`, slices S1 to S5).
Product authority: `docs/feature/epic-6474-one-structure/feature-delta.md`.

## What was delivered

The promise of the feature is that nobody's numbers change: the structure underneath Teams and Portfolios changes,
and what a user or an API client sees stays as it was, apart from the refusals below.

- **S1, slice 01 (Story 6483): a check that nobody's numbers change.** `NumbersStayTheSameTest` records, for every
  Team and Portfolio of the demo data and of an upgrade fixture shaped like real installs, the item counts by type,
  the 90-day throughput, Work Item Age and every Feature's When-forecast percentiles on pinned draws. Every later
  slice ran it; it fails naming the unit and the number. Test only.
- **S2, slice 02 (Story 6484): two levels named from Terminology, and item types per connection and level.** An
  expand-only migration and a start-up migrator give every installation two levels: level 1 where the work is done
  (Teams, Work Items) and level 2 that groups it (Portfolios, Features), named from the installation's own
  Terminology. Each connection maps its item types onto the two levels, once each ignoring case; a type that a Team
  and a Portfolio of one connection both read sits on both levels. A connection with no units on a level gets
  today's create defaults (User Story and Bug on level 1, Epic on level 2). `GET /terminology/all` returns the same
  eight Team, Portfolio, Work Item and Feature entries, now served from the levels; `PUT /terminology` writes them to
  the levels under today's Premium and System Admin guard and still writes the old rows for the previous release.
- **S3, slice 03 (Story 6485): every Team and Portfolio is a unit on its level.** Same ids, routes and payloads.
  Creating one creates its unit and publishes `UnitCreated`; deleting one publishes `UnitDeleted`, which replaced
  `TeamDeleted` and `PortfolioDeleted`. The reactions to `UnitDeleted` remove everything keyed to the unit: its
  members (user permissions, SSO group mappings, API-key rows; a key left with no row is deleted, never widened),
  its reports, its snapshots and its refresh log. Today's delete left members and snapshots behind; the maintainer
  chose on 2026-11-28 to remove them.
- **S4, slice 04 (Story 6486): a unit reads its subset of its level's types.** Each unit's fetch reads its subset
  of the types its connection maps to its level, equal to its old list ignoring case (only a unit whose spelling
  changes to the connection's spelling refetches once). `/teams` and `/portfolios` still return it as
  `workItemTypes`. A write naming a type that the connection does not map to the unit's level is refused with 400
  (`team-item-type-not-on-level`, `portfolio-item-type-not-on-level`) naming the type, the level and the
  connection, for everyone, System Admins included, and nothing is saved. A level still on its create defaults
  accepts the type and adds it. A Jira, Azure DevOps or CSV unit with no types carries `needsItemTypes`, is not
  refreshed by schedule or by Update (409 `unit-needs-item-types`) and keeps its data.
- **S5, slice 07 (Story 6489): a Team's forecasting inputs live in Forecasting.** Feature WIP, the throughput window
  and the forecast filter rules live in Forecasting's `LeafCapacity` record (table `LeafCapacities`, one row per
  Team, keyed by its id with a cascading foreign key), copied by an expand-only migration and a seeder, and
  written together with the Team columns for the previous release. The forecast run, its fingerprint and its filter
  read the record. Team settings payloads are unchanged and forecasts give the same answers. Feature WIP became one
  whole number of at least 1 on the way, in Story 6737, which was delivered and finalized on its own
  (`docs/evolution/story-6737-feature-wip-is-a-number/evolution.md`).

## Commits

Code commits (`git log --oneline c12de3566~1..HEAD -- Lighthouse.Backend Lighthouse.Frontend`), by slice. The run
records (`chore(structure): record …`) and the design documents are in the same range and not listed.

| Slice | Commits |
|---|---|
| S1 | `60051fc6f` |
| S2 | `2d11fb367` prefactoring, `3d5ac988c` and `00814f24c` oracle, `49a58acf0` feature, `bc3426e58`, `742c1fde4` refactors, `543e96a3e` fix |
| S3 | `5e0715ea3` and `971605aeb` prefactoring, `b49a71a5f`, `b5b7adc94`, `c835a04cc`, `effd1bacd` oracle, `927058cca` and `fdaf3f1d2` feature, `d623d339b`, `57b25d121`, `f6556a648` refactors, `845ef9d5c` and `4c4391a07` tests, `dc35a2725` fix (a restricted API key is created with its permission rows or not at all) |
| S4 | `a2214a81e` prefactoring, `73cf705f7`, `c26e6c1ac`, `03783cdc1`, `06f4767e6` oracle, `d0d6657fe`, `a1bc94f65` feature, `43241ff6e` fix (the later of two first saves on a connection answers 409), `fd7964ffb`, `c6d85880e`, `d0e27fbd3`, `24afbf2c9`, `02e716217` refactors, `b4e8e8d18`, `ae6e409ae` test fixtures |
| S5 | `9b6e54ba8` oracle, `ea9e33845` feature, `6637dc2ee`, `9d07b8796` refactors; after Story 6737: `2b07fadd6` revised oracle, `8936920dd` feature, `aec81aaef`, `fb774b1da`, `253b3e11b`, `16305c5c1` refactors |
| Mutation | `17b37ee77`, `397761d08` |

Story 6737's own commits (`ccbb378a0` to `a923c9e7e`, with `95dd1c921`), Story 6647's test moves and the dependency
updates fall in the same range and belong to their own records.

## Gates

Backend `dotnet test` (filtered) 16,077 passed; `pnpm test` 10,605 passed; `dotnet build` and `pnpm build` clean.
Whole-candidate review: first rejected with one gate finding (the S1 oracle support `UnitNumbersRecorder.cs` had
changed after its approval, when slice 5 wired the leaf capacity into it); accepted at `8d9a5b3dd` after the
acceptance-designer reviewer re-approved the S1 oracle at its current bytes, with no findings, on the runs at
`58271f2cd` (touched classes 1,102 passed, architecture 369, design checks 197). EXAMINE accepted: no admitted
public probe could observe the six expectations E1 to E6, so the maintainer waived each of them on 2026-11-29, each
with the tests that cover it (`NumbersStayTheSameTest`, `TwoLevelsFromTerminologyTest`, `MappingFromUnitsTest`,
`UnitsOnLevelsTest` with `UnitsOnLevelsDeletedTogetherTest`, `UnitReadsItsSubsetTest` with
`UnmappedItemTypeWireContractTest`, `LeafCapacityInForecastingTest`).

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done in this commit: `docs/teams/edit.md` and `docs/portfolios/edit.md` ("Work Item Types") say that a connection keeps one list of types per level, that a type not on it is refused for everyone, and that a Jira, Azure DevOps or CSV Team or Portfolio with no types is not updated. Checked and unchanged: `docs/settings/terminology.md` (renaming the eight terms works as before, the words are the same), `docs/settings/configuration.md`, `docs/teams/detail.md`, `docs/settings/refresh.md` and the connector pages under `docs/concepts/worktrackingsystems/` (their "Work Item Types" passages say nothing the change makes wrong). The levels have no screen yet, so no Levels section; that is feature C. |
| Screenshots | N/A: feature A changes no screen. The only frontend lines it touched are Story 6737's, which checked its screenshots. |
| Demo data | N/A, nothing to add: the demo Teams and Portfolios are units on the two levels like every other Team and Portfolio, and `NumbersStayTheSameTest` (DemoData case) and `DemoDataFactoryTest` pass in the backend gate. |
| Website assets | N/A: no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | Deferred by the maintainer to slice 14 (feature D): DISCUSS (M1, M9) decided that the 400 on an unmapped type is a breaking change for the clients, shipped with a major client release that also reads the levels. Until then a client that writes a type not on the level gets the 400 with its `code`. |
| Context map, `ARCHITECTURE.md` | Done in this commit: ADR-270 (header, Decision 1 rows of Organisation set-up and Forecasting, the open-host edge, R-OS5 and ratchet candidate 5, the pivotal events and the event table, the glossary rows Level, Unit, Connection mapping with the level's item types, Unit's subset, Needs item types, Terminology, Feature WIP and Leaf capacity, Decision 8) and `ARCHITECTURE.md` §4 rows 3 and 4 and the open-host rule. Still target only: a third level, levels above the Feature, one entity type for a unit, and the Organisation UI surface for the levels (feature C). |
| Usage-data event | N/A, as DESIGN and DEVOPS decided (D13): every slice of feature A is invisible to a user, so nothing is started that an event could count. |
| Mutation | Done in `17b37ee77` and `397761d08`: backend **80.88 %** (313 of 387) on the lines feature A changed; frontend N/A, because every frontend line it changed is Story 6737's, mutated there (85.71 %). Deviations recorded in `docs/feature/epic-6474-a-units-on-levels/mutation/results.md`: the acceptance suite is left out except for the database-backed Organisation set-up files of round A, which run with `Tests.Acceptance.OneStructure`; `coverage-analysis: perTest` instead of `perTestInIsolation`; a class-level filter of the 84 unit-test classes that name a mutated type instead of whole namespaces. |
| Release notes | N/A; written at /release. |

## Decisions taken in AFK mode, worth a look

- **The S1 oracle was re-approved after slice 5 changed its support.** Slice 5 wired the leaf capacity into the
  recorder that `NumbersStayTheSameTest` uses; the whole-candidate review refused the candidate on that, and the
  acceptance-designer reviewer re-approved the oracle at its current bytes. The recorded numbers did not change.
- **EXAMINE accepted on six waivers.** The examiner's public probes could not see levels, Terminology, the delete
  clean-up, the item-type refusal or the leaf capacity, so all six expectations are covered by tests only, not by
  an independent observation.
- **Readers outside the forecast run still read the Team columns.** The Team payload, SLE, the Refinement need,
  process behaviour, the manual How Many, the backtest, the reality check and `HasForecastFilter` read the
  dual-written Team columns, which hold the same values as the leaf capacity. They move to the record in the release
  that stops writing the columns.
- **Old data stays and is written twice.** `WorkItemTypes`, the eight Terminology rows and the Team capacity columns
  are kept and written beside their new owners, so a rollback to the previous release reads the same values. A unit
  that the previous release edited is detected at the next start and only that unit is re-derived.
- **A level on its create defaults widens.** On a connection that had no units on a level at the upgrade, or one
  added later, a type a unit names is accepted and added to the list; every other level refuses it. Until feature C
  gives the levels a screen, an installation cannot add a new type to a level that was filled from its units.
- **Mutation was scoped down** (see the Mutation row): the score covers the unit tests plus the one acceptance
  suite for the database-backed files, not the whole acceptance and integration suites.
- **`UnitCreated` has no handler yet.** It is published by the unit life cycle and nothing reacts to it.
