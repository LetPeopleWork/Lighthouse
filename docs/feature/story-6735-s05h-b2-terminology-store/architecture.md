# Architecture brief: story\-6735\-s05h\-b2\-terminology\-store

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Port ITerminologyStore in Modules/OrganisationSetup/Application, a Store because TerminologyService also writes. Members only what callers use: IReadOnlyList<TerminologyEntry> AllById() (all rows, tracked, ordered by Id in the database), TerminologyEntry? FindByKey(string key) (tracked, single row, Key condition sent to the database, same SingleOrDefault semantics as before), Task Save(). One interface, not a Reader plus a Store: the only member LevelTerminologyRows does not call is Save, and a second interface would hold one member.
```

#### D2

```text
Adapter TerminologyStore in Modules/OrganisationSetup/Adapters/Persistence over LighthouseAppContext.TerminologyEntries, registered scoped in AddOrganisationSetup (beside ITerminologyService, which is registered there). LevelTerminologyRows (registered in AddOrganisationStructure) resolves it from the same scope. Both stores take the scope-shared LighthouseAppContext, so rows LevelTerminologyRows changes are tracked by that context and the structure store SaveIfUnchanged (SaveChangesAsync inside its transaction) commits them with the level write, as RepositoryBase did.
```

#### D3

```text
TerminologyService and LevelTerminologyRows take ITerminologyStore instead of IRepository<TerminologyEntry>. Behaviour preserved: GetAll orders by Id, an unknown key in UpdateTerminology is ignored, Follow changes tracked rows and does not save, SeededLevelAbove reads all rows.
```

#### D4

```text
TerminologyRepository and the IRepository<TerminologyEntry> registration in Program.cs are deleted. Evidence: git grep finds no consumer of IRepository<TerminologyEntry> in production beyond these two callers; TerminologySeeder takes LighthouseAppContext directly, so it is unaffected. Keeping the repository would leave the generic door open that the rule closes; features A and B removed their repositories the same way.
```

#### D5

```text
Rule: new architecture test TerminologyPortsArchUnitTest in Architecture/SmallTablePorts, same shape as AppSettingPortsArchUnitTest: SmallTablePortsRule.TypesDependingOnRepository(production, typeof(TerminologyEntry)) is empty with an empty exceptions list, plus the bystander control. It reuses the rule unchanged. PortGivensGuardTest discovers I...Store ports by name, so ITerminologyStore is covered without a row. OrganisationSetupMembership lists no store ports (IAppSettingStore and IBlackoutPeriodStore have no rows), so the new port and adapter need no row there; this corrects the proposal.
```

#### D6

```text
Paradigm object_oriented, read from the repository (CLAUDE.md, services with constructor-injected ports). Domain decisions stay with their owners: TerminologyWords (level words, SeededLevelAbove) and TerminologyEntry.ValueRendering; the store holds no decision, it is a persistence adapter. No application-service decision about one entry data is added.
```

#### D7

```text
Formal verification: No model for the port move: no shared state beyond the scoped DbContext, no multi-step protocol, no crash window the move changes. The single load-bearing claim (a level write commits the rows LevelTerminologyRows changed) is a same-context claim checked by existing acceptance tests RenameLevelTest and RemoveLevelAboveTest plus a unit test, not by Quint, TLA+ or Agda. Liveness: no liveness claim, the operations are synchronous request-scoped calls with no waiting or retry. Property testing: the lookup law is finite (a key present, a key absent, the Id order) and is tested as examples and in the provider parity test; no broad generator is justified.
```

#### D8

```text
Cross-layer algebra. Domain: unchanged, TerminologyEntry rows keyed by Key, ordered by Id. Application: ITerminologyStore outcomes are a row or null for FindByKey and an Id-ordered list for AllById; refusals stay in TerminologyUpdateOutcome. Adapter: the same LINQ condition runs as SQL on SQLite and Postgres; a database failure propagates as an exception as before. Infrastructure: no new timeout, replay or recovery behaviour; the unit of work stays the scoped context.
```

#### D9

```text
Carriers: decisions stay in TerminologyService (application) and TerminologyWords (domain); effects in TerminologyStore (adapter); errors as before (TerminologyUpdateOutcome, exceptions); per-process state none. No usage-data event, DTO or route changes; the DEVOPS usage-data answer is N/A because no user sees any change.
```

### Constraints

#### K1

```text
No behaviour change: same answers in Id order, same rows written, level rows in step with a level write, filtering lookups run in the database on SQLite and Postgres. No screen, API route, DTO or usage-data event added or changed. Reads stay tracked. The generic GetAllByPredicate protection and the other small tables are out of scope.
```

#### K2

```text
No input bound is added or changed: Key and Value keep their stored lengths and nullability; FindByKey accepts any string and answers null for an unknown key, as GetByPredicate did.
```

#### K3

```text
Test budgets are the defaults: unit and architecture tests within the per-test budget, the parity test is one Postgres container test as its siblings; the feature adds no infrastructure suite and requests no derogation. Architecture classes run under systemd-run --user --scope -p MemoryMax=14G.
```

#### K4

```text
One slice only: B2 is the only part of Story 6735 that remains. DISCUSS was settled at Story level (maintainer decisions of 2026-11-29 and 2026-11-30).
```

#### K5

```text
Ports are named after what the caller does: a port that only reads is a Reader, one that also writes is a Store.
```

#### K6

```text
Reads stay tracked and run in the database.
```

#### K7

```text
LevelTerminologyRows is in scope because it is a second caller of the same table.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyRows\.cs

Create

```text
Narrow tracked-read port for LevelTerminologyRows: AllById() and FindByKey(string).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/TerminologyPortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TerminologyPortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TerminologyStoreTest|FullyQualifiedName~TerminologyServiceTest|FullyQualifiedName~LevelAboveBeforeTheUpgradeTest|FullyQualifiedName~LevelAdministrationServiceTest|FullyQualifiedName~OrganisationStructureMigratorTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TerminologyStoreParityOnBothProvidersTests|FullyQualifiedName~RenameLevelTest|FullyQualifiedName~RemoveLevelAboveTest|FullyQualifiedName~LevelsShownTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStoreTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceWithLevelsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAboveBeforeTheUpgradeTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigratorTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs

None.

None.

#### Public oracle

```text
Run TerminologyPortsArchUnitTest through dotnet test: the rule scans the production assembly IL for types outside the composition root and persistence adapters that depend on IRepository<TerminologyEntry>; the adapter and parity tests call ITerminologyStore.FindByKey and AllById on SQLite and Postgres.
```

```text
The dependent list is empty (today it names TerminologyService and LevelTerminologyRows), the bystander control stays empty, FindByKey and AllById answer as the laws state, and the lookup SQL carries the key condition.
```

```text
A production type that takes IRepository<TerminologyEntry> is named by the rule; a FindByKey that reads the whole table or an AllById out of Id order fails the adapter and parity tests; a level rename leaving the rows unchanged fails RenameLevelTest.
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
The S1 oracle carries no positive control of its own: the shared SmallTablePortsRule's positive control lives in BlackoutPortsArchUnitTest and covers the rule for every small-table oracle.
```

```text
Ports: ITerminologyRows (Application) has AllById() and FindByKey(string), tracked, database-side filter; a caller may change a row's Value and a later save of the scope's context commits it, which is how LevelTerminologyRows works with the structure save. ITerminologyStore : ITerminologyRows adds Task Save(). LevelTerminologyRows depends on ITerminologyRows; TerminologyService depends on ITerminologyStore. One TerminologyStore adapter implements both, registered scoped once with ITerminologyRows forwarded to it, so both resolve to the same instance per scope.
```

```text
The member-set constraint (each caller depends on a port with only the members it uses) is checked by the slice and candidate reviews, not by an oracle row, as in sibling features A and B; the oracle is unchanged.
```

##### Constraints

None.

##### Reuse

IAppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs\:6

Reuse

```text
Sibling Store port: its placement, naming and scoped registration are the pattern. It is a different table, so it cannot own terminology rows.
```

AppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs\:7

Reuse

```text
Sibling adapter over LighthouseAppContext: shape for TerminologyStore. Its table is app settings, so it cannot own terminology rows.
```

ITerminologyStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyStore\.cs\:1

CreateNew

```text
No port owns the terminology table; the only access is IRepository<TerminologyEntry>, a whole-table generic door. Use the Store port named for the role.
```

TerminologyStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStore\.cs\:1

CreateNew

```text
The adapter that implements the new port; TerminologyRepository is the generic repository being removed and cannot implement a role port without keeping the generic door.
```

TerminologyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:17

Extend

```text
Owns the terminology answers and updates; only its dependency changes from the repository to the port.
```

LevelTerminologyRows

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs\:11

Extend

```text
Owns keeping the level rows in step; only its dependency changes.
```

TypesDependingOnRepository

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:26

Reuse

```text
The rule already pairs the generic repository with a named table and exempts the composition root and persistence adapters; used unchanged with typeof(TerminologyEntry).
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:19

Extend

```text
Owns the module registrations; gains one scoped registration beside the sibling stores.
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1287

Extend

```text
Composition root; loses the generic terminology repository registration.
```

ITerminologyRows

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyRows\.cs\:1

CreateNew

```text
LevelTerminologyRows only reads tracked rows and never saves; no existing port offers AllById and FindByKey without Save, so ITerminologyStore alone would give it a member it does not use.
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:17

Changed

```text
Constructor takes ITerminologyStore; GetAll uses AllById, UpdateTerminology uses FindByKey and Save.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs\:11

Changed

```text
Constructor takes ITerminologyStore; Follow uses FindByKey, SeededLevelAbove uses AllById.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:19

Changed

```text
Registers ITerminologyStore as TerminologyStore scoped in AddOrganisationSetup.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1287

Changed

```text
Removes the IRepository<TerminologyEntry> registration; nothing resolves it afterwards.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TerminologyRepository\.cs\:6

Changed

```text
File is deleted.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/TerminologySeeder\.cs\:8

UnchangedCompatible

```text
Takes LighthouseAppContext directly, not the repository.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:15

UnchangedCompatible

```text
Takes LevelTerminologyRows; its public members are unchanged and the structure save still commits the rows through the shared scoped context.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddBack\.cs\:11

UnchangedCompatible

```text
Takes LevelTerminologyRows; unchanged.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs\:1

UnchangedCompatible

```text
Public service port and API controller consumer unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceTest\.cs\:16

Migrated

```text
Mocks IRepository<TerminologyEntry>; moves to ITerminologyStore with the same cases.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAboveBeforeTheUpgradeTest\.cs\:19

Migrated

```text
Mocks the repository for LevelTerminologyRows; moves to the port.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationServiceTest\.cs\:19

Migrated

```text
Builds LevelTerminologyRows over a repository mock; moves to a port mock.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigratorTest\.cs\:59

Migrated

```text
Builds LevelTerminologyRows over a repository mock; moves to a port mock.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs\:37

Migrated

```text
Registers the repository and reads rows through it (line 136); registers ITerminologyStore and reads through it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs\:352

Migrated

```text
Registers the repository; registers ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:365

Migrated

```text
Registers the repository; registers ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs\:580

Migrated

```text
Reads rows through the repository; reads through ITerminologyStore.AllById.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs\:288

Migrated

```text
Registers and reads the repository (lines 319, 435); moves to ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs\:350

Migrated

```text
Registers the repository; registers ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:271

Migrated

```text
Registers the repository; registers ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs\:57

Migrated

```text
Registers the repository; registers ITerminologyStore.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortGivensGuardTest\.cs\:47

UnchangedCompatible

```text
Discovers I...Store ports by name; ITerminologyStore is covered without a row.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs\:88

Migrated

```text
Line 118 names Services/Implementation/Repositories/TerminologyRepository.cs, which S1 deletes; the entry moves to the Organisation set-up persistence adapter path.
```

build

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:1

UnchangedCompatible

```text
SDK-style project globs sources; new files need no manifest, lock or package change.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyStore\.cs\:1

Changed

```text
New port file, consumed by TerminologyService and LevelTerminologyRows.
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStore\.cs\:1

Changed

```text
New adapter file, registered in AddOrganisationSetup.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceWithLevelsTest\.cs\:20

Migrated

```text
Mocks IRepository<TerminologyEntry> (lines 20, 27); moves to ITerminologyStore with the same cases.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs\:65

Migrated

```text
Line 65 names Services/Implementation/Repositories/TerminologyRepository.cs, which S1 deletes; the entry moves to the Organisation set-up persistence adapter path.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyRows\.cs\:1

Changed

```text
New port; ITerminologyStore extends it and adds Task Save(); TerminologyStore implements both and OrganisationSetupModule registers the adapter once, forwarding ITerminologyRows to the same scoped instance.
```

##### Agreement

ITerminologyStore\: terminology rows read and written through the scoped LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStore\.cs\:1

Producer

Migrated

```text
New adapter implements the port over the scope-shared context.
```

ITerminologyStore\: terminology rows read and written through the scoped LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:17

Consumer

Migrated

```text
Moves from the repository to the port.
```

ITerminologyStore\: terminology rows read and written through the scoped LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs\:11

Consumer

Migrated

```text
Moves from the repository to the port; does not save, the structure store commits.
```

Level write commits the changed terminology rows in the structure save

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:9

Producer

UnchangedCompatible

```text
SaveIfUnchanged calls SaveChangesAsync on the same scoped context, so rows tracked by TerminologyStore are written in that transaction.
```

Level write commits the changed terminology rows in the structure save

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:15

Consumer

UnchangedCompatible

```text
Calls LevelTerminologyRows.Follow then SaveIfUnchanged; same order, same context.
```

##### Not applicable

prefactoring

```text
Per touched file: TerminologyService.cs holds one type (TerminologyService), nothing moves; LevelTerminologyRows.cs holds one type, nothing moves; OrganisationSetupModule.cs holds one static class, nothing moves; Program.cs is a single top-level program, nothing moves; TerminologyRepository.cs holds one type and is deleted, not split; the two new files hold one type each. No file holds several types, and no preserving move makes the change easier.
```

contract_tests

```text
Producer (TerminologyStore) and consumers (TerminologyService, LevelTerminologyRows) live in one deployable and change in one commit; no persisted or wire data outlives a producer version, because the table schema is untouched. The primary oracle and the adapter provider parity test cover the real adapter through the port.
```

##### Boundaries

```text
ITerminologyService (UpdateTerminology, GetAll) and ILevelAdministration, which drives LevelTerminologyRows
```

###### Driven ports

```text
ITerminologyStore (AllById, FindByKey, Save)
```

```text
Application (TerminologyService, LevelTerminologyRows) depends on the ITerminologyStore port in Application; TerminologyStore in Adapters/Persistence depends on Application and LighthouseAppContext; the composition root wires them; no Application type depends on IRepository<TerminologyEntry>.
```

###### Failures

None.

##### Observations

```text
Terminology rows answered by TerminologyService.GetAll: Id order, level words answered from the structure.
```

IEnumerable\<TerminologyEntry\>

```text
Whether the rows came from a repository or the store, or whether ordering ran in memory or the database.
```

```text
Which production types depend on IRepository<TerminologyEntry>.
```

IReadOnlyList\<string\> of type names

```text
Runtime behaviour; it sees only IL dependencies.
```

```text
The SQL a FindByKey lookup sends, observed through a command-capturing interceptor on SQLite and Postgres.
```

list of command texts

```text
Query plans or timing.
```

##### Equality

GetAll and stored rows

```text
Two compositions are equal when GetAll gives the same sequence of (Id, Key, Description, DefaultValue, Value, NamesALevel) and the stored rows after the same updates hold the same Key and Value pairs.
```

##### Constructors

None.

##### Laws

###### L1

```text
FindByKey(k) gives the single stored row whose Key is k, tracked so a change to it is written by the next save, and null when no row holds k.
```

Invariant

Adapter

TerminologyStore

###### Treatment

Finite

###### Cases

```text
key held by a row
```

```text
key held by no row
```

```text
changed Value saved then read back
```

```text
Finite domain: a closed set of named cases, so examples are exhaustive; no broad generator is justified.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStoreTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

###### L2

```text
AllById returns every stored row ordered by Id ascending, whatever the insertion order.
```

Invariant

Adapter

TerminologyStore

###### Treatment

Finite

###### Cases

```text
rows inserted out of Id order
```

```text
empty table
```

```text
Finite domain: a closed set of named cases, so examples are exhaustive; no broad generator is justified.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStoreTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

###### L3

```text
FindByKey sends its Key condition to the database and does not read the whole table, on SQLite and Postgres.
```

Invariant

Adapter

TerminologyStore

###### Treatment

Finite

###### Cases

```text
captured SELECT text holds the key as a WHERE parameter on SQLite
```

```text
same on Postgres
```

```text
Finite domain: a closed set of named cases, so examples are exhaustive; no broad generator is justified.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

###### L4

```text
A level write commits the rows LevelTerminologyRows changed in the same structure save.
```

Refinement

Application

LevelTerminologyRows

###### Treatment

Finite

###### Cases

```text
rename a level, then read rows through a fresh scope
```

```text
remove the level above, then read rows through a fresh scope
```

```text
Finite domain: a closed set of named cases, so examples are exhaustive; no broad generator is justified.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

##### Refuted

None.

##### Claims

###### C1

```text
No production type outside the composition root and persistence adapters can reach the terminology table through the generic repository.
```

```text
A caller reads or writes the whole table without a role-specific port, losing the database-side filtering guarantee.
```

TerminologyPortsArchUnitTest

```text
every type in the production assembly, including nested types
```

AddScoped\<ITerminologyStore\, TerminologyStore\>\(\) in OrganisationSetupModule\; no IRepository\<TerminologyEntry\> registration

TerminologyService\, LevelTerminologyRows

```text
SmallTablePortsRule.TypesDependingOnRepository(production, typeof(TerminologyEntry)) is empty
```

```text
Reflection, resolving LighthouseAppContext then Set<TerminologyEntry>(), and test assemblies are not seen by the rule.
```

##### States

Excluded

```text
A production caller holding IRepository<TerminologyEntry> outside the composition root and persistence adapters
```

TerminologyPortsArchUnitTest

Admitted

```text
Any caller holding ITerminologyStore, and TerminologySeeder holding the context directly
```

OrganisationSetupModule

Unknown

```text
Production code that reaches TerminologyEntries through LighthouseAppContext directly, which the rule does not see
```

maintainer

##### Models

None.

##### Closure

```text
Terminology callers reach the table only through ITerminologyStore
```

Safety

Pass

DesignedNotBuilt

```text
Excluded state is observed by the architecture rule on production IL; checked by the oracle, not a formal checker.
```

###### Evidence

None.

```text
TerminologyService.UpdateTerminology and GetAll through ITerminologyStore
```

Inhabitation

Pass

DesignedNotBuilt

```text
Entries -> TerminologyService -> TerminologyStore.FindByKey/Save -> ITerminologyService; existing TerminologyServiceTest cases exercise each.
```

###### Evidence

None.

```text
Level write reaches the terminology rows through ITerminologyStore
```

PublicReachability

Pass

DesignedNotBuilt

```text
ILevelAdministration -> LevelAdministrationService -> LevelTerminologyRows.Follow -> ITerminologyStore.FindByKey -> scoped context -> OrganisationStructureStore.SaveIfUnchanged; RenameLevelTest drives it through the service port.
```

###### Evidence

None.

```text
Terminology store operations
```

Liveness

Pass

Indeterminate

```text
No liveness claim: every operation is a synchronous request-scoped call with no wait, retry or background step.
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption: both stores share one scoped LighthouseAppContext. Negated: a second context for the terminology store.
```

```text
Rows changed by LevelTerminologyRows are committed with the level write.
```

```text
None.
```

```text
A level renamed while its terminology rows stay unchanged in the database.
```

```text
A future registration giving the store another context; RenameLevelTest and RemoveLevelAboveTest read rows from a fresh scope and would fail.
```

crafter

###### Y2

Stressor

```text
Assumption: AllById may order in the database. Negated: a provider that orders differently.
```

```text
Id order for GetAll.
```

```text
None; Id is an integer key.
```

```text
Rows answered in another order on Postgres.
```

```text
None beyond the parity test over both providers.
```

TerminologyStore

###### Y3

SinglePointOfFailure

```text
The architecture rule IL scan of the production module is the only guard of the closed door.
```

```text
A new generic repository caller is refused.
```

```text
None.
```

```text
A caller passes unseen.
```

```text
Context-direct access is not seen (Unknown state); the bystander control proves the rule pairs the table with the repository.
```

TerminologyPortsArchUnitTest

###### Y4

Bypass

```text
Second stressor set: DbContext resolved directly, a stale list from a port mock, a second Save in one scope, two TerminologyService instances in one scope.
```

```text
Same rows, same order.
```

```text
A second Save writes no extra rows.
```

```text
A duplicate row, a lost update.
```

```text
Walked, not executed: none adds a write path; Save is SaveChangesAsync on the shared context as before.
```

crafter

##### Architectural tests

###### T1

```text
No production type outside the composition root and the persistence adapters depends on IRepository<TerminologyEntry>, with an empty exception list, and the rule names no bystander table.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/TerminologyPortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TerminologyPortsArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
