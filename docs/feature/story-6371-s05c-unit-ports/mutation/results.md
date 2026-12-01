# Mutation testing — Story 6371 S05c

## S1 — the unit reader and store; Organisation set-up and the connection delete check

Run 2026-12-01 against `ccbb07115` (S1 craft, review fixes and records). Per-slice run of the AFK
`refactor-review-mutation` wrap-up. Gate: 80 % on the backend; the frontend is N/A because S1 changes no frontend file.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6371-s1.backend.json` | **92.36 %** | 149 (+8 no coverage) | 145 | 4 | 8 | 8 m 25 s |

The filter selects the `Modules.OrganisationSetup` test namespace (the new adapter tests included) and
`WorkTrackingSystemConnectionControllerTest`.

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| `Adapters/Persistence/UnitReader.cs` | 20 | 2 | 0 |
| `Adapters/Persistence/UnitStore.cs` | 4 | 0 | 2 |
| `Application/Connections/ConnectionSaveService.cs` | 76 | 0 | 2 |
| `Application/Connections/WorkTrackingSystemConnectionUsage.cs` | 2 | 2 | 0 |
| `Application/Units/UnitDirectory.cs` | 5 | 0 | 0 |
| `Application/Units/UnitLifecycleService.cs` | 17 | 0 | 3 |
| `Application/Units/UnitSettingsService.cs` | 21 | 0 | 1 |

### Accepted survivors (equivalent)

- `UnitReader` lines 68–69, `AsEnumerable()` to `Reverse()` in `AllUnits`: its only caller,
  `WorkTrackingSystemConnectionUsage.FollowerGroupsByConnection`, groups the units by connection and then by what they
  follow, and the group's representative value is the same for every member, so the order cannot be observed.
- `WorkTrackingSystemConnectionUsage` line 32, `First()` to `FirstOrDefault()`: a `GroupBy` group is never empty.
- `WorkTrackingSystemConnectionUsage` line 31, the `","` separator to `""` in the follow key: moved unchanged from
  before the slice; it differs only for follow lists whose names concatenate to the same text, which the setting
  names cannot produce.

### No coverage

- `UnitStore` line 29: the throw for a unit whose level is neither Team nor Portfolio; `UnitId` cannot construct one.
- `ConnectionSaveService` line 193, `UnitLifecycleService` lines 25, 39, 91 and `UnitSettingsService` line 49:
  logging and a failure branch that predate the slice and were moved with their callers unchanged.

No kill round was needed.

## S2 — Flow metrics reads units through the reader

Run 2026-12-01 against `7aea161bd` (S2 craft and refactor), then one kill round. Gate: 80 % on the backend lines the slice
changed. The frontend is N/A because S2 changes no frontend file.

| run | config | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- | --- |
| S2, the 11 moved files | `stryker.6371-s2.backend.json` | 76.25 % (whole files) | 218 | 181 (+2 timeout) | 35 | 22 |
| kill round, `WithinSleOverTimeSeriesQuery.cs` | `stryker.6371-s2-kill.backend.json` | 77.78 % (whole file) | 7 | 7 | 0 | 2 |

**Lines the slice changed: 3 of 3 killed.** The move rewrote one line Stryker can mutate,
`WithinSleOverTimeSeriesQuery.cs:38`, the choice between the Team and the Portfolio reader. Its three mutants (the
condition always true, always false, and inverted) all survived the first run: no test told a Team owner from a
Portfolio owner with the same number. `WithinSleAnswersCarryTheMinimumTest` now asks for both and expects each owner's
own SLE; the kill round shows all three mutants killed.

The other changed lines (the constructor parameters and `using` lines) carry no mutant.

### Survivors outside the slice's lines

All 35 survivors and 20 of the 22 uncovered mutants are in old logic S2 did not touch, nearly all in the two demo-only
backfill handlers:

- `DemoBlockedHistoryBackfillHandler.cs`: 17 survived, 16 no coverage — the snapshot and transition matching
  (`OwnerId`/`OwnerType`/`RecordedAt` conditions), the day spreading arithmetic and the portfolio branch, which no test
  reaches.
- `DemoPercentilesBackfillHandler.cs`: 14 survived — the same snapshot matching and the made-up demo values.
- `WithinSleOverTimeSeriesQuery.cs:40` (`owner is null ? null : …`) survived the first run; it predates the slice.

They are left as they are: S2 moved these files' reads behaviour-free, and pinning the demo backfill's matching rules is
work for the Story that next changes them.

## S3 — Reports, Refinement, Promises, platform, seeding and the Delivery controllers

Run 2026-12-01 against `3673de38a` (S3 craft, review rework and review record), then one kill round. Gate: 80 % on the
backend lines the slice changed. The frontend is N/A because S3 changes no frontend file.

| run | config | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- | --- |
| S3, the 13 moved files and `UnitReader.cs` | `stryker.6371-s3.backend.json` | 74.36 % (whole files) | 504 | 409 | 95 | 46 |
| kill round, `UnitReader.cs` | `stryker.6371-s3-kill.backend.json` | 46.15 % (whole file, one test class) | 12 | 12 | 0 | 14 |

**Lines the slice changed: 22 of 22 killed.** One mutant on a changed line survived the first run:
`UnitReader.cs:71`, the Portfolio order in `AllUnitNamesAndCutoffs` turned descending. The test stored a single
Portfolio, so no order could show. It now stores two, the higher number first, and the kill round shows both order
mutants killed. The kill round runs only `UnitReaderTest`, so the reader's other members show as uncovered there; S1's
run measured them.

### Survivors outside the slice's lines

All 95 survivors and the 46 uncovered mutants are in old logic S3 moved behaviour-free and did not rewrite:

- `DemoDataService.cs`: 65 survived — the made-up demo values and scenario wiring.
- `DeliveriesController.cs`: 16 survived, 20 no coverage — request validation and mapping branches.
- `DeliveryRulesController.cs`: 7 survived — rule validation.
- `UpdateTaskNaming.cs`: 1 survived, 9 no coverage — the task name text.
- `CategoryListNormalisationSeeder.cs`: 4 survived, 3 no coverage — the log messages and the failure branches.
- `DeliveryForecastPublishingHandler.cs`: 1 survived.

They are left for the Story that next changes that logic.

## S4 — the Team, Portfolio, forecast, metrics and demo controllers

Run 2026-12-01 against `210f1f2a3` (S4 craft, review rework and review record), in a separate checkout of that
commit, then one kill round on the working tree. Gate: 80 % on the backend lines the slice changed. The frontend is
N/A because S4 changes no frontend file.

| run | config | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- | --- |
| S4, the 13 API files | `stryker.6371-s4.backend.json` | 59.82 % (whole files) | 607 | 460 | 147 | 105 |
| kill round, 5 of those files | `stryker.6371-s4-kill.backend.json` | 72.63 % (whole files, 5 test classes) | 164 | 130 | 34 | — |

**Lines the slice changed: 22 of 22 killed after the kill round** (14 of 22 in the first run). S4 only swapped which
port these lines call, but the swap exposed old gaps: no test checked that a sent concurrency token is applied when
Team or Portfolio settings are saved, the owning Team's name when the caller cannot read that Team, the Portfolio
settings handed to the tracker for validation, the CSV-Team check against a mix of CSV and other Teams, or the
asynchronous Portfolio-by-id helper. Eight tests now pin them. The kill round shows `APIHelpers.cs:31` as uncovered
only because its filter leaves out the metrics controller tests, which killed it in the first run.

### Survivors outside the slice's lines

The survivors and uncovered mutants are in old logic the slice did not rewrite, mostly the metrics controllers'
request validation and mapping (`TeamMetricsController.cs`, `PortfolioMetricsController.cs`), the forecast and
suggestion controllers, and `TeamFeatureSizeMetricsController.cs`, which no test reaches. They are left for the Story
that next changes that logic.

## S5 — the Team, Portfolio and Unit refresh paths, and Bug #6746

Run 2026-12-01 on the working tree at `f228ac1eb` (S5 craft, review rework and the Bug #6746 fix; test-only changes
since). Gate: 80 % on the backend lines changed since `210f1f2a3`, the S4 review record. The frontend is N/A because
neither S5 nor the bug fix changes a frontend file.

| run | config | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- | --- |
| S5, the 12 changed files | `stryker.6371-s5.backend.json` | 78.14 % (whole files) | 677 | 529 (6 by timeout) | 110 | 38 |

**Lines the slice and the bug fix changed: 18 of 19 killed (94.7 %), so the gate holds and no kill round ran.** The one
survivor is `WorkItemService.cs:122`, the `unitStore.SaveChanges()` that persists the Team's fetch fingerprint on the
path without a refresh-time write. No test reads the fingerprint back from a store separate from the one the service
wrote to, so removing the save goes unseen. It is a real gap, not an equivalent mutant; it is left for the Story that next
changes that path.

The other changed lines carry no mutant (declarations, usings, attributes and logging lines the config ignores).

### Survivors outside the slice's lines

The 110 survivors and 38 uncovered mutants are in old logic the slice did not rewrite, mostly `WorkItemService.cs` (80
survived, 27 uncovered: tracker-state and changelog handling), then `TeamsController.cs` (9 and 4), `ForecastUpdater.cs`,
`PortfolioUpdater.cs`, `RefreshLogService.cs` and `PortfoliosController.cs`. They are left for the Story that next changes
that logic. The run leaves out the `Tests.Acceptance` classes, as the S4 config does, so some of these may be covered
by scenarios it never ran.
