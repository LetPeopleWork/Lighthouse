# Architecture brief: epic\-6455\-s\-level3\-page\-fixes

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
DL33 and DL37 confirmed unchanged. DL13 holds: no code branches on a level number except the S4 rule, which asks for the level right above the Teams through LEVEL_ABOVE_THE_LEAF_UNITS (frontend) and nothing on the backend. DL14 holds: every old Portfolio name the slices touch is renamed in its own refactor commit before the behaviour change (FeatureListOwner kind portfolio to upper, PortfolioSizeNote to UnitSizeNote). Legacy /portfolios and /teams routes stay as they are.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
Paradigm object_oriented, as the repository declares. Carriers: UnitController (API, driving adapter) owns level-aware routing; UpperUnitEndpoints owns upper-unit answers; UpperItemOutlooks (Forecasting application) is the single owner of the walk below items above the Teams; UpperItemOutlook (Forecasting contract record) carries what the walk found; UpperItemFacts (API DTO record) carries it into rows; Feature (domain entity) keeps the rules over an item that holds Team work. No new per-process state; every carrier is built per request.
```
Governed slices: S1, S2, S3, S4

#### D3

```text
Checker per claim: the S3 laws (Teams, size and children of an upper item through the items below it, and a unit's Teams as the union of its items' Teams) are checked by Quint simulation over the model at docs/feature/epic-6455-s-level3-page-fixes/models/upper_items_below.qnt, because they are laws of a pure walk over a finite item tree. No model for S1, S2 and S4: each is a stateless mapping from a unit's level and id to a route or to a set of shown sections, with no shared state, no multi-step protocol, no concurrency and no crash window; their finite domains are covered by native examples. No liveness claim: every path is one synchronous read with no wait, retry or background step.
```
Governed slices: S1, S2, S3, S4

#### D4

```text
Type strength: TypeScript and C# compile-time types. The frontend upper owner of a list and UpperUnitFeatureList carry the unit's level as a plain number in a required field, so an upper list without a level does not compile. The UpperUnitLevel brand is not used there: it would force a cast on every caller and on literal levels in tests, and Biome (Sonar S6564) refuses a bare number alias. A wrong upper level number is not excluded by type; the backend answers it with 404. Property testing: the S3 laws get a seeded generated-tree property in the backend oracle, as UpperItemDatesAndProgressTest already does for progress; S1, S2 and S4 have finite domains and use examples.
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
Levels: the Team level is 1, upper levels are every number above it with no upper bound; the level right above the Teams is the only level with the four sections of S4. Stored settings values are never changed by this feature.
```
Governed slices: S3, S4

#### K2

```text
Backend scenarios drive the application-service port (UnitController and its endpoints built in-process over ServicePortHarness); no web host, no container. No nWave scenario tags in any test.
```
Governed slices: S1, S2, S3, S4

#### K3

```text
DL33: Default size, Ownership, Estimation field and Dependencies belong to the level right above the Teams only; units on other upper levels do not show them; stored values stay untouched
```
Governed slices: S4

#### K4

```text
DL37: approved sketch, the settings page of a unit on level 3 or higher is today's page without those four sections and without the size-check failure line
```
Governed slices: S2, S4

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Every producer and consumer changed here (UnitController routes, FeatureListRowDto, PortfolioDto and the frontend services) ship in the same deployable and change in the same commit; the primary oracles cover them. The legacy routes kept for outside clients do not change.
```

### Boundaries

```text
Frontend: the unit page and settings components through their service fakes (IFeatureService, IUnitService). Backend: UnitController routes /levels/{levelId}/units/{unitId}[/items|/size]
```

#### Driven ports

```text
IFeatureWorkReader (items and their children with their work)
```

```text
IPortfolioRepository.FeatureCountOf (size)
```

```text
Frontend component -> service -> HTTP route -> UnitController -> UpperUnitEndpoints -> Forecasting contract IUpperItemOutlookReader -> WorkItems contract IFeatureWorkReader; nothing points outward
```

#### Failures

##### B1

```text
Unit id not on the given level
```

Refusal

```text
404 from the level route; the frontend shows its existing could-not-load look
```

##### B2

```text
The list or size read fails in transport
```

Indeterminate

```text
List: the notes and grid show the existing failure look with retry. Size: the note shows its could-not-check line, which is now reached only when the read truly failed
```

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

Admitted

```text
Upper item with items below it on any depth
```

nw\-software\-crafter

Admitted

```text
Upper item with no item below it: size 0, no children yet
```

nw\-software\-crafter

Excluded

```text
An upper list or size read without a level
```

nw\-software\-crafter

Unknown

```text
Item whose parent is not admitted by the unit below it
```

maintainer

### Models

Quint

docs\/feature\/epic\-6455\-s\-level3\-page\-fixes\/models\/upper\_items\_below\.qnt

##### Properties

teamsThroughBelow

Invariant

```text
An upper item's Teams are the Team work of the items right above the Teams below it
```

UpperItemOutlook leaf units below

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:9

sizeThroughBelow

Invariant

```text
An upper item's size is the sum of the sizes of the distinct items right above the Teams below it
```

UpperItemFacts size

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:7

childrenThroughBelow

Invariant

```text
An upper item says it has no children only when no item is below it
```

FeatureListRowDto\.HasNoChildWorkItemsYet

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:32

unitTeamsAreItemTeams

Invariant

```text
A unit's Teams are the union of its items' Teams
```

PortfolioDto\.InvolvedTeams

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:16

##### Atoms

State

parentOf

Feature\.ParentReferenceId

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs\:57

None.

State

workOf

Feature\.FeatureWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:134

None.

State

sizeOf

Feature\.Size

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:77

None.

Action

walkBelow

UpperItemOutlooks\.BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:35

None.

##### Assumptions

```text
Items sit on levels 2 to 4 and a parent link is kept only when the parent is one level up
```

```text
Only items right above the Teams hold Team work and a size
```

```text
A unit holds items of its own level only
```

##### Mutants

###### N1

```text
Upper item answers its own Team work (the current defect)
```

###### Kills

teamsThroughBelow

###### N2

```text
Upper item answers its own size (the current defect)
```

###### Kills

sizeThroughBelow

###### N3

```text
Upper item has no children when its own size is 0 (the current defect)
```

###### Kills

childrenThroughBelow

###### N4

```text
Unit Teams from its items' own Team work (the current defect)
```

###### Kills

unitTeamsAreItemTeams

### Closure

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: every level-2 item carries its level-3 parent link
```

```text
Linked children still give Teams, size and children
```

```text
An unlinked item counts under no parent and shows in the without-parent note
```

```text
A failed read or a guessed parent
```

```text
Unmapped states such as New hide children by configuration, not by defect
```

maintainer

#### Y2

Stressor

```text
Assumption negated: parent links form a tree
```

```text
The walk ends: it visits each item once by its seen set
```

```text
An item in a cycle is counted once
```

```text
Endless walk or double count
```

```text
none
```

nw\-software\-crafter

#### Y3

Bypass

```text
Legacy routes /portfolios/{id}/feature-list and /portfolios/{id}/size answer level 2 only
```

```text
Old clients keep their answers
```

```text
A level-3 id there answers 404 as before
```

```text
The app itself calling a legacy route for an upper unit
```

```text
Legacy routes stay level-2 only by design
```

nw\-solution\-architect

#### Y4

SinglePointOfFailure

```text
IOrganisationStructureQuery decides which level is right above the Teams
```

```text
The same structure read decides progress, dates, Teams and size, so they never disagree
```

```text
Structure unreadable: the read fails loudly
```

```text
Teams from one structure and progress from another
```

```text
none
```

nw\-software\-crafter

#### Y5

Stressor

```text
Second stressor set (walkthrough, not executed): a unit on level 4 with items two levels above the Teams; a level-2 unit whose items hold no Team work yet; a deep tree with many items
```

```text
Level 4 walks two rounds; level 2 is unchanged because its items answer their own work; the walk reads one batch per level
```

```text
Slower answer on a very wide tree
```

```text
A level-2 unit changing its answers
```

```text
Wide-tree latency not measured
```

nw\-software\-crafter

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/models\/FeatureListOwner\.ts

Create

```text
The owner of a list moves out of FeatureList.ts in the prefactoring split; its upper variant carries the unit's level
```

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts

Extend

```text
Loses FeatureListOwner to its own file
```

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts

Extend

```text
getFeatureList asks /levels/{level}/units/{id}/items for an upper owner; a team owner keeps /teams/{id}/feature-list
```

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.ts

Extend

```text
The query key holds the level, so a level-2 and a level-3 unit with the same number never share an answer
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

```text
Asks for its list with the unit's level; unitLevel becomes required
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitForecastView\.tsx

Extend

```text
unitLevel becomes required and is passed on
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx

Extend

```text
The refresh of the list names the same owner, with the level
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Units/Detail/UpperUnitFeatureList.anyLevel.test.tsx src/services/Api/FeatureService.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

None.

None.

#### Public oracle

```text
Render the items tab of an upper unit on level 3 (unitLevel 3, id 8) with a feature service whose list answers only for an upper owner of level 3 and id 8, and fails for any other owner
```

```text
The grid lists the unit's items, the held-elsewhere note names the items another unit holds, and the without-parent note shows its count; no failure look; the service test sees GET /levels/3/units/8/items
```

```text
Today's list asks for an owner without a level (/portfolios/8/feature-list), so the fake fails and the tab shows the failure look with no rows and no notes
```

##### Promises

P1

#### Prefactoring

```text
L2 rename plus L4 split, own refactor commit before the behaviour change, behaviour unchanged. FeatureList.ts: split-now, FeatureListOwner moves to models/FeatureListOwner.ts with its kind portfolio renamed to upper (DL14); the schema and the interfaces of one wire answer stay. FeatureService.ts: not-applicable, it holds the IFeatureService port and its one adapter as every services/Api file does; moving only this one breaks the convention its siblings follow, so no move in this slice. useFeatureList.ts: not-applicable, one hook module whose FeatureListLook alias is part of the hook's answer. UpperUnitFeatureList.tsx, UpperUnitForecastView.tsx: not-applicable, one component and its props each. UpperUnitDetail.tsx: not-applicable, the change is one argument to a hook call in the page component. Follow-up made easier: adding the level to the upper owner
```

```text
Every list keeps its route, key and rows; the existing useFeatureList, FeatureService and UpperUnitFeatureList tests stay green unchanged except the renamed kind
```

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/hooks/useFeatureList.test.tsx src/services/Api/FeatureService.test.ts src/pages/Units/Detail
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

Items

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:60

Reuse

```text
Already answers the items of a unit on any level; the defect is only that the frontend never asks it
```

FeatureListOwner

Lighthouse\.Frontend\/src\/models\/FeatureListOwner\.ts\:2

Replace

```text
Its portfolio variant could not name a level; replaced by an upper variant with a required level: number, so a level-less upper list does not compile. Plain number, not the UpperUnitLevel brand: the brand forces casts on every caller and on literal levels in the oracle, and Biome (Sonar S6564) refuses a bare number alias
```

getFeatureList

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts\:69

Extend

```text
Single owner of the list request; no other code builds the list URL
```

featureListKey

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.ts\:11

Extend

```text
Single owner of the list cache key
```

FeatureListOwner

Lighthouse\.Frontend\/src\/models\/FeatureListOwner\.ts\:1

CreateNew

```text
New file from the prefactoring split of FeatureList.ts; no other file owns the owner of a list
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:36

Extend

```text
The upper items tab; already holds unitLevel
```

UpperUnitForecastView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitForecastView\.tsx\:11

Extend

```text
Passes unitLevel on
```

useRefreshFeatureList

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:88

Extend

```text
The page's refresh names the same owner
```

FeatureListSchema

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:5

Reuse

```text
The wire schema of the list stays here unchanged; only the owner type left this file
```

##### Impact

production

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:99

UnchangedCompatible

```text
Team owner unchanged
```

production

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:1

UnchangedCompatible

```text
Team owner unchanged
```

production

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsHeldElsewhereNote\.tsx\:1

UnchangedCompatible

```text
Reads only FeatureListLook
```

test

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.test\.tsx\:37

Migrated

```text
Owner kind renamed; upper owners carry a level
```

test

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts\:421

Migrated

```text
The upper row expects /levels/{level}/units/{id}/items
```

test

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.test\.tsx\:149

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.test\.tsx\:1

Migrated

```text
Renders with a required unitLevel
```

type

Lighthouse\.Frontend\/src\/models\/FeatureListOwner\.ts\:1

Changed

```text
New home of the list owner, upper variant with level
```

type

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:22

Changed

```text
Owner moved out
```

adapter

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts\:69

Changed

```text
Level route for upper owners
```

hook

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.ts\:11

Changed

```text
Key holds the level
```

component

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:40

Changed

```text
Asks with the level
```

component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitForecastView\.tsx\:8

Changed

```text
unitLevel required
```

component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:88

Changed

```text
Refresh owner with the level
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.oneList\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.withoutParent\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/featureListSearch\.everyList\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitForecastView\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

test

Lighthouse\.Frontend\/src\/hooks\/useFeatureList\.refresh\.test\.tsx\:1

Migrated

```text
unitLevel became required on the upper list, and the cached feature-list key now carries the level (["feature-list","upper",level,id])
```

##### Agreement

GET \/levels\/\{levelId\}\/units\/\{unitId\}\/items \-\> FeatureListDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:58

Producer

UnchangedCompatible

```text
Same FeatureListDto the legacy route forwards
```

GET \/levels\/\{levelId\}\/units\/\{unitId\}\/items \-\> FeatureListDto

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts\:69

Consumer

Migrated

```text
Parses the same FeatureListSchema from the level route
```

##### Not applicable

architectural_tests

```text
No dependency, boundary or owner law changes: a frontend service calls a different existing backend route of the same controller
```

##### Boundaries

None.

##### Observations

```text
Rows, held-elsewhere items and without-parent count of the list the tab shows
```

FeatureList

```text
Which route the answer came from; the service test observes that
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
An upper list asks the items route of the unit's own level and id, and its cache key holds both
```

Algebraic

Adapter

FeatureService

###### Treatment

Finite

###### Cases

```text
level 2, id 2 -> /levels/2/units/2/items
```

```text
level 3, id 8 -> /levels/3/units/8/items
```

```text
level 2 and level 3 with the same id get different keys
```

```text
team id 3 -> /teams/3/feature-list
```

```text
Finite mapping over the owner variants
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
Upper items tab on any level
```

Safety

Pass

DesignedNotBuilt

```text
An upper owner without a level does not compile; a wrong level number is answered 404 by the backend
```

###### Evidence

None.

```text
Upper items tab on any level
```

Inhabitation

Pass

DesignedNotBuilt

```text
UpperUnitDetail holds an UpperUnitLevel from the address and passes it down
```

###### Evidence

None.

```text
Upper items tab on any level
```

PublicReachability

Pass

DesignedNotBuilt

```text
address level -> UpperUnitDetail -> UpperUnitForecastView -> UpperUnitFeatureList -> useFeatureList -> FeatureService -> UnitController.Items
```

###### Evidence

None.

```text
Upper items tab on any level
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous read with no wait or retry step
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs

Extend

```text
Adds GET size on the level route: an upper level and an existing unit answer its size, anything else 404
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

```text
Size takes a UnitId and checks the unit on its own level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
The legacy size route hands UnitId.ForPortfolio to the same Size
```

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts

Extend

```text
getUnitSize(level, unit) asks /levels/{level}/units/{unit}/size
```

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts

Extend

```text
getSize goes: its one caller moves to UnitService
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx

Create

```text
PortfolioSizeNote renamed in the prefactoring commit; takes the unit's level and keys its query on level and id
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx

Extend

```text
Renders UnitSizeNote with its level
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitSizeOnAnyLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitSizeOnAnyLevelTest
pnpm --dir Lighthouse.Frontend test src/components/Common/ProjectSettings/ModifyUpperUnitSettings.sizeNote.test.tsx src/services/Api/UnitService.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.test\.ts

None.

None.

#### Public oracle

```text
Through UnitController built over ServicePortHarness: ask the size of a level-3 unit that exists and holds items, of a level-2 unit, and of a number no unit has on level 3; in the frontend, render the settings of a level-3 unit with a unit service that answers the size only for level 3 and that id
```

```text
Level 3 and level 2 answer 200 with the unit's item count and threshold; the missing number answers 404; the settings show no could-not-check line
```

```text
Today Size checks the unit as a Portfolio, so the level-3 unit answers 404 and the settings show Couldn't check this Portfolio's size
```

##### Promises

P2

#### Prefactoring

```text
L2 rename, own refactor commit before the behaviour change, behaviour unchanged. PortfolioSizeNote.tsx: rename to UnitSizeNote.tsx and its component and props (DL14), one component per file, so the rename is the whole move. ModifyUpperUnitSettings.tsx: not-applicable, one component and its props. UnitController.cs, UpperUnitEndpoints.cs, PortfolioController.cs: not-applicable, one class each. UnitService.ts and PortfolioService.ts: not-applicable, a port and its one adapter as every services/Api file holds; moving only these breaks the convention of their siblings. Follow-up made easier: the note taking the unit's level
```

```text
The note's words, threshold and failure line stay; the existing PortfolioSizeNote and sizeNote tests stay green under the new name
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/PortfolioSizeNote\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/ProjectSettings
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

Size

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:232

Extend

```text
Sole owner of the size answer; only its existence check is level-blind
```

FeatureCountOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:19

Reuse

```text
Counts the items of an upper unit by its number on any level
```

WhereTheUnitIs

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:101

Reuse

```text
Existing level-aware existence check every unit route uses
```

addressOf

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:55

Extend

```text
Owner of level route addresses on the frontend; getUnitSize joins it
```

PortfolioSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/PortfolioSizeNote\.tsx\:15

Extend

```text
Keeps its warning on every level; only the read and its key take the level
```

GetPortfolioSize

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:51

Extend

```text
Legacy route hands UnitId.ForPortfolio to Size
```

getSize

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts\:51

Replace

```text
Replaced by UnitService.getUnitSize; its one caller moves
```

UnitSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx\:1

CreateNew

```text
PortfolioSizeNote renamed in its own refactor commit (DL14); same component, keeps its warning on every level
```

PortfolioSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:187

Extend

```text
Renders the note with the level
```

##### Impact

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/PortfolioSizeNote\.test\.tsx\:32

Migrated

```text
Renamed with the component to UnitSizeNote.test.tsx in the prefactoring commit, and fakes UnitService.getUnitSize instead of PortfolioService.getSize
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx\:79

Migrated

```text
Fakes getUnitSize with the level
```

test

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx\:42

Migrated

```text
Drops the PortfolioService.getSize stub; getSize is removed from IPortfolioService
```

test

Lighthouse\.Frontend\/src\/hooks\/useLicenseRestrictions\.test\.ts\:37

Migrated

```text
Drops the PortfolioService.getSize stub; getSize is removed from IPortfolioService
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:119

UnchangedCompatible

```text
Uses FeatureCountOf directly, untouched
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:58

Changed

```text
New size route on the level address
```

endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:232

Changed

```text
Size takes a UnitId
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:51

Changed

```text
Legacy route passes UnitId.ForPortfolio
```

adapter

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:55

Changed

```text
getUnitSize added
```

adapter

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts\:51

Changed

```text
getSize removed from IPortfolioService and PortfolioService; its one caller, the size note, reads UnitService.getUnitSize. The backend legacy route /portfolios/{id}/size stays for outside clients
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx\:1

Changed

```text
Renamed note reading the level route
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:187

Changed

```text
Passes the level to the note
```

test

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.test\.ts\:39

Migrated

```text
Its getSize case is removed with the method; the level size route is pinned in UnitService.test.ts
```

test\-support

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:332

Migrated

```text
createMockPortfolioService drops getSize; the unit service mock gains getUnitSize
```

##### Agreement

GET \/levels\/\{levelId\}\/units\/\{unitId\}\/size \-\> PortfolioSizeDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:25

Producer

Migrated

```text
New level route answering the existing PortfolioSizeDto
```

GET \/levels\/\{levelId\}\/units\/\{unitId\}\/size \-\> PortfolioSizeDto

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:55

Consumer

Migrated

```text
Reads the same size shape from the level route
```

GET \/portfolios\/\{portfolioId\}\/size \-\> PortfolioSizeDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:49

Producer

UnchangedCompatible

```text
Legacy route kept, same answer for level-2 units
```

##### Not applicable

architectural_tests

```text
No dependency, boundary or owner law changes: a route on the existing unit controller calls the existing endpoint
```

##### Boundaries

None.

##### Observations

```text
Status and body of the size route; presence of the could-not-check line in settings
```

PortfolioSizeDto

```text
A slow read from a fast one
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L5

```text
The size route answers 200 for a unit that exists on an upper level and 404 for any other level or number
```

Algebraic

Application

UnitController

###### Treatment

Finite

###### Cases

```text
level 2, existing unit -> 200
```

```text
level 3, existing unit -> 200
```

```text
level 3, a number held on level 2 -> 404
```

```text
level 1 -> 404
```

```text
Finite partition of level kind and existence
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
Size check on any upper level
```

Safety

Pass

DesignedNotBuilt

```text
A number held on another level is 404 by WhereTheUnitIs
```

###### Evidence

None.

```text
Size check on any upper level
```

Inhabitation

Pass

DesignedNotBuilt

```text
Any existing upper unit has a count from FeatureCountOf
```

###### Evidence

None.

```text
Size check on any upper level
```

PublicReachability

Pass

DesignedNotBuilt

```text
ModifyUpperUnitSettings level -> UnitSizeNote -> UnitService.getUnitSize -> UnitController size -> UpperUnitEndpoints.Size
```

###### Evidence

None.

```text
Size check on any upper level
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous read with no retry
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs

Extend

```text
Carries SizeBelow and the leaf unit ids below the item
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs

Extend

```text
Adds LeafUnitsWorkingOn(items): the Teams of held items, through the items below those above the Teams
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs

Extend

```text
One walk (BelowThe) answers dates, progress, Teams and size
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs

Extend

```text
Size and HasNoChildrenYet of an upper item
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
Size and HasNoChildWorkItemsYet from UpperItemFacts when present
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Same, for the item details
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
InvolvedTeams from the leaf unit ids it is handed, not from the items' own work
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

```text
Get and Settings ask IUpperItemOutlookReader.LeafUnitsWorkingOn for the unit's Teams
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs

Extend

```text
Each unit of a level list hands PortfolioDto the same Teams
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperItemTeamsAndSizeTest|FullyQualifiedName~UpperItemOutlooksTest|FullyQualifiedName~UpperItemDatesAndProgressTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksTest\.cs

None.

None.

#### Public oracle

```text
Over ServicePortHarness: a level-3 unit holds an item with two level-2 children, each held by a level-2 unit and worked on by Teams Atlas and Borealis with 3 and 2 Work Items; ask UnitController Get and Items for level 3, and Get for the level-2 unit; plus a seeded generated-tree property over trees of items on levels 2 to 4
```

```text
Level 3 names Atlas and Borealis as its Teams; the item's row has Size 5 and HasNoChildWorkItemsYet false; a level-3 item with no item below has Size 0 and HasNoChildWorkItemsYet true; the level-2 unit's Teams and rows are as before; the property matches the reference sums for every generated tree
```

```text
Today the level-3 unit lists 0 Teams and the item shows Size 0 with HasNoChildWorkItemsYet true, because both come from the item's own Team work
```

##### Promises

P3

#### Prefactoring

```text
One decision per touched file. UpperItemOutlook.cs, IUpperItemOutlookReader.cs, UpperItemFacts.cs, FeatureListRowDto.cs, FeatureDto.cs, PortfolioDto.cs, UpperUnitEndpoints.cs, UpperUnitCollectionEndpoints.cs: not-applicable, each holds one type. UpperItemOutlooks.cs: not-applicable, its second type ItemsBelow is a private nested class of the walk and is not a type of its own. No preserving move precedes the behaviour
```

```text
Not applicable: no move
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperItemDatesAndProgressTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:35

Extend

```text
The one walk below upper items, already used for dates and progress; Teams and size read the same items it finds, so the answers never disagree
```

LeafUnitIdsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:159

Reuse

```text
Domain rule for the Teams of items that hold work; applied to the items right above the Teams found below
```

Size

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:77

Reuse

```text
Size of an item right above the Teams, default-sized items counting 0 as on level 2
```

TeamIdsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs\:28

Reuse

```text
Left as is: its one production caller, ForecastUpdater, recomputes the forecasts of a unit's Teams; an upper item's date comes from the items right above the Teams, whose own units hold those Teams
```

HasNoChildWorkItemsYet

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:69

Reuse

```text
Stays the rule for items that hold Team work; an upper item's answer comes from UpperItemFacts
```

UpperItemOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:9

Extend

```text
Contract record of the walk gains SizeBelow and leaf units below
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:4

Extend

```text
Reader of the walk gains LeafUnitsWorkingOn
```

UpperItemFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:7

Extend

```text
Carries the walk's answers into rows
```

HasNoChildWorkItemsYet

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:32

Extend

```text
Row takes size and children from UpperItemFacts
```

HasNoChildWorkItemsYet

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:30

Extend

```text
Details take size and children from UpperItemFacts
```

InvolvedTeams

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:16

Extend

```text
Teams handed in
```

LeafUnitIdsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:146

Extend

```text
Unit Teams from the reader
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:74

Extend

```text
Level lists hand the same Teams
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:53

UnchangedCompatible

```text
Already turns UpperItemOutlook into UpperItemFacts; carries the new fields with no change
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:136

UnchangedCompatible

```text
Keeps TeamIdsOf, see reuse
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsAboveTheTeamsTest\.cs\:22

Migrated

```text
Mocks IUpperItemOutlookReader; the record gains fields
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:161

UnchangedCompatible

```text
TeamIdsOf unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:69

UnchangedCompatible

```text
Item rules unchanged
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:9

Changed

```text
New fields
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:4

Changed

```text
New method
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:35

Changed

```text
Walk answers Teams and size
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:7

Changed

```text
Size and no-children
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:32

Changed

```text
Upper values from facts
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:30

Changed

```text
Upper values from facts
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:16

Changed

```text
Teams handed in
```

endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:146

Changed

```text
Teams from the reader in Get and Settings
```

endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:74

Changed

```text
Teams from the reader per unit
```

##### Agreement

FeatureListRowDto and FeatureDto Size\, HasNoChildWorkItemsYet\; PortfolioDto\.InvolvedTeams

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:32

Producer

UnchangedCompatible

```text
Same names and shapes; only the values for upper items change
```

FeatureListRowDto and FeatureDto Size\, HasNoChildWorkItemsYet\; PortfolioDto\.InvolvedTeams

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:74

Consumer

UnchangedCompatible

```text
Reads the same fields
```

##### Not applicable

None.

##### Boundaries

None.

##### Observations

```text
PortfolioDto.InvolvedTeams; row Size and HasNoChildWorkItemsYet
```

Unit and row DTOs

```text
Teams the reader may not read, which are left out by RBAC as before
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L2

```text
An upper item's Teams are the Team work of the items right above the Teams below it, and a unit's Teams are the union over its items
```

Invariant

Application

UpperItemOutlooks

###### Treatment

Broad

###### Generator

```text
Trees of items on levels 2 to 4, parent one level up or none, Team work and size only on level 2, a unit holding items of its own level
```

up to 12 items\, 3 Teams

fixed seed\, printed on failure

###### Must include

```text
a level-3 item with no item below
```

```text
a level-4 item two levels above the Teams
```

```text
a level-2 child held by no level-2 unit
```

3 levels

```text
No shrinking library: the failing tree is printed with its seed and replayed by that seed
```

```text
Reference sum over items whose parent chain reaches the root
```

```text
Teams from the item's own work
```

###### Evidence

docs\/feature\/epic\-6455\-s\-level3\-page\-fixes\/models\/upper\_items\_below\.qnt

###### L3

```text
An upper item's size is the sum of the sizes of the distinct items right above the Teams below it, and it has no children only when no item is below it; a level-2 item's answers are unchanged
```

Invariant

Application

UpperItemFacts

###### Treatment

Broad

###### Generator

```text
Same trees as the Teams law
```

up to 12 items

fixed seed\, printed on failure

###### Must include

```text
a level-3 item with no item below
```

3 levels

```text
Seed replay of the printed tree
```

```text
Reference sum of Feature.Size over items whose parent chain reaches the root
```

```text
Size and no-children from the item's own Team work
```

###### Evidence

docs\/feature\/epic\-6455\-s\-level3\-page\-fixes\/models\/upper\_items\_below\.qnt

##### Refuted

None.

##### Claims

###### C1

```text
An upper item's Teams, size and children come from the same walk as its progress
```

```text
Two walks would let progress say 1 child while size says 0
```

UpperItemOutlooks

```text
Item ids of the unit
```

UpperItemOutlooks\.OutlookOfEach

FeatureListRows\, UpperUnitEndpoints

```text
Unit Get and Items answers
```

```text
IFeatureWorkReader.TeamIdsOf, kept for ForecastUpdater only
```

##### States

None.

##### Models

None.

##### Closure

```text
Teams, size and children through the items below
```

Safety

Pass

DesignedNotBuilt

```text
quint verify of the four laws passed over every tree of five items; each current-defect mutant was killed by quint run
```

###### Evidence

None.

```text
Teams, size and children through the items below
```

Inhabitation

Pass

DesignedNotBuilt

```text
A level-3 item with linked level-2 children yields non-empty Teams and size in the model
```

###### Evidence

None.

```text
Teams, size and children through the items below
```

PublicReachability

Pass

DesignedNotBuilt

```text
UnitController Get/Items -> UpperUnitEndpoints / FeatureListRows -> IUpperItemOutlookReader -> UpperItemOutlooks.BelowThe -> IFeatureWorkReader.ChildrenOf
```

###### Evidence

None.

```text
Teams, size and children through the items below
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: the walk is bounded by the levels and its seen set, inside one synchronous read
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
The Forecasting adapters stay reachable from outside the module only through the composition root: the new wiring of UpperUnitEndpoints and UpperUnitCollectionEndpoints to IUpperItemOutlookReader adds no direct use of a Forecasting adapter type. It does not check that the endpoints avoid Forecasting application types; the API is a legal caller of that layer, and the behavioural rows carry the outcome
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest.TheForecastingAdapters_AreReachedFromOutsideOnlyByTheCompositionRoot
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts

Extend

```text
isRightAboveTheLeafUnits(level): the one helper the S4 rule asks, next to LEVEL_ABOVE_THE_LEAF_UNITS
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx

Extend

```text
Renders FeatureSizeComponent, OwnershipComponent, EstimationFieldComponent and DependenciesComponent only when the helper says so; the rest of the page unchanged
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.ts

Extend

```text
Gains a required sixth parameter level: number after stored; the Default size blockers apply only where that section shows, so a hidden section never blocks a save
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.levelSections\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/ProjectSettings/ModifyUpperUnitSettings.levelSections.test.tsx src/components/Common/ProjectSettings/portfolioAutoSaveBlockers.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.test\.ts

None.

None.

#### Public oracle

```text
Render the settings of a level-3 unit and of a level-2 unit through ModifyUpperUnitSettings with their service fakes
```

```text
Level 3 shows none of Default size, Ownership, Estimation field, Dependencies, and every other section as today; level 2 shows all four; a level-3 unit whose stored size values would fail the Default size checks still saves
```

```text
Today the four sections render on every level
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
portfolioAutoSaveBlockers takes a required sixth parameter level: number, after stored: portfolioAutoSaveBlockers(s: IPortfolioSettings, system: IWorkTrackingSystemConnection | null, isDefault: boolean, getTerm: (key: string) => string, stored: IStoredStateSettings | undefined, level: number): string[]. The Default size checks (default number of items, size percentile and history) run only when isRightAboveTheLeafUnits(level); every other check runs on every level. Required, not optional: an upper unit's settings always know their level, and a required parameter cannot be forgotten. ModifyUpperUnitSettings passes its level prop. The five-argument blockersOf helper in portfolioAutoSaveBlockers.test.ts migrates in the same delta as the signature change, passing the level.
```

##### Constraints

None.

##### Reuse

LEVEL\_ABOVE\_THE\_LEAF\_UNITS

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:7

Extend

```text
The one name of the level right above the Teams; DL13 lets only such a rule name it
```

ModifyUpperUnitSettings

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:69

Extend

```text
Already holds the level prop; the four sections are its children
```

portfolioAutoSaveBlockers

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.ts\:10

Extend

```text
Sole owner of what blocks an upper unit's save
```

##### Impact

production

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:169

UnchangedCompatible

```text
Already passes the level
```

production

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:509

UnchangedCompatible

```text
Already passes the level
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.test\.ts\:28

Migrated

```text
Declared S4 support: its blockersOf helper passes the level as the new required sixth argument, in the same delta as the signature change
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:204

UnchangedCompatible

```text
Backend stays as is; stored values untouched (DL33)
```

model

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:7

Changed

```text
isRightAboveTheLeafUnits helper
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:261

Changed

```text
Four sections only on the level right above the Teams
```

function

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.ts\:10

Changed

```text
Required sixth parameter level: number; Default size blockers only where the section shows
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
UnitLevel.ts: not-applicable, it holds the level constants and the UpperUnitLevel brand of one concept, no type to move. ModifyUpperUnitSettings.tsx: not-applicable, one component and its props. portfolioAutoSaveBlockers.ts: not-applicable, one function with its private helper. No move eases the change
```

agreement

```text
Frontend rendering only; no shared contract changes and the saved settings body keeps every field
```

architectural_tests

```text
The DL13 rule (only a rule tied to the level right above the Teams names it) has no executable check in the repository; the review checks it
```

##### Boundaries

None.

##### Observations

```text
Which settings sections the page shows
```

Rendered sections

```text
Stored values of hidden sections, which stay untouched
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
The four sections show exactly when the unit's level is the level right above the Teams
```

Algebraic

Domain

UnitLevel

###### Treatment

Finite

###### Cases

```text
level 2 -> shown
```

```text
level 3 -> hidden
```

```text
level 4 -> hidden
```

```text
Finite partition: the level right above the Teams or any other upper level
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
Level-bound settings sections
```

Safety

Pass

DesignedNotBuilt

```text
One helper decides; a hidden section adds no blocker
```

###### Evidence

None.

```text
Level-bound settings sections
```

Inhabitation

Pass

DesignedNotBuilt

```text
Level 2 keeps all four
```

###### Evidence

None.

```text
Level-bound settings sections
```

PublicReachability

Pass

DesignedNotBuilt

```text
Unit settings page -> ModifyUpperUnitSettings level -> isRightAboveTheLeafUnits
```

###### Evidence

None.

```text
Level-bound settings sections
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: a pure render decision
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
