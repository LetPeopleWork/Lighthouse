# Architecture brief: story\-6923\-level\-defaults

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Carrier: one typed row per (connection, level id) in new table ConnectionLevelDefaults, owned collection of WorkTrackingSystemConnection (EF OwnsMany, cascade on connection delete), concurrency token per row. Value object LevelDefaults (parent sources, estimation bundle, dependency/size-estimate/feature-owner field ids) lives in Models, not OrganisationSetup Domain: the kernel rule forbids Models types (WorkTrackingSystemConnection, UnitOnItsConnection) from depending on any module, so the design's placement in OrganisationSetup Domain is changed. Writers: the level-defaults seeder, LevelDefaultsAdministrationService (S2) and the connection save mirror (S1). Confirms ADR-299 decisions 1-5 except the module of LevelDefaults.
```

#### D2

```text
Offer rule: SharedSettingCatalogue in Modules/OrganisationSetup/Application/LevelDefaults (the set-up Domain may not reach the module's Contracts, where LevelPosition lives), OfferedOn(LevelPosition, WorkTrackingSystems): Parent sources and Estimation on every level (top included, DS5); Dependency, Size Estimate, Feature Owner only on LevelPosition.RightAboveTheLeaf; intersected with SupportedConnectionDefaults. The enum SharedSetting stays in Modules/OrganisationSetup/Domain (no dependency). Every writer decides through the catalogue, so a row never holds a setting its level does not offer; UnitOnItsConnection (Models) reads the row as stored. Valid because levels are only added on top and removed from the top, so a level id keeps its place (OrganisationStructure.AddLevelOnTop/RemoveLevelAbove).
```

#### D3

```text
Read: UnitOnItsConnection gets the five defaults from Connection.DefaultsFor(LevelId.Of(Unit)) (empty LevelDefaults when no row); the abstract kind-keyed members of TeamOnItsConnection/PortfolioOnItsConnection go. Follow/own unchanged (SettingSource; ConnectionDefault keeps its wire name, DS7). A level without the setting reads no value for a follower (M29).
```

#### D4

```text
Host ruling on DV3 confirmed: LevelDefaultsSeeder (Modules/OrganisationSetup/Adapters/Startup, ISeeder, registered in AddOrganisationStructure right after OrganisationStructureMigrator and LevelFreshnessSeeder) fills a connection only when it holds no level-defaults row, then writes one row for every held level, empty ones included: leaf <- *ForTeams Parent sources and Estimation; every upper level <- *ForPortfolios Parent sources and Estimation; right above the leaf also Dependency, Size Estimate, Feature Owner. No unit row is written. One save per connection, a failure logged and skipped (as PredefinedAdditionalFieldsSeeder). Placement follows OrganisationStructureMigrator/LevelFreshnessSeeder: the owner of the rows is Organisation set-up; the TrackerIntegration seeder is the pattern, not the place.
```

#### D5

```text
Removing the top level deletes that level's defaults rows on every connection in the same save (LevelAdministrationService.RemoveLevelAbove), because a new top level takes the highest held id plus one and would otherwise revive the removed level's values (M33).
```

#### D6

```text
Expand-only (DS8): until the reminder in Story #6937 (M44) the connection save writes the leaf and right-above rows in step with the kind columns (S1 mirror), and the level-defaults save writes the kind columns in step for the leaf and right-above levels (S2). GET and PUT worktrackingsystemconnections/{id} keep their defaults member unchanged. A connection created after the upgrade gets its leaf and right-above rows on its first save.
```

#### D7

```text
Application layer: ILevelDefaultsAdministration in Modules/OrganisationSetup/Application/LevelDefaults: Read(connectionId) -> LevelDefaultsRead (closed: Found(levels with offered settings, values, version) | ConnectionNotFound) from S1; Set(connectionId, LevelId, LevelDefaultsEdit, version, startUpdates) -> LevelDefaultsWriteOutcome closed union (Done(units whose fetch moved, updates queued) | ConnectionNotFound | LevelNotFound | Refused(all independent refusals: NotOfferedOnLevel, NotSupportedByTracker, NamesNoFieldOfConnection, ParentSourcesCannotBeKept) | ChangedMeanwhile) in S2. Refusals decided on the pure edit before any write. FetchShapeWatch (Application/Connections) owns snapshot-before, diff with OwnersWhoseFetchMoved, build ConnectionFetchShapeChanged; used by ConnectionSaveService and the level-defaults service (DS11). Per-process state: none.
```

#### D8

```text
Cross-layer algebra. Domain: states = rows per (connection, level) or none; operations seed, set, remove-level, mirror; observation = each unit's effective setting values and FetchFingerprint. Application: Read/Set outcomes as above, 409 stale, refusals all at once. Adapter: PUT connection-mappings/{c}/levels/{l}/defaults 204/400/404/409; EF owned rows, CAS on the row token. Infrastructure: seeder at every start and restore; two pods may race on the primary key, one restart heals it (M35).
```

#### D9

```text
Checkers: EffectivePreserved and NoSourceFlip by Quint (simulator and Apalache) on docs/feature/epic-6349-shared-settings/design/models/level_default_rekey.qnt; the every-start seeding rule (LaterLevelStartsEmpty, UpgradeKeepsTheKindDefault) by Quint on docs/feature/story-6923-level-defaults/models/level_defaults_seeding.qnt, because restarts, level add/remove and admin edits interleave over several steps. Offer table: finite, no model, exhaustive example table. No liveness claim: the refetch after a save is the unchanged ConnectionFetchShapeChanged handler. Each invariant gets a default-suite projection on the pure core.
```

#### D10

```text
Usage data: no new event (M36). Event 25 ParentSourcesSavedWithSeveralEntries is sent by the level-defaults save from S2 on the same terms; S3 removes the connection page call and the docs row says a level default. UI copy: block heading Level defaults (M37), unit radio Level default: ... (M20); configurable terms through the terminology hook.
```

#### D11

```text
Test substrate: NUnit 4.6 at the application-service port on ServicePortHarness under Tests/Acceptance/LevelDefaults (namespace Tests.Acceptance.LevelDefaults, named in the mutation config); the seeder driven directly on a harness scope, no host. Wire: ConnectionMappingWireContractTest extended in S2. Frontend: Vitest + RTL at the lowest layer. Budgets: the test-writing skill's limits win; no derogation.
```

#### D12

```text
Examine probes (built by Scripts/examine/build-examine-commands, listed in committed .nwave/examine.json): level-defaults-upgrade-show (S1, driver Scripts/examine/level-defaults-upgrade-show.cs): starts the backend in-process on a fresh SQLite database, stores a connection in the previous shape (kind defaults set, no level rows) with units on levels 1-3 following and owning, prints each unit's effective values computed by the previous rule from the stored columns, restarts (seeders run), prints each level's defaults through ILevelDefaultsAdministration.Read and each unit's effective values through the unit settings port, adds a level on top, restarts again, prints its empty defaults; VERDICT UNCHANGED exit 0 only when every compared value matches and the new level is empty. level-defaults-edit-show (S2, driver Scripts/examine/level-defaults-edit-show.cs): on the same kind of database calls ILevelDefaultsAdministration.Set with a valid edit, an edit with three independent defects, a stale version and an unknown level, and prints each outcome, its refusals and the units whose fetch moved; then removes a field a level-3 default uses through IConnectionSaveService and prints the refusal; VERDICT OBSERVED exit 0 when each expected outcome appears.
```

#### D13

```text
ADR evidence: docs/feature/epic-6349-shared-settings/design/adr-299-a-shared-setting-default-is-held-per-connection-and-level.md (number 299 reserved). At finalize it is promoted to docs/product/architecture/ with Status Accepted and two amendments from this design: LevelDefaults lives in the shared kernel (Models), and removing a level deletes its defaults rows. nwdes declares no ADR here because it writes only upper-case ADR-NNN file names.
```

#### D14

```text
Query budget: keep the ConnectionLevelDefaults table and accept one more split-query statement per connection load. New budgets: AUnitKnowsItsConnectionByIdTest 4 -> 5, settings save 12 -> 15, forecast 5 -> 6, move-unit save 16/17 -> 20. Why: the statement reads a few rows by the connection's primary-key prefix (one row per level, tens of rows in total), on per-request and per-refresh connection loads, not per work item. A JSON column on the connections table (ToJson owned) was rejected. It would merge every level under the connection's single concurrency token, so an edit on one level would refuse a concurrent edit on another and S2's per-level compare-and-set would be lost. It would also add a second serialization of the estimation bundle and parent list, which ADR-299 rejects. And it would redo S1's migration, mapping and seeder on both providers for one statement. AutoInclude(false) leaves the defaults unread and AsSingleQuery multiplies rows, so neither keeps the old count.
```

#### D15

```text
S2 prefactoring, architecture edge lists: extracting FetchShapeWatch renames the existing edge ConnectionSaveService -> WorkItems.Domain.FetchFingerprint to FetchShapeWatch -> FetchFingerprint. The rename applies in the three lists that hold that edge: ContextContractsArchUnitTest, the OutsideTypesReachingTheDomain list, and TrackerIntegrationMembershipArchUnitTest. The edge points at the same target and is counted the same, so no list grows and this is not a new entry.
```
Governed slices: S2

### Constraints

#### K1

```text
Key is (connection id, level id); level id is the fixed internal id, never a position number in stored data.
```

#### K2

```text
Settings per level (M25, M27, M29): every level Parent sources and Estimation; only the level right above the leaf Dependency, Size Estimate, Feature Owner field; levels 3+ never offer those three. Parent sources list: no new bound; the existing ParentSources rules apply (same refusal texts naming the level). Estimation category values: no new bound beyond EstimationBundle's.
```

#### K3

```text
M33: a level added after the upgrade starts with no level defaults, across any number of restarts and database restores.
```

#### K4

```text
Expand-only migration through Lighthouse.Backend/Create-Migration.ps1 for SQLite and PostgreSQL; nothing dropped or renamed; old kind columns and DTO members kept until Story #6937 (M44). Build the backend before the migration projects (HintPath references).
```

#### K5

```text
RBAC: writes RbacGuard SystemAdmin; GET connection-mappings stays SignedInOnly; unit settings guard unchanged.
```

#### K6

```text
Loading/failure looks (DS9, M37): tab lone spinner until mapping and defaults are read; Could not load the mapping. with Try again; saving row dims under a small spinner; 409 Someone changed this meanwhile. Reload to see the current value. keeping typed input; invalid -> helper text in error colour; refetch ask via UpdateQuestion.
```

#### K7

```text
Comments rare, plain-language why, no internal ids; tests carry no nWave scenario tags; new tests start no host or container.
```

### Reuse

UnitOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:7

Extend

```text
Owner of the effective setting a unit reads; now reads its level's defaults instead of kind columns.
```

WorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:7

Extend

```text
Carries the level rows as it carries the kind columns; gains DefaultsFor and the in-step mirror.
```

LevelDefaults

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:7

CreateNew

```text
Nothing owns one level's defaults; value object in Models because Models may not depend on modules.
```

ConnectionFieldDefaults

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/ConnectionFieldDefaults\.cs\:1

Replace

```text
Keys defaults by kind (DefaultHeldFor); replaced by SharedSettingCatalogue keyed by LevelPosition.
```

LevelPosition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs\:8

Reuse

```text
Sole owner of a level's place; the catalogue asks it, never a number.
```

LevelFreshnessSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelFreshnessSeeder\.cs\:16

Reuse

```text
Pattern and module place for a per-level start-up seeder.
```

PredefinedAdditionalFieldsSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Startup\/PredefinedAdditionalFieldsSeeder\.cs\:11

Reuse

```text
Pattern: one save per connection, failure logged, start never blocked.
```

FetchFingerprint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:79

Reuse

```text
Observation of what a unit fetches, before and after.
```

OwnersWhoseFetchMoved

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMoved\.cs\:1

Reuse

```text
Diff of fetches; used by FetchShapeWatch.
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
Keeps fields-in-use and refetch; loses default bookkeeping to FetchShapeWatch and the level-defaults service.
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Extend

```text
Mapping API stays in one controller: GET gains defaults, new PUT levels/{l}/defaults.
```

ServicePortHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:1

Reuse

```text
Port-level acceptance substrate.
```

### Impact

persistence

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Changed

```text
New owned table ConnectionLevelDefaults, migrations for both providers.
```

kernel\-catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Each new Models type (LevelDefaults, its row type) needs exactly one Owned row with measured blockers.
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs\:1

Changed

```text
S2: levels[].defaults and defaultsVersion, additive.
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

UnchangedCompatible

```text
defaults member kept one release, written in step.
```

openapi

Lighthouse\.Backend\/Lighthouse\.Backend\/openapi\.json\:1

Migrated

```text
Regenerated with S2's wire change; frontend client follows.
```

event

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:277

UnchangedCompatible

```text
ConnectionFetchShapeChanged payload unchanged; second publisher through FetchShapeWatch.
```

demo\-data

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/DemoData\/DemoDataService\.cs\:1

Migrated

```text
Demo connections get level rows from the seeder after load (restore re-runs seeders).
```

### Agreement

GET connection\-mappings\/\{c\} levels\[\]\.defaults

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Producer

Migrated

```text
Additive members in S2.
```

GET connection\-mappings\/\{c\} levels\[\]\.defaults

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Consumer

Migrated

```text
Reads defaults in S2.
```

worktrackingsystemconnections\/\{id\} defaults

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Producer

UnchangedCompatible

```text
Kept one release, kind columns written in step.
```

worktrackingsystemconnections\/\{id\} defaults

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:1

Consumer

Migrated

```text
S3 stops reading and sending it.
```

ConnectionFetchShapeChanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:277

Producer

UnchangedCompatible

```text
Same payload, built by FetchShapeWatch.
```

SettingSource wire strings

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:7

Producer

UnchangedCompatible

```text
ConnectionDefault name kept (DS7).
```

### Not applicable

None.

### Boundaries

```text
ILevelDefaultsAdministration (Read S1, Set S2) behind ConnectionMappingsController; start-up ISeeder LevelDefaultsSeeder; IConnectionSaveService for the connection save mirror and fields-in-use
```

#### Driven ports

```text
IConnectionStore/IConnectionReader (connection with owned level rows)
```

```text
IOrganisationStructureStore / IOrganisationStructureQuery (held levels, LevelPosition)
```

```text
IUnitReader (units on the connection)
```

```text
domain event dispatcher (ConnectionFetchShapeChanged)
```

```text
API -> OrganisationSetup Application -> OrganisationSetup Domain and Contracts -> Models; Models depend on no module
```

#### Failures

None.

### Observations

```text
Each unit's effective value of each shared setting (via the unit settings port) and its FetchFingerprint
```

per unit\: values and fingerprint string

```text
whether the value came from a row or the old kind column
```

```text
Each level's defaults of a connection via ILevelDefaultsAdministration.Read
```

LevelDefaultsRead

```text
an empty row from a never-written level (both read as no value)
```

```text
Set outcome with all refusals and the units whose fetch moved
```

LevelDefaultsWriteOutcome

```text
order of refusals
```

### Equality

unit\-effective

```text
Two states are equal when every unit has the same follow/own source and the same effective value of every setting its level offers, and the same FetchFingerprint.
```

### Constructors

LevelDefaults\.Empty

LevelDefaults\.Empty \: LevelDefaults

LevelDefaults\.FromKindDefaults

\(kind columns of the connection\, offered set\) \-\> LevelDefaults

LevelDefaultsEdit\.Judge

\(edit\, offered set\, tracker support\, connection fields\) \-\> Accepted\(LevelDefaults\) \| Refused\(all refusals\)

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

#### T1

```text
Models (incl. LevelDefaults and UnitOnItsConnection) depend on no module; each new Models type has one KernelCatalogue row
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.Kernel
```

#### T2

```text
OrganisationSetup module boundaries and layout hold for LevelDefaults application, domain and the startup seeder
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OrganisationSetup
```

#### T3

```text
Only LevelPosition compares level places; the catalogue never compares numbers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OnlyLevelPositionComparesPositionsArchUnitTest
```

#### T4

```text
ConnectionFetchShapeChanged built synchronously by its declared publishers incl. FetchShapeWatch
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionFetchShapeChangedSinglePublisherArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionFetchShapeChangedSinglePublisherArchUnitTest
```

#### T5

```text
Migration is expand-only on both providers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ExpandOnlyMigrationGuardTest
```

#### T6

```text
No new host-starting test; touched host classes leave HostUsersStillToMove
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TestHostUseGuardTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/LevelDefaults\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/SharedSetting\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/SharedSettingCatalogue\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsRead\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
migration via Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
migration via Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
rows for the new Models types
```

Scripts\/examine\/level\-defaults\-upgrade\-show\.cs

Create

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

\.nwave\/examine\.json

Extend

```text
list level-defaults-upgrade-show
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsOnLevel\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.LevelDefaults
pwsh Lighthouse.Backend/Test-Fast.ps1
bash Scripts/examine/build-examine-commands
bash Scripts/examine/bin/level-defaults-upgrade-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/PreviousShapeConnection\.cs

None.

None.

#### Public oracle

```text
On a harness database holding a Jira connection in the previous shape (kind defaults set for Teams and Portfolios, no level rows), three levels, units on each level following and owning each setting: run the start-up seeding, then add a level on top and run it again.
```

```text
ILevelDefaultsAdministration.Read shows one row per held level: leaf = Team values, level 2 = Portfolio values incl. Dependency/Size/Owner, level 3 = Portfolio Parent sources and Estimation only; every unit keeps its source and its effective values and FetchFingerprint equal to the previous rule's (level-3 followers of the three level-2 fields read none); the level added later reads empty; a second start writes nothing.
```

```text
seeder writing only missing rows (later level gets Portfolio values), leaving level 3 empty, flipping a unit to follow, or units still reading kind columns after a row was changed
```

##### Promises

P1

#### Prefactoring

```text
Signature step (L1, adds public types without behaviour, see S1 decision): LevelDefaults, WorkTrackingSystemConnection.DefaultsFor, SharedSetting, SharedSettingCatalogue, LevelDefaultsOnLevel, LevelDefaultsRead, ILevelDefaultsAdministration.Read, inert LevelDefaultsAdministrationService and LevelDefaultsSeeder registered, KernelCatalogue row; one commit before the acceptance designer so S1's oracle compiles and its RED is a behaviour RED. Touched existing files each hold one type (WorkTrackingSystemConnection.cs, OrganisationSetupModule.cs, KernelCatalogue.cs): nothing to split.
```

```text
every existing test outcome; no behaviour reads the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

```text
S1 signature step (first craft commit of S1, before the acceptance designer; public types with no behaviour, so the existing suite stays green and the oracle's RED is an assertion RED). Exact C#:
1. Lighthouse.Backend/Lighthouse.Backend/Models/LevelDefaults.cs, namespace Lighthouse.Backend.Models:
   public sealed record LevelDefaults(ParentSources? ParentSources, EstimationBundle Estimation, int? DependencyFieldId, int? SizeEstimateFieldId, int? FeatureOwnerFieldId) { public static LevelDefaults Empty { get; } = new(null, EstimationBundle.None, null, null, null); }
   Setting types: Parent sources = ParentSources? (null = the tracker's own parent), Estimation = EstimationBundle (EstimationBundle.None = no estimation field), the three fields = int? additional-field-definition id (null = none). Value equality (record; crafter overrides Equals for ParentSources content and EstimationBundle category list when behaviour lands).
2. Models/WorkTrackingSystemConnection.cs gains: public LevelDefaults DefaultsFor(LevelId level) => LevelDefaults.Empty; (inert in this step).
3. Modules/OrganisationSetup/Domain/SharedSetting.cs, namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain: public enum SharedSetting { ParentSources, Estimation, DependencyField, SizeEstimateField, FeatureOwnerField }
4. Modules/OrganisationSetup/Application/LevelDefaults/SharedSettingCatalogue.cs, namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults (not the Domain: the set-up Domain may reach only the shared kernel and the base library, and LevelPosition lives in the module's Contracts): public static class SharedSettingCatalogue { public static IReadOnlySet<SharedSetting> OfferedOn(LevelPosition position, WorkTrackingSystems tracker) => new HashSet<SharedSetting>(); } (inert: empty set). LevelPosition from Lighthouse.Backend.Modules.OrganisationSetup.Contracts, WorkTrackingSystems from Lighthouse.Backend.Models, SharedSetting from Lighthouse.Backend.Modules.OrganisationSetup.Domain.
5. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultsOnLevel.cs, namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults:
   public sealed record LevelDefaultsOnLevel(LevelId Level, LevelPosition Position, IReadOnlySet<SharedSetting> Offered, LevelDefaults Values, Guid? Version);
   Not offered = the setting is absent from Offered (its value in Values is ignored and is always empty). Offered and not set = in Offered with the empty value (null, EstimationBundle.None). Version null = no row stored for this connection and level; a stored empty row has a Version. Levels are listed leaf first, one entry per held level.
6. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultsRead.cs, same namespace:
   public abstract record LevelDefaultsRead { private LevelDefaultsRead() { } public sealed record Found(int ConnectionId, WorkTrackingSystems Tracker, IReadOnlyList<LevelDefaultsOnLevel> Levels) : LevelDefaultsRead; public sealed record ConnectionNotFound(int ConnectionId) : LevelDefaultsRead; }
7. Modules/OrganisationSetup/Application/LevelDefaults/ILevelDefaultsAdministration.cs: public interface ILevelDefaultsAdministration { Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken); }
8. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultsAdministrationService.cs: public sealed class LevelDefaultsAdministrationService(IConnectionReader connections, IOrganisationStructureStore structureStore) : ILevelDefaultsAdministration; Read returns Task.FromResult<LevelDefaultsRead>(new LevelDefaultsRead.ConnectionNotFound(connectionId)) in this step. Registered: services.AddScoped<ILevelDefaultsAdministration, LevelDefaultsAdministrationService>() in OrganisationSetupModule.AddOrganisationStructure.
9. Modules/OrganisationSetup/Adapters/Startup/LevelDefaultsSeeder.cs, namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup: public sealed class LevelDefaultsSeeder(IConnectionReader connections, IConnectionStore store, IOrganisationStructureStore structureStore, ILogger<LevelDefaultsSeeder> logger) : ISeeder; Seed() returns Task.CompletedTask in this step. Registered services.AddScoped<ISeeder, LevelDefaultsSeeder>() in AddOrganisationStructure directly after the LevelFreshnessSeeder line (so after OrganisationStructureMigrator).
10. KernelCatalogue.cs gains the row for LevelDefaults (Owned, OrganisationSetup, measured blockers) so the architecture suite stays green.
The table, migration, EF mapping and every behaviour come after the oracle, in S1's implementation phase.
```

##### Constraints

None.

##### Reuse

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

LevelDefaults

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/LevelDefaults\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

PortfolioOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

TeamOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

LevelDefaultsSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

ILevelDefaultsAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsRead\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

SharedSettingCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/SharedSettingCatalogue\.cs\:1

CreateNew

```text
no existing owner of the offer rule by level place (shared reuse analysis); in Application because it needs LevelPosition from Contracts
```

SharedSetting

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/SharedSetting\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
EF model snapshot of the provider; the migration comes from Create-Migration.ps1
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
EF model snapshot of the provider; the migration comes from Create-Migration.ps1
```

examine

\.nwave\/examine\.json\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

level\-defaults\-upgrade\-show

Scripts\/examine\/level\-defaults\-upgrade\-show\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsOnLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsOnLevel\.cs\:1

CreateNew

```text
read model entry of one level; no existing owner
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/LevelDefaults\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsRead\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/SharedSettingCatalogue\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/SharedSetting\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
EF model snapshot of the provider; the migration comes from Create-Migration.ps1
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
EF model snapshot of the provider; the migration comes from Create-Migration.ps1
```

examine\-probe

\.nwave\/examine\.json\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

examine\-probe

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

examine\-probe

Scripts\/examine\/level\-defaults\-upgrade\-show\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsOnLevel\.cs\:1

Changed

```text
new public read type
```

##### Agreement

None.

##### Not applicable

contract_tests

```text
No wire change in S1; stored rows are read by the same deployable that writes them
```

##### Boundaries

```text
start-up ISeeder LevelDefaultsSeeder and ILevelDefaultsAdministration.Read
```

###### Driven ports

```text
IConnectionStore and IConnectionReader
```

```text
IOrganisationStructureStore
```

```text
API -> OrganisationSetup Application -> Domain and Contracts -> Models; Models name no module
```

###### Failures

####### B6

```text
seeder fails for a connection
```

Retry

```text
warning logged; next start or save fills it
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
The upgrade changes no unit's follow/own source (NoSourceFlip).
```

Invariant

Domain

LevelDefaultsSeeder

###### Treatment

Broad

###### Generator

```text
units on levels 1-4, each of five settings following or owning, own values and kind defaults from a small field-id pool incl. none
```

up to 6 units\, 4 levels

fixed seed per run\, printed on failure

###### Must include

```text
a level-3 unit following the Portfolio Dependency default
```

None.

```text
NUnit seeded generator with explicit shrinking to fewest units and settings
```

```text
source per unit and setting read through the unit settings port before and after
```

```text
a seeder that sets every unit to follow, or writes any unit row
```

###### Evidence

docs\/feature\/epic\-6349\-shared\-settings\/design\/models\/level\_default\_rekey\.qnt

###### L5

```text
Every setting a unit holds and its level offers keeps its effective value and every unit its FetchFingerprint across the upgrade (EffectivePreserved).
```

Invariant

Domain

LevelDefaultsSeeder

###### Treatment

Broad

###### Generator

```text
as NoSourceFlip
```

up to 6 units\, 4 levels

fixed seed per run\, printed on failure

###### Must include

```text
level-3 follower of Portfolio Parent sources and Estimation
```

None.

```text
explicit shrinking to fewest units
```

```text
value by the previous rule computed in the test from the stored kind columns and own values, against the unit settings answer after the seeder
```

```text
a seeder that leaves levels 3+ without values
```

###### Evidence

docs\/feature\/epic\-6349\-shared\-settings\/design\/models\/level\_default\_rekey\.qnt

###### L6

```text
A level added after the upgrade holds no default on any connection, through any number of restarts and top-level removals, until an admin sets one (LaterLevelStartsEmpty).
```

Invariant

Infrastructure

LevelDefaultsSeeder

###### Treatment

Finite

###### Cases

```text
restart after a level added on top: new level empty
```

```text
remove top level with values, add a level on top, restart: new level empty
```

```text
connection with rows: second start writes nothing
```

```text
closed finite domain of cases; examples at the application-service port cover each
```

###### Evidence

docs\/feature\/story\-6923\-level\-defaults\/models\/level\_defaults\_seeding\.qnt

###### L7

```text
After the first start every level held then holds the kind default its place takes (UpgradeKeepsTheKindDefault); a level-3+ row holds no Dependency, Size Estimate or Feature Owner value.
```

Invariant

Domain

LevelDefaultsSeeder

###### Treatment

Finite

###### Cases

```text
two-level and three-level organisation, Jira connection with every default set
```

```text
CSV connection: only the settings its tracker supports
```

```text
closed finite domain of cases; examples at the application-service port cover each
```

###### Evidence

docs\/feature\/story\-6923\-level\-defaults\/models\/level\_defaults\_seeding\.qnt

###### L8

```text
SharedSettingCatalogue: Parent sources and Estimation offered on every position; the three field settings only right above the leaf; intersected with tracker support.
```

Algebraic

Domain

SharedSettingCatalogue

###### Treatment

Finite

###### Cases

```text
every (leaf, right above, place 3, place 4) x (five settings) x (Jira, AzureDevOps, ServiceNow, Linear, Csv)
```

```text
closed finite domain of cases; examples at the application-service port cover each
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
A level row never holds a setting its level does not offer
```

```text
a level-3 follower would read a Dependency field nobody can see or edit
```

SharedSettingCatalogue

```text
kind defaults, admin edits
```

LevelDefaults\.FromKindDefaults

UnitOnItsConnection

```text
unit settings answer of a level-3 unit
```

```text
direct database writes; deserialization of old rows; EF materialization (runtime-checked only at writers)
```

##### States

Admitted

```text
connection with one row per held level, possibly empty
```

LevelDefaultsSeeder

Admitted

```text
connection with no row (pre-upgrade or new, before first save)
```

LevelDefaultsSeeder

Excluded

```text
row on a removed level surviving to a re-added level id
```

LevelAdministrationService

Unknown

```text
edit made on a downgraded build after the upgrade (not carried into rows)
```

maintainer

##### Models

Quint

docs\/feature\/epic\-6349\-shared\-settings\/design\/models\/level\_default\_rekey\.qnt

###### Properties

NoSourceFlip

Invariant

```text
no unit switches follow/own
```

LevelDefaultsSeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

EffectivePreserved

Invariant

```text
held and offered settings keep their effective value
```

UnitOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs

###### Atoms

State

kindDefault

WorkTrackingSystemConnection\.\*ForTeams\/\*ForPortfolios

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

None.

State

levelDefault

LevelDefaults

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/LevelDefaults\.cs

None.

Action

migrate

LevelDefaultsSeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

None.

###### Assumptions

```text
one migrate step; 4 units, 3 levels, 5 settings, 3 values
```

###### Mutants

######## N1

```text
migration leaves levels 3+ without values
```

###### Kills

EffectivePreserved

######## N2

```text
migration makes every unit follow
```

###### Kills

NoSourceFlip

Quint

docs\/feature\/story\-6923\-level\-defaults\/models\/level\_defaults\_seeding\.qnt

###### Properties

LaterLevelStartsEmpty

Invariant

```text
a level added after the upgrade holds no value until an admin sets it
```

LevelDefaultsSeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

UpgradeKeepsTheKindDefault

Invariant

```text
levels held at the first start hold the kind default
```

LevelDefaultsSeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

###### Atoms

Action

seed

LevelDefaultsSeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelDefaultsSeeder\.cs

None.

Action

removeTop

LevelAdministrationService\.RemoveLevelAbove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

None.

Action

addLevelOnTop

OrganisationStructure\.AddLevelOnTop

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

None.

###### Assumptions

```text
2 connections, up to 4 levels, one value per connection for the kind default
```

###### Mutants

######## N3

```text
seeder inserts every missing row instead of filling only a connection with none
```

###### Kills

LaterLevelStartsEmpty

######## N4

```text
removing the top level keeps its rows
```

###### Kills

LaterLevelStartsEmpty

######## N5

```text
seeder writes empty rows
```

###### Kills

UpgradeKeepsTheKindDefault

##### Closure

```text
upgrade keeps effective values
```

Safety

Pass

DesignedNotBuilt

```text
Quint simulator and Apalache on both models; mutants killed; projection tests owed
```

###### Evidence

docs\/feature\/epic\-6349\-shared\-settings\/design\/models\/level\_default\_rekey\.qnt

docs\/feature\/story\-6923\-level\-defaults\/models\/level\_defaults\_seeding\.qnt

```text
a level's defaults row
```

Inhabitation

Pass

DesignedNotBuilt

```text
seeder and connection save construct rows from admitted kind columns
```

###### Evidence

None.

```text
level defaults readable
```

PublicReachability

Pass

DesignedNotBuilt

```text
seeder -> rows -> UnitOnItsConnection -> unit settings port; ILevelDefaultsAdministration.Read
```

###### Evidence

None.

```text
refetch after a save
```

Liveness

Pass

DesignedNotBuilt

```text
no liveness claim: the refetch is the unchanged ConnectionFetchShapeChanged handler
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
negate: the seeder runs once (it runs every start and restore)
```

```text
levels held at upgrade keep values
```

```text
repeated no-op starts
```

```text
a later level gets Portfolio values
```

```text
none; covered by LaterLevelStartsEmpty
```

solution\-architect

###### Y2

Stressor

```text
negate: one pod starts (two replicas race on the primary key)
```

```text
rows correct
```

```text
one pod start fails and restarts
```

```text
duplicate or partial rows
```

```text
one restart, accepted (M35)
```

maintainer

###### Y3

Bypass

```text
direct database edit or old build after downgrade
```

```text
units read stored rows
```

```text
values that differ from kind columns
```

```text
crash on read
```

```text
downgraded edit not carried (accepted, DV5)
```

maintainer

###### Y4

SinglePointOfFailure

```text
seeder fails for one connection
```

```text
other connections filled, host starts
```

```text
that connection's followers read no value until next start or save
```

```text
host does not start
```

```text
logged warning
```

crafter

###### Y5

Stressor

```text
second set: level 3+ followers of Portfolio Dependency/Size/Owner
```

```text
Parent sources and Estimation
```

```text
read no value (M29)
```

```text
hidden link to level 2
```

```text
dev and demo data only, levels 3+ unreleased
```

maintainer

###### Y6

Stressor

```text
second set: box edit between S1 and S3 on a three-level organisation
```

```text
leaf and right-above follow the box
```

```text
level 3+ rows not changed by the box
```

```text
box edit lost for levels 1-2
```

```text
levels 3+ unreleased until joint release
```

maintainer

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/FetchShapeWatch\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsEdit\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsWriteOutcome\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDefaultsDto\.cs

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

None.

Scripts\/examine\/level\-defaults\-edit\-show\.cs

Create

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

\.nwave\/examine\.json

Extend

```text
list level-defaults-edit-show
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultValue\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultRefusal\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.LevelDefaults|FullyQualifiedName~ConnectionMappingWireContractTest
pnpm --dir Lighthouse.Frontend vitest run src/pages/Settings/Organization
bash Scripts/examine/build-examine-commands
bash Scripts/examine/bin/level-defaults-edit-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.test\.ts

None.

None.

#### Public oracle

```text
Through ILevelDefaultsAdministration.Set on a harness database with levels 1-3 and followers/owners: a valid Estimation edit on level 1 with startUpdates; an edit on level 3 naming a Dependency field, an unknown field and an unsupported setting; an edit with an old version; then a connection save removing a field level 3's Estimation default uses.
```

```text
valid: Done with exactly the following level-1 units whose fetch moved, ConnectionFetchShapeChanged for them, kind columns in step; three-defect edit: one answer with three refusals, nothing written; stale: ChangedMeanwhile, row kept; field removal refused naming the level; wire contract: 204/400/409 and defaults absent when not offered; the tab block shows loading, failure, dimmed saving, 409 text keeping input and the UpdateQuestion; event 25 sent on a saved list of several parent sources.
```

```text
first refusal only, write before refusal, owners or other levels refetched, stale write accepted, field-in-use reading only kind columns
```

##### Promises

P2

#### Prefactoring

```text
In separate refactor commits before the behaviour change: L3 extract FetchShapeWatch from ConnectionSaveService; split-now Application/Connections/ChangedConnectionDefault.cs (OwnerWords, PendingDefault, UpdatesQueued, ParentSourcesMoved, OwnersMoved, ChangedConnectionDefault each to its own file), Application/Connections/IConnectionSaveService.cs (interface, ConnectionSaveHandle, NamedField, ConnectionSaveOutcome), Domain/ConnectionFieldDefaults.cs (DefaultHeldFor.cs, ConnectionFieldDefault.cs), Models/SupportedConnectionDefaults.cs (ConnectionDefaultSetting.cs). Then the S2 signature step (see S2 decision): Set, LevelDefaultsEdit, LevelDefaultValue, LevelDefaultsWriteOutcome, LevelDefaultRefusal, LevelDefaultsDto and MappedLevelDto members, frontend schema members, saveLevelDefaults, levelDefaultsEdit.ts and LevelDefaultsBlock.tsx stubs, all without behaviour, before the acceptance designer. Eases the level-defaults service reusing the refetch and lets the oracle compile.
```

```text
connection save outcomes, refusals and published refetch unchanged; every existing test outcome
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice06DefaultChangeUpdatesTheFollowersScenarios\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Slice06DefaultChangeUpdatesTheFollowersScenarios|FullyQualifiedName~Slice01SavesThatStartNothing|FullyQualifiedName~ConnectionSaveServiceTest
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

```text
S2 signature step (first craft commit of S2 after its prefactoring moves, before the acceptance designer; no behaviour). Exact C# and TypeScript:
1. ILevelDefaultsAdministration gains: Task<LevelDefaultsWriteOutcome> Set(int connectionId, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates, CancellationToken cancellationToken); service body returns new LevelDefaultsWriteOutcome.ConnectionNotFound().
2. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultsEdit.cs: public sealed record LevelDefaultsEdit(IReadOnlyDictionary<SharedSetting, LevelDefaultValue> Sent); a setting absent from Sent is left as stored. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultValue.cs: public abstract record LevelDefaultValue { private LevelDefaultValue() { } public sealed record OfParentSources(IReadOnlyList<ParentSourceEntry> Entries) : LevelDefaultValue; public sealed record OfEstimation(EstimationBundle Bundle) : LevelDefaultValue; public sealed record OfField(int? AdditionalFieldDefinitionId) : LevelDefaultValue; }
3. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultsWriteOutcome.cs: public abstract record LevelDefaultsWriteOutcome { private LevelDefaultsWriteOutcome() { } public sealed record Done(IReadOnlyList<int> UnitsWhoseFetchMoved, int UpdatesQueued) : LevelDefaultsWriteOutcome; public sealed record ConnectionNotFound : LevelDefaultsWriteOutcome; public sealed record LevelNotFound : LevelDefaultsWriteOutcome; public sealed record Refused(IReadOnlyList<LevelDefaultRefusal> Refusals) : LevelDefaultsWriteOutcome; public sealed record ChangedMeanwhile : LevelDefaultsWriteOutcome; }
4. Modules/OrganisationSetup/Application/LevelDefaults/LevelDefaultRefusal.cs: public abstract record LevelDefaultRefusal(SharedSetting Setting, string Message) { public sealed record NotOfferedOnLevel(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message); public sealed record NotSupportedByTracker(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message); public sealed record NamesNoFieldOfConnection(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message); public sealed record ParentSourcesCannotBeKept(SharedSetting Setting, string Message) : LevelDefaultRefusal(Setting, Message); }
5. API/DTO/LevelDefaultsDto.cs: public sealed record LevelDefaultsDto(IReadOnlyList<ParentSourceEntryDto>? ParentSources, EstimationDefaultDto? Estimation, int? DependencyField, int? SizeEstimateField, int? FeatureOwnerField) serialised with JsonIgnore(WhenWritingDefault) per member so a member not offered is absent and an offered unset one is null (crafter chooses the converter; the wire contract test pins absent versus null). MappedLevelDto gains LevelDefaultsDto? Defaults and string? DefaultsVersion (null in this step). The PUT body: public sealed record LevelDefaultsSaveDto(... same five optional members ..., string? Version, bool StartUpdates). The PUT action itself comes in the implementation phase; the wire contract names the route by its URL, so no controller stub is needed.
6. Frontend: models/Mapping/ConnectionMapping.ts gains optional schema members defaults and defaultsVersion; IConnectionMappingService gains saveLevelDefaults(connectionId: number, level: number, defaults: ILevelDefaultsEdit, version: string, startUpdates: boolean): Promise<void> (body throws new Error("not built")); pages/Settings/Organization/levelDefaultsEdit.ts exports type ILevelDefaultsEdit and function rowsOfLevel(defaults) returning []; pages/Settings/Organization/LevelDefaultsBlock.tsx exports LevelDefaultsBlock(props: { connectionId: number; level: IMappedLevel; version: string }) returning null.
```

##### Constraints

None.

##### Reuse

ConnectionMappingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

LevelDefaultsDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDefaultsDto\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

FetchShapeWatch

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/FetchShapeWatch\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

ILevelDefaultsAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsEdit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsEdit\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultsWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsWriteOutcome\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

ConnectionMappingLevels

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

levelDefaultsEdit

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.ts\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

examine

\.nwave\/examine\.json\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

level\-defaults\-edit\-show

Scripts\/examine\/level\-defaults\-edit\-show\.cs\:1

CreateNew

```text
no existing owner of this responsibility (shared reuse analysis); created here
```

LevelDefaultValue

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultValue\.cs\:1

CreateNew

```text
new closed type of the Set port; no existing owner
```

LevelDefaultRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultRefusal\.cs\:1

CreateNew

```text
new closed type of the Set port; no existing owner
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDefaultsDto\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/FetchShapeWatch\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/ILevelDefaultsAdministration\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsEdit\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsWriteOutcome\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.ts\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

examine\-probe

\.nwave\/examine\.json\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

examine\-probe

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

examine\-probe

Scripts\/examine\/level\-defaults\-edit\-show\.cs\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultValue\.cs\:1

Changed

```text
new public type
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultRefusal\.cs\:1

Changed

```text
new public type
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
ILevelDefaultsAdministration.Set behind PUT connection-mappings/{c}/levels/{l}/defaults; IConnectionSaveService for fields in use
```

###### Driven ports

```text
IConnectionStore and IConnectionReader
```

```text
IOrganisationStructureStore
```

```text
API -> OrganisationSetup Application -> Domain and Contracts -> Models; Models name no module
```

###### Failures

####### B1

```text
connection missing
```

Refusal

```text
404, nothing written
```

####### B2

```text
level missing
```

Refusal

```text
404, nothing written
```

####### B3

```text
setting not offered, unsupported by tracker, field unknown, parent list refused
```

Refusal

```text
400 listing every refusal, nothing written
```

####### B4

```text
stale version
```

Refusal

```text
409 Someone changed this meanwhile; row kept
```

####### B5

```text
saved, refetch could not be published
```

Indeterminate

```text
204, logged; units update on schedule
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
A refused or stale Set leaves every level row, kind column and unit untouched and publishes nothing; every independent refusal is reported in one answer.
```

Invariant

Application

LevelDefaultsAdministrationService

###### Treatment

Finite

###### Cases

```text
three independent defects in one edit -> three refusals
```

```text
stale version -> ChangedMeanwhile, row unchanged
```

```text
level 3 sent a Dependency field -> NotOfferedOnLevel
```

```text
closed finite domain of cases; examples at the application-service port cover each
```

###### Evidence

None.

###### L2

```text
A Set publishes ConnectionFetchShapeChanged with exactly the units whose FetchFingerprint moved, only those on that level that follow.
```

Invariant

Application

FetchShapeWatch

###### Treatment

Finite

###### Cases

```text
two followers and one owner on the level: the two
```

```text
edit equal to current: none published
```

```text
closed finite domain of cases; examples at the application-service port cover each
```

###### Evidence

None.

###### L3

```text
A field any level's default names cannot be removed from the connection; the refusal names the level.
```

Invariant

Application

ConnectionSaveService

###### Treatment

Finite

###### Cases

```text
field used by level 3's Estimation default
```

```text
closed finite domain of cases; examples at the application-service port cover each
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
admin edits a level default
```

PublicReachability

Pass

DesignedNotBuilt

```text
PUT -> ILevelDefaultsAdministration.Set -> rows -> units
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

###### T7

```text
GET connection-mappings answers defaults (absent when not offered, null when unset) and defaultsVersion; PUT defaults 204/400/404/409 with JSON names
```

connection\-mappings wire

ConnectionMappingsController

Lighthouse\.Frontend ConnectionMappingService and lighthouse\-clients

```text
status, JSON member names and absence
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingWireContractTest
```

### S3

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/ParentSourcesSetting\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ConnectionDefaultFieldSelect\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Extend

None.

docs\/settings\/usagedata\.md

Extend

```text
event 25 row says a level default
```

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/AdvancedInputs\.parentSources\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Common/AdvancedInputs src/components/Common/Connection src/components/Common/ConnectionDefault
pnpm --dir Lighthouse.Frontend build
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

None.

None.

#### Public oracle

```text
Render the connection page of a Jira connection and a unit Settings tab whose unit follows its level's Parent sources, Estimation and (level 2) field defaults.
```

```text
No defaults box on the connection page, a link Mapping and level defaults: Organization > Connection mapping to /settings/organization/connection-mapping?connection=<id>; the unit's radio reads Level default: <value> for each setting, never Connection default; event 25 is no longer sent by the connection page.
```

```text
box still rendered, old wording on any of the settings, event 25 sent twice
```

##### Promises

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

Parent sources were saved with several entries

docs\/settings\/usagedata\.md\:70

Extend

```text
event 25 row names a level default; prose, verified by review
```

ConnectionDefaultFieldSelect

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ConnectionDefaultFieldSelect\.tsx\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

ParentSourcesSetting

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/ParentSourcesSetting\.tsx\:1

Extend

```text
existing owner, extended for level-keyed defaults
```

EditConnectionPage

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:55

Extend

```text
event 25 call leaves the connection page
```

##### Impact

prose

docs\/settings\/usagedata\.md\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ConnectionDefaultFieldSelect\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/ParentSourcesSetting\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

frontend

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:1

Changed

```text
target of this slice; consumers in the shared impact closure
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Each touched frontend file holds one component; S3 removes a section and changes copy
```

contract_tests

```text
No wire change in S3; frontend and backend ship together
```

##### Boundaries

```text
unit settings answer and connection page in the frontend
```

###### Driven ports

```text
IConnectionStore and IConnectionReader
```

```text
IOrganisationStructureStore
```

```text
API -> OrganisationSetup Application -> Domain and Contracts -> Models; Models name no module
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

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
unit tab says Level default
```

PublicReachability

Pass

DesignedNotBuilt

```text
unit settings answer *DefaultName -> radio label
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
