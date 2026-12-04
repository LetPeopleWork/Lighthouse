# Mutation testing — Story 6375 S05g feature A

## A1 — named reads replace the predicate reads in the work-item sync and the blocked-spell handlers

Run 2026-12-04 against `08c49a69b` (A1 craft, refactor and slice review; slice base `bc21866d4`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A1 changes no frontend file.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A1 | `stryker.6375-a1.backend.json` | 65.91 % | 395 | 319 | 76 | 89 | 13 m 59 s |

The filter selects the `Modules.WorkItems.Application` test namespace (the `WorkItemService` tests and the
blocked-spell handler tests under `Policies`) and the three repository test classes the slice extended
(`WorkItemRepositoryTest`, `FeatureRepositoryTest`, `WorkItemBlockedTransitionRepositoryTests`). It leaves out
`Tests.Acceptance`, `API.Integration` and the live-connector categories. The interfaces
(`IFeatureRepository`, `IWorkItemBlockedTransitionRepository`, `IWorkItemRepository`) carry nothing to mutate.

Stryker.NET ignores line ranges, so every file is mutated whole and the changed lines were read off
`mutation-report.json` by location (each mutant's start to end line). The whole-file score is low because
`WorkItemService` (1,529 lines) and `FeatureRepository` carry much code the slice did not touch.

| file | changed lines | changed-line result |
| --- | --- | --- |
| `Modules/WorkItems/Application/WorkItemService.cs` | 164, 647, 753, 954, 1255, 1323, 1402, 1445 | no scoreable mutant: 2 compile errors (the `true`/`false` conditional at 1253–1255), enclosing block removals ignored (block already covered); the `[.. x]` collection expressions and the named calls carry no mutator |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCaptureHandler.cs` | 16 | no mutant of its own; enclosing block ignored (already covered) |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCloseHandler.cs` | 15 | no mutant of its own; enclosing block ignored (already covered) |
| `Services/Implementation/Repositories/WorkItemRepository.cs` | 42–43 (`ItemsWithParent`) | 1 killed (`==` to `!=`) |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 191–192 (`FeatureWithReferenceId`) | 1 killed (`==` to `!=`) |
| `Services/Implementation/Repositories/WorkItemBlockedTransitionRepository.cs` | 18–19 (`GetOpenSpell`) | 3 killed (`&&` to `\|\|`, both `==` to `!=`) |

**Changed-line score: 5 killed, 0 survived, 0 no coverage of 5 scoreable (100 %).** The predicates the slice
moved out of the callers now live in the three named reads, and every mutant of them is killed.

No kill round: no survivor and no uncovered mutant sits on a line the slice changed, so no test was added.

### Whole-file figures

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `WorkItemService.cs` | 271 | 71 | 24 | 92 | 137 |
| `WorkItemBlockedTransitionCaptureHandler.cs` | 7 | 0 | 0 | 0 | 2 |
| `WorkItemBlockedTransitionCloseHandler.cs` | 6 | 0 | 0 | 0 | 2 |
| `WorkItemRepository.cs` | 6 | 1 | 17 | 1 | 2 |
| `FeatureRepository.cs` | 17 | 4 | 48 | 11 | 8 |
| `WorkItemBlockedTransitionRepository.cs` | 12 | 0 | 0 | 0 | 1 |

### Surviving and uncovered mutants outside the changed lines (not chased)

All predate the slice; none is on a line A1 changed, so none is an A1 gap. Equivalent-mutant verdicts were not
needed for a changed line.

| file | lines | note |
| --- | --- | --- |
| `WorkItemService.cs` | survived at 71–122, 182–183, 333–558, 631–637, 733–783, 848–911, 955–995, 1274–1311, 1355–1466, 1503–1514; no coverage at 60–116, 384–389, 588–591, 1201–1206, 1283–1307, 1482–1526 | sync logging, fetch-mode branches, the feature-size and parent-feature updates; 955 is the `existingFeature != null &&` guard next to the changed read on 954, unchanged by the slice |
| `FeatureRepository.cs` | survived at 115, 145, 156; no coverage at 32–37, 92–184 | the feature-list and include reads the filtered tests do not reach |
| `WorkItemRepository.cs` | survived at 28; no coverage at 31–37, 53, 58 | the older team-scoped reads the filtered tests do not reach |

**A1 gate: met. 5 of 5 scoreable changed-line mutants killed; no kill round needed.**

## A2 — named reads replace the predicate reads in the controllers, the write-back trigger, the refinement list and the connection health service

Run 2026-12-04 against `4aff63924` (A2 craft, refactor and two slice reviews; slice base `c98561eb5`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A2 changes no frontend file.

| run | config | tested (will be tested) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| A2 | `stryker.6375-a2.backend.json` | 26 | 20 (13 + 1 + 12 across three files, whole files) | 0 | 83 (5 + 21 + 57) | 4 m 45 s (Stryker), about 5 min with the build |

"26 will be tested" matches the three files. Scope is narrower than A1 by maintainer decision: only the repository
files whose A2 change adds a named read are mutated, because they hold the conditions callers depend on.
The filter selects `FeatureRepositoryTest`, `BlockedCountSnapshotRepositoryTests` and
`ConnectionHealthVerdictRepositoryTest`, and leaves out `Tests.Acceptance`, `API.Integration` and the live-connector categories.

Stryker.NET ignores line ranges, so each file is mutated whole and the changed lines were read off `mutation-report.json` by location.

| file | changed lines | changed-line result |
| --- | --- | --- |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 191-192 (`FeaturesWithIds`) | no scoreable mutant: `Contains` and `ToList` carry no mutator and the lambda is one membership test |
| `Modules/FlowMetrics/Adapters/Persistence/BlockedCountSnapshotRepository.cs` | 22-25 (`GetOnDate`) | 5 killed (`&&` to `\|\|` twice, the three `==` to `!=`); the enclosing block removal is ignored (already covered) |
| `Services/Implementation/Repositories/ConnectionHealthVerdictRepository.cs` | 10-12 (`VerdictOf`) | 1 killed (`==` to `!=`) |

**Changed-line score: 6 killed, 0 survived, 0 no coverage of 6 scoreable (100 %).**

Not mutated: `FeaturesController`, `TeamMetricsController`, `PortfolioMetricsController`, `WriteBackTriggerService`,
`RefinementList` and `ConnectionHealthService`. Their A2 change only swaps a call name for the named read, which gives
Stryker nothing to mutate; the compiler, the oracle and their existing tests cover them. The interfaces carry nothing to mutate.

No kill round: no survivor and no uncovered mutant sits on a changed line, so no test was added.

### Whole-file figures

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `FeatureRepository.cs` | 12 | 0 | 57 | 11 | 8 |
| `BlockedCountSnapshotRepository.cs` | 13 | 0 | 5 | 0 | 4 |
| `ConnectionHealthVerdictRepository.cs` | 1 | 0 | 21 | 0 | 6 |

### Surviving and uncovered mutants outside the changed lines (not chased)

No mutant survived anywhere. The no-coverage mutants predate the slice: `FeatureRepository.cs` lines outside 191-192
that the three filtered test classes do not reach (the feature-list and include reads), `BlockedCountSnapshotRepository.cs`
lines 17-19 and the `RemoveAllOf` and save paths that are not in the filtered classes' reach, and the claim and write
methods of `ConnectionHealthVerdictRepository.cs` (covered elsewhere, by tests outside this filter).

**A2 gate: met. 6 of 6 scoreable changed-line mutants killed; no kill round needed.**

## A3 — named reads replace the predicate reads in the Flow metrics application and the history readers

Run 2026-12-04 against `9db525c25` (A3 craft, refactor and slice review; slice base `db1b1fa79`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A3 changes no frontend file.

| run | config | tested (will be tested) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| A3 first run | `stryker.6375-a3.backend.json` | 98 | 97 (23 + 23 + 19 + 7 + 16 + 8, six whole files) | 2 | 109 (5 + 5 + 5 + 17 + 57 + 20) | 3 m 59 s (Stryker) |
| A3 kill round | same config narrowed to the two files with a survivor (not committed) | 41 | n/a | 1 | n/a | 2 m 29 s |

"98 will be tested" matches the six files. Scope is narrower than the whole slice by maintainer decision: only the
repository files whose A3 change adds a named read are mutated, because they hold the conditions, the ordering and the MIN.
The filter selects `BlockedCountSnapshotRepositoryTests`, `PercentilesOverTimeSnapshotRepositoryTests`,
`ProcessBehaviorSnapshotRepositoryTests`, `WithinSleSnapshotRepositoryTests`, `FeatureRepositoryTest` and
`WorkItemRepositoryTest`, and leaves out `Tests.Acceptance`, `API.Integration` and the live-connector categories.

Stryker.NET ignores line ranges, so each file is mutated whole and the changed lines were read off `mutation-report.json` by location.

| file | changed lines | scoreable | killed | survived | changed-line score |
| --- | --- | --- | --- | --- | --- |
| `Modules/FlowMetrics/Adapters/Persistence/BlockedCountSnapshotRepository.cs` | 27-34 (`GetBetween`) | 10 | 9 | 1 (`ThenBy` to `ThenByDescending`, equivalent) | 90 % |
| `Modules/FlowMetrics/Adapters/Persistence/PercentilesOverTimeSnapshotRepository.cs` | 40-48 (`GetOnDate`) | 9 | 9 | 0 | 100 % |
| `Modules/FlowMetrics/Adapters/Persistence/ProcessBehaviorSnapshotRepository.cs` | 39-46 (`GetOnDate`) | 7 | 7 | 0 | 100 % |
| `Modules/FlowMetrics/Adapters/Persistence/WithinSleSnapshotRepository.cs` | 37-44 (`GetOnDate`) | 7 | 7 | 0 | 100 % |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 56-59 (`EarliestClosedDateOfPortfolio`) | 5 | 4, then 5 after the kill round | 1, then 0 | 80 %, then 100 % |
| `Services/Implementation/Repositories/WorkItemRepository.cs` | 42-45 (`EarliestClosedDateOfTeam`) | 4 | 4 | 0 | 100 % |

The enclosing block-removal mutant of each new method is ignored by Stryker and not counted.

**Changed-line score, first run: 40 killed, 2 survived, 0 no coverage of 42 scoreable (95.2 %).
After the kill round: 41 killed, 1 equivalent survivor of 42 (97.6 %).**

### Closed by this pass

- `FeatureRepository.cs` line 58, `Any()` to `All()` on `feature.Portfolios`: survived because every seeded Feature held one
  Portfolio, where `Any` and `All` agree. New test
  `FeatureRepositoryTest.EarliestClosedDateOfPortfolio_AFeatureOfTwoPortfolios_CountsForEachOfThem`: a closed Feature in
  two Portfolios gives its close date for each of them. Killed in the narrowed re-run.

### Accepted survivor (equivalent)

- `BlockedCountSnapshotRepository.cs` line 29, `ThenBy(s => s.Id)` to `ThenByDescending`: the tie-break only acts when two
  rows of one owner share a `RecordedAt`. The table has a unique index on (`OwnerId`, `OwnerType`, `RecordedAt`)
  (`LighthouseAppContext`), so that state cannot exist. A test that tried to seed it failed with
  `UNIQUE constraint failed: BlockedCountSnapshots.OwnerId, ... RecordedAt`, so the test was dropped. The tie-break is
  a determinism guard and no test can reach it.

### Not mutated

`BlockedCountSeriesBuilder`, `OverTimeFillTarget`, `PercentileSnapshotWriter`, `ProcessBehaviorSnapshotWriter`,
`WithinSleSnapshotWriter` and `BlockedCountSnapshotRecordingHandler`: their A3 change only swaps a predicate call for the
named read, which gives Stryker nothing to mutate. The compiler, the oracle and their existing tests cover them.
The interfaces carry nothing to mutate.

### Whole-file figures (first run)

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `BlockedCountSnapshotRepository.cs` | 23 | 1 | 5 | 0 | 5 |
| `PercentilesOverTimeSnapshotRepository.cs` | 23 | 0 | 5 | 0 | 6 |
| `ProcessBehaviorSnapshotRepository.cs` | 19 | 0 | 5 | 0 | 6 |
| `WithinSleSnapshotRepository.cs` | 7 | 0 | 17 | 0 | 6 |
| `FeatureRepository.cs` | 16 | 1 | 57 | 11 | 8 |
| `WorkItemRepository.cs` | 8 | 0 | 20 | 1 | 2 |

### Survivors and uncovered mutants outside the changed lines (not chased)

No survivor sits outside the changed lines. The no-coverage mutants predate the slice: the older reads and write paths
of these six files that the filtered classes do not reach (for example the feature-list and include reads of
`FeatureRepository.cs` and the team-scoped reads of `WorkItemRepository.cs`; `WithinSleSnapshotRepository.cs` 17 and the other
snapshot repositories' save and prune paths).

**A3 gate: met. 95.2 % of changed-line mutants killed on the first run, 97.6 % after one kill round; the one remaining survivor is equivalent.**

## A4 — the snapshot repositories answer "is there an earlier snapshot" with a named existence read

Run 2026-12-04 against `e497cad19` (A4 craft, refactor and slice review; slice base `4d7c36a4b`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A4 changes no frontend file.

| run | config | tested (will be tested) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| A4 | `stryker.6375-a4.backend.json` | 88 | 87 (29 + 31 + 27, three whole files) | 1 | 15 (5 + 5 + 5) | 3 m 41 s (Stryker) |

"88 will be tested" matches the three files. Scope is narrower than the whole slice by maintainer decision: only the
repository files whose A4 change adds the `HasSnapshotBefore` existence read are mutated, because they hold the condition
callers depend on. The filter selects `BlockedCountSnapshotRepositoryTests`, `PercentilesOverTimeSnapshotRepositoryTests` and
`ProcessBehaviorSnapshotRepositoryTests`, and leaves out `Tests.Acceptance`, `API.Integration` and the live-connector categories.

Stryker.NET ignores line ranges, so each file is mutated whole and the changed lines were read off `mutation-report.json` by location.

| file | changed lines | scoreable | killed | survived | changed-line score |
| --- | --- | --- | --- | --- | --- |
| `Modules/FlowMetrics/Adapters/Persistence/BlockedCountSnapshotRepository.cs` | 36-41 (`HasSnapshotBefore`) | 6 | 6 | 0 | 100 % |
| `Modules/FlowMetrics/Adapters/Persistence/PercentilesOverTimeSnapshotRepository.cs` | 50-58 (`HasSnapshotBefore`) | 8 | 8 | 0 | 100 % |
| `Modules/FlowMetrics/Adapters/Persistence/ProcessBehaviorSnapshotRepository.cs` | 49-56 (`HasSnapshotBefore`) | 8 | 8 | 0 | 100 % |

Each file also has one compile-error mutant on the changed lines (`Any()` to `All()` does not compile, so it is not scoreable) and one ignored block-removal mutant of the new method.

**Changed-line score: 22 killed, 0 survived, 0 no coverage of 22 scoreable (100 %).** The `<` bound is pinned from both
sides (`<` to `<=` and `<` to `>` both killed) and every `&&` operand and the owner, owner type and metric type
comparisons are killed.

No kill round: no survivor and no uncovered mutant sits on a line the slice changed, so no test was added.

### Not mutated

`DemoBlockedHistoryBackfillHandler` and `DemoPercentilesBackfillHandler`: their A4 change only swaps calls for named reads,
which gives Stryker nothing to mutate. The compiler, the oracle and their existing tests cover them. The interfaces carry
nothing to mutate.

### Whole-file figures

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `BlockedCountSnapshotRepository.cs` | 29 | 1 | 5 | 1 | 6 |
| `PercentilesOverTimeSnapshotRepository.cs` | 31 | 0 | 5 | 1 | 7 |
| `ProcessBehaviorSnapshotRepository.cs` | 27 | 0 | 5 | 1 | 7 |

### Survivors and uncovered mutants outside the changed lines (not chased)

- `BlockedCountSnapshotRepository.cs` line 29, `ThenBy(s => s.Id)` to `ThenByDescending`: the equivalent survivor already
  accepted in A3 (the unique index on `OwnerId`, `OwnerType`, `RecordedAt` makes a tie impossible). Not an A4 line.
- No coverage, all predating the slice: the `RemoveAllOf` and save paths of the three files (lines 44-49, 62-67 and 60-65),
  which the filtered classes do not reach.

**A4 gate: met. 22 of 22 scoreable changed-line mutants killed; no kill round needed.**

## A5 — the team and portfolio repositories name the six unit reads, and a unit names its own fields

Run 2026-12-04 against `610883e96` (A5 craft, refactor and slice review; slice base `09ea7773e`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A5 changes no frontend file.

| run | config | tested (will be tested) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| A5 | `stryker.6375-a5.backend.json` | 62 | 32 | 30 | 40 | 3 m 22 s (Stryker) |
| A5 filter check | same config narrowed to `WorkTrackingSystemOptionsOwner.cs`, with `ConnectionSaveServiceTest` added to the filter (not committed) | 23 | 9 | 14 | 17 | 3 m 40 s (Stryker) |

"62 will be tested" matches the four files mutated whole. Scope is narrower than the whole slice by maintainer decision:
only the files whose A5 change adds logic are mutated. The filter selects `UnitReadsByConnectionTest`, `TeamRepositoryTest`,
`PortfolioRepositoryTest` and `UnitReaderTest`, and leaves out `Tests.Acceptance`, `API.Integration` and the live-connector
categories. No model test class covers `OwnFieldIds`; `UnitReadsByConnectionTest` reaches it through the two
`OwnedFieldsOnConnection` reads. The low whole-run score is the untouched rest of the two model files, which these classes do
not reach.

Stryker.NET ignores line ranges, so each file is mutated whole and the changed lines were read off `mutation-report.json` by location.

| file | changed lines | scoreable | killed | survived | changed-line score |
| --- | --- | --- | --- | --- | --- |
| `Services/Implementation/Repositories/TeamRepository.cs` | 55-84 (six reads and `OnConnection`) | 7 | 7 | 0 | 100 % |
| `Services/Implementation/Repositories/PortfolioRepository.cs` | 86-115 (six reads and `OnConnection`) | 7 | 7 | 0 | 100 % |
| `Models/WorkTrackingSystemOptionsOwner.cs` | 222-226 (`OwnFieldIds`, `OwnParentSourceFieldIds`) | 2 | 1, then 2 after the filter check | 1, then 0 | 50 %, then 100 % |
| `Models/Portfolio.cs` | 210-217 (`OwnFieldIds` override) | 0 | 0 | 0 | n/a |

Each repository also has three compile-error mutants on the changed lines (`Any()` to `All()` and two `Count()` to `Sum()`
do not compile, so they are not scoreable). Stryker makes no mutant of the `Portfolio.OwnFieldIds` collection expression:
it lists five members and has no operator, literal or call Stryker mutates.

**Changed-line score: 15 killed, 1 survived, 0 no coverage of 16 scoreable (93.8 %) in the recorded run; 16 of 16 (100 %)
once the filter covers the test class that pins the survivor.**

### Closed by this pass

- `WorkTrackingSystemOptionsOwner.cs` line 225, `ParentSources?.AdditionalFieldIds() ?? []` to `[]` (drop a unit's own
  parent-source fields): survived the recorded run because the seeded units in `UnitReadsByConnectionTest` own no parent
  sources. It is not a missing test but a filter gap: the field-in-use refusals of `ConnectionSaveServiceTest` own exactly
  that case (removing the first, second or third field of a Team's or a Portfolio's parent-source list is refused naming the
  unit), and its test doubles ask the unit for `OwnFieldIds()`. The narrowed re-run with that class in the filter killed it
  with eight of its tests. No test was added.

### Not mutated

- `RepositoryBase.cs`, `FeatureRepository.cs`, `WorkItemRepository.cs` and `IRepository.cs`: accessibility only (`public`
  to `protected`). The compiler and the S5 oracle cover it.
- `UnitReader.cs`: its A5 change swaps the predicate reads for calls onto the named reads, which gives Stryker nothing to
  mutate that the repositories above do not already carry.
- `Program.cs`: registrations only, covered by `PortFixtureLifetimesTest` and the integration suite at the gates.

### Whole-file figures (recorded run)

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `TeamRepository.cs` | 13 | 8 | 0 | 8 | 4 |
| `PortfolioRepository.cs` | 17 | 5 | 8 | 4 | 7 |
| `WorkTrackingSystemOptionsOwner.cs` | 1 | 14 | 25 | 8 | 2 |
| `Portfolio.cs` | 1 | 3 | 7 | 0 | 3 |

### Survivors and uncovered mutants outside the changed lines (not chased)

All predate the slice and sit on code the filtered classes do not reach or do not assert:

- `TeamRepository.cs` lines 30-46: the log statements and the feature-work removal of the update path (`fw.TeamId != id`,
  `Count > 0` to `>= 0` and its negation, the removal statement).
- `PortfolioRepository.cs` lines 57, 75 and 78: two log statements and the `p.Id != id` of the update path; no coverage on
  lines 18, 27, 64, 70, 82 and 117 (the include block, the feature-to-portfolio lookups and the save path).
- `WorkTrackingSystemOptionsOwner.cs`: the default state-list literals of lines 60-64 and the string of line 13 survive; the
  state, parent-source and workflow helpers of lines 40-70, 164, 211-262 and 296-316 have no coverage under this filter.
- `Portfolio.cs`: the string of line 9 and the statements of lines 196-197 survive; lines 20, 119, 128 and 202-222 (the
  feature-size inference) have no coverage under this filter.

**A5 gate: met. 15 of 16 scoreable changed-line mutants killed in the recorded run (93.8 %); the one survivor is killed by the
existing `ConnectionSaveServiceTest` once it is in the filter, so no test was added.**

## Final (after the feature refactor)

Run 2026-12-04 against `main` @ `546dab873`. The final refactor (410044fac, a23cd3603, b5544416c) changed three repository
files after their slice runs, so only those were re-run. Scope: the lines `git diff 98caf2e7f 546dab873` changes in them,
plus the feature's named reads. Scoreable = killed + timeout + survived + no coverage; ignored and compile-error mutants are
left out, as Stryker does.

Configs: `stryker.6375-a-final.backend.json` (first run, all three files, 53 mutants, 4 m 49 s) and
`stryker.6375-a-final-kill.backend.json` (kill round, `WorkItemRepository` and `FeatureRepository` only, the new test class
added to the filter, 45 mutants, 2 m 33 s).

| file | scope (lines of the current file) | first run | after the kill round |
| --- | --- | --- | --- |
| `BlockedCountSnapshotRepository.cs` | `GetOnDate`, `GetBetween` (the removed `ThenBy` included), `HasSnapshotBefore` (22-39) | **100 %** (21 of 21) | not re-run, nothing to kill |
| `WorkItemRepository.cs` | `GetAllByPredicate`, the four team-state reads that lost `ItemsWithTeam`, `ItemsOfTeam`, `EarliestClosedDateOfTeam`, `ItemsWithParent` (18-44) | 25.0 % (6 of 24; 18 had no coverage) | **100 %** (24 of 24) |
| `FeatureRepository.cs` | `EarliestClosedDateOfPortfolio`, `EveryFeatureOfPortfolio`, `WholeFeaturesWhere`, `FeaturesWithReferenceIds`, `FeaturesWithIds`, `FeatureWithReferenceId` (56-59, 140-144, 186-200) | 66.7 % (6 of 9; 3 had no coverage) | **88.9 %** (8 of 9) |

Total on the scope after the kill round: 53 of 54 scoreable (98.1 %). Gate (80 %): met on every file.

### Closed by this pass

The first run showed that no test in the filter reached five reads the refactor had rewritten. Two test files now pin them:

- `WorkItemRepositoryTeamStateReadsTest` (new file): `DoneItemsOfTeam`, `DoingOrDoneItemsOfTeam`, `ToDoOrDoingItemsOfTeam` each read
  only that team's items in exactly the states they name, with their team; `CountToDoOrDoingItemsOfTeam` counts 5 for a team
  holding 2 to do, 3 doing and 5 done next to a second team with one of each (the sizes differ so a flipped team or state
  comparison changes the count).
- `FeatureRepositoryTest` (3 added rows): `FeaturesWithReferenceIds` reads only the asked reference ids in forecast order, and
  nothing for an empty ask; `EveryFeatureOfPortfolio` reads only that Portfolio's Features in forecast order with their
  Portfolios, and a Feature held by two Portfolios is read for each of them (kills `Any()` to `All()`).

### Accepted survivor (equivalent)

- `FeatureRepository.cs` line 189, block removal in `FeaturesWithReferenceIds`: without the early `return []` an empty
  reference-id list falls through to `WholeFeaturesWhere(... referenceIds.Contains(...))`, which matches no row and returns the
  same empty list. The guard saves a query; it changes no result.

### Not mutated / not scored

- `GetLatestAtOrBefore` (`BlockedCountSnapshotRepository.cs`, line 17), `RemoveAllOf`, and the rest of `FeatureRepository.cs`
  and `WorkItemRepository.cs` are outside the changed lines and the named reads. Whole-file figures in the recorded runs:
  Blocked 85.3 % first run (5 no-coverage mutants in `RemoveAllOf`), WorkItem 92.6 % after the kill round (2 no-coverage in
  `RemoveWorkItemsForTeam`), Feature 26.0 % (53 no-coverage mutants in reads outside this filter's test classes,
  for instance `ParentsOf` and the Feature list reads); not chased.
- Compile-error mutants (`Order()` to `OrderDescending()`, `Count` to `Sum`, the `Any()` in `HasSnapshotBefore`) cannot run
  and are not scored.
