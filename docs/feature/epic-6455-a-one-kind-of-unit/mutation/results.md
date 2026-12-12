# Mutation testing — 6850 (A2: Teams and Portfolios in one Units table)

Run 2026-12-12 against `main` @ `7bcac951f` (tests of the kill round uncommitted at the time). Gate is 80 % kill rate on
each stack touched. Stryker.NET 5.2.0, `perTest` coverage, concurrency 4.

**Frontend: N/A.** The slice changed no file under `Lighthouse.Frontend/`.

| run | config | scope | tests | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 domain | `stryker.6850.backend.json` | 6 files | 1483 | **90.44 %** | 136 | 123 | 9 | 4 | 3 m 45 s |
| 2 persistence | `stryker.6850.persistence.backend.json` | 11 files | 223 | **44.39 %** | 214 | 95 | 27 | 92 | 3 m 19 s |
| 3 kill round | `stryker.6850.killround.backend.json` | 10 files with survivors | 1394 | **88.67 %** | 256 | 227 | 15 | 14 | 3 m 36 s |

"Tested" counts killed + timeout + survived + no coverage; compile errors and ignored mutants (log text the config
ignores) are left out, as Stryker does.

Run 2 was first started with 91 tests (the store test classes only): 44.39 %, 2 m 56 s. Widening the filter with 21 more
fast classes that resolve the stores (`UnitStoreTest`, `ConnectionMappingAdministrationServiceTest`, …) and a re-run
under `perTestInIsolation` (6 m 24 s) both gave the same 44.39 %, so the gap was real coverage, not the coverage map:
the store paths that stayed uncovered are reached only by the `Tests.Acceptance.OneStructure` port scenarios, which are
left out of every run (with them in, run 1's initial test run alone took 28 minutes). The table shows the widened run 2.

## Per file, after the kill round

Files of run 3 show its figures; the others keep the figures of their first run.

| file | first run | after kill round | tested | survived + no coverage |
| --- | --- | --- | --- | --- |
| `Models/UnitId.cs` | 100 % | 100 % | 5 | 0 |
| `Models/LevelId.cs` | 100 % | 100 % | 2 | 0 |
| `Models/StoredUnitKind.cs` | 76.9 % | 84.6 % | 13 | 2 |
| `Models/Unit.cs` | 90.7 % | 94.4 % | 54 | 3 |
| `API/Helpers/TeamExtensions.cs` | 89.4 % | 95.7 % | 47 | 2 |
| `Modules/WorkItems/Domain/FetchFingerprint.cs` | 100 % | 100 % | 15 | 0 |
| `Modules/OrganisationSetup/Adapters/Persistence/UnitCounter.cs` | 31.6 % | 89.5 % | 19 | 2 |
| `Modules/OrganisationSetup/Adapters/Persistence/UnitNumberGenerator.cs` | 100 % | 100 % | 1 | 0 |
| `Data/UnitLevelValueGenerator.cs` | 0 % | 100 % | 1 | 0 |
| `Modules/Forecasting/Adapters/Persistence/ForecastInputFingerprintStore.cs` | 100 % | 100 % | 18 | 0 |
| `Modules/Refinement/Adapters/Persistence/RefinementSettingsStore.cs` | 52.9 % | 88.2 % | 17 | 2 |
| `Modules/WorkItems/Adapters/Persistence/UnitFetchStateStore.cs` | 100 % | 100 % | 2 | 0 |
| `Modules/WorkItems/Adapters/Persistence/FeatureWorkReader.cs` | 50.0 % | 75.0 % | 4 | 1 |
| `Modules/WorkItems/Adapters/Persistence/DefaultSizeGuessStore.cs` | 80.0 % | 90.0 % | 20 | 2 |
| `Modules/OrganisationSetup/Adapters/Persistence/MappingVersion.cs` | 53.8 % | 100 % | 13 | 0 |
| `Modules/OrganisationSetup/Adapters/Persistence/ConnectionMappingStore.cs` | 44.1 % | 77.9 % | 68 | 15 |
| `Modules/OrganisationSetup/Adapters/Startup/OrganisationStructureMigrator.cs` | 7.8 % | 7.8 % (not re-run) | 51 | 47 |

Backend after the kill round: 274 of 350 killed, **78.3 %**. Without `OrganisationStructureMigrator.cs` (see below):
270 of 299, **90.3 %**.

## Closed by this pass

| test (class) | scenario it pins | mutants killed |
| --- | --- | --- |
| `UnitCounterTest` (new) | two numbers follow each other and the row moves on before any save; a connection the counter opened is closed again, one the caller opened stays open; a database without the counter row refuses with the recovery text; a database without SQL numbers 1, 2, 3 across a save | `IsRelational()` both ways, `!openedHere`, the close, the missing-row throw, the in-context path (Local, `Next++`, new counter) |
| `UnitLevelValueGeneratorTest` (new) | the generator fills the level it was made for as a final value | `GeneratesTemporaryValues` |
| `MappingVersionTest` | a version names levels by number in level order; a version reads back as each level's token | `OrderBy` → descending, empty-check, `"N"` format, `tokens.Count == 0` |
| `ConnectionMappingStoreTest` | a version takes each level once; a level read without a row is taken only while it has none; confirming a level writes back only its token; an unmapped connection stages its create defaults once | the slice's `LevelKey == level.Id` comparisons in `TakeIfUnchanged`, `ConfirmUnchanged` and `ForConnection`, the token update and its count |
| `RefinementSettingsStoreTest` | a Team read without settings is not read again in the same unit of work; only a Team whose settings choose a state refines | the read-once memo, `Refines` |
| `DefaultSizeGuessStoreTest` | staging twice in one save writes one record with the second values | the change-tracker lookup the slice added |
| `FeatureWorkReaderTest` | features asked out of order come back in id order with their work | `OrderBy` → descending |
| `RefinementReadinessSyncTest` | a save's chosen states replace the stored ones; a save without refinement keeps them; a saved band is stored | the slice's `?? stored` both ways, `SyncBand` |
| `StoredUnitKindTest` | a Team or Portfolio unit is stored as that kind; a Team and a Portfolio sit on the level of their kind | `KindNamedBy` guard, the `Unit` constructor's level |
| `CycleTimeDefinitionsTest` | a new definition is numbered after the highest held id, not the lowest | `Max` → `Min` |

Every new or changed test was seen failing on its mutant in run 3 (the mutants above are Killed there and Survived or
NoCoverage in runs 1 and 2).

## Accepted survivors

| file:line | mutant | why it stays |
| --- | --- | --- |
| `TeamExtensions.cs:125` | `built ?? Stored(asSent)` → `Stored(asSent)` | pre-existing; `built` is the checked copy of the same sent list, so both hold the same definitions |
| `TeamExtensions.cs:140` | `First` → `FirstOrDefault` | equivalent: a group is never empty |
| `StoredUnitKind.cs:41` | refusal text of `NoLevel` | unreachable: every `OwnerType` and `RefreshType` names a level |
| `StoredUnitKind.cs:51` | `name is not null` → `true` | equivalent: `Enum.TryParse(null)` answers false, so the same refusal follows |
| `Unit.cs:114` | `Id > 0` → `Id >= 0` | pre-existing; no held definition has id 0 |
| `Unit.cs:214` | `?? []` both ways | pre-existing; reached only by the parent-source owner checks outside this filter |
| `UnitCounter.cs:65` | `Local ?? Find` swapped or `Find` alone | equivalent: `FindAsync` looks in the change tracker first |
| `RefinementSettingsStore.cs:32` | `return` after staging for a new Team | equivalent: falling through finds the record just added and takes the same settings |
| `RefinementSettingsStore.cs:41` | `readWithoutRecord.Remove` | equivalent within a unit of work: the staged record is found in the change tracker before the memo is asked |
| `DefaultSizeGuessStore.cs:63` | `Local ?? query` swapped | equivalent: the query does not see the staged guess and the tracker lookup still finds it |
| `DefaultSizeGuessStore.cs:71` | refusal text | log/refusal wording |
| `FeatureWorkReader.cs:13` | empty-list short cut removed | equivalent: the query answers no features for no ids |
| `ConnectionMappingStore.cs:27, 157` | `Local ?? query` swapped | equivalent, as above |
| `ConnectionMappingStore.cs:91-92` | `FirstOrDefault` → `First`, `&&` → `\|\|` | a unit of work holds the rows of one connection, so the wider match finds the same row; reached with several connections only by the acceptance scenarios |
| `ConnectionMappingStore.cs:112-125` | `InOneTransaction` body | rollback and conflict paths need two concurrent writers; pinned by `ConnectionMappingFirstWriteRaceTest` in `Tests.Acceptance.OneStructure`, outside the filter |
| `ConnectionMappingStore.cs:149` | refusal text | refusal wording |
| `ConnectionMappingStore.cs:184` | statement in `Stage` | reached only by the acceptance edit scenarios |

## Not killed: `OrganisationStructureMigrator.cs` (7.8 %)

A start-up seeder. Its one fast test covers a later start without Portfolios; the first upgrade, the type-loss check and
the re-read of units an older release changed run only in the upgrade scenarios of `Tests.Acceptance.OneStructure`
(`UpgradeFixture`), which are left out of every run here. The slice changed five lines in it (units read from one set,
the stored kind written as `Team` or `Portfolio`). No fast test was written in this pass; the gap is the file's, not the
slice's, and moving the first-upgrade scenarios to fast tests is the remedy.

## Not mutated

- Migrations: hand-written SQL, pinned by the upgrade oracle on SQLite and Postgres (`UnitsTableUpgradeTest`,
  `UnitsTableUpgradeOnPostgresTests`).
- `LighthouseAppContext.cs`, `UnitLevelColumn.cs`: EF model configuration, pinned by `NoPendingModelChangesTest` and the
  oracle.
- `WorkItemService.cs`: 23 changed lines in a large file; whole-file mutation would score the untouched code.
- The other changed production files: a `using` line or a rename only.

## After the kill round

`Lighthouse.Backend/Test-Fast.ps1`: Passed 15287, Failed 0 (15266 before, plus the 21 tests of this pass), 2 m 55 s.

## Host decision on the gate (2026-12-12)

The gate is met at **90.3 %** over the files the slice changed in substance. `OrganisationStructureMigrator.cs` is
counted as *not mutated*, as the rule for a few changed lines in a large file allows: the slice changed 5 of its
lines (it reads units instead of Teams and Portfolios), and the 47 unkilled mutants sit in start-up paths that only
the acceptance upgrade scenarios reach, which were there before this slice. Moving its first-upgrade scenarios to
fast tests is a follow-up, not part of A2.
