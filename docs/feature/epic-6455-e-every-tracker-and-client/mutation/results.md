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

---

# Mutation testing — S2 (E2: a unit takes only a connection that fills its level)

Run 2026-12-20 on `main` @ `8f4f11cd9` (slice base `fb970e8f4`), frozen production code; kill tests added after the first runs.
Both stacks changed. Gate is 80 % kill rate on the slice's changed lines.

| run | config | score | scored | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend, 7 files | `stryker.S2.backend.json` | 72.97 % | 185 | 135 | 46 | 4 | 2 m 38 s |
| Backend kill round (2 files, narrowed) | `stryker.S2.kill.backend.json` | 92.00 % | 25 | 23 | 0 | 2 | 1 m 56 s |
| Frontend, 10 files, changed lines (first run) | `stryker.S2.frontend.json` | 76.19 % | 189 | 144 | 41 | 4 | 11 m 28 s |
| Frontend (after the kill tests, incremental) | `stryker.S2.frontend.json` | 86.77 % | 189 | 164 | 23 | 2 | 2 m 21 s |

Stryker.NET 5.2.0 `perTest`, concurrency 4; StrykerJS `perTest` with `incremental`, concurrency 2, line ranges = the lines
`git diff -U0 fb970e8f4 HEAD` adds. The backend kill round's 2 no-coverage mutants in `UnitItemTypes.cs` are covered by the
oracle (`UnitsTakeOnlyConnectionsThatFillTheirLevelTest`), which the narrowed filter leaves out; the first run killed them.

**Gate figures**

| scope | killed / scored | score |
| --- | --- | --- |
| Backend, mutants on S2's changed lines (`UnitItemTypes.cs`, `UnitRefusals.cs`; the four endpoint files have no mutant on a changed line), first run | 6 / 10 | 60.00 % |
| Backend, same lines after the kill tests | 10 / 10 | **100 %** |
| Backend, `UnitItemTypes.cs` + `UnitRefusals.cs` whole, first run | 20 / 25 | 80.00 % |
| Backend, all 7 files whole, first run / after kill tests | 135 / 185 / 139 / 185 | 72.97 % / 75.14 % |
| Frontend, changed lines of 10 files (41 ranges), after kill tests | 164 / 189 | **86.77 %** |

The backend whole-file figure stays under 80 % only because of the four endpoint files (160 scored, 45 unkilled): S2 changed
8 of their lines, and no mutant sits on those lines (a `switch` arm and a call to `RefusalOf`). The 45 survivors are on older lines.
The oracle acceptance class is under `allowed-slow-classes`: it drives the create and validate at the application-service port
(`ServicePortHarness`, no web host) and is the only test that reaches the level-not-filled refusal through `UnitItemTypes`.
The wire contract `UnitsOnLevelsTheirConnectionCannotFillWireContractTest` starts a host and stays out.

## Per file

| file | stack | killed / scored (final) | note |
| --- | --- | --- | --- |
| UnitItemTypes.cs | BE | 14 / 14 | |
| UnitRefusals.cs | BE | 11 / 11 | |
| UnitSaveOutcome.cs | BE | no mutants (records) | |
| Leaf/Upper UnitEndpoints, UnitCollectionEndpoints | BE | 115 / 160 | older lines only, see below |
| levelReach.ts | FE | 68 / 69 | |
| Level.ts | FE | 6 / 6 | |
| useCreateWizard.ts | FE | 15 / 17 | |
| useTrackersFillingEveryLevel.ts | FE | 15 / 19 | |
| useLevels.ts | FE | 2 / 3 | |
| ConnectionChoiceStep.tsx | FE | 10 / 17 | |
| CreateWizardShell.tsx | FE | 7 / 7 | |
| CreateUpperUnitWizard.tsx | FE | 27 / 32 | |
| EditUpperUnit.tsx | FE | 14 / 19 | |
| WorkTrackingSystemService.ts | FE | no mutant (one property in an object literal) | |

## Closed by this pass

| mutant | test that now kills it |
| --- | --- |
| `UnitItemTypes.UnitWordOf`: `FirstOrDefault` to `First` | `UnitItemTypesTest.A_refusal_on_a_level_the_structure_no_longer_holds_names_it_as_a_unit`; shown red with the mutant applied by hand |
| `UnitRefusals.LevelNotFilledByConnection`: title and both detail strings emptied (3, no coverage) | `UnitRefusalsTest.A_unit_on_a_level_its_connection_cannot_fill_is_refused_...`: 409, code, title, full detail; shown red with the title emptied |
| `levelReach.ts`: tracker names, `joinedWithOr`, reach ordering and wording, the optional "Of your trackers" part, `fillsLevel` (15 mutants) | new `levelReach.test.ts`: full sentences for limited and unlimited trackers, one, two and three trackers to add |
| `placeOfLevel`: `?.` removed | `levelReach.test.ts`, `placeOfLevel`: an id the structure does not hold gives `undefined` |
| `useTrackersFillingEveryLevel`: initial state, error log text and settle value | new `useTrackersFillingEveryLevel.test.tsx` |

## Accepted survivors on S2's lines

| mutant | why |
| --- | --- |
| `levelReach.ts` `joinedWithOr`: `names.join("")` argument | Equivalent: joining zero or one name gives the same text for any separator. |
| `useTrackersFillingEveryLevel`: `if (current)` forced true, the cleanup emptied or `current = false` to true, the dependency array emptied | The unmount guard only stops a state update on an unmounted hook, which React ignores without a trace, and the service never changes within a page; no public observation tells them apart. |
| `useLevels.useLevelsLoader`: dependency array emptied | The level service is a fixed instance of the provider; a changed one is not a product case. |
| `useCreateWizard.ts` 118, 121: `useState(false)` to true, `place === null` forced false | Not triaged further: the gate is met without them. Open for the close-out. |
| `ConnectionChoiceStep.tsx`: `sx` objects and strings (6), `connections.length === 0 && ...` forced true | Styling only. The forced-true mutant (`connections.length === 0 && ...`) is not triaged further; gate met without it. |
| `CreateUpperUnitWizard.tsx` 47 (3), 110, 111 | The could-not-load condition `levelsRead.isFailed \|\| (levels !== undefined && place === null)` (3) and the unit word lookup and fallback (2) survive. Not triaged further: the gate is met without them. Open for the close-out. |
| `EditUpperUnit.tsx` 92, 93 (no coverage), 172, 173 | The throw for a level the structure lacks is a programming-error guard behind the read; 172-173 are container and alert styling. |

## Survivors on older lines (not changed by S2)

`LeafUnitEndpoints.cs` 13, `LeafUnitCollectionEndpoints.cs` 8, `UpperUnitEndpoints.cs` 12, `UpperUnitCollectionEndpoints.cs` 12 unkilled
(of 160 scored): `request.X ?? default` fallbacks (16 "remove left"), boolean mutations in guards, removed blocks in
endpoints the unit tests do not reach (the wire contracts do, and start a host). Listed for the close-out, not fixed.

---

# Mutation testing — Close-out fixes (`5b5cd3248` one name for a level before the upgrade, `bbccd6801` one name for each tracker)

Run 2026-12-20 on `main` @ `bf0d0ca83`, frozen code. Gate is 80 % kill rate on the changed lines. No kill test was needed.

| stack | config | changed-line score | whole files | wall clock |
| --- | --- | --- | --- | --- |
| Backend (Stryker.NET, `perTest`) | `stryker.closeout.backend.json` | **5 / 5 = 100 %** | 24 / 26 = 92.31 % | 3 m 22 s |
| Frontend (StrykerJS, `perTest`) | `stryker.closeout.frontend.json`, `vitest.stryker.closeout.ts` | **9 / 9 = 100 %** | 9 / 9 = 100 % | 11 s |

Backend scope: `LevelsInReach.cs` (`HeldOrBeforeTheUpgrade` and its call, 2 mutants on changed lines) and `UnitItemTypes.cs` (`UnitWordOf`, 3 mutants).
Filter: `LevelsInReachTest`, `UnitItemTypesTest`, `OrganisationStructureMigrationPlanTest`, `UnitLifecycleServiceTest`, `UnitValidateOnItsLevelTest` and the two
service-port acceptance classes under `allowed-slow-classes` (`UnitsTakeOnlyConnectionsThatFillTheirLevelTest`, `ConnectionsFillOnlyTheirLevelsTest`).
Frontend scope: `nameOfTracker.ts` whole (new file, 8 mutants) and `parentSources.ts` line 145 (`theTrackersOwn`, 1 mutant).
`levelReach.ts` changed only by an import and the removal of its private copy of the function, so no mutant sits on a changed line. The `fieldDirectionTips.ts`,
`WriteConsentAlert.tsx` and `WorkItemTypesComponent.tsx` edits are an import or a call swapped to the shared function and carry no mutant of their own.

## Survivors left (both older than the close-out, not on its lines)

| mutant | why it is accepted |
| --- | --- |
| `LevelsInReach.OutOfReach`: `ArgumentNullException.ThrowIfNull(mapping)` removed | Already accepted in S1: defensive guard on a non-nullable parameter. |
| `UnitItemTypes.Resolved`: message of the unreachable `default` arm (no coverage) | Message of a programming-error throw on an outcome no resolver returns. |
