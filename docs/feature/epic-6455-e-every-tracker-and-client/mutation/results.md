# Mutation testing — S1 (E1: connection mapping only on the levels a tracker fills, silent sweep)

Run 2026-12-20 on the lane `lane/epic-6455-e-every-tracker-and-client` @ `eb892d906` (slice base `253d59d08`), frozen code.
Backend only: S1 changed no frontend file, so the frontend run is N/A for this slice. Gate is 80 % kill rate.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mapping and structure (12 files) | `stryker.S1.backend.json` | 73.18 % | 302 | 221 | 35 | 46 | 5 m 17 s |
| API (5 files) | `stryker.S1-api.backend.json` | 85.16 % | 128 | 109 | 12 | 7 | 2 m 01 s |
| Kill round (3 files, narrowed) | `stryker.S1.kill.backend.json` | 96.00 % | 50 | 48 | 2 | 0 | 2 m 34 s |

Stryker.NET 5.2.0, `perTest`, concurrency 4. "tested" counts every scored mutant (killed, survived, no coverage).

**Gate figures, first runs with the kill round folded in:**

| scope | killed / scored | score |
| --- | --- | --- |
| Mutants on the lines S1 added or changed (`git diff -U0 253d59d08 HEAD`), all 17 files | 42 / 45 | **93.33 %** |
| All 17 files whole, except `OrganisationStructureMigrator.cs` | 320 / 377 | **84.88 %** |
| All 17 files whole (first runs alone: 330 / 430 = 76.74 %) | 335 / 430 | 77.91 % |

The gate is met on the slice's own code. The whole-file figure stays under 80 % because of
`OrganisationStructureMigrator.cs` (15 / 53): S1 changed 8 of its 191 lines (the start-up now runs the sweep after
building or reading the structure), and both mutants on those lines are killed. The other 38 unkilled mutants sit in its
older failure paths (a dirty change tracker, a concurrent first start, a unit that would lose item types), which no
fast test reaches. Stryker.NET ignores line ranges, so the file was mutated whole and is reported here per file rather
than left out.

Filters are test class names only. `ConnectionsFillOnlyTheirLevelsTest` (the slice's oracle) is listed under
`allowed-slow-classes`: it runs at the application-service port on `ServicePortHarness` (in-process SQLite, no web host)
and is the only test that drives the sweep at start-up and after a level change. The wire contracts
(`ConnectionMappingWireContractTest`, `ConnectionReadWireContractTest`) start a host and stay out.

## Backend — per file (after the kill round)

| file | S1 changed lines | killed / scored | survived | no coverage |
| --- | --- | --- | --- | --- |
| Modules/TrackerIntegration/Contracts/LevelReach.cs | new | 3 / 4 | 0 | 1 |
| Application/Mapping/LevelsInReach.cs | new | 11 / 12 | 1 | 0 |
| Application/Mapping/ConnectionMappingSweep.cs | new | 3 / 4 | 1 | 0 |
| Application/Mapping/ConnectionMappingAdministrationService.cs | 35 | 45 / 64 | 7 | 12 |
| Application/Mapping/MappingWriteOutcome.cs | 7 | no mutants (records) | | |
| Domain/Mapping/ConnectionMapping.cs | 6 | 38 / 43 | 3 | 2 |
| Adapters/Persistence/ConnectionMappingStore.cs | 12 | 59 / 71 | 7 | 5 |
| Adapters/Startup/OrganisationStructureMigrator.cs | 8 | 15 / 53 | 13 | 25 |
| Application/Structure/OrganisationStructureMigrationPlan.cs | 16 | 14 / 15 | 1 | 0 |
| Application/Structure/OrganisationStructureQuery.cs | 10 | 14 / 14 | 0 | 0 |
| Application/Structure/LevelAdministrationService.cs | 48 | 14 / 15 | 0 | 1 |
| Application/Structure/UpgradeNoteDismissalService.cs | new | 7 / 7 | 0 | 0 |
| API/Helpers/MappingRefusals.cs | 11 | 23 / 23 | 0 | 0 |
| API/ConnectionMappingsController.cs | 1 | 19 / 27 | 4 | 4 |
| API/LevelsController.cs | 6 | 61 / 63 | 2 | 0 |
| API/DTO/WorkTrackingSystemConnectionDto.cs | 9 | 9 / 13 | 4 | 0 |
| API/DTO/WorkTrackingSystemConnectionSummaryDto.cs | 4 | 0 / 2 | 2 | 0 |

Paths without a prefix are under `Modules/OrganisationSetup/`. `IConnectionMappingStore`, `ILevelAdministration`,
`IUpgradeNoteDismissal` and `OrganisationSetupModule` hold no logic (interfaces and wiring) and were not mutated.

### Closed by this pass

| mutant | test that now kills it |
| --- | --- |
| `LevelsInReach.HighestLevel`: `Last()` to `First()` | `LevelsInReachTest.The_highest_level_is_the_word_of_the_highest_level_the_tracker_fills` (new class): a Linear connection's reach ends at the level right above the leaf units, so a refusal names that level, not the leaf level |
| `OrganisationStructureMigrationPlan.MappingOf`: the in-reach check forced true | `OrganisationStructureMigrationPlanTest.A_level_without_units_that_the_tracker_cannot_fill_gets_no_create_defaults`: a ServiceNow connection with only a leaf unit gets a mapping on the leaf level only |
| `MappingRefusals.LevelNotFilledByConnector`: title and both detail strings emptied (3, no coverage before) | a `LevelNotFilledByConnector` row in `ConnectionMappingsControllerTest.A_refused_write_says_why_and_what_to_do`: status 409, code, title and the full detail naming the tracker and its highest level |

### Accepted survivors on lines S1 added or changed

| mutant | why it is accepted |
| --- | --- |
| `ConnectionMappingSweep.Run`: `outOfReach.Count > 0` to `>= 0` | Equivalent. With nothing out of reach the store's `DeleteRowsOn` runs a delete whose `levelKeys.Contains` matches no row, so nothing changes; only a mock-call count could tell the two apart. |
| `LevelsInReach.OutOfReach`: `ArgumentNullException.ThrowIfNull(mapping)` removed | Defensive guard on a non-nullable parameter. Without it a null still fails at once, with a `NullReferenceException`; no caller passes null. |
| `LevelReach.For`: message of the default arm emptied (no coverage) | The arm is unreachable for every declared tracker kind: `HighestFillablePlaceDtoTest` runs one row per `WorkTrackingSystems` value and fails for a kind without a reach. Only the wording of a programming-error message is mutated. |

### Survivors on older lines (not changed by S1)

These sit on code S1 did not change; they are recorded for the feature's close-out and were not part of this slice's
one kill round.

| file | survivors / no coverage | kind |
| --- | --- | --- |
| OrganisationStructureMigrator.cs | 13 / 25 | Log lines and their messages; the older start-up paths (dirty change tracker, concurrent first start, item-type loss check and its notice); `SaveChangesAsync` and `ChangeTracker.Clear()` removals the harness tests do not observe; the read-again step on an existing structure. |
| ConnectionMappingAdministrationService.cs | 7 / 12 | Copy and narrowing branches (`target is null \|\| source is null`, the copy refusal for a connector without types, team or upper unit lookup, ordering of narrowed teams, both-levels check with and without a structure); block removals and `return false` in the write-race retry paths. |
| ConnectionMappingStore.cs | 7 / 5 | `Local ?? database` swapped (both find the same row when nothing is staged); `FirstOrDefault` to `First` and `&&` to `\|\|` in the staged-row lookup; rollback and concurrency-exception paths; a refusal message string; a `continue` that only skips rewriting an equal row. |
| ConnectionMapping.cs | 3 / 2 | The copy-preview diff (`removed` list, `All` to `Any` in the same-mapping check) and two block removals in guard branches. |
| OrganisationStructureMigrationPlan.cs | 1 / 0 | `First()` to `FirstOrDefault()` on a non-empty group: equivalent. |
| LevelAdministrationService.cs | 0 / 1 | Message of an invariant exception (no level above an added level). |
| ConnectionMappingsController.cs | 4 / 4 | `request.ConfirmedUnits ?? []` and `request.Type ?? string.Empty` forced to the fallback (the tests send only the missing-field case); messages of four unreachable `_ =>` arms. |
| LevelsController.cs | 2 / 0 | `Single` to `SingleOrDefault` for the leaf level: equivalent, a structure always holds exactly one leaf level. |
| WorkTrackingSystemConnectionDto.cs | 4 / 0 | Default `string.Empty` initializers overwritten by the constructor; the write-back mapping `AddRange` in the constructor. |
| WorkTrackingSystemConnectionSummaryDto.cs | 2 / 0 | The additional-field `AddRange` and the `Name` default; `WorkTrackingSystemConnectionsControllerTest` reads neither. |

### Not mutated

None of the changed production files was left out; the four interface and wiring files above hold no logic.
