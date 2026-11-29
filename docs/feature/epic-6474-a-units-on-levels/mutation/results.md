# Mutation testing — Epic 6474 feature A (units on levels)

Run 2026-11-29 against `main` @ `fa045eb95` (tests added on top); feature A's changes are `c12de3566~1..fa045eb95`. Gate is 80 % kill rate on each stack touched.

**The backend gate is met: 80.88 % (313 of 387) on the lines feature A changed, across the full scope.**

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.1.0) | first, full scope, 44 files, all lines | 53.70 % | 1000 | 533 | 205 | 4 | 258 | 12 m 24 s |
| Backend | first, full scope, changed lines only | 53.23 % | 387 | 206 | 48 | 0 | 133 | — |
| Backend | kill round, 10 domain files | 92.98 % | 114 | 106 | 7 | 0 | 1 | 1 m 9 s |
| Backend | round A first measure, 9 database-backed files, changed lines | 58.62 % | 174 | 102 | 37 | 0 | 35 | 10 m 28 s |
| Backend | round A after its tests (`roundA3`), changed lines | 78.16 % | 174 | 136 | 19 | 0 | 19 | 5 m 53 s |
| Backend | round B, 8 files, changed lines | 90.91 % | 44 | 40 | 3 | 0 | 1 | 2 m 54 s |
| Backend | **full scope after all rounds, changed lines** | **80.88 %** | 387 | 313 | — | 0 | — | — |
| Frontend | N/A | — | — | — | — | — | — | — |

The full-scope figure takes the first run's changed-line counts and replaces the counts of each file a later round measured with that
round's: 207 killed after the kill round, plus 94 more in round A's nine files (42 before, 136 after) and 12 more in round B's eight files
(28 before, 40 after). Every later round changed only tests, so the other files' counts stand. "Changed lines" counts mutants on lines
`git diff -U0 c12de3566~1 HEAD` marks as added or changed; Stryker.NET mutates whole files, so the "all lines" columns include untouched code.

Configs, all run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file ../../docs/feature/epic-6474-a-units-on-levels/mutation/<config> --output <folder>`:
`stryker.6474a.backend.json` (first run), `stryker.6474a.backend.killround.json`, `stryker.6474a.backend.roundA.json`, `stryker.6474a.backend.roundB.json`.

## Frontend: N/A

Every line feature A changed in its 8 frontend files is a line of Story 6737 (`git diff c12de3566~1 0d189c2ec` and `git diff 03a00baf6 fa045eb95`
over those files are both empty), and Story 6737 mutated those lines and recorded them in
`docs/feature/story-6737-feature-wip-is-a-number/mutation/results.md` (85.71 %).

## Backend

### How the runs were scoped, and why

- **No acceptance suite, against rule 6 of the backend test-writing guidance.** That rule says a feature's config names `Tests.Acceptance.<Feature>`.
  The configs leave out `Tests.Acceptance` (and `API.Integration`, `Tests.Contracts`, `Tests.Architecture`, `Integration.Containers`, every
  `*IntegrationTest`) on the coordinator's decision: an earlier feature measured a run with the acceptance suite at about 80 minutes against 3
  without. Feature A's oracles in `Tests.Acceptance.OneStructure` therefore run for no mutant, which is why the adapters show as uncovered.
- **A filter of the 84 unit-test classes that name a mutated type**, not whole namespaces. A first attempt filtered eight namespaces (4688 tests): a
  plain `dotnet test` of that filter took 581 s, and the Stryker run was still in its initial test run after 21 minutes, so it was stopped.
- **`coverage-analysis: perTest`, not `perTestInIsolation`.** Isolation starts one test process per test to capture coverage, about 1,400 of them
  for this filter; the maintainer stopped that run during its coverage step. `perTest` captures coverage in one process; the whole first run then
  took 12 m 24 s.

### Per file, first run

| file | all lines: score / tested / killed / survived / timeout / no cov | changed lines: same |
| `API/Helpers/TeamExtensions.cs` | 49.15 % | 59 | 29 | 19 | 0 | 11 | 33.33 % | 3 | 1 | 2 | 0 | 0 |
| `API/Helpers/UnitRefusals.cs` | 0.00 % | 4 | 0 | 0 | 0 | 4 | 0.00 % | 4 | 0 | 0 | 0 | 4 |
| `Models/ThroughputSettings.cs` | 75.00 % | 8 | 6 | 2 | 0 | 0 | 71.43 % | 7 | 5 | 2 | 0 | 0 |
| `Models/WorkTrackingSystemOptionsOwner.cs` | 86.84 % | 38 | 33 | 3 | 0 | 2 | 33.33 % | 6 | 2 | 3 | 0 | 1 |
| `Modules/Access/Application/ApiKeyService.cs` | 91.46 % | 82 | 75 | 4 | 0 | 3 | 64.29 % | 14 | 9 | 2 | 0 | 3 |
| `Modules/Access/Application/UnitDeletedMembershipCleanupHandler.cs` | 87.50 % | 8 | 7 | 1 | 0 | 0 | 87.50 % | 8 | 7 | 1 | 0 | 0 |
| `Modules/FlowMetrics/Adapters/Persistence/BlockedCountSnapshotRepository.cs` | 92.31 % | 13 | 12 | 1 | 0 | 0 | 80.00 % | 5 | 4 | 1 | 0 | 0 |
| `Modules/FlowMetrics/Adapters/Persistence/PercentilesOverTimeSnapshotRepository.cs` | 94.74 % | 19 | 18 | 1 | 0 | 0 | 80.00 % | 5 | 4 | 1 | 0 | 0 |
| `Modules/FlowMetrics/Adapters/Persistence/ProcessBehaviorSnapshotRepository.cs` | 94.12 % | 17 | 16 | 1 | 0 | 0 | 80.00 % | 5 | 4 | 1 | 0 | 0 |
| `Modules/FlowMetrics/Adapters/Persistence/WithinSleSnapshotRepository.cs` | 29.41 % | 17 | 5 | 0 | 0 | 12 | 100.00 % | 5 | 5 | 0 | 0 | 0 |
| `Modules/FlowMetrics/Application/Policies/UnitDeletedSnapshotCleanupHandler.cs` | 88.89 % | 9 | 8 | 1 | 0 | 0 | 88.89 % | 9 | 8 | 1 | 0 | 0 |
| `Modules/FlowMetrics/Application/TeamMetricsService.cs` | 26.77 % | 269 | 72 | 119 | 0 | 78 | 7.14 % | 14 | 1 | 8 | 0 | 5 |
| `Modules/Forecasting/Adapters/Startup/LeafCapacitySeeder.cs` | 0.00 % | 5 | 0 | 0 | 0 | 5 | 0.00 % | 5 | 0 | 0 | 0 | 5 |
| `Modules/Forecasting/Application/ForecastFilterRuleService.cs` | 0.00 % | 32 | 0 | 0 | 0 | 32 | 0.00 % | 4 | 0 | 0 | 0 | 4 |
| `Modules/Forecasting/Application/ForecastInputFingerprint.cs` | 100.00 % | 15 | 15 | 0 | 0 | 0 | nan % | 0 | 0 | 0 | 0 | 0 |
| `Modules/Forecasting/Application/ForecastService.cs` | 73.63 % | 91 | 65 | 24 | 2 | 0 | 100.00 % | 1 | 1 | 0 | 0 | 0 |
| `Modules/Forecasting/Application/Policies/TeamDeletedForecastRetriggerHandler.cs` | 50.00 % | 2 | 1 | 1 | 0 | 0 | 50.00 % | 2 | 1 | 1 | 0 | 0 |
| `Modules/Forecasting/Domain/ForecastRunPlan.cs` | 84.21 % | 19 | 14 | 2 | 2 | 1 | 0.00 % | 1 | 0 | 0 | 0 | 1 |
| `Modules/OrganisationSetup/Adapters/Persistence/ConnectionMappingStore.cs` | 0.00 % | 38 | 0 | 0 | 0 | 38 | 0.00 % | 38 | 0 | 0 | 0 | 38 |
| `Modules/OrganisationSetup/Adapters/Persistence/OrganisationStructureStore.cs` | 0.00 % | 13 | 0 | 0 | 0 | 13 | 0.00 % | 13 | 0 | 0 | 0 | 13 |
| `Modules/OrganisationSetup/Adapters/Startup/OrganisationStructureMigrator.cs` | 0.00 % | 41 | 0 | 0 | 0 | 41 | 0.00 % | 41 | 0 | 0 | 0 | 41 |
| `Modules/OrganisationSetup/Application/Structure/OrganisationStructureMigrationPlan.cs` | 81.82 % | 11 | 9 | 2 | 0 | 0 | 81.82 % | 11 | 9 | 2 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Structure/OrganisationStructureQuery.cs` | 100.00 % | 4 | 4 | 0 | 0 | 0 | 100.00 % | 4 | 4 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Structure/PlannedSubset.cs` | 100.00 % | 1 | 1 | 0 | 0 | 0 | 100.00 % | 1 | 1 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Structure/TerminologyWords.cs` | 77.78 % | 18 | 14 | 4 | 0 | 0 | 77.78 % | 18 | 14 | 4 | 0 | 0 |
| `Modules/OrganisationSetup/Application/TerminologyService.cs` | 29.41 % | 34 | 10 | 15 | 0 | 9 | 23.33 % | 30 | 7 | 14 | 0 | 9 |
| `Modules/OrganisationSetup/Application/Units/UnitDirectory.cs` | 100.00 % | 5 | 5 | 0 | 0 | 0 | 100.00 % | 5 | 5 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Units/UnitItemTypes.cs` | 84.62 % | 13 | 11 | 1 | 0 | 1 | 84.62 % | 13 | 11 | 1 | 0 | 1 |
| `Modules/OrganisationSetup/Application/Units/UnitLifecycleService.cs` | 85.00 % | 20 | 17 | 0 | 0 | 3 | 85.00 % | 20 | 17 | 0 | 0 | 3 |
| `Modules/OrganisationSetup/Application/Units/UnitSettingsService.cs` | 85.71 % | 21 | 18 | 1 | 0 | 2 | 85.71 % | 21 | 18 | 1 | 0 | 2 |
| `Modules/OrganisationSetup/Contracts/UnitId.cs` | 100.00 % | 2 | 2 | 0 | 0 | 0 | 100.00 % | 2 | 2 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/Mapping/ConnectionMapping.cs` | 100.00 % | 21 | 21 | 0 | 0 | 0 | 100.00 % | 21 | 21 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/Structure/Level.cs` | 100.00 % | 1 | 1 | 0 | 0 | 0 | 100.00 % | 1 | 1 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/Structure/LevelId.cs` | 100.00 % | 4 | 4 | 0 | 0 | 0 | 100.00 % | 4 | 4 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/Structure/OrganisationStructure.cs` | 97.22 % | 36 | 35 | 1 | 0 | 0 | 97.22 % | 36 | 35 | 1 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/UnitTypeLossNotice.cs` | 0.00 % | 2 | 0 | 0 | 0 | 2 | 0.00 % | 2 | 0 | 0 | 0 | 2 |
| `Modules/WorkItems/Application/Policies/PortfolioDeletedOrphanedFeatureCleanupHandler.cs` | 33.33 % | 3 | 1 | 1 | 0 | 1 | 33.33 % | 3 | 1 | 1 | 0 | 1 |
| `Modules/WorkItems/Application/Policies/TeamDeletedRefreshLogCleanupHandler.cs` | 80.00 % | 5 | 4 | 1 | 0 | 0 | 80.00 % | 5 | 4 | 1 | 0 | 0 |
| **total** | 53.70 % | 1000 | 533 | 205 | 4 | 258 | 53.23 % | 387 | 206 | 48 | 0 | 133 |

### Closed by this pass

Seven new unit-test classes (69 tests) under `Lighthouse.Backend.Tests/Modules/OrganisationSetup/`, at the lowest layer, for types only the
acceptance oracles reached:

- `OrganisationStructureTest`: the seeded order and names, levels given from the top, one, three or two same-keyed levels refused naming the keys, a
  rename keeping its place and the other level, an unknown level and each of the four empty names refused.
- `ConnectionMappingTest`: the create defaults with and without item types and from a connection; once each whatever the case; an unrecorded origin;
  `UsesItemTypes` and `NeedsItemTypes` per tracker; `Resolve` keeping the mapping, refusing the first unlisted type, widening a level on its defaults;
  `Lists`; `TypesOnBothLevels`.
- `TerminologyWordsTest`: `NamesALevel`, `From` with a blank row and with missing rows, `Of`, `WordFor` for each key and an unknown one, `With`
  changing only its own word, `RenameTheLevelsOf`.
- `OrganisationStructureMigrationPlanTest`: levels, only used connections mapped, the Portfolio subsets after the Team ones (kills
  `Concat` → `Except` at line 58, the kill round's one new kill), first-appearance order, majority spelling counted once per unit, a tie to the
  lowest number, subsets and `NeedsItemTypes`, `PlannedSubset` dropping, applying and `IsReadBy`.
- `UnitItemTypesTest`: an unknown connection, a save without widening stages nothing, a widening save stages, a check never stages, Jira without
  types needs some, a refusal in the organisation's word, and Team or Portfolio before the structure is stored.
- `OrganisationStructureQueryTest`, `UnitDirectoryTest`: not migrated, levels and mappings as views; units per level by number, none for an
  unknown level.

### Accepted survivors in the kill round's files

- `OrganisationStructureMigrationPlan.cs:97`, `First()` → `FirstOrDefault()` inside `GroupBy`: equivalent, a group is never empty.
- `TerminologyWords.cs:46, 47`, `Single()` → `SingleOrDefault()`: equivalent, a structure always holds both levels (its constructor refuses anything else).
- `UnitItemTypes.cs:58`, `FirstOrDefault()` → `First()`: equivalent for the same reason.
- `TerminologyWords.cs:34, 62`, `OrganisationStructure.cs:19`: the second sentence of an exception message for a programming error; the tests pin the
  part that names the offending keys.
- `UnitItemTypes.cs:47` (no coverage): the `default` arm of a switch over a closed result type with a private constructor; it cannot be reached.

### Round A: the database-backed OrganisationSetup files, with the feature's acceptance suite

`ConnectionMappingStore`, `OrganisationStructureMigrator`, `OrganisationStructureStore`, `UnitTypeLossNotice`, `UnitRefusals`,
`UnitLifecycleService`, `UnitSettingsService`, `TerminologyService` and `LeafCapacitySeeder`. Its filter adds
`Tests.Acceptance.OneStructure`, the one acceptance suite this round includes, for the reason the command allows: these files are reached
only through the feature's oracles at the application-service port (a start-up migrator, the stores behind the port), so without them
nearly all their mutants show as uncovered. The suite runs at the port with no host; `API.Integration`, `Integration.Containers` and the live
connector categories stay out. Measured first (58.62 %), then tests were added only for what was still uncovered or surviving:

- `TerminologyServiceWithLevelsTest`: level words answered from the levels in row order, a blank row answered blank, rows alone before the
  levels exist, an update writing the row and renaming the level, an update before the levels exist, and a rename that would leave a level
  without a word refused with nothing saved.
- `ConnectionMappingStoreTest` (over `ServicePortHarness`'s own database, no host): create defaults on a peek that stages nothing, an
  unknown connection refused, a saved mapping read back in a new unit of work with its origins, a staged mapping read in the same unit of
  work, a re-save dropping a level and keeping a changed origin, `All` by connection, an unreadable origin held to its list.
- `UnitRefusalsTest`: status, code, title and detail of both refusals.

| file | all lines: score / tested / killed / survived / timeout / no cov | changed lines: same |
| `API/Helpers/UnitRefusals.cs` | 100.00 % | 4 | 4 | 0 | 0 | 0 | 100.00 % | 4 | 4 | 0 | 0 | 0 |
| `Modules/Forecasting/Adapters/Startup/LeafCapacitySeeder.cs` | 60.00 % | 5 | 3 | 0 | 0 | 2 | 60.00 % | 5 | 3 | 0 | 0 | 2 |
| `Modules/OrganisationSetup/Adapters/Persistence/ConnectionMappingStore.cs` | 89.47 % | 38 | 34 | 4 | 0 | 0 | 89.47 % | 38 | 34 | 4 | 0 | 0 |
| `Modules/OrganisationSetup/Adapters/Persistence/OrganisationStructureStore.cs` | 76.92 % | 13 | 10 | 2 | 0 | 1 | 76.92 % | 13 | 10 | 2 | 0 | 1 |
| `Modules/OrganisationSetup/Adapters/Startup/OrganisationStructureMigrator.cs` | 46.34 % | 41 | 19 | 6 | 0 | 16 | 46.34 % | 41 | 19 | 6 | 0 | 16 |
| `Modules/OrganisationSetup/Application/TerminologyService.cs` | 91.18 % | 34 | 31 | 3 | 0 | 0 | 90.00 % | 30 | 27 | 3 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Units/UnitLifecycleService.cs` | 90.00 % | 20 | 18 | 2 | 0 | 0 | 90.00 % | 20 | 18 | 2 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Units/UnitSettingsService.cs` | 100.00 % | 21 | 21 | 0 | 0 | 0 | 100.00 % | 21 | 21 | 0 | 0 | 0 |
| `Modules/OrganisationSetup/Domain/UnitTypeLossNotice.cs` | 0.00 % | 2 | 0 | 2 | 0 | 0 | 0.00 % | 2 | 0 | 2 | 0 | 0 |
| **total** | 78.65 % | 178 | 140 | 19 | 0 | 19 | 78.16 % | 174 | 136 | 19 | 0 | 19 |

Accepted in round A: `ConnectionMappingStore.cs:26, 69` (`??` left-to-right: the local lookup finds nothing in a fresh unit of work, so the
database read answers either way), `:96` (`continue` removed: the record is rewritten with the same values), `:61` (second sentence of a
programming-error message); `TerminologyService.cs:44` (`&&` to `||`: the words exist exactly when the structure does), `:50, 51` (message
wording past the pinned part); `UnitLifecycleService.cs:24, 38` and `UnitTypeLossNotice.cs:8, 12` (string defaults overwritten on every
write); the migrator's 16 uncovered and 6 surviving mutants are its log lines and log text, plus `OrganisationStructureStore.cs:35, 55`
and `LeafCapacitySeeder.cs:23, 24`, which the start-up order reaches only inside the host. These stay open for a later round, not
claimed as equivalent.

### Round B: unit tests for the remaining services

- `UnitDeletedReactionsTest`: each of the five reactions to a deleted unit refuses a missing event.
- `ThroughputSettingsWindowTest`: a rolling window, a fixed window counting both ends, a fixed window without dates.
- `WorkTrackingSystemOptionsOwnerItemTypesTest`: `ReadsExactly` against each differing part, `AnOlderReleaseChangedItsTypes`.
- `ForecastFilterRuleServiceTest`: no stored rules (null, empty, blank) mean no filter.

| file | all lines: score / tested / killed / survived / timeout / no cov | changed lines: same |
| `Models/ThroughputSettings.cs` | 100.00 % | 8 | 8 | 0 | 0 | 0 | 100.00 % | 7 | 7 | 0 | 0 | 0 |
| `Models/WorkTrackingSystemOptionsOwner.cs` | 78.95 % | 38 | 30 | 1 | 0 | 7 | 100.00 % | 6 | 6 | 0 | 0 | 0 |
| `Modules/Access/Application/UnitDeletedMembershipCleanupHandler.cs` | 100.00 % | 8 | 8 | 0 | 0 | 0 | 100.00 % | 8 | 8 | 0 | 0 | 0 |
| `Modules/FlowMetrics/Application/Policies/UnitDeletedSnapshotCleanupHandler.cs` | 100.00 % | 9 | 9 | 0 | 0 | 0 | 100.00 % | 9 | 9 | 0 | 0 | 0 |
| `Modules/Forecasting/Application/ForecastFilterRuleService.cs` | 3.12 % | 32 | 1 | 5 | 0 | 26 | 25.00 % | 4 | 1 | 3 | 0 | 0 |
| `Modules/Forecasting/Application/Policies/TeamDeletedForecastRetriggerHandler.cs` | 100.00 % | 2 | 2 | 0 | 0 | 0 | 100.00 % | 2 | 2 | 0 | 0 | 0 |
| `Modules/WorkItems/Application/Policies/PortfolioDeletedOrphanedFeatureCleanupHandler.cs` | 66.67 % | 3 | 2 | 0 | 0 | 1 | 66.67 % | 3 | 2 | 0 | 0 | 1 |
| `Modules/WorkItems/Application/Policies/TeamDeletedRefreshLogCleanupHandler.cs` | 100.00 % | 5 | 5 | 0 | 0 | 0 | 100.00 % | 5 | 5 | 0 | 0 | 0 |
| **total** | 61.90 % | 105 | 65 | 6 | 0 | 34 | 90.91 % | 44 | 40 | 3 | 0 | 1 |

Accepted in round B: `ForecastFilterRuleService.cs:49` (three mutants: a blank rule set deserialises to no filter either way, so the
guard is a shortcut), `PortfolioDeletedOrphanedFeatureCleanupHandler.cs:15` (an early return of a completed task).

### Not re-measured

`TeamMetricsService.cs` (8 survived, 5 uncovered on changed lines), `ApiKeyService.cs` (2, 3), `TeamExtensions.cs` (2), the three
snapshot repositories' `Save` after removal (1 each) and `ForecastRunPlan.cs:171` (message text) keep their first-run counts; the gate is
met without them, and they are the next to close.

### Not mutated

- Controllers (`PortfolioController`, `PortfoliosController`, `TeamController`, `TeamsController`): host-tested routes; a whole-file mutation would bury the change, and the outcomes come from the unit services, which are mutated.
- `LighthouseAppContext.cs` (1132 lines, EF model configuration), `RbacAdministrationService.cs` (1557 lines, 79 added), `WorkItemService.cs` (1527 lines, 17 added): whole-file mutation would bury the change.
- `DemoDataFactory.cs` (2 lines), `Team.cs` (1 added, 15 deleted), `TeamDeleted.cs` (rename only): almost nothing to mutate.
- `SimulatedRun.cs`, `LeafCapacity.cs`, `LeafCapacityStore.cs`, `FeatureWip.cs`, `FeatureWipRequest.cs`, `OwnerTerms.cs`, `OwnerSettingRefusals.cs`: mutated as whole files by Story 6737 after feature A's earlier lines in them were in place; feature A changed none of their lines after Story 6737.
- Records, views, DTOs, interfaces and registrations with no logic: `SettingsOwnerDtoBase`, `TeamSettingDto`, `WorkTrackingSystemOptionsOwnerDtoBase`, `RbacOperationResult`, `IRbacAdministrationService`, the four `I*SnapshotRepository`, `ITeamMetricsService`, `IThroughputFilter`, `CapacityStaging`, `ILeafCapacityStore`, `LeafCapacityValues`, `LeafCapacityView`, `ForecastingModule`, `OrganisationSetupModule`, the persistence records (`ConnectionLevelMappingRecord`, `ConnectionMappingRecord`, `LevelRecord`, `OrganisationStructureRecord`), `IConnectionMappingStore`, `IOrganisationStructureStore`, `PlannedLevel`, `PlannedMapping`, `IUnitItemTypes`, `IUnitLifecycle`, `IUnitSettings`, `TeamSettingsView`, the Contracts views (`ConnectionMappingView`, `IOrganisationStructureQuery`, `IUnitDirectory`, `LevelView`, `OrganisationStructureView`, `UnitCreated`, `UnitDeleted`, `UnitView`), `MappingOrigin`, `TermPair`, `UnitTypeLossNotice` (a property bag; it is in `mutate` only because it is cheap).
