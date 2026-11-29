# Mutation testing — Epic 6474 feature A (units on levels)

Run 2026-11-29 against `main` @ `fa045eb95`; feature A's changes are `c12de3566~1..fa045eb95`. Gate is 80 % kill rate on each stack touched.

**The backend gate is not met: 53.49 % on the lines feature A changed.** The remaining gap sits in adapters and services that no unit
test reaches (listed under "Still open"), not in the domain types, which the kill round brought to 92.98 %.

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.1.0) | first, full scope, 44 files, all lines | 53.70 % | 1000 | 533 | 205 | 4 | 258 | 12 m 24 s |
| Backend | first, full scope, changed lines only | 53.23 % | 387 | 206 | 48 | 0 | 133 | — |
| Backend | kill round, 10 files narrowed | 92.98 % | 114 | 106 | 7 | 0 | 1 | 1 m 9 s |
| Backend | **full scope after the kill round, changed lines** | **53.49 %** | 387 | 207 | 47 | 0 | 133 | — |
| Frontend | N/A | — | — | — | — | — | — | — |

The figure after the kill round is the first run with the kill round's one extra kill (`OrganisationStructureMigrationPlan.cs:58`); the kill round
changed only a test that reaches the ten narrowed files. "Changed lines" counts mutants on lines `git diff -U0 c12de3566~1 HEAD` marks as added or
changed; Stryker.NET mutates whole files, so the "all lines" columns include untouched code of the large files.

Configs: `stryker.6474a.backend.json` (first run), `stryker.6474a.backend.killround.json` (kill round). Both run from
`Lighthouse.Backend/Lighthouse.Backend.Tests/` as `dotnet stryker --config-file ../../docs/feature/epic-6474-a-units-on-levels/mutation/<config> --output <folder>`.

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

### Still open: what keeps the stack under 80 %

Changed-line mutants that no unit test in the filter reaches or kills; each needs a test before the gate is met:

- `ConnectionMappingStore.cs` (38), `OrganisationStructureStore.cs` (13), `OrganisationStructureMigrator.cs` (41), `LeafCapacitySeeder.cs` (5),
  `UnitTypeLossNotice.cs` (2): all uncovered. They run on a database; tests over `ServicePortHarness`'s context, with no host, as backend rule 1
  describes for start-up code.
- `TerminologyService.cs`: 14 survived, 9 uncovered on changed lines; its existing unit test does not reach the level rename.
- `TeamMetricsService.cs`: 8 survived, 5 uncovered on its 14 changed-line mutants.
- `UnitRefusals.cs` (4), `ForecastFilterRuleService.cs` (4), `ApiKeyService.cs` (2 survived, 3 uncovered), `WorkTrackingSystemOptionsOwner.cs`
  (3 survived, 1 uncovered), `UnitLifecycleService.cs` (3 uncovered), `UnitSettingsService.cs` (1 survived, 2 uncovered), `TeamExtensions.cs`,
  `ThroughputSettings.cs` (2 survived each), and one survivor or uncovered mutant each in the cleanup handlers, the three snapshot repositories,
  `ForecastRunPlan.cs` and `TeamDeletedForecastRetriggerHandler.cs`.

### Not mutated

- Controllers (`PortfolioController`, `PortfoliosController`, `TeamController`, `TeamsController`): host-tested routes; a whole-file mutation would bury the change, and the outcomes come from the unit services, which are mutated.
- `LighthouseAppContext.cs` (1132 lines, EF model configuration), `RbacAdministrationService.cs` (1557 lines, 79 added), `WorkItemService.cs` (1527 lines, 17 added): whole-file mutation would bury the change.
- `DemoDataFactory.cs` (2 lines), `Team.cs` (1 added, 15 deleted), `TeamDeleted.cs` (rename only): almost nothing to mutate.
- `SimulatedRun.cs`, `LeafCapacity.cs`, `LeafCapacityStore.cs`, `FeatureWip.cs`, `FeatureWipRequest.cs`, `OwnerTerms.cs`, `OwnerSettingRefusals.cs`: mutated as whole files by Story 6737 after feature A's earlier lines in them were in place; feature A changed none of their lines after Story 6737.
- Records, views, DTOs, interfaces and registrations with no logic: `SettingsOwnerDtoBase`, `TeamSettingDto`, `WorkTrackingSystemOptionsOwnerDtoBase`, `RbacOperationResult`, `IRbacAdministrationService`, the four `I*SnapshotRepository`, `ITeamMetricsService`, `IThroughputFilter`, `CapacityStaging`, `ILeafCapacityStore`, `LeafCapacityValues`, `LeafCapacityView`, `ForecastingModule`, `OrganisationSetupModule`, the persistence records (`ConnectionLevelMappingRecord`, `ConnectionMappingRecord`, `LevelRecord`, `OrganisationStructureRecord`), `IConnectionMappingStore`, `IOrganisationStructureStore`, `PlannedLevel`, `PlannedMapping`, `IUnitItemTypes`, `IUnitLifecycle`, `IUnitSettings`, `TeamSettingsView`, the Contracts views (`ConnectionMappingView`, `IOrganisationStructureQuery`, `IUnitDirectory`, `LevelView`, `OrganisationStructureView`, `UnitCreated`, `UnitDeleted`, `UnitView`), `MappingOrigin`, `TermPair`, `UnitTypeLossNotice` (a property bag; it is in `mutate` only because it is cheap).
