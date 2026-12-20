# Architecture brief: epic\-6455\-e\-every\-tracker\-and\-client

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
LevelReach (new, Modules/TrackerIntegration/Contracts/LevelReach.cs) is the one owner of which places a tracker fills: an abstract sealed-hierarchy record with two cases, Every and UpTo(LevelPosition Highest), the question bool Fills(LevelPosition) and the table static LevelReach For(WorkTrackingSystems): ServiceNow UpTo(LevelPosition.Leaf), Linear UpTo(LevelPosition.RightAboveTheLeaf), Jira, Azure DevOps and CSV Every. The separate FillableLevels class of the DESIGN note is folded into LevelReach.For: one published shape, and a static behaviour class would count as a behaviour type for the context contracts check. Nobody compares a place number; Fills uses LevelPosition comparison. LevelReach is listed in ContextContractsMembership.PublishedInPlace as a TrackerIntegration seed.
```

#### D2

```text
LevelsInReach (new Application type, Modules/OrganisationSetup/Application/Mapping/LevelsInReach.cs) is the one owner of which held levels a connection's tracker can fill. It holds the held levels in place order and the tracker's LevelReach; LevelsInReach.Of(OrganisationStructure?, WorkTrackingSystems) builds it, reading each level's place through OrganisationStructureQuery.ViewOf (extracted, the one level-to-LevelView mapping). It answers Levels() (filled held levels, leaf first), Holds, Fills, HighestLevel (the singular unit word of the highest filled level, for the refusal), CreateDefaultsOf(connection) and Swept(mapping) (drops rows on held levels the tracker cannot fill; a row on a level no longer held stays). Before the upgrade it uses OrganisationStructure.Seed with the leaf level and the level above. The set-up Domain reaches no published contract and only listed types read a level's place, so this policy, which needs LevelReach and LevelPosition, lives in Application, not on OrganisationStructure.
```

#### D3

```text
ConnectionMapping gains ConnectionMapping OnlyOn(IReadOnlyCollection<LevelId> levels), which drops the rows of every other level; it knows nothing of trackers. Create defaults go through LevelsInReach.CreateDefaultsOf (ConnectionMappingStore.CreateDefaultsOf and OrganisationStructureMigrationPlan), so a new ServiceNow connection stores no row above the leaf level; the sweep deletes through IConnectionMappingStore.DeleteRowsOutside(LevelsInReach.Swept(mapping)).
```

#### D4

```text
Wire: WorkTrackingSystemConnectionDto and WorkTrackingSystemConnectionSummaryDto gain highestFillablePlace (int, nullable): UpTo(h) answers h.Place, Every answers null. A plain place number as levels travel; additive, old clients ignore it. The frontend model IWorkTrackingSystemConnection gains highestFillablePlace?: number | null.
```

#### D5

```text
Checkers: the sweep and refusal state claim (no stored row on a held level its connection cannot fill once the sweep has run after the last level move) is a Quint model, checked exhaustively with quint verify --backend=tlc and mutant-tested with quint run; the Apalache backend did not finish within the shell limit, so TLC is the backend. LevelReach.Fills, LevelsInReach.Levels, LevelsInReach.Swept, ConnectionMapping.OnlyOn and the sweep idempotence are pure functions over a finite domain: checked by finite example tables in the default suite, no Agda proof (no type-level claim; C# centralises construction but proves no predicate).
```

#### D6

```text
Carriers: decisions LevelReach (TrackerIntegration Contracts), LevelsInReach (OrganisationSetup Application.Mapping) and ConnectionMapping.OnlyOn (OrganisationSetup Domain); effects ConnectionMappingSweep (OrganisationSetup Application.Mapping, deletes rows through IConnectionMappingStore.DeleteRowsOutside); errors MappingWriteOutcome.LevelNotFilledByConnector and UnitSaveOutcome.LevelNotFilledByConnection; no per-process state.
```

#### D7

```text
Layers. Domain: states are held levels with places and per-connection rows; operations OnlyOn, AddLevelAbove/AddLevelOnTop/RemoveLevelAbove (unchanged). Application: LevelsInReach answers Fills, Levels, Swept and CreateDefaultsOf; Read lists only fillable levels; Add/Remove refuse in order connection missing, connector uses no item types, level not held, level not filled; Copy copies only fillable levels; unit create and save refuse an unfillable level; the sweep runs at start-up and after each level add or remove. Adapter: two new wire refusal codes and one additive DTO field. Infrastructure: rows are deleted in the existing mapping table, no migration; a crash between a level move and its sweep is repaired by the next start-up sweep.
```

### Constraints

#### K1

```text
DL13: no code, screen or test branches on a level number or id; place rules go through LevelPosition (backend) and the level ordinal compared with highestFillablePlace in one frontend function.
```

#### K2

```text
Bounds: LevelPosition place is an integer of 1 or more (LevelPosition.At refuses less); highestFillablePlace is null or an integer of 1 or more; the number of levels has no bound from this feature (LevelAllowance unchanged).
```

#### K3

```text
DL29: adding a level never consults LevelReach and is never refused for reach. DL30: the sweep deletes silently, no log line, no upgrade note. DE2: no handling, marker or test for a unit already on a level its connection cannot fill. No EF migration, no usage-data event.
```

#### K4

```text
DL28 (maintainer): Linear stays at two levels, ServiceNow at one; connectors declare the levels they fill (ServiceNow 1, Linear 2, Jira, ADO and CSV any).
```

#### K5

```text
DL29 (maintainer): adding a level stays allowed when no connection can fill it; no blocking.
```

#### K6

```text
DL30 (maintainer): mappings already stored on levels a connection cannot fill are deleted silently (no log line, no upgrade note).
```

#### K7

```text
DE1 (maintainer 2026-12-19): sketches K1-K3 in feature-delta.md section 4 accepted as sketched; K4 (edit form picker) has no '(cannot fill this level)' marker.
```

#### K8

```text
DE2 (maintainer): a unit already on a level its connection cannot fill is not a use case (levels above 2 are not released yet): no handling, no marker, no test.
```

#### K9

```text
DE3 (maintainer): level-3 reports labelled Portfolio in the clients stay until Epic 6749; no client or backend change.
```

#### K10

```text
DE4 (maintainer): when the connection list fails to load, the create form shows the existing wizard error alert 'Could not load the connections. Reload the page to try again.'
```

#### K11

```text
DE5 (maintainer): rigor E1 thorough (opus crafts, sonnet reviews); E2 and E3 standard (sonnet crafts, haiku reviews).
```

#### K12

```text
DE6 (maintainer): no CI test-timings costs for the host test classes; skip that step.
```

#### K13

```text
DL13 (maintainer, standing): no code, screen or test branches on a level number or id; a rule tied to a place asks through LevelPosition. A level travels on the wire as its plain place number (DO5).
```

#### K14

```text
DEVOPS: no usage-data event (narrows choices, adds no action); no EF migration; the sweep is an idempotent start-up step.
```

### Reuse

None.

### Impact

None.

### Agreement

connection DTOs field highestFillablePlace

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:106

Producer

Migrated

```text
adds the nullable field beside supportedDefaults
```

connection DTOs field highestFillablePlace

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionSummaryDto\.cs\:35

Producer

Migrated

```text
same field on the summary
```

connection DTOs field highestFillablePlace

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:132

Consumer

Migrated

```text
reads it to filter connections per level
```

connection DTOs field highestFillablePlace

lighthouse\-clients\/packages\/client\/src

Consumer

UnchangedCompatible

```text
additive field, the client parsers ignore unknown fields (E4 checked)
```

### Not applicable

contract_tests

```text
no party changes apart for a changed field: the frontend ships in the same deployable, and the clients only gain an ignored additive field; the new refusal codes are pinned by the existing wire contract tests in the slices
```

### Boundaries

```text
IConnectionMappingAdministration (Read, Add, Remove, Copy, CopyPreview), ILevelAdministration (AddLevelAbove, AddLevelOnTop, RemoveLevelAbove), IUnitLifecycle (CreateTeam, CreateUpperUnit) and IUnitSettings (SaveTeam, SavePortfolio), and the start-up ISeeder OrganisationStructureMigrator
```

#### Driven ports

```text
IConnectionMappingStore
```

```text
IOrganisationStructureStore
```

```text
IConnectionReader
```

```text
API -> OrganisationSetup Application -> OrganisationSetup Domain -> TrackerIntegration Contracts (LevelReach) and OrganisationSetup Contracts (LevelPosition); TrackerIntegration never references OrganisationSetup beyond its Contracts
```

#### Failures

##### B1

```text
mapping add or remove on a level the connection reach does not fill
```

Refusal

```text
MappingWriteOutcome.LevelNotFilledByConnector, wire code level-not-filled-by-connector
```

##### B2

```text
unit create or connection change to a connection that cannot fill the unit level
```

Refusal

```text
UnitSaveOutcome.LevelNotFilledByConnection, wire code level-not-filled-by-connection
```

##### B3

```text
the connection list of the create form cannot be loaded
```

Indeterminate

```text
wizard error alert: Could not load the connections. Reload the page to try again.
```

### Observations

```text
Levels the mapping read lists for a connection
```

list of level ids in place order

```text
a row deleted by the sweep from a row never stored
```

```text
Outcome of a mapping write or a unit create or save
```

MappingWriteOutcome or UnitSaveOutcome case with its words

```text
which earlier refusal would also apply once the first in order answers
```

### Equality

mapping read

```text
two mappings are equal when the read lists the same levels with the same types on each
```

### Constructors

LevelReach\.For

LevelReach For\(WorkTrackingSystems tracker\)

LevelReach\.UpTo

LevelReach\.UpTo\(LevelPosition highest\)

### Laws

#### L1

```text
Every fills every place; UpTo(h) fills place p exactly when p is not above h.
```

Algebraic

Domain

LevelReach

##### Treatment

Finite

###### Cases

```text
ServiceNow fills place 1 not 2
```

```text
Linear fills places 1 and 2, not 3
```

```text
Jira, Azure DevOps and CSV fill places 1, 2, 3 and 10
```

```text
closed domain: five trackers and places 1 to a few; an exhaustive table covers every tracker
```

##### Evidence

None.

#### L2

```text
The sweep is idempotent: sweeping a swept mapping deletes nothing more.
```

Algebraic

Domain

ConnectionMapping

##### Treatment

Finite

###### Cases

```text
Linear mapping with rows on places 1, 2, 3 swept twice keeps places 1 and 2
```

```text
Jira mapping swept keeps every row
```

```text
closed domain: five trackers and places 1 to a few; an exhaustive table covers every tracker
```

##### Evidence

None.

#### L3

```text
Once the sweep has run after the last level add or remove, no stored mapping row sits on a held level its connection cannot fill.
```

Invariant

Application

ConnectionMappingSweep

##### Treatment

Finite

###### Cases

```text
upgrade: ServiceNow row on place 2 is gone after start-up
```

```text
level added right above the leaf: Linear row that moved to place 3 is gone
```

```text
the state space is checked exhaustively by the model; the port test pins the two entry points
```

##### Evidence

docs\/feature\/epic\-6455\-e\-every\-tracker\-and\-client\/models\/connection\_mapping\_reach\.qnt

#### L4

```text
Create defaults store rows only on levels the connection reach fills.
```

Invariant

Domain

ConnectionMapping

##### Treatment

Finite

###### Cases

```text
new ServiceNow connection: leaf row only
```

```text
new Jira connection: leaf and level above
```

```text
closed domain: five trackers and places 1 to a few; an exhaustive table covers every tracker
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
A mapping write or unit create or save on a level the connection cannot fill is refused before anything is written
```

```text
a unit set up on a level its tracker cannot fill reads wrong or no items
```

LevelReach

```text
connection id, level id
```

LevelReach\.For

ConnectionMappingAdministrationService\.RefusalOf\, UnitItemTypes\.Resolved

```text
refusal outcome naming the tracker and the highest level it fills
```

```text
direct database writes and an older release rolled back to; the start-up sweep removes their rows
```

### States

Admitted

```text
row on a held level the connection reach fills
```

None.

Excluded

```text
row on a held level the reach does not fill, after the sweep has run since the last level move
```

None.

Unknown

```text
unit already on a level its connection cannot fill (DE2: not a use case)
```

maintainer

### Models

Quint

docs\/feature\/epic\-6455\-e\-every\-tracker\-and\-client\/models\/connection\_mapping\_reach\.qnt

##### Properties

noUnfillableRowAtRest

Invariant

```text
not sweepPending implies every row on a held level is fillable
```

ConnectionMappingSweep\.Run

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingSweep\.cs

##### Atoms

State

rows

ConnectionLevelMappingRecord

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionLevelMappingRecord\.cs

None.

State

places

Level\.Ordinal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/Level\.cs

None.

Action

sweep

ConnectionMappingSweep\.Run

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingSweep\.cs

None.

Action

adminAdd

ConnectionMappingAdministrationService\.Add

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

None.

Action

addLevelAbove

LevelAdministrationService\.AddLevelAbove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

None.

Action

createDefaults

ConnectionMapping\.WithCreateDefaults

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

None.

##### Assumptions

```text
two connections plus Jira, three level ids, one added level
```

##### Mutants

###### N1

```text
sweep keeps every row
```

###### Kills

None.

###### N2

```text
adding a level above the leaf does not schedule the sweep
```

###### Kills

None.

###### N3

```text
admin add without the reach refusal
```

###### Kills

None.

### Closure

```text
no unfillable row at rest
```

Safety

Pass

DesignedNotBuilt

```text
quint verify --backend=tlc: complete search, no violation; three mutants each violate the invariant under quint run
```

##### Evidence

docs\/feature\/epic\-6455\-e\-every\-tracker\-and\-client\/models\/connection\_mapping\_reach\.qnt

```text
a valid mapping and unit on every level
```

Inhabitation

Pass

DesignedNotBuilt

```text
Jira, Azure DevOps and CSV have LevelReach.Every, so every held level has a connection that can fill it when one is configured; every tracker fills the leaf
```

##### Evidence

None.

```text
reach reaches the screens
```

PublicReachability

Pass

DesignedNotBuilt

```text
LevelReach.For -> LevelsInReach.Of(structure, tracker).Levels -> ConnectionMappingAdministrationService.Read -> GET api/v1/connection-mappings/{id}; LevelReach -> connection DTO highestFillablePlace -> useCreateWizard and EditUpperUnit
```

##### Evidence

None.

```text
sweep completes
```

Liveness

Pass

DesignedNotBuilt

```text
no liveness claim: the sweep is a synchronous call inside the start-up seeder and inside the level add or remove request; no scheduler or fairness is involved, and a crash before it is repaired by the next start-up
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
assumption negated: the process survives between a level move and its sweep
```

```text
the read lists only fillable levels
```

```text
unfillable rows stay stored until the next start-up
```

```text
an unfillable level shown or written
```

```text
stored rows until restart, invisible and unwritable
```

S1

#### Y2

Bypass

```text
direct database writes or a rollback to an older release that writes level-2 defaults
```

```text
read filter and write refusal
```

```text
rows reappear until the next start-up
```

```text
a refusal skipped
```

```text
start-up sweep removes them
```

S1

#### Y3

Stressor

```text
assumption negated: no admin writes while the sweep runs
```

```text
mapping concurrency token
```

```text
the admin write answers ChangedMeanwhile
```

```text
a row written on an unfillable level
```

```text
none: the write is refused for reach before it reaches the store
```

S1

#### Y4

SinglePointOfFailure

```text
LevelReach.For table
```

```text
one owner for every reach answer
```

```text
none
```

```text
a second per-tracker reach rule elsewhere
```

```text
a wrong table entry is wrong everywhere; pinned by the finite law table
```

S1

#### Y5

Stressor

```text
second set, walkthrough: a level removed so Linear rows on place 3 move to place 2
```

```text
rows already deleted stay deleted
```

```text
Linear shows place 2 with no types until mapped again
```

```text
deleted rows restored
```

```text
none
```

S1

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingSweep\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureMigrationPlan\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionSummaryDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
LevelReach is published in TrackerIntegration Contracts and reached by OrganisationSetup
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
glossary term level reach and the conformist edge; prose, verified by review
```

ARCHITECTURE\.md

Extend

```text
section 4 edge; prose, verified by review
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs

Extend

```text
ViewOf extracted so LevelsInReach reads each level's place the way the structure query does
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionsFillOnlyTheirLevelsTest|FullyQualifiedName~ConnectionMappingWireContractTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

None.

None.

#### Public oracle

```text
On the ServicePortHarness with three levels, connections Jira, Linear and ServiceNow: read each mapping through IConnectionMappingAdministration.Read; add a type on place 3 to the Linear connection and on place 2 to the ServiceNow connection; copy a Jira mapping onto a second Jira; create a new ServiceNow connection and read it; seed a ServiceNow row on place 2 and a Linear row on place 3, run the start-up seeder; add a level right above the leaf and read the Linear mapping; one wire row posts the refused add over HTTP.
```

```text
ServiceNow read lists the leaf level only, Linear the first two, Jira all three; both adds answer LevelNotFilledByConnector whose words name the tracker and its highest level (wire code level-not-filled-by-connector); the new ServiceNow connection stores only the leaf row; after start-up the seeded rows are gone and after the level add the Linear row now on place 3 is gone; adding the level itself is not refused.
```

```text
a read that lists every held level, a write accepted on an unfillable level, a ServiceNow default row on place 2, or a seeded row still stored after the seeder fails the oracle
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
Open refactor items for the S1 wrap-up, behavior unchanged. R1: ConnectionMappingStore builds its own OrganisationStructureStore with new on the same context, a hidden dependency on a sibling adapter that bypasses composition and test doubles; take IOrganisationStructureStore through the constructor instead (both are scoped on the one LighthouseAppContext in OrganisationSetupModule), and keep LevelsInReach.CreateDefaultsOf as the one place create defaults are narrowed. R2: ConnectionMappingAdministrationService.LevelsHeldBy (its null case lists the leaf level and the level above) repeats what LevelsInReach.Of decides before the upgrade, and Holds loads the structure a second time; let the refusal and the read ask LevelsInReach.Holds on the one loaded structure and delete LevelsHeldBy and Holds, so one type owns the levels before the upgrade.
```

##### Constraints

None.

##### Reuse

LevelReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/SupportedConnectionDefaults\.cs\:16

CreateNew

```text
SupportedConnectionDefaults is the per-tracker capability precedent but answers settings, not places; no owner answers which places a tracker fills
```

LevelPosition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs\:8

Reuse

```text
the only way to ask about a place
```

ConnectionMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:31

Extend

```text
owns rows per level; gains OnlyOn used by create defaults and the sweep
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:280

Extend

```text
RefusalOf, MappedLevelsOf and Copy already own read and write of mappings
```

ConnectionMappingSweep

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:20

CreateNew

```text
the migrator runs once per start and the level service per request; neither owns deleting rows by reach, and both must call one owner
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:62

Extend

```text
calls the sweep after a successful add or remove
```

LevelReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs\:1

CreateNew

```text
no owner answers which places a tracker fills; SupportedConnectionDefaults answers settings only
```

ConnectionMappingSweep

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingSweep\.cs\:1

CreateNew

```text
one owner of deleting rows by reach, called by the start-up seeder and the level service
```

MappingWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Extend

```text
gains LevelNotFilledByConnector
```

IConnectionMappingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs\:1

Extend

```text
gains the row deletion the sweep needs
```

ConnectionMappingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:1

Extend

```text
implements the deletion; CreateDefaultsOf keeps only fillable levels
```

OrganisationStructureMigrationPlan

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureMigrationPlan\.cs\:1

Extend

```text
upgrade plan keeps create defaults only on fillable levels
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
registers the sweep
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Extend

```text
answers the new outcome
```

MappingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:1

Extend

```text
gains the level-not-filled-by-connector refusal with WHAT/WHY/HOW words
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:1

Extend

```text
gains highestFillablePlace beside supportedDefaults
```

WorkTrackingSystemConnectionSummaryDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionSummaryDto\.cs\:1

Extend

```text
gains highestFillablePlace
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Extend

```text
lists LevelReach as published in place
```

Tracker integration

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
the context map owns glossary terms and edges; gains level reach and the conformist edge
```

Tracker integration

ARCHITECTURE\.md\:1

Extend

```text
section 4 mirrors the ADR-270 edges
```

LevelsInReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:15

CreateNew

```text
No owner can hold it: OrganisationStructure (Domain) may reach no published contract and may not read places, LevelReach (TrackerIntegration Contracts) knows no held levels, and the services would each decide it again; one Application value owns filled levels, the refusal word, create defaults and the swept mapping
```

ViewOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:34

Extend

```text
OrganisationStructureQuery already maps a Level to the LevelView whose Position is the listed way to read a place; ViewOf extracted rather than copied
```

##### Impact

wire DTO

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:106

Changed

```text
additive highestFillablePlace
```

wire DTO

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionSummaryDto\.cs\:35

Changed

```text
additive highestFillablePlace
```

wire refusal

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:100

Changed

```text
answers the new outcome with code level-not-filled-by-connector
```

store port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs\:1

Changed

```text
gains the row deletion the sweep needs; ConnectionMappingStore implements it
```

start\-up step

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:28

Changed

```text
runs the sweep on every start, idempotent
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
registers ConnectionMappingSweep
```

frontend screen

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:26

UnchangedCompatible

```text
renders the levels the read returns; the narrower read needs no frontend change
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:114

Changed

```text
lists LevelReach as published in place
```

published contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs\:1

Changed

```text
new published shape
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingSweep\.cs\:1

Changed

```text
new; consumers OrganisationStructureMigrator and LevelAdministrationService
```

domain aggregate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:1

Changed

```text
gains OnlyOn; WithCreateDefaults callers apply it
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Changed

```text
read filter, refusal, copy limited
```

outcome sum type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Changed

```text
new case; the controller switch handles it
```

store adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:1

Changed

```text
deletion and filtered create defaults
```

upgrade plan

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureMigrationPlan\.cs\:1

Changed

```text
filtered create defaults
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
calls the sweep after add or remove
```

wire refusal helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:1

Changed

```text
new refusal
```

docs

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
glossary and edge
```

docs

ARCHITECTURE\.md\:1

Changed

```text
edge
```

application policy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:15

Changed

```text
new; consumed by ConnectionMappingAdministrationService, ConnectionMappingSweep, ConnectionMappingStore.CreateDefaultsOf and OrganisationStructureMigrationPlan
```

application query

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:34

Changed

```text
ViewOf extracted as a public static; Read output unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
per file: LevelReach.cs, ConnectionMappingSweep.cs and LevelsInReach.cs new; ConnectionMapping.cs, ConnectionMappingAdministrationService.cs, IConnectionMappingStore.cs, ConnectionMappingStore.cs, OrganisationStructureMigrationPlan.cs, OrganisationStructureQuery.cs, OrganisationStructureMigrator.cs, LevelAdministrationService.cs, OrganisationSetupModule.cs, ConnectionMappingsController.cs, MappingRefusals.cs and both connection DTO files each hold one type; MappingWriteOutcome.cs is one sum type with its variants (sum-type). No touched type is named Team or Portfolio.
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

None.

##### Risks

###### Y6

Stressor

```text
assumption negated: no mapping write is in flight while the sweep deletes rows with one bulk delete outside the change tracker
```

```text
no stored row on a held level its connection cannot fill after the sweep; the mapping write either keeps the rows it read or is refused
```

```text
an in-flight unit save or mapping write that confirmed or changes a swept row fails as a concurrency conflict and is retried by the user
```

```text
a write that silently stores a row on a level its connection cannot fill
```

```text
a write that leaves the swept row untouched writes nothing back for it; the next sweep (next start or level move) removes any row an older release left
```

ConnectionMappingSweep

##### Architectural tests

###### T1

```text
LevelReach is a published shape of TrackerIntegration Contracts, reached by OrganisationSetup only through Contracts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~ContextContractsArchUnitTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Frontend\/src\/models\/WorkTracking\/levelReach\.ts

Create

```text
one owner of fillsLevel(connection, ordinal) and the empty-list sentence built from highestFillablePlace and level words
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitItemTypes\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSaveOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitCollectionEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsTakeOnlyConnectionsThatFillTheirLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitsTakeOnlyConnectionsThatFillTheirLevelTest
pnpm --dir Lighthouse.Frontend exec vitest run src/hooks/useCreateWizard.test.ts src/pages/Portfolios/Edit/EditUpperUnit.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.test\.ts

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

None.

None.

#### Public oracle

```text
Backend, on the ServicePortHarness with three levels: create an upper unit on place 3 with a Linear connection through IUnitLifecycle.CreateUpperUnit, and change a place-3 Jira unit to the ServiceNow connection through IUnitSettings.SavePortfolio. Frontend: render the create wizard for place 3 and the upper unit edit form with connections Jira, Linear, ServiceNow; then with only Linear and ServiceNow; then with a failing connection load.
```

```text
Both server calls answer LevelNotFilledByConnection and nothing is saved; the same calls with Jira succeed. The form lists Jira only; with no fillable connection it says no connection can fill the level, names what each configured tracker fills in the level words, and points to Settings > Connections; a failed load shows Could not load the connections. Reload the page to try again.
```

```text
a Linear or ServiceNow connection offered or accepted on place 3, an empty list on load failure, or a hard-coded tracker list in the empty text fails the oracle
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

UnitSaveOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSaveOutcome\.cs\:5

Extend

```text
gains LevelNotFilledByConnection beside ItemTypeNotMapped
```

useCreateWizard

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:151

Extend

```text
already loads connections; filters by the level ordinal and keeps a load-failure state
```

CreateWizardShell

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:214

Extend

```text
its connection list and existing error alert carry K2, K3 and the load failure
```

fillsLevel

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:132

CreateNew

```text
no frontend owner of the place rule exists; one function keeps the comparison out of the screens
```

UnitItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:8

Extend

```text
Resolved is the one surface every unit create, save and validate passes, with the unit connection and level at hand; it refuses an unfillable level first
```

fillsLevel

Lighthouse\.Frontend\/src\/models\/WorkTracking\/levelReach\.ts\:1

CreateNew

```text
no frontend owner of the place rule or the empty-list sentence exists
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:1

Extend

```text
its getConnections feeds the connection picker; filtered by the unit level ordinal
```

IUnitItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitItemTypes\.cs\:1

Extend

```text
answers UnitSaveOutcome? so the new refusal travels
```

UnitLifecycleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:1

Extend

```text
passes the widened refusal through
```

UnitRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs\:1

Extend

```text
gains the level-not-filled-by-connection refusal
```

LeafUnitCollectionEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitCollectionEndpoints\.cs\:1

Extend

```text
answers the new unit refusal
```

LeafUnitEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitEndpoints\.cs\:1

Extend

```text
answers the new unit refusal
```

UpperUnitCollectionEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:1

Extend

```text
answers the new unit refusal
```

UpperUnitEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:1

Extend

```text
answers the new unit refusal
```

##### Impact

port signature

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitItemTypes\.cs\:15

Changed

```text
NarrowToItsLevel and Validate answer UnitSaveOutcome? so the new refusal travels; callers UnitLifecycleService and UnitSettingsService pass it through
```

wire refusal

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs\:8

Changed

```text
new code level-not-filled-by-connection, answered by the four unit endpoints
```

settings save

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:69

UnchangedCompatible

```text
returns whatever NarrowToItsLevel refuses
```

leaf unit edit form

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:1

UnchangedCompatible

```text
every tracker fills the leaf level, so its picker needs no filter
```

frontend model

Lighthouse\.Frontend\/src\/models\/WorkTracking\/levelReach\.ts\:1

Changed

```text
new
```

frontend model

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:1

Changed

```text
gains highestFillablePlace
```

frontend hook

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:1

Changed

```text
filters connections and keeps a load-failure state
```

frontend component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:1

Changed

```text
empty-list text and load-failure alert
```

frontend page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:1

Changed

```text
picker filtered
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:1

Changed

```text
refuses an unfillable level before narrowing
```

outcome sum type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSaveOutcome\.cs\:1

Changed

```text
new case
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:1

Changed

```text
passes the refusal through
```

wire endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitCollectionEndpoints\.cs\:1

Changed

```text
answers the new refusal
```

wire endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitEndpoints\.cs\:1

Changed

```text
answers the new refusal
```

wire endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:1

Changed

```text
answers the new refusal
```

wire endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:1

Changed

```text
answers the new refusal
```

##### Agreement

None.

##### Not applicable

architectural_tests

```text
no new module edge: OrganisationSetup Application already reads TrackerIntegration Contracts; the S1 membership test covers LevelReach
```

prefactoring

```text
per file: levelReach.ts new; UnitItemTypes.cs, IUnitItemTypes.cs, UnitLifecycleService.cs, UnitRefusals.cs, the four unit endpoint files, WorkTrackingSystemConnection.ts, useCreateWizard.ts, CreateWizardShell.tsx and EditUpperUnit.tsx each hold one main type or component; UnitSaveOutcome.cs is one sum type with its variants (sum-type). The touched names are already leaf/upper names.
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

###### L5

```text
A unit create or save is refused exactly when its connection reach does not fill the unit level.
```

Invariant

Application

UnitItemTypes

###### Treatment

Finite

###### Cases

```text
Linear connection, unit on place 3: refused
```

```text
Linear connection, unit on place 2: saved
```

```text
Jira connection, unit on place 3: saved
```

```text
closed domain: five trackers and places 1 to a few; an exhaustive table covers every tracker
```

###### Evidence

None.

###### L6

```text
The create form lists a connection exactly when its highestFillablePlace is null or not below the level ordinal.
```

Invariant

Adapter

levelReach\.ts

###### Treatment

Finite

###### Cases

```text
place 3: Jira, ADO, CSV listed; ServiceNow and Linear not
```

```text
place 1: every connection listed
```

```text
closed domain: five trackers and places 1 to a few; an exhaustive table covers every tracker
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

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

docs\/concepts\/worktrackingsystems\/csv\.md

Extend

```text
rewritten for any number of levels in the seeded terms; prose, verified by review
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs

Extend

```text
moved down to unit level, no host, in its own test commit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
its CsvWorkTrackingConnectorTest line comes off
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~CsvItemsOnEveryLevelTest|FullyQualifiedName~CsvWorkTrackingConnectorTest|FullyQualifiedName~TestHostUseGuardTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On the ServicePortHarness with three levels and one CSV connection whose mapping lists a type per level, upload one file with Work Item, Feature and a third-level item rows linked by Parent Reference Id to a leaf unit, a place-2 unit and a place-3 unit, refresh them, and read the place-3 unit items with their children.
```

```text
The place-3 unit holds only the third-level rows; each lists its place-2 children by Parent Reference Id, and those children carry the Work Items of the leaf unit.
```

```text
a place-3 unit with no items, with rows of another level, or whose children do not roll up fails the oracle
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

CsvWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnector\.cs\:15

Reuse

```text
reads the rows a unit level maps on any level; code changes only if the oracle shows a gap
```

Parent Reference Id

docs\/concepts\/worktrackingsystems\/csv\.md\:1

Extend

```text
existing CSV page gains the levels section
```

CsvWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:1

Extend

```text
moved down, no host
```

HostUsersStillToMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Extend

```text
one line comes off
```

##### Impact

docs

docs\/concepts\/worktrackingsystems\/csv\.md\:73

Changed

```text
levels section rewritten
```

test class

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:1

Migrated

```text
host removed, rows at unit level
```

test guard list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Changed

```text
one line removed
```

##### Agreement

None.

##### Not applicable

agreement

```text
no shared contract changes: the CSV columns and the connector stay as they are
```

architectural_tests

```text
no production code expected; TestHostUseGuardTest already governs the host-user list
```

prefactoring

```text
per file: csv.md is prose; CsvWorkTrackingConnectorTest.cs and TestHostUseGuardTest.HostUsersStillToMove.cs each hold one type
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

###### L7

```text
A CSV unit on any level above the leaf reads the rows whose type its level maps, and the items of the level below roll up into the row their Parent Reference Id names.
```

Invariant

Adapter

CsvWorkTrackingConnector

###### Treatment

Finite

###### Cases

```text
three-level file: level-3 unit reads its rows and its level-2 children with their Work Items
```

```text
one example file with three levels exercises the join on every level; no place-specific code exists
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

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
