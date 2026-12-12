# Architecture brief: epic\-6455\-p\-preparation

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The design of the Epic is agreed: docs/feature/epic-6455-deeper-hierarchies/design/design.md, sections 2, 7, 8, 8a and 8b. This feature records its preparation and changes none of it, except where a slice decision says so.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
A level has a number: 1 for the Teams, 2 for the level above. One pair of methods translates between the number and the stored text key, and everything else asks it.
```
Governed slices: S1, S4

#### D3

```text
Checkers. The laws of Throughput: the Quint model models/throughput.qnt, and generated tests in C#. No model for the level numbers (a fixed table of two), for the settings reads of S3 (a read of one row, no protocol) and for the level of a stored row (a value set with its kind); none has shared state, a second step or a crash window, so examples and the migration test check them.
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
Expand-only migrations: columns are added and filled, none is dropped, renamed or made required without a default. Both copies of every duplicated setting stay written.
```
Governed slices: S3, S4

#### K2

```text
No test starts a web host or a container that does not start one today. New tests are unit tests, architecture rules or run on the in-process SQLite harness; S1 extends the host that LevelsWireContractTest already has.
```
Governed slices: S1, S2, S3, S4

#### K3

```text
Nothing a person sees changes, loading and failure looks included. No bound on the number of units, rows or Features is given or added.
```
Governed slices: S1, S2, S3, S4

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Every producer and consumer is in one deployable and one commit; the one wire contract that changes, the level number, is checked by the wire tests S1 changes. The CLI and MCP clients read no level address.
```

### Boundaries

```text
The HTTP API for S1; the application services, resolved without a web host, for S2 to S4
```

#### Driven ports

```text
EF Core on SQLite and Postgres
```

```text
API -> module Application and Contracts -> module Domain -> Models. Flow metrics never reaches Forecasting: it asks through ports in its own Contracts, which Forecasting answers.
```

#### Failures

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

#### C1

```text
A row that names a unit kind always carries the level number of that kind
```

```text
History, roles or logs of a unit are lost or go to another unit when units get their two-part key
```

The stored row types

```text
Any unit kind a row can hold
```

Setting the kind sets the level number\; the number has no public setter

The Units migration of the next feature

```text
The LevelId column of each table
```

```text
SQL that writes a row directly, and an older release running on the same database; the first does not exist for these tables, the second leaves the number empty or 0
```

### States

Admitted

```text
A permission or log row that names no unit, such as a System Admin or everyone signed in: it has no level number
```

Access

Excluded

```text
A row of a Team with level 2, or of a Portfolio with level 1
```

The stored row types

Unknown

```text
A row written by an older release after the upgrade: no level number, or 0 in the daily history
```

Slice A2\, whose migration fills it from the kind

### Models

None.

### Closure

```text
Level numbers
```

Safety

Pass

DesignedNotBuilt

```text
The word and any other number reach no level: the route takes a whole number only
```

##### Evidence

None.

```text
Level numbers
```

PublicReachability

Pass

DesignedNotBuilt

```text
HTTP route -> LevelId -> today's application services -> answer with the number
```

##### Evidence

None.

```text
Throughput
```

Safety

Pass

DesignedNotBuilt

```text
Immutable type; its laws are checked by the model and by generated tests
```

##### Evidence

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

```text
Throughput
```

Inhabitation

Pass

DesignedNotBuilt

```text
Finished items of a Team -> TeamMetricsService -> Throughput -> forecasts and charts
```

##### Evidence

None.

```text
Settings read from their owner
```

PublicReachability

Pass

DesignedNotBuilt

```text
Stored record -> its module's store -> controllers, metrics and forecasts
```

##### Evidence

None.

```text
Level of a stored row
```

Safety

Pass

DesignedNotBuilt

```text
The kind sets the number; the migration fills the rows that exist
```

##### Evidence

None.

```text
Every slice
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: no step must eventually happen; background work and its retries do not change
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
The assumption that nobody goes back a release is wrong: the previous release runs on the upgraded database
```

```text
It starts and saves, because only columns that may stay empty or have a default were added
```

```text
Rows it writes carry no level number, or 0; settings it saves are taken over at the next start, as today
```

```text
A failed insert, or a setting lost after coming back
```

```text
Rows without a level number
```

Slice A2

#### Y2

Stressor

```text
Second set, walked through: a Team with no settings record, an organization without the level above, a Team with nothing finished, a connection or unit deleted while its settings are open
```

```text
Each answers as today: the store copies the columns, level 2 is not found, the throughput is empty, 404
```

```text
Nothing new
```

```text
An error where there was an answer
```

```text
None
```

The slice that touches the read

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs

Extend

```text
The one translation between number and key
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

```text
Routes take the number; answers map to the DTOs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

```text
Routes take the number; answers map to the DTOs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs

Extend

```text
Data freshness by number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataFreshnessDto\.cs

Extend

```text
levelId is a number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitKeyDto\.cs

Extend

```text
level is a number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitReadingDto\.cs

Extend

```text
level is a number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappingCopyPreviewDto\.cs

Extend

```text
Every level is a number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs

Extend

```text
An unknown level answers 404 and names the number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDto\.cs

Create

```text
The level as the API answers it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs

Create

```text
The mapping as the API answers it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs

Create

```text
One level of a mapping as the API answers it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpgradeNotesDto\.cs

Create

```text
The notes as the API answers them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/NeedsItemTypesNoteDto\.cs

Create

```text
A unit line of the notes, with its level number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

Extend

```text
Pins the word; pins the number instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

Create

```text
The round trip of numbers and keys
```

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts

Extend

```text
The two named numbers
```

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts

Extend

```text
level is a number
```

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts

Extend

```text
level is a number
```

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts

Extend

```text
Only if its type changes
```

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts

Extend

```text
level is a number
```

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts

Extend

```text
level number instead of unitKind
```

Lighthouse\.Frontend\/src\/models\/AppSettings\/DataFreshness\.ts

Extend

```text
levelId is a number
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

```text
Addresses by number
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

```text
Addresses by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelWords\.ts

Extend

```text
Looks a level up by number; falls back on the terms while levels load
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

```text
Settings page by level number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.tsx

Extend

```text
Level by number
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx

Extend

```text
Level by number, named by its term
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx

Extend

```text
Types of its level by number
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.tsx

Extend

```text
Types of its level by number
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx

Extend

```text
Types of its level by number
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx

Extend

```text
Types of its level by number
```

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx

Extend

```text
Types of its level by number
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Answers with numbers
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.licenseCheck\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.licenseCheck\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelButton\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelDialog\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.fields\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts

Extend

```text
Set up with a word; set up with the number instead
```

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/connectionMappings\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/tests\/specs\/csv\/csv\.spec\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/tests\/specs\/screenshots\/Screenshots\.spec\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/tests\/specs\/settings\/PeriodicRefreshSettings\.spec\.ts

Extend

```text
Names a level; names its number
```

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts

Extend

```text
Names a level; names its number
```

docs\/settings\/refresh\.md

Extend

```text
Prose: a script names the level by its number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LevelsWireContractTest"
pnpm --dir Lighthouse.Frontend test src/services/Api/levelNumbers.test.ts
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LevelRemovedWireContractTest|FullyQualifiedName~ConnectionMappingWireContractTest|FullyQualifiedName~ConnectionMappingCopyWireContractTest|FullyQualifiedName~UpgradeNotesWireContractTest|FullyQualifiedName~TerminologyKeyOnLevelWireContractTest|FullyQualifiedName~LevelsControllerTest|FullyQualifiedName~LevelsControllerLevelAboveTest|FullyQualifiedName~ConnectionMappingsControllerTest|FullyQualifiedName~AppSettingsController|FullyQualifiedName~LevelIdTest"
```

#### Supports

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

None.

None.

#### Public oracle

```text
On a started installation: read the levels, a connection mapping and the data freshness; rename level 1, ask the readers of level 1, and ask each address for level 99 and for the word Team. In the app: read and write levels, mappings and data freshness through the API services.
```

```text
The answers say 1 and 2 and no word; level 1 is renamed and read; 99 and Team answer 404. The app accepts answers with numbers, refuses answers with words, and calls /levels/2, /connection-mappings/4/levels/1/types and the like.
```

```text
The word still answered or accepted; a word answering 200 or 500; level 99 answering 400 or an empty list
```

##### Promises

P1

P2

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
LevelId gets two methods: from a number (1 and 2 to their keys; any other number to a key no level has, so every not-found path of today answers) and to its number. Methods, not properties: a record prints its properties, and the tests use made-up keys.
```

```text
The API translates, nothing inside changes: the routes take {level:int}, the controllers hand the text key to today's ports, and answer types in API/DTO carry the number. LevelView, MappedLevel, the events, the free-tier check and the acceptance tests keep the text until A2.
```

```text
Answers that name a level: GET and POST levels (level), connection mapping (levels[].level), readers (level), copy preview (levels[].level, removed[].level, stopReading[].level, leftWithNone[].level), upgrade notes (needsItemTypes[].level, today unitKind) and data freshness (levelId). Requests: confirmedUnits[].level and data freshness levelId. Roles, reports and refresh logs name a unit kind, not a level, are released, and stay.
```

```text
{level:int} makes a word match no route, and an unmatched /api address answers 404. A level number nobody has answers 404 on every level address. The connection mapping addresses answer 400 for an unknown level today, so MappingRefusals.LevelNotFound becomes 404. Data freshness names the level in its body and keeps its 400.
```

```text
In the app UnitLevel becomes the two named numbers. While the levels load, useLevelWords shows the stored key as the word; with a number the reader would see "1", so it and the Refresh settings fall back on the Team and Portfolio terms instead.
```

##### Constraints

None.

##### Reuse

LevelId

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:5

Extend

```text
Owns what a level is called; the number is its other name
```

LevelView

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelView\.cs\:4

Reuse

```text
Read inside by the free-tier check, which compares the text; the API answers its own DTO
```

ILevelAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:3

Reuse

```text
Keeps taking the text key until A2, as IConnectionMappingAdministration does
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:17

Extend

```text
Routes take the number; answers map to the DTOs
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:16

Extend

```text
Routes take the number; answers map to the DTOs
```

AppSettingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs\:15

Extend

```text
Data freshness by number
```

DataFreshnessDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataFreshnessDto\.cs\:5

Extend

```text
levelId is a number
```

UnitKeyDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitKeyDto\.cs\:6

Extend

```text
level is a number
```

UnitReadingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitReadingDto\.cs\:5

Extend

```text
level is a number
```

MappingCopyPreviewDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappingCopyPreviewDto\.cs\:5

Extend

```text
Every level is a number
```

MappingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:6

Extend

```text
An unknown level answers 404 and names the number
```

LevelDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDto\.cs

CreateNew

```text
The level as the API answers it
```

ConnectionMappingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs

CreateNew

```text
The mapping as the API answers it
```

MappedLevelDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs

CreateNew

```text
One level of a mapping as the API answers it
```

UpgradeNotesDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpgradeNotesDto\.cs

CreateNew

```text
The notes as the API answers them
```

NeedsItemTypesNoteDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/NeedsItemTypesNoteDto\.cs

CreateNew

```text
A unit line of the notes, with its level number
```

LevelsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:16

Extend

```text
Pins the word; pins the number instead
```

LevelsControllerLevelAboveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs\:15

Extend

```text
Pins the word; pins the number instead
```

ConnectionMappingsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs\:17

Extend

```text
Pins the word; pins the number instead
```

AppSettingsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs\:15

Extend

```text
Pins the word; pins the number instead
```

AppSettingsControllerDataFreshnessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs\:11

Extend

```text
Pins the word; pins the number instead
```

LevelRemovedWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs\:30

Extend

```text
Pins the word; pins the number instead
```

ConnectionMappingWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs\:24

Extend

```text
Pins the word; pins the number instead
```

ConnectionMappingCopyWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs\:31

Extend

```text
Pins the word; pins the number instead
```

UpgradeNotesWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs\:23

Extend

```text
Pins the word; pins the number instead
```

TerminologyKeyOnLevelWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs\:26

Extend

```text
Pins the word; pins the number instead
```

LevelIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

CreateNew

```text
The round trip of numbers and keys
```

UnitLevel

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:2

Extend

```text
The two named numbers
```

IUnitKey

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:49

Extend

```text
level is a number
```

MappingCopyPreviewSchema

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts\:28

Extend

```text
level is a number
```

BoardTypesPartition

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts\:9

Extend

```text
Only if its type changes
```

LevelSchema

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts\:10

Extend

```text
level is a number
```

NeedsItemTypesNoteSchema

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts\:7

Extend

```text
level number instead of unitKind
```

ILevelDataFreshness

Lighthouse\.Frontend\/src\/models\/AppSettings\/DataFreshness\.ts\:3

Extend

```text
levelId is a number
```

IUpgradeNotesService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:14

Extend

```text
Addresses by number
```

IConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:16

Extend

```text
Addresses by number
```

useLevelWords

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelWords\.ts\:5

Extend

```text
Looks a level up by number; falls back on the terms while levels load
```

LevelWords

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:16

Extend

```text
Level by number
```

CouldNotLoad

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:26

Extend

```text
Level by number
```

CopyMappingDialogProps

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx\:27

Extend

```text
Level by number
```

RemoveItemTypeDialogProps

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx\:21

Extend

```text
Level by number
```

UPGRADE\_NOTES

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:24

Extend

```text
Settings page by level number
```

LevelRenaming

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:45

Extend

```text
Level by number
```

LevelFreshnessRowProps

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.tsx\:9

Extend

```text
Level by number
```

PLURAL\_TERM\_OF\_LEVEL

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:12

Extend

```text
Level by number, named by its term
```

GeneralSettingsComponentProps

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:33

Extend

```text
Types of its level by number
```

CreatePortfolioWizardProps

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.tsx\:13

Extend

```text
Types of its level by number
```

CreateTeamWizardProps

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:14

Extend

```text
Types of its level by number
```

ModifyProjectSettingsProps

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:48

Extend

```text
Types of its level by number
```

ModifyTeamSettingsProps

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:44

Extend

```text
Types of its level by number
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:40

Extend

```text
Answers with numbers
```

describe

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:26

Extend

```text
Set up with a word; set up with the number instead
```

COULD\_NOT\_CHECK

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.licenseCheck\.test\.tsx\:16

Extend

```text
Set up with a word; set up with the number instead
```

RenderOptions

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.test\.tsx\:211

Extend

```text
Set up with a word; set up with the number instead
```

COULD\_NOT\_CHECK

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.licenseCheck\.test\.tsx\:16

Extend

```text
Set up with a word; set up with the number instead
```

RenderOptions

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx\:213

Extend

```text
Set up with a word; set up with the number instead
```

mockedAxios

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx\:35

Extend

```text
Set up with a word; set up with the number instead
```

theLicense

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:26

Extend

```text
Set up with a word; set up with the number instead
```

squads

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.test\.ts\:5

Extend

```text
Set up with a word; set up with the number instead
```

TheApp

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:204

Extend

```text
Set up with a word; set up with the number instead
```

theMapping

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx\:13

Extend

```text
Set up with a word; set up with the number instead
```

POOL

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.test\.ts\:5

Extend

```text
Set up with a word; set up with the number instead
```

levelOne

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx\:30

Extend

```text
Set up with a word; set up with the number instead
```

describe

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.test\.ts\:5

Extend

```text
Set up with a word; set up with the number instead
```

aJiraConnection

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:17

Extend

```text
Set up with a word; set up with the number instead
```

JIRA

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:35

Extend

```text
Set up with a word; set up with the number instead
```

TARGET

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:27

Extend

```text
Set up with a word; set up with the number instead
```

reportUsage

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx\:23

Extend

```text
Set up with a word; set up with the number instead
```

theTwoLevels

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:22

Extend

```text
Set up with a word; set up with the number instead
```

COULD\_NOT\_SAVE

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx\:15

Extend

```text
Set up with a word; set up with the number instead
```

initiatives

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelButton\.test\.tsx\:6

Extend

```text
Set up with a word; set up with the number instead
```

initiatives

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelDialog\.test\.tsx\:7

Extend

```text
Set up with a word; set up with the number instead
```

levelOne

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.fields\.test\.tsx\:6

Extend

```text
Set up with a word; set up with the number instead
```

reportUsage

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:28

Extend

```text
Set up with a word; set up with the number instead
```

AFTER\_THE\_UPGRADE

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:22

Extend

```text
Set up with a word; set up with the number instead
```

JIRA

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:24

Extend

```text
Set up with a word; set up with the number instead
```

Instance

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:62

Extend

```text
Set up with a word; set up with the number instead
```

portfolioListsAskedAgain

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx\:22

Extend

```text
Set up with a word; set up with the number instead
```

whenTheRowIsShown

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.test\.tsx\:5

Extend

```text
Set up with a word; set up with the number instead
```

getTerm

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:12

Extend

```text
Set up with a word; set up with the number instead
```

settingsServiceAnswering

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx\:13

Extend

```text
Set up with a word; set up with the number instead
```

mockedAxios

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:6

Extend

```text
Set up with a word; set up with the number instead
```

mockedAxios

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:6

Extend

```text
Set up with a word; set up with the number instead
```

mockedAxios

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts\:6

Extend

```text
Set up with a word; set up with the number instead
```

addMappedType

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/connectionMappings\.ts\:13

Extend

```text
Names a level; names its number
```

RefreshAndOrderingPage

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts\:7

Extend

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/csv\/csv\.spec\.ts\:12

Extend

```text
Names a level; names its number
```

BOARD\_NAME

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts\:11

Extend

```text
Names a level; names its number
```

it

Lighthouse\.EndToEndTests\/tests\/specs\/screenshots\/Screenshots\.spec\.ts\:647

Extend

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/settings\/PeriodicRefreshSettings\.spec\.ts\:3

Extend

```text
Names a level; names its number
```

RoundReading

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts\:22

Extend

```text
Names a level; names its number
```

DataFreshness

docs\/settings\/refresh\.md\:31

Extend

```text
Prose: a script names the level by its number
```

##### Impact

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:49

Changed

```text
Address and answer by number; unreleased
```

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:34

Changed

```text
Address and answer by number; unknown level 404; unreleased
```

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs\:36

Changed

```text
levelId by number; unreleased
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:87

UnchangedCompatible

```text
Compares the text inside
```

consumer

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts\:100

Migrated

```text
The performance runs write the data freshness too
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs\:33

UnchangedCompatible

```text
Its refusal names the unit in the person's own word, not by a level key
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:1

Changed

```text
The one translation between number and key
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataFreshnessDto\.cs\:1

Changed

```text
levelId is a number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitKeyDto\.cs\:1

Changed

```text
level is a number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitReadingDto\.cs\:1

Changed

```text
level is a number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappingCopyPreviewDto\.cs\:1

Changed

```text
Every level is a number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:1

Changed

```text
An unknown level answers 404 and names the number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelDto\.cs

Changed

```text
The level as the API answers it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionMappingDto\.cs

Changed

```text
The mapping as the API answers it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs

Changed

```text
One level of a mapping as the API answers it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpgradeNotesDto\.cs

Changed

```text
The notes as the API answers them
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/NeedsItemTypesNoteDto\.cs

Changed

```text
A unit line of the notes, with its level number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs\:1

Migrated

```text
Pins the word; pins the number instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

Migrated

```text
The round trip of numbers and keys
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:1

Changed

```text
The two named numbers
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Changed

```text
level is a number
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts\:1

Changed

```text
level is a number
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts\:1

Changed

```text
Only if its type changes
```

implementation

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts\:1

Changed

```text
level is a number
```

implementation

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts\:1

Changed

```text
level number instead of unitKind
```

implementation

Lighthouse\.Frontend\/src\/models\/AppSettings\/DataFreshness\.ts\:1

Changed

```text
levelId is a number
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Changed

```text
Addresses by number
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Changed

```text
Addresses by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelWords\.ts\:1

Changed

```text
Looks a level up by number; falls back on the terms while levels load
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Changed

```text
Settings page by level number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.tsx\:1

Changed

```text
Level by number
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:1

Changed

```text
Level by number, named by its term
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:1

Changed

```text
Types of its level by number
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.tsx\:1

Changed

```text
Types of its level by number
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:1

Changed

```text
Types of its level by number
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:1

Changed

```text
Types of its level by number
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:1

Changed

```text
Types of its level by number
```

implementation

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Changed

```text
Answers with numbers
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.licenseCheck\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.licenseCheck\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelButton\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelDialog\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.fields\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/LevelFreshnessRow\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts\:1

Migrated

```text
Set up with a word; set up with the number instead
```

test

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/connectionMappings\.ts\:1

Migrated

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts\:1

Migrated

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/csv\/csv\.spec\.ts\:1

Migrated

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts\:1

Migrated

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/screenshots\/Screenshots\.spec\.ts\:1

Migrated

```text
Names a level; names its number
```

test

Lighthouse\.EndToEndTests\/tests\/specs\/settings\/PeriodicRefreshSettings\.spec\.ts\:1

Migrated

```text
Names a level; names its number
```

prose

docs\/settings\/refresh\.md\:1

Changed

```text
Prose: a script names the level by its number
```

##### Agreement

A level is named by its number

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:43

Producer

Migrated

```text
Answers the number
```

A level is named by its number

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:22

Producer

Migrated

```text
Answers the number
```

A level is named by its number

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs\:30

Producer

Migrated

```text
Answers the number
```

A level is named by its number

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:23

Consumer

Migrated

```text
Reads and sends the number
```

A level is named by its number

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:54

Consumer

Migrated

```text
Reads and sends the number
```

A level is named by its number

Lighthouse\.Frontend\/src\/models\/AppSettings\/DataFreshness\.ts\:4

Consumer

Migrated

```text
Reads and sends the number
```

A level is named by its number

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/connectionMappings\.ts\:13

Consumer

Migrated

```text
Sends the number
```

A level is named by its number

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts\:18

Consumer

Migrated

```text
Sends the number
```

##### Not applicable

architectural_tests

```text
No dependency or owner changes; the rule that the domain reaches only the kernel exists and stays green.
```

prefactoring

```text
Every file this slice touches holds one type, and the translation is new: nothing has to move first.
```

##### Boundaries

```text
GET, POST /api/latest/levels; DELETE /levels/{n}; PUT /levels/{n}/names; GET /levels/upgrade-notes; /connection-mappings/{c} and its /levels/{n}/readers, /types, /removals, /copy-preview; GET, PUT /appsettings/DataFreshness
```

###### Driven ports

None.

```text
API -> LevelId (Organisation set-up Domain, which the API reaches already) and the ports of Organisation set-up
```

###### Failures

####### B1

```text
A level number nobody has, or a word
```

Refusal

```text
404
```

##### Observations

```text
Status and body of each level address
```

HTTP status and JSON

```text
Where the translation happens
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
A whole number turned into a level and back is the same number; 1 is the Team key, 2 the Portfolio key
```

RoundTrip

Domain

LevelId

###### Treatment

Finite

###### Cases

```text
1
```

```text
2
```

```text
0
```

```text
99
```

```text
Two numbers have a key; every other number behaves like 99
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

###### Y3

SinglePointOfFailure

```text
LevelId translates for every address
```

```text
One table of two rows with a unit test
```

```text
Nothing
```

```text
A second table somewhere else
```

```text
None
```

Organisation set\-up

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

Create

```text
The finished items of a window
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/FilteredThroughput\.cs

Create

```text
What the rules left, and what to say about it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamForecastWindow\.cs

Create

```text
The question which days
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastSample\.cs

Create

```text
The counts a forecast draws from
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastWindow\.cs

Create

```text
Which days and which rules
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastThroughputStatus\.cs

Create

```text
Moved from Flow metrics
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastThroughput\.cs

Create

```text
The port callers ask
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs

Create

```text
Window and rules over the Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputs\.cs

Create

```text
Moved out of the fingerprint file
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs

Create

```text
Moved out of RunChartDataDto.cs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Metrics\/RunChartData\.cs

Extend

```text
Loses what only throughput used
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IHowManyForecaster\.cs

Extend

```text
Takes a Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs

Extend

```text
Answers a FilteredThroughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Extend

```text
Throughput; forecast methods go
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs

Extend

```text
Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
Throughput; window, rules and status go
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs

Extend

```text
Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

```text
Throughput in predictability and process behavior
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs

Extend

```text
Asks the port for the rolling days
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputFingerprint\.cs

Extend

```text
Same text from the new type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
Samples; asks IForecastThroughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastingAnswersToFlowMetrics\.cs

Extend

```text
Answers the window too
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs

Extend

```text
Owns the whole filter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Extend

```text
Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastService\.cs

Extend

```text
HowMany takes a Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs

Extend

```text
Synchronous read by Team
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs

Extend

```text
Gives the ForecastWindow
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs

Extend

```text
Synchronous read by Team
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastDataSufficiencyPolicy\.cs

Extend

```text
Reads the sample
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastRunPlan\.cs

Extend

```text
Reads the sample
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs

Extend

```text
Reads the sample
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementNeedCalculator\.cs

Extend

```text
Asks Forecasting
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSeriesReading\.cs

Extend

```text
Counts of a Throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
Asks Forecasting
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Extend

```text
Asks Forecasting
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Maps Throughput to the same answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Maps Throughput to the same answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs

Extend

```text
Maps Throughput to the same answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckForecastScript\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckPortAnswerTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RunChartDataGenerator\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsDoesNotReachForecastingArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WindowedForecastThroughput\.cs

Extend

```text
Type names, constructors or mocks only; no expected number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Contracts\/ThroughputTest\.cs

Create

```text
Unit tests of the new type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastSampleTest\.cs

Create

```text
Unit tests of the new type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs

Create

```text
Unit tests of the new type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SeededForecastsStayTheSameTest|FullyQualifiedName~ForecastInputFingerprintTest|FullyQualifiedName~SkipUnchangedForecastsAcceptanceTest|FullyQualifiedName~LeafCapacityInForecastingTest|FullyQualifiedName~ThroughputTest|FullyQualifiedName~ForecastSampleTest|FullyQualifiedName~ForecastThroughputTest|FullyQualifiedName~TeamMetricsServiceTests|FullyQualifiedName~PortfolioMetricsServiceTests|FullyQualifiedName~FlowMetricsDoesNotReachForecastingArchUnitTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled application
```

```text
Flow metrics publishes an immutable Throughput and answers a unit's finished items with it; Forecasting's Domain draws from ForecastSample and names no RunChartData; ForecastThroughputStatus belongs to Forecasting; no type of Flow metrics reads a Team's forecast window or asks for a Team's rules itself; each question Flow metrics asks Forecasting is a port of its own that Forecasting answers. With it, today's pins of forecast, chart and fingerprint numbers stay green.
```

```text
A Throughput with a public setter; Flow metrics still choosing the window; a second copy of the filter; any pinned number changed
```

##### Promises

P3

#### Prefactoring

```text
ForecastInputs moves from ForecastInputFingerprint.cs to ForecastInputs.cs, and the Work Item rows of a run chart from RunChartDataDto.cs to files of their own, so that the files this slice changes hold one type each
```

```text
The fingerprint digest and the JSON of the charts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastInputFingerprintTest|FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests"
```

#### Records

##### Decisions

```text
Throughput (Flow metrics, Contracts): immutable, the items finished on each day of a window, in order. Total, days with items, count and items of a day, Keeping(items), WithoutDays(days). It replaces RunChartData wherever the data is finished items; RunChartData stays for arrivals, started and created items and work in progress.
```

```text
ForecastSample (Forecasting, Domain): immutable daily counts a forecast draws from, made from counts because the Domain may name only Models and .NET. ForecastRunPlan, SimulatedRun and the rule for enough data read it. No type outside Forecasting names it (its Domain has a list of outside callers): IForecastService.HowMany keeps taking what its callers hold, a Throughput, and turns it into a sample inside, as it does with created items.
```

```text
Forecasting decides the days and the items: IForecastThroughput (Forecasting, Contracts) answers ForecastThroughputStatus for a Team and filter mode, or for a window and rules. It asks Flow metrics for the blackout-aware Throughput of the window and applies the rules. ForecastController, ForecastRealityCheckController, Refinement and ForecastService ask it; ITeamMetricsService loses its three forecast methods, ForecastThroughputStatus moves, and the port IForecastDataSufficiency falls away.
```

```text
ForecastWindow (Forecasting, Contracts) is which days and which rules: LeafCapacityView gives it for a day. ThroughputSettings stays as the days.
```

```text
The filter exists once: the rule that an empty filtered sample falls back to the unfiltered one, with its sentence, moves behind IThroughputFilter, which answers a FilteredThroughput. Flow metrics uses it for its filtered charts, Forecasting for its status.
```

```text
Flow metrics asks which days through its own new port ITeamForecastWindow (Contracts), answered by Forecasting from the stored capacity: the window on a day, and the rolling days or none with fixed dates. Readers: the risk of missing the SLE and the process behavior snapshots. The readers are synchronous, so ILeafCapacityStore gets a synchronous read by Team, with the same fallback to the Team's columns as today.
```

```text
Two craft dispatches, two or more commits, one oracle: first the two value types and the type name in the tests; then window, rules and status to Forecasting.
```

##### Constraints

```text
The fingerprint text stays byte-identical: the literal digest in ForecastInputFingerprintTest does not change. No expected number in any test changes; in the tests named here only type names, constructors and mocks do.
```

```text
Green and not edited: LeafCapacityInForecastingTest, FeatureWipWireContractTest, RealityCheckWireContractTest, ForecastRoundsKeepTheirRefreshLogEntryTest, the frontend and E2E tests. SkipUnchangedForecastsAcceptanceTest keeps every assertion.
```

```text
A forecast status is no longer cached as such; the Throughput under it still is. The number of database reads of a reality check stays as RealityCheckQueryCountTest counts it.
```

##### Reuse

RunChartData

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Metrics\/RunChartData\.cs\:3

Replace

```text
For finished items: it can be changed by anyone, and cannot say that it is throughput
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Metrics\/RunChartData\.cs\:16

CreateNew

```text
RunChartData also is arrivals and work in progress, and carries blackout days for one chart
```

ForecastSample

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastRunPlan\.cs\:34

CreateNew

```text
The Domain may not name a Flow metrics type
```

LeafCapacityView

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs\:16

Extend

```text
Holds window and rules already
```

ForecastingAnswersToFlowMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastingAnswersToFlowMetrics\.cs\:17

Extend

```text
The place where Forecasting answers Flow metrics' questions
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

CreateNew

```text
The finished items of a window
```

FilteredThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/FilteredThroughput\.cs

CreateNew

```text
What the rules left, and what to say about it
```

ITeamForecastWindow

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamForecastWindow\.cs

CreateNew

```text
The question which days
```

ForecastSample

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastSample\.cs

CreateNew

```text
The counts a forecast draws from
```

ForecastWindow

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastWindow\.cs

CreateNew

```text
Which days and which rules
```

ForecastThroughputStatus

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastThroughputStatus\.cs

CreateNew

```text
Moved from Flow metrics
```

IForecastThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastThroughput\.cs

CreateNew

```text
The port callers ask
```

ForecastThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs

CreateNew

```text
Window and rules over the Throughput
```

ForecastInputs

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputs\.cs

CreateNew

```text
Moved out of the fingerprint file
```

RunChartWorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs

CreateNew

```text
Moved out of RunChartDataDto.cs
```

ForecastThroughputStatus

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastThroughputStatus\.cs\:5

Extend

```text
Moves to Forecasting; this file goes
```

IHowManyForecaster

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IHowManyForecaster\.cs\:9

Extend

```text
Takes a Throughput
```

IThroughputFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs\:9

Extend

```text
Answers a FilteredThroughput
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Extend

```text
Throughput; forecast methods go
```

IPortfolioMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs\:7

Extend

```text
Throughput
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:16

Extend

```text
Throughput; window, rules and status go
```

PortfolioMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:13

Extend

```text
Throughput
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Extend

```text
Throughput in predictability and process behavior
```

ProcessBehaviorSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:9

Extend

```text
Asks the port for the rolling days
```

ForecastInputs

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputFingerprint\.cs\:23

Extend

```text
Same text from the new type
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:18

Extend

```text
Samples; asks IForecastThroughput
```

ForecastFilterRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:11

Extend

```text
Owns the whole filter
```

ForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:13

Extend

```text
Throughput
```

IForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastService\.cs\:8

Extend

```text
HowMany takes a Throughput
```

ILeafCapacityStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:10

Extend

```text
Synchronous read by Team
```

LeafCapacityStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:11

Extend

```text
Synchronous read by Team
```

ForecastDataSufficiencyPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastDataSufficiencyPolicy\.cs\:5

Extend

```text
Reads the sample
```

SimulatedRun

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:13

Extend

```text
Reads the sample
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:13

Extend

```text
Registration
```

RefinementNeedCalculator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementNeedCalculator\.cs\:18

Extend

```text
Asks Forecasting
```

ReportSeriesReading

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSeriesReading\.cs\:7

Extend

```text
Counts of a Throughput
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:24

Extend

```text
Asks Forecasting
```

ForecastRealityCheckController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:22

Extend

```text
Asks Forecasting
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:26

Extend

```text
Maps Throughput to the same answer
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:26

Extend

```text
Maps Throughput to the same answer
```

RunChartDataDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs\:19

Extend

```text
Maps Throughput to the same answer
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
Registration
```

ForecastControllerCalendarDayAnchorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs\:27

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

BlackoutForecastShiftItemPredictionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs\:13

Extend

```text
Type names, constructors or mocks only; no expected number
```

BlackoutForecastShiftTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

BenchmarkPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs\:29

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:31

Extend

```text
Type names, constructors or mocks only; no expected number
```

SharedClockBaselineFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:31

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastFilterBacktestIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastFilterTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

HeldUpTo

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckForecastScript\.cs\:9

Extend

```text
Type names, constructors or mocks only; no expected number
```

RealityCheckPortAnswerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckPortAnswerTest\.cs\:10

Extend

```text
Type names, constructors or mocks only; no expected number
```

RealityCheckQueryCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:45

Extend

```text
Type names, constructors or mocks only; no expected number
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastedStartDateHost

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:39

Extend

```text
Type names, constructors or mocks only; no expected number
```

StartForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:36

Extend

```text
Type names, constructors or mocks only; no expected number
```

InstanceDayForecastWindowIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs\:27

Extend

```text
Type names, constructors or mocks only; no expected number
```

RecurringBlackoutRulesByDateForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs\:18

Extend

```text
Type names, constructors or mocks only; no expected number
```

RecurringBlackoutRulesTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:23

Extend

```text
Type names, constructors or mocks only; no expected number
```

RefinementAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:47

Extend

```text
Type names, constructors or mocks only; no expected number
```

RefinementNeedAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs\:33

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastWhileItUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:38

Extend

```text
Type names, constructors or mocks only; no expected number
```

SkipUnchangedForecastsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:47

Extend

```text
Type names, constructors or mocks only; no expected number
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:22

Extend

```text
Type names, constructors or mocks only; no expected number
```

RunChartDataGenerator

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RunChartDataGenerator\.cs\:5

Extend

```text
Type names, constructors or mocks only; no expected number
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:22

Extend

```text
Type names, constructors or mocks only; no expected number
```

InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:39

Extend

```text
Type names, constructors or mocks only; no expected number
```

SeededForecastsStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs\:46

Extend

```text
Type names, constructors or mocks only; no expected number
```

ContractAdmission

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:5

Extend

```text
Type names, constructors or mocks only; no expected number
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:40

Extend

```text
Type names, constructors or mocks only; no expected number
```

FlowMetricsAndForecastingPublishTheirContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:15

Extend

```text
Type names, constructors or mocks only; no expected number
```

FlowMetricsDoesNotReachForecastingArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsDoesNotReachForecastingArchUnitTest\.cs\:32

Extend

```text
Type names, constructors or mocks only; no expected number
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastFilterSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastingApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs\:16

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastingDomainLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

InstantsUnaffectedByZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:35

Extend

```text
Type names, constructors or mocks only; no expected number
```

KernelStanding

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Extend

```text
Type names, constructors or mocks only; no expected number
```

ClosedInRangeCharacterisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs\:33

Extend

```text
Type names, constructors or mocks only; no expected number
```

InstanceDayItemBucketingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

MetricsAsOfGroupNameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

NamedCycleTimeAnswerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs\:24

Extend

```text
Type names, constructors or mocks only; no expected number
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:25

Extend

```text
Type names, constructors or mocks only; no expected number
```

PortfolioMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

TeamMetricsServiceSnapshotTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:20

Extend

```text
Type names, constructors or mocks only; no expected number
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:19

Extend

```text
Type names, constructors or mocks only; no expected number
```

TeamWorkItemAgeAsOfDateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs\:29

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:30

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastFilterFeatureForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:24

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastFilterRuleServiceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:14

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastInputFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:31

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastRealityCheckServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:18

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastRoundReadsTheTeamsOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:56

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:30

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:29

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastServiceSchedulerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:29

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:21

Extend

```text
Type names, constructors or mocks only; no expected number
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:24

Extend

```text
Type names, constructors or mocks only; no expected number
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:30

Extend

```text
Type names, constructors or mocks only; no expected number
```

RefinementNeedCalculatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs\:15

Extend

```text
Type names, constructors or mocks only; no expected number
```

RefinementViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:24

Extend

```text
Type names, constructors or mocks only; no expected number
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Type names, constructors or mocks only; no expected number
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Type names, constructors or mocks only; no expected number
```

WindowedForecastThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WindowedForecastThroughput\.cs\:13

Extend

```text
Type names, constructors or mocks only; no expected number
```

ThroughputTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Contracts\/ThroughputTest\.cs

CreateNew

```text
Unit tests of the new type
```

ForecastSampleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastSampleTest\.cs

CreateNew

```text
Unit tests of the new type
```

ForecastThroughputTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs

CreateNew

```text
Unit tests of the new type
```

##### Impact

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:134

UnchangedCompatible

```text
Same JSON
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:15

Changed

```text
Moves to Forecasting; every caller is a target
```

stored value

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputFingerprint\.cs\:116

UnchangedCompatible

```text
Same text to the byte
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1326

Changed

```text
Ports registered here
```

architecture rules

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:45

Migrated

```text
Lists of contracts and of the questions Flow metrics asks
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

Changed

```text
The finished items of a window
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/FilteredThroughput\.cs

Changed

```text
What the rules left, and what to say about it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamForecastWindow\.cs

Changed

```text
The question which days
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastSample\.cs

Changed

```text
The counts a forecast draws from
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastWindow\.cs

Changed

```text
Which days and which rules
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastThroughputStatus\.cs

Changed

```text
Moved from Flow metrics
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastThroughput\.cs

Changed

```text
The port callers ask
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs

Changed

```text
Window and rules over the Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputs\.cs

Changed

```text
Moved out of the fingerprint file
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs

Changed

```text
Moved out of RunChartDataDto.cs
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Metrics\/RunChartData\.cs\:1

Changed

```text
Loses what only throughput used
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ForecastThroughputStatus\.cs\:1

Changed

```text
Moves to Forecasting; this file goes
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IForecastDataSufficiency\.cs\:1

Changed

```text
Nobody asks any more; this file goes
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IHowManyForecaster\.cs\:1

Changed

```text
Takes a Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs\:1

Changed

```text
Answers a FilteredThroughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs\:1

Changed

```text
Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:1

Changed

```text
Throughput; window, rules and status go
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:1

Changed

```text
Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:1

Changed

```text
Throughput in predictability and process behavior
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:1

Changed

```text
Asks the port for the rolling days
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Changed

```text
Samples; asks IForecastThroughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastingAnswersToFlowMetrics\.cs\:1

Changed

```text
Answers the window too
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:1

Changed

```text
Owns the whole filter
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:1

Changed

```text
Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastService\.cs\:1

Changed

```text
HowMany takes a Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:1

Changed

```text
Synchronous read by Team
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs\:1

Changed

```text
Gives the ForecastWindow
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:1

Changed

```text
Synchronous read by Team
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastDataSufficiencyPolicy\.cs\:1

Changed

```text
Reads the sample
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastRunPlan\.cs\:1

Changed

```text
Reads the sample
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:1

Changed

```text
Reads the sample
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:1

Changed

```text
Registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementNeedCalculator\.cs\:1

Changed

```text
Asks Forecasting
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSeriesReading\.cs\:1

Changed

```text
Counts of a Throughput
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:1

Changed

```text
Asks Forecasting
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:1

Changed

```text
Asks Forecasting
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Changed

```text
Maps Throughput to the same answer
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs\:1

Changed

```text
Maps Throughput to the same answer
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckForecastScript\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckPortAnswerTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RunChartDataGenerator\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsDoesNotReachForecastingArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WindowedForecastThroughput\.cs\:1

Migrated

```text
Type names, constructors or mocks only; no expected number
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Contracts\/ThroughputTest\.cs

Migrated

```text
Unit tests of the new type
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastSampleTest\.cs

Migrated

```text
Unit tests of the new type
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs

Migrated

```text
Unit tests of the new type
```

##### Agreement

None.

##### Not applicable

agreement

```text
No wire format, table or event changes; only in-process types, with every caller in this slice.
```

##### Boundaries

```text
IForecastService, IForecastThroughput, ITeamMetricsService and IPortfolioMetricsService, resolved without a web host
```

###### Driven ports

```text
ITeamForecastWindow and IThroughputFilter: Flow metrics asks, Forecasting answers
```

```text
Forecasting -> Flow metrics Contracts; API and Refinement -> Forecasting Contracts; Flow metrics -> no Forecasting type
```

###### Failures

None.

##### Observations

```text
Percentiles of a seeded forecast, the stored fingerprint, the counts per day of a chart
```

Numbers and one text

```text
Which type carries the counts; the architecture rule sees that
```

##### Equality

A Throughput

```text
Two are the same when they have the same number of days and the same items on each day, in the same order of days
```

##### Constructors

Throughput

Throughput\(IReadOnlyList\<IReadOnlyList\<WorkItemBase\>\> itemsPerDay\)

ForecastSample

ForecastSample\(IEnumerable\<int\> countPerDay\)

##### Laws

###### L2

```text
A sample has the same total, days and count per day as the Throughput or created items it is made from
```

Refinement

Application

Forecasting

###### Treatment

Finite

###### Cases

```text
An uneven fortnight
```

```text
No days
```

```text
Only days without items
```

```text
The counts are copied once
```

###### Evidence

None.

###### L3

```text
Keeping some items never changes the number of days
```

Invariant

Domain

Throughput

###### Treatment

Broad

###### Generator

```text
Windows of finished items, with items to keep and days to leave out
```

0 to 60 days\, 0 to 8 items a day

Fixed list of seeds\, printed on failure

###### Must include

```text
No days
```

```text
A day without items
```

```text
Everything kept
```

```text
Nothing kept
```

```text
Every day left out
```

1

```text
Halve the days, then the items, while it still fails; no PBT library is used
```

```text
Number of days before and after
```

```text
Keeping drops a day that becomes empty
```

###### Evidence

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

###### L4

```text
Leaving out days never changes the items of the other days
```

Invariant

Domain

Throughput

###### Treatment

Broad

###### Generator

```text
Windows of finished items, with items to keep and days to leave out
```

0 to 60 days\, 0 to 8 items a day

Fixed list of seeds\, printed on failure

###### Must include

```text
No days
```

```text
A day without items
```

```text
Everything kept
```

```text
Nothing kept
```

```text
Every day left out
```

1

```text
Halve the days, then the items, while it still fails; no PBT library is used
```

```text
The other days, listed by the test
```

```text
Leaving out a day empties it instead
```

###### Evidence

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

###### L5

```text
Keeping items and leaving out days can be done in either order
```

Algebraic

Domain

Throughput

###### Treatment

Broad

###### Generator

```text
Windows of finished items, with items to keep and days to leave out
```

0 to 60 days\, 0 to 8 items a day

Fixed list of seeds\, printed on failure

###### Must include

```text
No days
```

```text
A day without items
```

```text
Everything kept
```

```text
Nothing kept
```

```text
Every day left out
```

1

```text
Halve the days, then the items, while it still fails; no PBT library is used
```

```text
Both orders compared
```

```text
Keeping drops empty days, which shifts the positions
```

###### Evidence

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

###### L6

```text
Two windows side by side, each with some items kept, are the same as one window over both
```

Algebraic

Domain

Throughput

###### Treatment

Broad

###### Generator

```text
Windows of finished items, with items to keep and days to leave out
```

0 to 60 days\, 0 to 8 items a day

Fixed list of seeds\, printed on failure

###### Must include

```text
No days
```

```text
A day without items
```

```text
Everything kept
```

```text
Nothing kept
```

```text
Every day left out
```

1

```text
Halve the days, then the items, while it still fails; no PBT library is used
```

```text
The test joins the days itself
```

```text
Keeping treats the first or last day differently
```

###### Evidence

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

Quint

docs\/feature\/epic\-6455\-p\-preparation\/models\/throughput\.qnt

###### Properties

keepingKeepsTheDays

Invariant

```text
Keeping items keeps the number of days
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

leavingOutChangesNoOtherDay

Invariant

```text
Leaving out days changes no other day
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

eitherOrder

Invariant

```text
Either order gives the same
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

sideBySide

Invariant

```text
Two windows side by side are one window
```

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

###### Atoms

State

days

Throughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

None.

Action

keeping

Throughput\.Keeping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

None.

Action

withoutDays

Throughput\.WithoutDays

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/Throughput\.cs

None.

###### Assumptions

```text
At most four days and four items
```

###### Mutants

######## N1

```text
Leaving out a day empties it instead
```

###### Kills

leavingOutChangesNoOtherDay

######## N2

```text
Keeping empties the first day
```

###### Kills

sideBySide

######## N3

```text
Keeping drops a day that becomes empty
```

###### Kills

keepingKeepsTheDays

eitherOrder

##### Closure

None.

##### Risks

###### Y4

Stressor

```text
The assumption that a Team always has a stored capacity is wrong: a Team without one is asked for its window
```

```text
The window of the Team's own columns, as today
```

```text
One more read
```

```text
An error, or a window of no days
```

```text
The fallback in the store
```

Forecasting\; it ends with the columns in A2

##### Architectural tests

###### T1

```text
Flow metrics reaches no Forecasting type and asks only through ports in its own Contracts that Forecasting answers, the new window port included; Forecasting's Domain names only Models and .NET
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsDoesNotReachForecastingArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsDoesNotReachForecastingArchUnitTest|FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest|FullyQualifiedName~FlowMetricsAndForecastingPublishTheirContractsArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamDto\.cs

Extend

```text
Built from the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs

Extend

```text
Built from the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
Built from the size guess
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

```text
Built from the size guess
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
Hands the capacity on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
Hands the size guess on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs

Extend

```text
Stored rolling days from the record
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
Reads the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Reads all capacities once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
Reads the size guess
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Reads all size guesses once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Extend

```text
Hands the capacity to the check
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs

Extend

```text
Asked by the stored rules
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs

Extend

```text
Asked by the stored rules
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs

Extend

```text
Rules of a Team from the record
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs

Extend

```text
Takes the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Extend

```text
Window from the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs

Extend

```text
Window from the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/DefaultSizeGuessValues\.cs

Extend

```text
InfersDefaultFeatureSize
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IDefaultSizeGuessStore\.cs

Extend

```text
All at once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuess\.cs

Extend

```text
InfersDefaultFeatureSize
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuessSettings\.cs

Extend

```text
InfersDefaultFeatureSize
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs

Extend

```text
Told whether the size is guessed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs

Extend

```text
InfersDefaultFeatureSize; all at once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs

Extend

```text
The new column
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Hands on whether the size is guessed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

```text
Stores the records
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs

Extend

```text
GetThroughputSettings goes
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Made by Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Made by Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/TeamDtoTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.Yardstick\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/DefaultSizeGuessTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Create

```text
One builder of settings answers and their records for the tests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SettingsAreReadFromTheirOwnerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitColumnsKeptInTwoPlacesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LeafCapacityInForecastingTest|FullyQualifiedName~FeatureLevelSettingsInRecordsTest|FullyQualifiedName~NewPortfolioStartingValueTest|FullyQualifiedName~DefaultFeatureSizingTest|FullyQualifiedName~DemoDataServiceTest|FullyQualifiedName~RealityCheckQueryCountTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~ExpandOnlyMigrationGuardTest|FullyQualifiedName~TeamControllerTest|FullyQualifiedName~TeamsControllerTest|FullyQualifiedName~PortfolioControllerTest|FullyQualifiedName~PortfoliosControllerTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Store a Team and a Portfolio with their records, then write other values straight into their columns; read every overview, list and settings answer, run the reality check, the SLE yardstick and a refresh. Load demo data into an empty database.
```

```text
Every answer shows the record's value. Each demo Team and Portfolio has its record, equal to its columns.
```

```text
Any answer with the column's value; a demo unit without a record
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
Window, Feature WIP and forecast filter of a Team are read from LeafCapacityView, default size and whether it is guessed from DefaultSizeGuessValues. The DTO constructors take that view as a required parameter, so no answer can be built from the columns. Lists read all records once (ILeafCapacityStore.All, and a new IDefaultSizeGuessStore.All), not one per unit.
```

```text
The forecast filter is asked by its stored rules, not by the Team: IForecastFilterRuleService.GetEffectiveRuleSet and GetStoredRuleSetJsonForEditing take the rules. The reality check takes the capacity as a parameter, so its number of reads stays. The setting checks get the stored rolling days from the record.
```

```text
InfersDefaultFeatureSize becomes a column of DefaultSizeGuesses: added with a migration that fills it from Portfolios, written with every save of the settings, taken over at start like the other columns. A new Portfolio's value is the one Portfolio.StartOnConnection or the sent setting decides.
```

```text
Demo data stores a LeafCapacity with every Team and a DefaultSizeGuess with every Portfolio, in the save that stores the unit, with the values of the unit's columns.
```

```text
What still reads the columns, until A2 removes them: the fallback of the three stores for a unit without a record, and the three start-up copies. A rule lists them and lets no other reader in. The fallbacks stay because nothing here gains from removing them, the fingerprint's is part of how two writers are kept apart, and 93 test files set the columns only.
```

##### Constraints

```text
Every answer keeps its value. One can differ in principle: a Feature WIP column below 1, which only an old release could write, reads 1 from the record; the upgrade that made it a number already raised those, and the forecast uses the record today.
```

```text
RefinementSettings stays on the Team until A2. The columns stay written by every save.
```

##### Reuse

ILeafCapacityStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:10

Reuse

```text
Reads one or all; nothing new
```

IDefaultSizeGuessStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IDefaultSizeGuessStore\.cs\:10

Extend

```text
Reads one; a list needs all
```

DefaultSizeGuess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuess\.cs\:6

Extend

```text
Holds the rest of the default size
```

TeamDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamDto\.cs\:6

Extend

```text
Built from the capacity
```

TeamSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:6

Extend

```text
Built from the capacity
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:7

Extend

```text
Built from the size guess
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:7

Extend

```text
Built from the size guess
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:8

Extend

```text
Hands the capacity on
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:9

Extend

```text
Hands the size guess on
```

TeamSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:15

Extend

```text
Stored rolling days from the record
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:37

Extend

```text
Reads the capacity
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Extend

```text
Reads all capacities once
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:34

Extend

```text
Reads the size guess
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Extend

```text
Reads all size guesses once
```

ForecastRealityCheckController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:22

Extend

```text
Hands the capacity to the check
```

IForecastFilterRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs\:7

Extend

```text
Asked by the stored rules
```

ForecastFilterRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:11

Extend

```text
Asked by the stored rules
```

IThroughputFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs\:9

Extend

```text
Rules of a Team from the record
```

IForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs\:7

Extend

```text
Takes the capacity
```

ForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:13

Extend

```text
Window from the capacity
```

SleYardstickResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs\:8

Extend

```text
Window from the capacity
```

DefaultSizeGuessValues

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/DefaultSizeGuessValues\.cs\:4

Extend

```text
InfersDefaultFeatureSize
```

DefaultSizeGuessSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuessSettings\.cs\:4

Extend

```text
InfersDefaultFeatureSize
```

PortfolioFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs\:9

Extend

```text
Told whether the size is guessed
```

DefaultSizeGuessStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:11

Extend

```text
InfersDefaultFeatureSize; all at once
```

DefaultSizeGuessConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs\:11

Extend

```text
The new column
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Extend

```text
Hands on whether the size is guessed
```

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:14

Extend

```text
Stores the records
```

Team

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:5

Extend

```text
GetThroughputSettings goes
```

AddInfersDefaultFeatureSizeToDefaultSizeGuesses

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

AddInfersDefaultFeatureSizeToDefaultSizeGuesses

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:13

Extend

```text
Made by Create-Migration.ps1
```

AddInfersDefaultFeatureSizeToDefaultSizeGuesses

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

AddInfersDefaultFeatureSizeToDefaultSizeGuesses

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:15

Extend

```text
Made by Create-Migration.ps1
```

CycleTimeDefinitionsRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs\:42

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

StateMappingsRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs\:41

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

TeamCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:29

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:30

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:28

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

BaselineSettingsDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:7

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

DataRetrievalSchemaDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:7

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

EstimationFieldDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:8

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PortfolioDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:9

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PortfolioSettingDtoCompatibilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:23

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:20

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

StateMappingDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:7

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

TeamDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/TeamDtoTest\.cs\:6

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:14

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RuleSetValidationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs\:11

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RealityCheckAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:42

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RealityCheckQueryCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:45

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RefinementAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:47

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

TeamFeatureSizeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs\:33

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

AUnitKnowsItsConnectionByIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:68

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

ConnectorsAreHandedAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs\:50

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

NewPortfolioStartingValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:41

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

FeatureLevelSettingsInRecordsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:37

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:57

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

ForecastFilterSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

PlatformLaneBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:29

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RefinementWithoutSignInWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.Yardstick\.cs\:19

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RefinementWithoutSignInWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.cs\:27

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

EstimationBundleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:16

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

ForecastFilterFeatureForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:24

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

ForecastFilterRuleServiceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:14

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

ForecastRealityCheckServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:18

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

RefinementViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:24

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

SleYardstickResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs\:12

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

DefaultSizedWorkReadsThePortfolioOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:16

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

DefaultSizeGuessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/DefaultSizeGuessTest\.cs\:10

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

DemoDataServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs\:16

Extend

```text
Sets up the record, or hands it on; no expected value changes
```

UnitSettingsForms

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

CreateNew

```text
One builder of settings answers and their records for the tests
```

##### Impact

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamDto\.cs\:6

UnchangedCompatible

```text
Same JSON
```

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:7

UnchangedCompatible

```text
Same JSON
```

database

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs\:11

Changed

```text
One column added
```

start\-up copy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:12

UnchangedCompatible

```text
Stays until A2
```

store

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:14

UnchangedCompatible

```text
Keeps its column half until A2
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:1

Changed

```text
Built from the capacity
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:1

Changed

```text
Built from the size guess
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
Hands the capacity on
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Changed

```text
Hands the size guess on
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Changed

```text
Stored rolling days from the record
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Changed

```text
Reads the capacity
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Changed

```text
Reads all capacities once
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Changed

```text
Reads the size guess
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Changed

```text
Reads all size guesses once
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:1

Changed

```text
Hands the capacity to the check
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs\:1

Changed

```text
Asked by the stored rules
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:1

Changed

```text
Asked by the stored rules
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IThroughputFilter\.cs\:1

Changed

```text
Rules of a Team from the record
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs\:1

Changed

```text
Takes the capacity
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:1

Changed

```text
Window from the capacity
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs\:1

Changed

```text
Window from the capacity
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/DefaultSizeGuessValues\.cs\:1

Changed

```text
InfersDefaultFeatureSize
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IDefaultSizeGuessStore\.cs\:1

Changed

```text
All at once
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuess\.cs\:1

Changed

```text
InfersDefaultFeatureSize
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuessSettings\.cs\:1

Changed

```text
InfersDefaultFeatureSize
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs\:1

Changed

```text
Told whether the size is guessed
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:1

Changed

```text
InfersDefaultFeatureSize; all at once
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Hands on whether the size is guessed
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Changed

```text
Stores the records
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:1

Changed

```text
GetThroughputSettings goes
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Made by Create-Migration.ps1
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212100000\_AddInfersDefaultFeatureSizeToDefaultSizeGuesses\.Designer\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Made by Create-Migration.ps1
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/TeamDtoTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.Yardstick\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/DefaultSizeGuessTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs\:1

Migrated

```text
Sets up the record, or hands it on; no expected value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Migrated

```text
One builder of settings answers and their records for the tests
```

##### Agreement

The settings of a unit stored twice

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:75

Producer

UnchangedCompatible

```text
Still writes both copies
```

The settings of a unit stored twice

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:342

Producer

Migrated

```text
Writes the record too
```

The settings of a unit stored twice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:14

Consumer

UnchangedCompatible

```text
Copies columns to records at start
```

The settings of a unit stored twice

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamDto\.cs\:14

Consumer

Migrated

```text
Reads the record
```

##### Not applicable

prefactoring

```text
The whole slice is behavior-free and every production file it touches holds one type; nothing has to move first.
```

##### Boundaries

```text
The Team and Portfolio controllers' actions, IForecastRealityCheckService, the refinement services, IWorkItemService and IDemoDataService, without a web host
```

###### Driven ports

```text
ILeafCapacityStore, IDefaultSizeGuessStore
```

```text
API, Refinement and demo data -> Contracts of Forecasting and Work Items
```

###### Failures

None.

##### Observations

```text
The settings, lists and dates a Team or Portfolio answers, and the records stored for demo units
```

DTOs and rows

```text
A record and a column that hold the same value; the oracle therefore makes them differ
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L7

```text
When record and column differ, every reader answers the record
```

Invariant

Application

Forecasting and Work Items

###### Treatment

Finite

###### Cases

```text
Team overview and list
```

```text
Team settings
```

```text
Blackout overlap of the window
```

```text
Reality check
```

```text
SLE yardstick
```

```text
Forecast filter
```

```text
Portfolio overview, list and settings
```

```text
Guessed default size
```

```text
One example for each reader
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

###### Y5

Stressor

```text
The assumption that record and column are equal is wrong after going back a release and forward again
```

```text
The start-up copies take the columns the old release saved, as today
```

```text
Nothing new
```

```text
A setting saved in the old release that is lost
```

```text
The start-up copies
```

Slice A2

##### Architectural tests

###### T2

```text
Only the three stores, the records' copy methods and the three start-up copies read the settings columns of Team and Portfolio that another module owns; code that writes them is free. The list only shrinks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitColumnsKeptInTwoPlacesArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlockedCountSnapshot\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PercentilesOverTimeSnapshot\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/ProcessBehaviorSnapshot\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WithinSleSnapshot\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserPermission\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/RbacGroupMapping\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/ApiKeyPermission\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshLog\.cs

Extend

```text
LevelId; RefreshType leaves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshType\.cs

Create

```text
Moved out of RefreshLog.cs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/UnitTypeLossNotice\.cs

Extend

```text
LevelId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs

Extend

```text
The number of a level key
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs

Extend

```text
The level number of a kind
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs

Extend

```text
Asks UnitId for the number
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Columns and the four indexes
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Made by Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

Create

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Made by Create-Migration.ps1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs

Extend

```text
The new columns
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs

Extend

```text
Level number of every kind
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

Create

```text
Still the same numbers; created in S1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
RefreshType, if the catalogue lists it by file
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RowsSayTheLevelOfTheirUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RowsSayTheLevelOfTheirUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~StoredUnitKindTest|FullyQualifiedName~LevelIdTest|FullyQualifiedName~OwnersThroughTheUnitTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~ExpandOnlyMigrationGuardTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On an SQLite file at the schema before this slice: store rows of every kind in the nine tables with plain SQL, upgrade, and read the column. Then write rows of every kind through the stored models that every writer uses, and read it again. Try the same unit and day twice in a history table.
```

```text
Team rows say 1, Portfolio and forecast rows 2, rows without a unit nothing, old and new alike. The second row for one day is refused.
```

```text
A column missing or empty in an old or a new row; a forecast log without a level; a System Admin row with one; two rows for one day
```

##### Promises

P5

#### Prefactoring

```text
RefreshType moves from RefreshLog.cs to RefreshType.cs, and the number of a level key from LevelId to UnitId, so that the row types can ask for it
```

```text
Stored refresh types and the level numbers of the API
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~StoredUnitKindTest|FullyQualifiedName~LevelIdTest|FullyQualifiedName~LevelsWireContractTest"
```

#### Records

##### Decisions

```text
Each of the nine row types gets LevelId, set where its kind is set and nowhere else: the kind's setter writes it, its own setter is private. No writer changes and none can forget it. Not a computed database column: A2 needs a plain one.
```

```text
The kinds: Team and Portfolio are 1 and 2. A forecast's refresh log names a Portfolio, so 2. A permission or group rule for the whole system, or for all units, has none. UnitTypeLossNotice keeps its kind as text.
```

```text
The four daily history tables: whole number, not empty, default 0, because every row has a unit; their unique index of unit and day gets the level as well, beside the kind. The other five tables: may be empty.
```

```text
Migration for both providers: add the columns, fill them from the kind with one plain UPDATE per table, then replace the four indexes. The kind is stored as a number everywhere but in UnitTypeLossNotices: OwnerType 0 and 1, PermissionScopeType 1 and 2 (0 and 3 have none), RefreshType 0 is level 1 and 1 and 2 are level 2.
```

```text
The number of a level key moves from LevelId (set-up's Domain) to UnitId in Models, which the row types and StoredUnitKind can reach; LevelId asks it. Still one table. UnitId keeps only the lookup from a level key to its number. LevelKeyOf, the text answered for a number that names no level, becomes private to LevelId, next to LevelIdTest's pin of that fallback; its only caller is LevelId.FromNumber.
```

```text
Nine row types write LevelId in their own kind setter, as nine explicit setters. The kinds are three different enums plus text; StoredUnitKind is the one owner of the mapping from a kind to a number; a shared base type for the entities would add inheritance to save one line each. The slice review's writer audit found that every production writer of the nine tables (TeamUpdater, PortfolioUpdater, ForecastRoundFinishedRefreshLogHandler, ApiKeyService, RbacAdministrationService, OrganisationStructureMigrator, the snapshot writers and recording handlers, the demo backfills) sets the kind on the model, whose setter writes the level, and that no production raw SQL or ExecuteUpdate touches these tables. So the oracle writes through the stored models; driving nine services would add set-up and no defect it could find.
```

```text
The four daily unique indexes include LevelId. That adds no uniqueness, because the level follows from the kind. No test reads index columns and none should: a schema-shape test would fail with no defect behind it. The Postgres migration is measured by the full backend gate's container migration tests if they apply every migration; otherwise it is not measured in this slice and is measured in A2.
```

##### Constraints

```text
No API answer shows the new value: a row type that is answered as it is hides it. No reader and no query uses it yet.
```

```text
HistoricalSchemaPatch lists each new column of a table an old-schema fixture fills through today's model. ExpandOnlyMigrationGuard and NoPendingModelChangesTest stay green.
```

##### Reuse

StoredUnitKind

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:7

Extend

```text
Knows which stored kind is which level
```

UnitId

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:4

Extend

```text
Holds the level key
```

BlockedCountSnapshot

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlockedCountSnapshot\.cs\:3

Extend

```text
LevelId
```

PercentilesOverTimeSnapshot

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PercentilesOverTimeSnapshot\.cs\:3

Extend

```text
LevelId
```

ProcessBehaviorSnapshot

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/ProcessBehaviorSnapshot\.cs\:10

Extend

```text
LevelId
```

WithinSleSnapshot

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WithinSleSnapshot\.cs\:8

Extend

```text
LevelId
```

UserPermission

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserPermission\.cs\:3

Extend

```text
LevelId
```

RbacGroupMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/RbacGroupMapping\.cs\:3

Extend

```text
LevelId
```

ApiKeyPermission

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/ApiKeyPermission\.cs\:3

Extend

```text
LevelId
```

RefreshType

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshLog\.cs\:5

Extend

```text
LevelId; RefreshType leaves
```

RefreshType

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshType\.cs

CreateNew

```text
Moved out of RefreshLog.cs
```

UnitTypeLossNotice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/UnitTypeLossNotice\.cs\:4

Extend

```text
LevelId
```

LevelId

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:5

Extend

```text
Asks UnitId for the number
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Extend

```text
Columns and the four indexes
```

AddLevelIdToUnitRows

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

AddLevelIdToUnitRows

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:13

Extend

```text
Made by Create-Migration.ps1
```

AddLevelIdToUnitRows

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

AddLevelIdToUnitRows

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

CreateNew

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:15

Extend

```text
Made by Create-Migration.ps1
```

HistoricalSchemaPatch

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs\:25

Extend

```text
The new columns
```

StoredUnitKindTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs\:8

Extend

```text
Level number of every kind
```

LevelIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

CreateNew

```text
Still the same numbers; created in S1
```

KernelStanding

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Extend

```text
RefreshType, if the catalogue lists it by file
```

##### Impact

database

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlockedCountSnapshot\.cs\:9

Changed

```text
Column added
```

database

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserPermission\.cs\:11

Changed

```text
Column added
```

database

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshLog\.cs\:16

Changed

```text
Column added
```

public interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RefreshLogDto\.cs\:12

UnchangedCompatible

```text
Does not show the level
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PercentilesOverTimeSnapshot\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/ProcessBehaviorSnapshot\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WithinSleSnapshot\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/RbacGroupMapping\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/ApiKeyPermission\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshType\.cs

Changed

```text
Moved out of RefreshLog.cs
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/UnitTypeLossNotice\.cs\:1

Changed

```text
LevelId
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:1

Changed

```text
The number of a level key
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:1

Changed

```text
The level number of a kind
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelId\.cs\:1

Changed

```text
Asks UnitId for the number
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Changed

```text
Columns and the four indexes
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Made by Create-Migration.ps1
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261212110000\_AddLevelIdToUnitRows\.Designer\.cs

Changed

```text
Made by Create-Migration.ps1; the time stamp it gives replaces this one
```

migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Made by Create-Migration.ps1
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/HistoricalSchemaPatch\.cs\:1

Migrated

```text
The new columns
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StoredUnitKindTest\.cs\:1

Migrated

```text
Level number of every kind
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

Migrated

```text
Still the same numbers; created in S1
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Migrated

```text
RefreshType, if the catalogue lists it by file
```

##### Agreement

Rows that name a unit by kind and number

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:92

Producer

UnchangedCompatible

```text
Sets the kind, which sets the level
```

Rows that name a unit by kind and number

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/UserWithPermissions\.cs\:58

Producer

UnchangedCompatible

```text
Sets the kind, which sets the level
```

Rows that name a unit by kind and number

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/ForecastRoundFinishedRefreshLogHandler\.cs\:21

Producer

UnchangedCompatible

```text
Sets the kind, which sets the level
```

Rows that name a unit by kind and number

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:157

Producer

UnchangedCompatible

```text
Sets the kind, which sets the level
```

Rows that name a unit by kind and number

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs\:150

Consumer

UnchangedCompatible

```text
Reads the kind until A2
```

##### Not applicable

architectural_tests

```text
The type itself rules out a row without its level, and the existing rules on the kernel and on migrations cover the rest.
```

##### Boundaries

```text
The services that write these rows (permissions, group rules, API keys, refresh log, daily history), on in-process SQLite; the EF migration
```

###### Driven ports

```text
EF Core
```

```text
Row types (Models and set-up Domain) -> UnitId and StoredUnitKind in Models
```

###### Failures

None.

##### Observations

```text
The LevelId column of each row
```

Whole number or empty

```text
Who wrote it
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L8

```text
The level number of a row is the one of its kind, whichever was set or filled
```

Invariant

Domain

The row types

###### Treatment

Finite

###### Cases

```text
Team
```

```text
Portfolio
```

```text
Forecast
```

```text
System
```

```text
All units
```

```text
Every member of the three kinds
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

###### Y6

Stressor

```text
The assumption that the upgrade runs on a small database is wrong: years of daily history and logs
```

```text
One UPDATE per table, no table copied by hand
```

```text
A start some seconds longer
```

```text
A half-filled column
```

```text
On SQLite a crash between the steps; restore the backup, as for every migration
```

Platform

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
