# Architecture brief: epic\-6455\-a\-one\-kind\-of\-unit

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Units: one Units table keyed (LevelId int, Id int) holds every unit; Team 3 becomes (1, 3), Portfolio 3 becomes (2, 3). WorkTrackingSystemOptionsOwner becomes the entity Unit (Models/Unit.cs) holding all state a unit has; Team and Portfolio stay empty subclasses mapped by one Kind column nobody reads, checked to be Team exactly when LevelId is 1. Each module keeps its own per-unit record keyed (level id, unit id). Owner: Organisation set-up.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
Level ids are integers given once: Teams 1, today's Portfolios 2. LevelId (Modules/OrganisationSetup/Domain/Structure/LevelId.cs) becomes an integer value object and UnitId (Models/UnitId.cs) becomes (LevelId, int); the text keys Team and Portfolio leave stored rows, Levels, ConnectionLevelMappings and dismissals in S1.
```
Governed slices: S1, S3, S4

#### D3

```text
Paradigm object_oriented, ports and adapters. Domain decisions sit on their owner: Unit (leaf or not, its own settings or the connection default), UnitId/LevelId (identity), the holder on Feature (S2). Application services (UnitLifecycleService, UnitSettingsService, WorkItemService) coordinate ports; adapters (UnitStore, UnitCounter, EF mapping, controllers) hold no rule. Errors are named outcomes (UnitSaveOutcome, DeletionOutcome); no new exception type.
```
Governed slices: S1, S2, S3, S4

#### D4

```text
Cross-layer algebra. Domain: states = units per (level, number), Features with at most one holder; operations = create unit, delete unit, refresh unit, claim, release; observation = what a unit holds and which unit holds a Feature. Application: unit read/change outcomes found, not found (404), refused (400/403), saved. Adapter/infrastructure: migration once before any read under the existing start-up lock, counter UPDATE RETURNING inside the insert transaction, a refused save leaves a gap; crash mid SQLite migration is recovered only by restoring the backup.
```
Governed slices: S1, S2, S3

#### D5

```text
Checkers: the unit counter (two writers, refused save, counter start over a deleted unit still named) is modelled in Quint at docs/feature/epic-6455-deeper-hierarchies/design/models/unit_counter.qnt, quint run plus quint verify (Apalache), one mutant per invariant. The one-holder protocol (S2) reuses item_ownership.qnt (Quint run and verify, six mutants). The migration's reference preservation is no state machine: it is checked by the seeded old-schema migration oracle and by the reference-encoding probe units_migration_probe.py; no model. The route equivalence (S3) and redirects (S4) are finite request/response mappings: examples, no model.
```
Governed slices: S1, S2, S3, S4

#### D6

```text
Order: S1, then the improvement Stories 6377 (split WorkItemService) and 6714 (OpenAPI file) run as their own items, then S2, then S3 (needs 6714's committed OpenAPI file), then S4. Delivery is serial (one slice at a time).
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
New units take numbers from one counter for all levels, starting above the highest number ever used anywhere (both old sequences, both tables, and every table naming a unit without a foreign key). No upper bound on unit numbers beyond the 32-bit integer column; gaps after refused saves are allowed (P2).
```
Governed slices: S1

#### K2

```text
The upgrade is one EF migration of plain SQL per provider, generated with Lighthouse.Backend/Create-Migration.ps1 (never dotnet ef migrations add directly); the generated DROP of Teams and Portfolios is removed by hand; old tables stay as an unread snapshot. Going back a release means restoring the backup (P3).
```
Governed slices: S1

#### K3

```text
Usage-data route keys stay /teams/:id and /portfolios/:id after the app's own addresses change, so counts stay comparable; no new usage-data event in this feature.
```
Governed slices: S4

#### K4

```text
No unit id, link, role, report, snapshot or history entry changes in the upgrade; numbers are kept, only the level part is added (P1).
```
Governed slices: S1, S2, S3, S4

#### K5

```text
Every test that starts no host and no container runs in the fast lane. The container tests this feature adds are exactly two: S1's Postgres migration support and S2's Postgres holder-fill support, both on the shared Postgres container. No nWave scenario tags in test names. Comments never cite decision ids.
```
Governed slices: S1, S2, S3, S4

#### K6

```text
Scope out: no third level, no new page, no write-back above level 2, no removal of /teams and /portfolios routes.
```
Governed slices: S1, S2, S3, S4

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
Unit application services: IUnitLifecycle, IUnitSettings, IUnitItemTypes (Modules/OrganisationSetup/Application/Units), the refresh services, and the HTTP controllers that forward to them
```

#### Driven ports

```text
IUnitStore (Modules/OrganisationSetup/Contracts/IUnitStore.cs) and per-module stores keyed (level id, unit id)
```

```text
LighthouseAppContext EF mapping and the provider migrations
```

```text
Controllers and start-up depend on application ports; application depends on domain and driven ports; adapters (EF, stores, counter) depend inward; no module reads another module's table
```

#### Failures

None.

### Observations

```text
A unit as read through the unit services: level id, number, name, settings
```

UnitView

```text
Which table or row layout stores the unit
```

```text
Every stored reference to a unit after the upgrade, compared with the snapshot tables
```

set of \(table\, row id\, level id\, unit id\)

```text
Physical row order and SQLite rowids
```

### Equality

unit observation

```text
Two units are equal when level id and number agree; two stored states are equal when every reference set and every unit view agrees
```

### Constructors

UnitId

UnitId\(LevelId level\, int number\)

LevelId

LevelId\(int id\)\; LevelId\.Team \= 1\, LevelId\.Portfolio \= 2

### Laws

None.

### Refuted

None.

### Claims

#### C1

```text
A unit key always names its level: UnitId cannot be built without a LevelId, and LevelId only from an integer id
```

```text
A Portfolio number read as a Team number names the wrong unit
```

UnitId

```text
level id and number from a route, a stored row or a unit
```

UnitId\(LevelId\, int\)

IUnitStore\, per\-module stores\, controllers

```text
GET /levels/{level id}/units/{unit id} answers that unit or 404
```

```text
About 220 files still pass a Portfolio as a bare int; safe only because one counter keeps numbers unique across levels; EF materialization; raw SQL in OrganisationStructureMigrator
```

#### C2

```text
A Team row is exactly a level-1 row: database check Kind = Team iff LevelId = 1; leaf references (WorkItems, FeatureWork, LeafCapacities, SizingLogEntries) checked LevelId = 1; upper references checked LevelId <> 1
```

```text
A Work Item pointing at an upper unit
```

LighthouseAppContext

```text
rows written by EF or migration SQL
```

check constraints in the migration

every reader of unit references

```text
an insert breaking the rule is refused by the database
```

```text
Database edits outside Lighthouse; the old snapshot tables, which nothing reads
```

### States

None.

### Models

Quint

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/unit\_counter\.qnt

##### Properties

distinctNumbers

Invariant

```text
No two units share a number, whatever their levels
```

UnitCounter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs

freshNumbers

Invariant

```text
A new unit never takes a number a deleted unit's rows still name
```

units migration counter start

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

counterAbove

Invariant

```text
A refused save does not give its number back: the counter stays at or above every number used or taken
```

UnitCounter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs

##### Atoms

State

counter

UnitCounter\.Next

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs

None.

Action

take

UnitCounter\.TakeNext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs

```text
one UPDATE RETURNING statement
```

Action

save

UnitStore\.Add plus SaveChanges

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

None.

Constant

START

migration counter seed

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

None.

Action

refuse

insert transaction rolled back after UnitCounter\.TakeNext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

None.

##### Assumptions

```text
The database runs UPDATE ... RETURNING atomically inside the insert's transaction on SQLite and Postgres
```

```text
Two writers; levels 1 and 2; one deleted unit still named by rows without a foreign key
```

##### Mutants

###### N3

```text
A refused save rolls the counter back by one
```

###### Kills

counterAbove

###### N4

```text
Read the counter in one statement and write it in another (non-atomic)
```

###### Kills

distinctNumbers

###### N5

```text
Start the counter from the units left in the tables only, ignoring rows that name a deleted unit
```

###### Kills

freshNumbers

Quint

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/item\_ownership\.qnt

##### Properties

None.

##### Atoms

None.

##### Assumptions

```text
Three units, one item; a refresh observes the holder through one conditional update
```

##### Mutants

None.

### Closure

None.

### Risks

#### Y1

Stressor

```text
Assumption: no old copy runs during the upgrade. Negated: Kubernetes rolling update keeps the old pod
```

```text
Units and references as migrated
```

```text
Short outage
```

```text
Settings saved into the old tables and lost
```

```text
Argo CD and own set-ups unchecked; docs say scale to zero first
```

chart\/templates\/deployment\-api\.yaml \(Recreate\)

#### Y2

Stressor

```text
Assumption: the migration finishes within the start limit. Negated: a large database takes over 150 s
```

```text
Postgres rolls back and retries
```

```text
Slow first start up to 30 minutes
```

```text
A migration that never finishes because the pod is restarted
```

```text
failureThreshold 360; DL1 timing on the curated dev backup
```

chart\/templates\/deployment\-api\.yaml

#### Y3

Stressor

```text
Assumption: SQLite migration is atomic. Negated: crash mid table rebuild with foreign keys off
```

```text
The backup taken before the upgrade
```

```text
Lighthouse does not start
```

```text
Silent half-migrated data read as valid
```

```text
Restore the backup (documented: keep the key folder)
```

docs\/Installation

#### Y4

Stressor

```text
Assumption: the counter starts above every number. Negated: SQLite sequence reset by an EF table rebuild forgot a deleted unit still named by a role or snapshot
```

```text
Old roles and snapshots keep meaning their unit
```

```text
Gaps in numbers
```

```text
A new unit inheriting a deleted unit's roles or history
```

```text
Counter start takes the max over sequences, tables and every keyless reference
```

UnitCounter

#### Y5

Bypass

```text
helm rollback without restoring the backup
```

```text
New release data in Units
```

```text
None
```

```text
Old release silently saving into tables the new release never reads
```

```text
Documented only: go back, then restore at once
```

docs\/Installation\/kubernetes\.md

#### Y6

SinglePointOfFailure

```text
EF mapping of Unit with two empty subclasses onto a two-column key is unverified
```

```text
Design shape
```

```text
Adjust the mapping inside S1
```

```text
Changing keys or numbers to make EF fit
```

```text
First hour of S1: if EF cannot map it, the crafter stops and returns to the architect
```

nw\-solution\-architect

#### Y7

Stressor

```text
Second set, walkthrough only: deleting a connection cascades into the old snapshot tables
```

```text
Units table untouched by the cascade except through its own FK
```

```text
Snapshot loses that connection's units
```

```text
Units rows deleted through the snapshot
```

```text
None found in the walkthrough
```

LighthouseAppContext

#### Y8

Stressor

```text
Second set, walkthrough only: demo data stores units without per-module records
```

```text
Demo installs start
```

```text
None
```

```text
Demo units with no LeafCapacity or DefaultSizeGuess after the seeders are deleted
```

```text
DemoDataService must write the records itself in S1
```

Platform\/DemoData\/DemoDataService\.cs

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Adapters\/Persistence\/UnitRefinementSettingsRecord\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Startup\/DefaultSizeGuessSeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Generated by Create-Migration.ps1 with the timestamped migration beside it
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Generated by Create-Migration.ps1 with the timestamped migration beside it
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeederTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitIdTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigratorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs

Create

None.

chart\/templates\/deployment\-api\.yaml

Extend

```text
strategy Recreate; startupProbe failureThreshold 360
```

chart\/tests\/unit\/render\_test\.yaml

Extend

None.

chart\/tests\/upgrade\-path\/run\.sh

Extend

```text
scenario: switch a running Deployment to Recreate
```

docs\/Installation\/kubernetes\.md

Extend

```text
short outage, scale to zero when skipping the chart version, rollback means restore, Argo CD unchecked
```

docs\/Installation\/installation\.md

Extend

```text
back up first; going back a release means restoring the backup; a broken SQLite upgrade: keep the key folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/UnitFetchState\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/UnitFetchStateStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Fetch fingerprint read and written through UnitFetchStateStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
Reads the fingerprint per unit; follows the move
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
WorkItemService -> Team and -> Portfolio entries removed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

Extend

```text
Dispatch 3: it expects a new Portfolio 3 and a new Team 6 from two sequences; with one counter both take the next number above the highest used anywhere
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitsTableUpgradeTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitsTableUpgradeOnPostgresTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NumbersStayTheSameTest|FullyQualifiedName~RowsSayTheLevelOfTheirUnitTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~ExpandOnlyMigrationGuardTest|FullyQualifiedName~JoinTablesArePinnedTest|FullyQualifiedName~UnitIdTest|FullyQualifiedName~LevelIdTest|FullyQualifiedName~StoredUnitKindTest"
helm unittest -f 'tests/unit/*.yaml' ./chart
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest|FullyQualifiedName~EveryTableHasOneOwnerArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

None.

None.

#### Public oracle

```text
Build an old-schema SQLite file through the previous release's migrations (up to AddLevelIdToUnitRows), seed Teams, Portfolios, a deleted highest unit still named by a role and a snapshot, Work Items, Features, Deliveries, reports, roles and snapshots; run this release's migration through the product's database start-up; then create a Team and a Portfolio through IUnitLifecycle from two writers at once
```

```text
Every unit is readable through the unit services as (1, n) or (2, n) with its name and settings unchanged; every stored reference names the same unit as in the kept Teams and Portfolios snapshot tables; nothing dangles; the two new units get two different numbers, both above every number any row ever named. The Postgres support runs the same seeding and comparison on the shared Postgres container
```

```text
A fill rule that maps a Portfolio number to level 1, a counter started from the remaining units only, or a read-then-write counter: a reference names a different unit, or a new unit reuses the deleted unit's number, or two new units share one
```

##### Promises

P1

P2

P3

#### Prefactoring

```text
Dispatch 1, behavior-free: rewrite every lookup and join a two-column key breaks (LeafCapacityStore and DefaultSizeGuessStore FindAsync by number, the FeaturePortfolio join mapping), move PortfolioRepository.TeamIdsOf and GetPortfolioIdsForTeams into Work Items, and move RefinementSettings into a Refinement record. LevelId and UnitId stay text keys here; they become integers with the migration in dispatch 3. Each touched file holds one type; no split needed. Follow-up made easier: dispatch 3 maps Unit onto the Units table with the migration
```

```text
Every unit number, item count, throughput, Work Item Age and When forecast recorded by NumbersStayTheSameTest; stored rows and level ids pinned by RowsSayTheLevelOfTheirUnitTest; no model change pinned by NoPendingModelChangesTest except the Refinement record's own migration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NumbersStayTheSameTest|FullyQualifiedName~RowsSayTheLevelOfTheirUnitTest|FullyQualifiedName~UnitIdTest|FullyQualifiedName~LevelIdTest|FullyQualifiedName~StoredUnitKindTest|FullyQualifiedName~RefinementSettingsJsonTest|FullyQualifiedName~NoPendingModelChangesTest"
```

#### Records

##### Decisions

```text
Work Items' per-unit refresh state (FetchFingerprint) leaves the unit row: a Work Items record UnitFetchState keyed (level id, unit id) in its own table UnitFetchStates, written only by UnitFetchStateStore; WorkItemService reads and writes it through that store, not through the unit; the migration copies the column; the WorkItemService -> Team and WorkItemService -> Portfolio entries leave the owner-only-writes exception list in the same change
```

```text
S1 is crafted in four dispatches, in order, each ending green on its named check. (1) Behavior-free: lookups and joins a two-column key breaks, PortfolioRepository's FeatureWork readers into Work Items, Refinement settings into their own record; LevelId and UnitId stay text, so stored keys are untouched; green: NumbersStayTheSameTest, RowsSayTheLevelOfTheirUnitTest, RefinementSettingsJsonTest, NoPendingModelChangesTest, Test-Fast.ps1. (2) Mechanical rename of WorkTrackingSystemOptionsOwner to Unit, no schema change; green: Test-Fast.ps1 and the same named tests. (3) The Units mapping and migration on both providers, LevelId and UnitId as integers together with the stored-key change of Levels, ConnectionLevelMappings and dismissals in the same migration (no temporary value converter), the counter, seeders deleted, HistoricalSchemaPatch, demo data, the Work Items fetch-state table; green: the S1 oracle UnitsTableUpgradeTest, its Postgres support, UnitIdTest, LevelIdTest, StoredUnitKindTest and the named preservation tests. (4) Chart Recreate and start limit, upgrade-path scenario, docs; green: helm unittest; then the host's DL1 timing and DL2 kind/Helm check
```

```text
Every new unit number comes from UnitCounter through an EF value generator on Unit.Id (async, one UPDATE ... RETURNING on the context's own connection), so UnitStore, DemoDataService and test set-ups that add a unit with Id 0 all draw from the one counter; this replaces 'UnitCounter is used only by UnitStore'. UnitStore.Add opens the transaction first so the counter update and the insert commit together; an add outside a transaction takes its number in its own statement, and if the insert then fails the number stays used (a gap). A number is never given back and never reused, as unit_counter.qnt states. At the database Units.Id is never generated: on Postgres the Npgsql identity strategy is switched off for Units.Id (value generation strategy None, no identity column in the migration or snapshot); on SQLite a two-column key gets no AUTOINCREMENT. NoPendingModelChangesTest and the S1 Postgres support catch a drift
```

##### Constraints

None.

##### Reuse

Unit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs\:5

Replace

```text
WorkTrackingSystemOptionsOwner became Unit with all state a unit has; the rename is a mechanical commit
```

UnitId

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:4

Extend

```text
Already the unit identity; its level becomes an integer LevelId
```

LevelId

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:6

Extend

```text
Already the level identity; becomes an integer
```

IUnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitStore\.cs\:9

Reuse

```text
The unit port stays; only its adapter changes table
```

UnitCounter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:1

CreateNew

```text
SQLite cannot number a two-column key; no existing numbering covers levels
```

RefinementSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Refinement\/RefinementSettings\.cs\:1

Reuse

```text
The value keeps its JSON shape; only its record moves into Refinement
```

FeatureWipUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureWipUpgradeMigrationTests\.cs\:22

Reuse

```text
Pattern for migrating a database built by the previous release's migrations on both providers
```

SharedPostgresContainer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainer\.cs\:11

Reuse

```text
The one shared Postgres fixture
```

Team

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

StoredUnitKind

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LeafCapacityStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DefaultSizeGuessStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ForecastInputFingerprintStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LeafCapacitySeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ForecastFingerprintSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeeder\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DefaultSizeGuessSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Startup\/DefaultSizeGuessSeeder\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

OrganisationStructureMigrator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

TeamRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ThroughputHistoryValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LeafCapacity

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

HistoricalSchemaPatch

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UnitColumnsKeptInTwoPlacesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

TableOwnership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ForecastFingerprintSeederTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeederTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UnitIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitIdTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

StoredUnitKindTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LevelIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

OrganisationStructureMigratorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigratorTest\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

include

chart\/templates\/deployment\-api\.yaml\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

suite

chart\/tests\/unit\/render\_test\.yaml\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

run

chart\/tests\/upgrade\-path\/run\.sh\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

kubernetes

docs\/Installation\/kubernetes\.md\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

title

docs\/Installation\/installation\.md\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

Unit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs\:1

CreateNew

```text
WorkTrackingSystemOptionsOwner renamed to Unit, the one class with all state a unit has; Team and Portfolio stay empty subclasses
```

UnitCounter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs\:1

CreateNew

```text
No numbering exists for a two-column key on SQLite; one counter row for all levels
```

UnitRefinementSettingsRecord

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Adapters\/Persistence\/UnitRefinementSettingsRecord\.cs\:1

CreateNew

```text
Refinement owns its settings; no Refinement record per unit exists
```

NothingNamesTheOldUnitTablesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs\:1

CreateNew

```text
No existing rule covers the old tables
```

UnitFetchState

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/UnitFetchState\.cs\:1

CreateNew

```text
Work Items owns its refresh state; FetchFingerprint computes the value, nothing stores it per unit outside the unit row
```

UnitFetchStateStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/UnitFetchStateStore\.cs\:1

CreateNew

```text
Only writer of the Work Items fetch-state table, like LeafCapacityStore for Forecasting
```

FetchFingerprint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:1

Reuse

```text
Computes the fingerprint; unchanged
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Writes the fingerprint through the new store instead of the unit
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Extend

```text
Reads the fingerprint per unit; follows the move
```

WritesIntoAnotherContextsTable

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Extend

```text
Exception list shrinks by the two WorkItemService entries
```

UnitsOnLevelsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs\:1

Extend

```text
Pinned test whose expected numbers change with the one counter
```

##### Impact

schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:38

Migrated

```text
Teams and Portfolios map onto Units; every foreign key gains a level column with its check
```

consumer\-tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs\:1

Changed

```text
Builds historical schemas; must know the Units table
```

tests\-using\-context

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs\:10

UnchangedCompatible

```text
About 120 test files use context.Teams and context.Portfolios; DbSet of the subclasses stays, so they keep compiling
```

deployment

chart\/templates\/deployment\-api\.yaml\:92

Changed

```text
Recreate and a 30-minute start limit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeeder\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Startup\/DefaultSizeGuessSeeder\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Startup\/ForecastFingerprintSeederTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitIdTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigratorTest\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

deployment

chart\/tests\/unit\/render\_test\.yaml\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

deployment

chart\/tests\/upgrade\-path\/run\.sh\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

docs

docs\/Installation\/kubernetes\.md\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

docs

docs\/Installation\/installation\.md\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs\:1

Changed

```text
Takes the members of WorkTrackingSystemOptionsOwner, Team and Portfolio; about 90 files naming the old class change in the rename commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitCounter\.cs\:1

Changed

```text
New adapter used only by UnitStore
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Adapters\/Persistence\/UnitRefinementSettingsRecord\.cs\:1

Changed

```text
New table owned by Refinement, filled by the migration from the Team column
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs\:1

Changed

```text
New test
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/UnitFetchState\.cs\:1

Changed

```text
New Work Items record keyed (level id, unit id)
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/UnitFetchStateStore\.cs\:1

Changed

```text
New store, registered in the Work Items module
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Fingerprint through the store; no write into the unit row
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Changed

```text
Reads fingerprints from Work Items' record
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Changed

```text
Two exception entries removed; the owner-only-writes test then refuses any write back into the unit row
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Migrated

```text
Fetch-state table added and filled from the Teams/Portfolios FetchFingerprint column in the same migration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs\:1

Changed

```text
Expected new unit numbers follow the one counter
```

##### Agreement

Stored database schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Producer

Migrated

```text
This release's migration writes Units and the level columns
```

Stored database schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:38

Consumer

Migrated

```text
The EF model reads only Units
```

Stored database schema

chart\/templates\/deployment\-api\.yaml\:1

Consumer

Incompatible

```text
An older release reads the old tables; accepted: going back means restoring the backup, Recreate stops it running beside
```

##### Not applicable

None.

##### Boundaries

```text
Database start-up migration (DatabaseConfigurator) and IUnitLifecycle create
```

###### Driven ports

```text
Units table through LighthouseAppContext and UnitCounter
```

```text
Start-up and unit services depend on IUnitStore; UnitStore and UnitCounter are adapters
```

###### Failures

####### B1

```text
Migration fails on Postgres
```

Refusal

```text
Transaction rolled back, start-up fails loudly, data as before
```

####### B2

```text
Migration interrupted on SQLite
```

Indeterminate

```text
Lighthouse may not start; restore the backup
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L5

```text
The upgrade keeps every reference: each row naming Team n names (1, n), Portfolio n names (2, n), unit counts per level equal the snapshot tables, nothing dangles
```

Invariant

Infrastructure

units migration

###### Treatment

Broad

###### Generator

```text
old-schema databases: 0-6 Teams, 0-6 Portfolios, 0-30 Work Items, 0-10 Features, roles, reports, snapshots, Deliveries; Team and Portfolio sharing numbers
```

60 rows per database\, 20 databases per run

fixed seed list printed on failure

###### Must include

```text
the highest unit deleted while a role and a snapshot still name it
```

```text
Team n and Portfolio n both present
```

```text
no units at all
```

None.

```text
No native PBT library: a failing seed is printed and replayed; no automatic shrinking (limitation)
```

```text
raw SQL over the kept Teams and Portfolios snapshot tables against the new references
```

```text
a fill rule mapping a Portfolio number to level 1
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/units\_migration\_probe\.py

###### L6

```text
No two units share a number on any level, and no new unit takes a number a deleted unit's rows still name; a save the database refuses after the counter moved does not give its number back
```

Invariant

Infrastructure

UnitCounter

###### Treatment

Finite

###### Cases

```text
two writers create a Team and a Portfolio at once on SQLite
```

```text
the same on Postgres
```

```text
delete the highest unit, upgrade, create one
```

```text
The refused-save gap has no public seam: every refusal IUnitLifecycle returns comes before a number is taken. It is carried by unit_counter.qnt (refuse action, invariant counterAbove, ROLLBACK mutant killed); the default suite runs the other cases on the real adapter
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/unit\_counter\.qnt

###### L7

```text
UnitId round trip: a stored (level id, number) read back gives the same UnitId; LevelId.Team is 1 and LevelId.Portfolio is 2 in both directions
```

RoundTrip

Domain

UnitId

###### Treatment

Finite

###### Cases

```text
(1, n)
```

```text
(2, n)
```

```text
unknown level id answers not found
```

```text
Closed two-level domain in this feature
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

Excluded

```text
A Team row with LevelId other than 1, or a Work Item naming an upper unit
```

LighthouseAppContext

Unknown

```text
EF mapping of Unit with two empty subclasses onto a two-column key
```

nw\-solution\-architect

##### Models

None.

##### Closure

```text
references kept
```

Safety

Pass

DesignedNotBuilt

```text
Probe over 500 random databases (reference encoding); oracle pins it on both providers
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/units\_migration\_probe\.py

```text
unit counter
```

Safety

Pass

DesignedNotBuilt

```text
Quint run 20000 samples and Apalache verify 6 steps, two mutants killed
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/unit\_counter\.qnt

```text
new unit
```

Inhabitation

Pass

DesignedNotBuilt

```text
IUnitLifecycle create -> UnitCounter -> UnitStore -> Units row
```

###### Evidence

None.

```text
unit read
```

PublicReachability

Pass

DesignedNotBuilt

```text
Existing /teams and /portfolios routes and unit services read Units
```

###### Evidence

None.

```text
upgrade
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous migration at start-up; its finishing time is a deployment limit (failureThreshold), not a scheduling property
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
Nothing but migrations names the old Teams and Portfolios tables
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NothingNamesTheOldUnitTablesArchUnitTest"
```

###### T5

```text
Every table has one owner and only the owner writes it, with Units owned by Organisation set-up and the refinement record by Refinement
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest|FullyQualifiedName~EveryTableHasOneOwnerArchUnitTest|FullyQualifiedName~UnitColumnsKeptInTwoPlacesArchUnitTest"
```

##### Contract tests

###### T6

```text
A database written by the previous release is read correctly by this one on both providers
```

Stored database schema

previous release migrations

this release\'s migration and EF model

```text
references compared with the snapshot tables
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitsTableUpgradeOnPostgresTests"
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteSources\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteSources\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Events\/ItemLeftUnit\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureHolderStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/ItemLeftUnitDeliveryHandler\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Holder column on Features, filled with the lowest Portfolio number with a claim
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioFeatureList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/FeaturesHeldElsewhereNote\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyTheHolderStoreWritesTheHolderArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerFeatureTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OneHolderPerFeatureTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/FeaturesHeldElsewhereNote.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureHolderUpgradeOnPostgresTests"
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/FeaturesHeldElsewhereNote\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureHolderUpgradeOnPostgresTests\.cs

None.

None.

#### Public oracle

```text
Through the service-port harness: two Portfolios whose queries return the same Feature refresh in either order; the holder's query stops returning it; the holder is deleted; the upgrade runs over two claims; two Teams read one Work Item and refresh
```

```text
Each Feature has one holder: after the upgrade the lowest Portfolio number with a claim, later the one that keeps returning it; the other Portfolio lists it as held by the holder; a Feature that moves leaves the loser's active Deliveries and stays in archived ones; the upgrade note lists the moved Features for System Admins; a Work Item read by two Teams counts for both with one warning per Team refresh naming the count
```

```text
Both Portfolios write the Feature, the holder changes while its query still returns it, an archived Delivery loses the Feature, or a warning per Work Item
```

##### Promises

P4

P5

P6

#### Prefactoring

```text
Behavior-free commit: the unit's Features read through one query owned by Work Items (the holder's queries out of FeatureRepository), and a Portfolio refresh reads its Features once. Follow-up made easier: switching that one query from claim to holder
```

```text
Features shown per Portfolio and every forecast recorded by NumbersStayTheSameTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NumbersStayTheSameTest|FullyQualifiedName~FeatureRepositoryTest|FullyQualifiedName~PortfolioFeaturesJoinWithoutANavigationTest"
```

#### Records

##### Decisions

```text
The holder fill (each Feature to the lowest Portfolio number with a claim) is provider-specific SQL in each generated migration, so it is proven on both: the SQLite oracle case and a separate Postgres support, FeatureHolderUpgradeOnPostgresTests, which seeds claims by two Portfolios through the previous migrations on the shared Postgres container, runs the upgrade and reads every holder
```

##### Constraints

None.

##### Reuse

IUpgradeNoteSources

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteSources\.cs\:4

Extend

```text
Existing upgrade-note channel for System Admins
```

IDomainEvent

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Events\/IDomainEvent\.cs\:1

Reuse

```text
Domain-event bus carries ItemLeftUnit from Work Items to Promises
```

FeatureHolderStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

CreateNew

```text
Only writer of the holder, one conditional update; FeatureRepository keeps reads
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UpgradeNoteSources

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteSources\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UpgradeNotesView

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

PortfolioFeatureList

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioFeatureList\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ItemLeftUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Events\/ItemLeftUnit\.cs\:1

CreateNew

```text
No event says an item left a unit
```

FeatureHolderStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureHolderStore\.cs\:1

CreateNew

```text
Sole writer of the holder by one conditional update; FeatureRepository keeps reads
```

ItemLeftUnitDeliveryHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/ItemLeftUnitDeliveryHandler\.cs\:1

CreateNew

```text
Promises reacts to the event like the existing deletion handlers
```

FeaturesHeldElsewhereNote

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/FeaturesHeldElsewhereNote\.tsx\:1

CreateNew

```text
The approved info alert; no note component lists held-elsewhere items
```

OnlyTheHolderStoreWritesTheHolderArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyTheHolderStoreWritesTheHolderArchUnitTest\.cs\:1

CreateNew

```text
No existing rule guards the holder
```

##### Impact

schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:314

Changed

```text
Nullable holder (level, unit) on Features beside the FeaturePortfolio claim
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs\:1

Changed

```text
Adds the moved-Features note
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteSources\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteSources\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioFeatureList\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Events\/ItemLeftUnit\.cs\:1

Changed

```text
Published by Work Items, consumed by Promises
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureHolderStore\.cs\:1

Changed

```text
Used by the refresh only
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/ItemLeftUnitDeliveryHandler\.cs\:1

Changed

```text
New handler, registered with the event bus
```

code

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/FeaturesHeldElsewhereNote\.tsx\:1

Changed

```text
Rendered by PortfolioFeatureList
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyTheHolderStoreWritesTheHolderArchUnitTest\.cs\:1

Changed

```text
New test
```

##### Agreement

Upgrade notes answer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs\:1

Producer

Migrated

```text
Adds moved Features
```

Upgrade notes answer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Consumer

Migrated

```text
Shows them; zod model extended
```

##### Not applicable

contract_tests

```text
Upgrade notes producer and consumer ship in one deployable and change in the same commit; the primary oracle covers them
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
At most one holder per Feature; the holder's query returns it; the holder keeps it while its query returns it; only the holder's refresh writes it
```

Invariant

Domain

Feature

###### Treatment

Broad

###### Generator

```text
sequences of refreshes and deletions over 2-3 Portfolios whose queries return subsets of 1-4 Features
```

30 steps

fixed seeds\, printed on failure

###### Must include

```text
two Portfolios returning the same Feature
```

```text
the holder deleted
```

```text
the holder's query stops returning it
```

None.

```text
No native PBT library: failing seed replayed, no automatic shrinking
```

```text
a dictionary reference model of claims and holders in the test
```

```text
claiming without the empty-holder condition
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/item\_ownership\.qnt

###### L2

```text
A Feature that moves leaves the losing unit's active Deliveries; archived Deliveries keep it; the upgrade gives it to the lowest Portfolio number with a claim
```

Invariant

Application

ItemLeftUnitDeliveryHandler

###### Treatment

Finite

###### Cases

```text
active Delivery loses it
```

```text
archived Delivery keeps it
```

```text
upgrade with claims by Portfolios 4 and 9 gives 4
```

```text
Finite cases of one event
```

###### Evidence

None.

###### L3

```text
A Team refresh logs one warning with the count of its Work Items another Team also reads, none when zero
```

Invariant

Application

WorkItemService

###### Treatment

Finite

###### Cases

```text
count 0
```

```text
count 12
```

```text
One query, two outcomes
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

```text
one holder
```

Safety

Pass

DesignedNotBuilt

```text
item_ownership.qnt run and Apalache verify, six mutants killed
```

###### Evidence

docs\/feature\/epic\-6455\-deeper\-hierarchies\/design\/models\/item\_ownership\.qnt

```text
holder note
```

Inhabitation

Pass

DesignedNotBuilt

```text
refresh -> FeatureHolderStore -> FeatureRepository holder query -> Portfolio feature list answer
```

###### Evidence

None.

```text
holder note
```

PublicReachability

Pass

DesignedNotBuilt

```text
Portfolio features route and the upgrade notes route
```

###### Evidence

None.

```text
release
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: taking a released item is asserted one refresh later as a safety step; whether refreshes run is the scheduler's existing behavior
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
Only the holder store writes the holder, whole assembly
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyTheHolderStoreWritesTheHolderArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyTheHolderStoreWritesTheHolderArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeprecatedUnitControllersOnlyForwardArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitRoutesTest|FullyQualifiedName~UnitRoutesWireContractTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

None.

None.

#### Public oracle

```text
Through the unit controller on the service port: GET, PUT, DELETE, refresh, items and settings at /levels/1/units/n and /levels/2/units/n, and the same requests at /teams/n and /portfolios/n
```

```text
Each unit route answers what the old route answers for the same unit (status and body); an unknown level or number answers 404; the same roles and licence rules apply; the OpenAPI file marks /teams and /portfolios deprecated and lists the unit routes
```

```text
A unit route that answers the Team for /levels/2/units/n, skips a role check, or an old route not marked deprecated
```

##### Promises

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
UnitController serves one unit at /levels/{level id}/units/{unit id}, UnitsController a level's collection at /levels/{level id}/units (a different resource); the old Team and Portfolio controllers only forward, ratcheted by DeprecatedUnitControllersOnlyForwardArchUnitTest. The Lighthouse-Clients major version comes at D3; S3 adds only the deprecation marks
```

##### Constraints

None.

##### Reuse

IUnitLifecycle

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs\:1

Reuse

```text
Capability port the unit controller drives
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:37

Extend

```text
Kept, forwards to the unit controller, deprecated
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:34

Extend

```text
Kept, forwards to the unit controller, deprecated
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

IUnitSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UnitController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:1

CreateNew

```text
One controller for a unit on any level; the Team and Portfolio controllers forward to it
```

UnitsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs\:1

CreateNew

```text
One list and create controller for a level; Teams and Portfolios controllers forward
```

DeprecatedUnitControllersOnlyForwardArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeprecatedUnitControllersOnlyForwardArchUnitTest\.cs\:1

CreateNew

```text
No rule says the old controllers only forward
```

##### Impact

public\-api

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:34

UnchangedCompatible

```text
Same routes and bodies, marked deprecated
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:1

Changed

```text
New routes /levels/{level id}/units/{unit id}
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs\:1

Changed

```text
New routes /levels/{level id}/units
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeprecatedUnitControllersOnlyForwardArchUnitTest\.cs\:1

Changed

```text
New test
```

##### Agreement

Public HTTP API \(OpenAPI document\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:1

Producer

Migrated

```text
New unit routes; deprecations
```

Public HTTP API \(OpenAPI document\)

Lighthouse\.Frontend\/src\/services\/Api\/TeamService\.ts\:1

Consumer

UnchangedCompatible

```text
Old routes still answer
```

Public HTTP API \(OpenAPI document\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:24

Consumer

UnchangedCompatible

```text
Lighthouse-Clients CLI/MCP read old routes; a major version records the deprecations
```

##### Not applicable

prefactoring

```text
TeamController and PortfolioController are rewritten to forward in the slice itself; no behavior-free move makes the unit controller easier
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
For every operation, /levels/1/units/n answers as /teams/n and /levels/2/units/n as /portfolios/n
```

Refinement

Application

UnitController

###### Treatment

Finite

###### Cases

```text
GET
```

```text
PUT
```

```text
DELETE
```

```text
refresh
```

```text
settings
```

```text
unknown level 404
```

```text
Finite operation set
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

```text
unit routes
```

PublicReachability

Pass

DesignedNotBuilt

```text
UnitController -> IUnitLifecycle/IUnitSettings -> IUnitStore
```

###### Evidence

None.

```text
unit routes
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: synchronous request/response
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
Deprecated Team and Portfolio controllers depend on no application service other than through the unit controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeprecatedUnitControllersOnlyForwardArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeprecatedUnitControllersOnlyForwardArchUnitTest"
```

##### Contract tests

###### T3

```text
Old and unit routes answer the same wire body for the same unit
```

Public HTTP API \(OpenAPI document\)

UnitController

clients of \/teams and \/portfolios

```text
status and JSON body
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitRoutesWireContractTest"
```

### S4

#### Targets

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx

Create

None.

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts

Create

None.

Lighthouse\.Frontend\/src\/App\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataRouteKeys\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataFeaturesHeld\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Units/Detail/UnitAddress.test.tsx src/unitAddress.enforcement.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/unitAddress\.enforcement\.test\.ts

None.

None.

#### Public oracle

```text
Render the app router at /levels/1/units/7/settings, /levels/2/units/7/deliveries, /teams/7/settings, /portfolios/7/reports/3 and follow unit links on the Overview and Feature lists
```

```text
Unit pages open at /levels/{level}/units/{unit}/... for Teams too; /teams/7/x and /portfolios/7/x replace the address with /levels/1/units/7/x and /levels/2/units/7/x keeping tab and report; every unit link points at the new address; loading and failure states as today
```

```text
A Team link still building /teams/7, a redirect dropping the tab, or level 2 opening the Team page
```

##### Promises

P8

#### Prefactoring

```text
Behavior-free commit: one detail page built from its parts, TeamDetail and PortfolioDetail composing the same shell. Follow-up made easier: one route serves both levels
```

```text
Team and Portfolio detail tabs as pinned by their tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Teams/Detail/TeamDetail.test.tsx src/pages/Portfolios/Detail/PortfolioDetail.test.tsx
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TeamDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.tsx\:1

Extend

```text
Its parts compose the one detail page
```

unitAddress

Lighthouse\.Frontend\/src\/App\.tsx\:257

CreateNew

```text
Unit links are built in about 15 places by hand; one owner of the page address
```

usageDataRouteKeyFor

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataRouteKeys\.ts\:110

Extend

```text
New addresses map to the old usage-data keys
```

PortfolioDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

TeamFeatureList

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

EditTeamPage

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:22

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

EditPortfolio

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DataOverviewTable

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

DeliveriesChips

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

PortfolioFeatureWipQuickSetting

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

ActiveWorkIndicator

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

FeatureProgressIndicator

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

OnboardingStepper

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

MARGINAL\_LIKELIHOOD\_HEADER

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

held

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataFeaturesHeld\.ts\:1

Extend

```text
Existing owner of this part; extended in place, no other owner decides it
```

UnitDetail

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx\:1

CreateNew

```text
One detail page from the parts of TeamDetail and PortfolioDetail
```

unitAddress

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:1

CreateNew

```text
Unit links are built by hand in about 15 places; one owner of the page address
```

##### Impact

routes

Lighthouse\.Frontend\/src\/App\.tsx\:257

Changed

```text
/levels/:level/units/:unit routes; /teams and /portfolios redirect
```

e2e

Lighthouse\.EndToEndTests\/package\.json\:1

UnchangedCompatible

```text
Page objects that open /teams/... follow the redirect; run E2E once
```

code

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataRouteKeys\.ts\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataFeaturesHeld\.ts\:1

Changed

```text
Changed by this slice; its consumers are in the same deployable and change in the same commit
```

code

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx\:1

Changed

```text
Served by the /levels/:level/units/:unit route
```

code

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:1

Changed

```text
Used by every unit link and the redirects
```

##### Agreement

None.

##### Not applicable

agreement

```text
Browser addresses are not a shared machine contract; old links redirect and usage-data keys stay unchanged
```

contract_tests

```text
No separately deployed consumer of page addresses
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L8

```text
Old address /teams/n/rest and /portfolios/n/rest redirect to /levels/1/units/n/rest and /levels/2/units/n/rest, rest kept
```

RoundTrip

Adapter

unitAddress

###### Treatment

Finite

###### Cases

```text
no tab
```

```text
tab
```

```text
tab and report id
```

```text
edit/n
```

```text
Finite route table
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

```text
unit page address
```

PublicReachability

Pass

DesignedNotBuilt

```text
App router -> UnitDetail -> existing tabs
```

###### Evidence

None.

```text
unit page address
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: synchronous client routing
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T7

```text
Only unitAddress builds a unit page address; no other source builds /teams/ or /portfolios/ page links, apart from the redirect routes and usage-data keys
```

Lighthouse\.Frontend\/src\/unitAddress\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/unitAddress.enforcement.test.ts
```

##### Contract tests

None.

## ADRs

- 014 Every unit lives in one table keyed by level and number — Accepted
- 015 An item above the Teams is held by one unit — Accepted
- 016 A unit is addressed by its level and number — Accepted
