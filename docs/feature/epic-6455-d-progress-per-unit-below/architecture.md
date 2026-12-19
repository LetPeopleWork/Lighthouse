# Architecture brief: epic\-6455\-d\-progress\-per\-unit\-below

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Owner chain (OO): ItemsHeldByUnit (new value object in the Forecasting contract) counts, per unit holding any item directly below an upper item, how many of those items it holds and how many are done; UpperItemOutlooks produces it; UpperItemFacts carries it; FeatureListRowDto and FeatureDto drop holders the reader may not open (as Projects already does) and emit UnitBelowProgressDto; the frontend Feature model owns turning either shape into progress holders and an overall; FeatureProgressIndicator only renders them. No decision about one holder lives in an application service or in the component.
```

#### D2

```text
One component, one rule, every level (DL52, DL53, DL13): FeatureProgressIndicator loses its separate branch for upper items and renders from Feature.getProgressHolders and Feature.getOverallProgress. The data shape picks the source (Team work for leaf-unit items, unitsBelow for upper items), never a level number. A holder link goes to unitAddress(holder level, holder id); a Team holder carries no level and defaults to the leaf level constant, which is not a branch. The rule is level 2 as it is today: a single holder replaces Overall only when it has work and its total equals the item total; otherwise Overall plus one row per readable holder (no rows when none is readable). The details icon sits only on Overall, or on the single holder when it replaces Overall, and opens the existing dialog listing all children of the item; rows have a name link and no icon.
```

#### D3

```text
Overall for an upper item stays the distinct directly-below children (ProgressDone and ProgressTotal as today). A child held by several units counts once in Overall and once in each holder row, so holder totals can sum to more than Overall. Children held by a unit the reader may not open count in Overall only.
```

#### D4

```text
Cross-layer algebra. Domain (Forecasting): state = tree of items with held-by sets; operation = group directly-below children by holding unit; observation = (unit id, name, level, done, total) per holder plus overall done and total. Application (API DTO): operation = drop holders outside the readable upper-unit set; observation = UnitsBelow list, absent holder never named. Adapter (HTTP JSON and zod): unitsBelow missing parses to empty. UI: Feature turns either shape into holders and overall; the component draws them. Infrastructure: no new storage, endpoint, query or recovery path; the children and their holders are already loaded by FeatureWorkReader.ChildrenOf with UpperUnits included.
```

#### D5

```text
Formal verification mapping: No model for the holder derivation: it is a pure function over one loaded snapshot with no shared mutable state, multi-step protocol, retry, crash window or concurrency. Quint, TLA+ and Agda are not applicable; its laws are checked by a seeded generated property on the pure core in the default suite (Broad law in S1) and finite examples. No liveness claim: nothing is awaited or retried by this change. Quint is installed; TLC is absent and not needed.
```

#### D6

```text
Type strength: C# records and TypeScript with zod at the parse boundary; the checker proves only the shape. Counts are non-negative and done is at most total by construction (ItemsHeldByUnit is only built by counting; a holder with zero children is never built); zod rejects a negative count. Bypass: any JSON body can be hand-built, so the property law on the producer, not the type, carries the done-at-most-total claim.
```

#### D7

```text
DEVOPS in one line: no platform risk (no new endpoint, storage, job or configuration); usage data N/A because this extends the existing Progress column and the existing items tab, so there is no new feature to count.
```

#### D8

```text
Loading and failure looks: same as level 2 today (DL53). The Progress cells draw from rows of the keyed useFeatureList query, so the list status look already covers them; no new loading look, fetch or state. The details dialog keeps its useFeatureChildItems loading and failure look.
```

#### D9

```text
Two slices, as the product fixed them: S1 (units below in Progress, backend and frontend, one vertical path) and S2 (the items word of a level-3 unit, frontend only). They share one code target, UpperUnitFeatureList.tsx, edited in different regions; S2 depends on nothing in S1, so either order works. Not merged, to keep the observation of each promise separate.
```

#### D10

```text
Closed by DL53: same component and same behavior on every level. With several holders the icon stays on Overall and the dialog lists all children of the item; rows carry a name link and no icon. Consequence: loading behavior is the same as level 2 today, so no new loading look is added for the Progress cell.
```

### Constraints

#### K1

```text
Bounds: no input bound is added. unitsBelow holds at most one entry per distinct unit holding a directly-below child; no cap, and counts are plain non-negative integers. Holders the reader cannot open are never named or linked, and their children still count in Overall. Deviation: none.
```

#### K2

```text
Binding maintainer decisions: DL13 (no level number branch, level 2 and level 10 behave the same), DL14 (touched Portfolio and Team names renamed in their own refactor commit), DL50, DL52, W15. Terms are written as the configurable words; American spelling; no comments citing ids.
```

#### K3

```text
Test substrate: backend NUnit 4.6 with Moq, driving FeatureListRows.Of and UpperItemOutlooks, no web host and no container; frontend Vitest with React Testing Library and MemoryRouter through the real components. Fast loop: pwsh Lighthouse.Backend/Test-Fast.ps1 and pnpm test --changed. Per-test default budgets apply and no derogation is requested; the property runs on the pure core within the default budget.
```

#### K4

```text
Maintainer decisions DL50, DL52 and W15 bind this feature; sketch approved; no level-number branch (DL13); touched Portfolio/Team names renamed (DL14).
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

```text
Unit feature-list read (FeatureListRows.Of behind the unit feature-list endpoint) and the UpperUnitFeatureList component
```

#### Driven ports

```text
IUpperItemOutlookReader
```

```text
IFeatureWorkReader
```

```text
API DTO depends on Forecasting contracts; Forecasting application depends on WorkItems contracts; the frontend component depends on the Feature model; nothing depends back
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

None.

### States

Admitted

```text
An upper item with one or more readable holders, each with total at least 1 and done at most total
```

UpperItemOutlooks

Excluded

```text
A holder row for a unit the reader may not open, or a holder with zero children
```

FeatureListRowDto

Unknown

```text
Unit renamed or moved between the read of children and the read of names; names come from the same loaded snapshot, residue accepted
```

UpperItemOutlooks

### Models

None.

### Closure

None.

### Risks

#### Y1

Stressor

```text
Negate: every holder is readable. All holders unreadable.
```

```text
Overall shows the true done and total of the children
```

```text
No holder rows
```

```text
Naming or linking an unreadable unit
```

```text
Reader sees only Overall
```

FeatureListRowDto

#### Y2

Stressor

```text
Negate: a child has one holder. A child held by two units, or by none.
```

```text
Overall counts the child once
```

```text
Holder totals sum above Overall; an item with no holder gets no rows
```

```text
Overall counted twice
```

```text
Overall vs row sums may differ by design
```

UpperItemOutlooks

#### Y3

Bypass

```text
Hand-built JSON for unitsBelow with done above total or a negative count
```

```text
Component does not crash
```

```text
Bar shows what was sent
```

```text
Crash of the list
```

```text
Producer is the only guard; zod checks non-negative integers only
```

Feature

#### Y4

SinglePointOfFailure

```text
Second stressor set walked over the finished design: slow connection, stale cached list, unit deleted, level renamed, level 10 unit
```

```text
List status look, keyed query; words come from the loaded levels
```

```text
Fallback words until levels are read
```

```text
Stale answer shown as current; a level number branch
```

```text
Walkthrough only, not executed
```

UpperUnitFeatureList

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemsHeldByUnit\.cs

Create

```text
Value object: unit id, name, level, how many directly-below items it holds and how many are done
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs

Extend

```text
Carries the holders of the items directly below
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs

Extend

```text
Groups the directly-below children by holding unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs

Extend

```text
Passes the holders on to the row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitBelowProgressDto\.cs

Create

```text
Wire shape of one readable holder row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
Emits UnitsBelow without unreadable units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Same emission for the other reads of an item
```

Lighthouse\.Frontend\/src\/models\/Feature\.ts

Extend

```text
unitsBelow in schema and class; getProgressHolders and getOverallProgress
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx

Extend

```text
Drops ItemsBelowProgress; renders the holders and overall on every level; prop teams renamed leafUnits
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

```text
Passes leafUnits prop name
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx

Extend

```text
Passes leafUnits prop name
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx

Extend

```text
Passes leafUnits prop name
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx

Create

```text
Rename of TeamFeatureList (file, component, tests) to a unit-level name, in its own refactor commit
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Additive unitsBelow in the item schemas; checked by the openapi-contract CI step
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Units/Detail/UpperUnitFeatureList.unitsBelow.test.tsx src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitsBelowTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksUnitsBelowTest\.cs

None.

None.

#### Public oracle

```text
Open the items tab of a level-3 unit whose Initiative has children held by two Portfolios, one the reader may open: render UpperUnitFeatureList with the rows the item list read produces; run the same rows at level 2 and level 10
```

```text
Overall plus one row for the readable Portfolio (its total is below the item total); its name links to that Portfolio page, the row has no icon, and the details icon on Overall opens the dialog of all the item children; the unreadable Portfolio has no row and no name and its children still count in Overall; a single holder whose total equals the item total replaces Overall; level 2 and level 10 render the same
```

```text
Keeping the separate upper branch (shows N of M only), putting an icon on rows, filtering by a level number, or naming the unreadable unit, fails the oracle
```

##### Promises

P1

P3

#### Prefactoring

```text
Two separate commits before the change that removes the upper branch. First: rename the FeatureProgressIndicator prop teams to leafUnits and its callers (UpperUnitFeatureList, TeamFeatureList, deliveryFeatureRow). Second: rename TeamFeatureList (file, component, its oneList, rows and plain test files and importers) to LeafUnitFeatureList. Behaviour unchanged. Per file: FeatureProgressIndicator.tsx holds one exported component plus ItemsBelowProgress, which the change deletes, so no split; Feature.ts holds one class with its schema and interface, one concept, not-applicable; the callers hold one component each; all new backend files hold one type each.
```

```text
Level 2 and delivery rows render exactly as before
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx src/pages/Units/Detail/UpperUnitFeatureList.test.tsx src/pages/Teams/Detail/TeamFeatureList.test.tsx
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

FeatureProgressIndicator

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:61

Extend

```text
Owns the Overall plus rows look of level 2 Teams; DL52 requires the same component on every level
```

Feature

Lighthouse\.Frontend\/src\/models\/Feature\.ts\:164

Extend

```text
Owns per-unit progress today (getTotalWorkForTeam); extended so it also derives holders and overall for upper items, keeping the decision with the data
```

UpperItemOutlooks

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:13

Extend

```text
Already walks the children of each upper item and counts done; the per-holder count is the same walk grouped by unit
```

UpperItemOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:10

Extend

```text
Existing carrier of per-item progress facts; an added member beats a parallel reader
```

UpperItemFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:12

Extend

```text
Existing hand-off from the outlook reader to the row DTOs
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:14

Extend

```text
Its Projects filter by readableUpperUnitIds is the same rule needed for holders; reuse that set instead of a second readability check, as CreateInvolvedTeamDtos does for Teams
```

ItemsHeldByUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:10

CreateNew

```text
No candidate holds per-unit counts: EntityReferenceDto has no counts or level, FeatureWork and TotalWork are keyed by Team id, UpperItemOutlook.LeafUnitsBelow lists Teams only
```

UnitBelowProgressDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/EntityReferenceDto\.cs\:5

CreateNew

```text
EntityReferenceDto carries id and name only; the row needs level, done and total, and widening EntityReferenceDto would change every reader of it
```

ProgressIndicator

Lighthouse\.Frontend\/src\/components\/Common\/ProgressIndicator\/ProgressIndicator\.tsx\:1

Reuse

```text
The bar and title look of every row, unchanged
```

unitAddress

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:8

Reuse

```text
Link to the page of a unit on any level
```

ItemsHeldByUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemsHeldByUnit\.cs\:1

CreateNew

```text
No candidate holds per-unit counts: EntityReferenceDto has no counts or level, FeatureWork and TotalWork are keyed by Team id, UpperItemOutlook.LeafUnitsBelow lists Teams only
```

UnitBelowProgressDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitBelowProgressDto\.cs\:1

CreateNew

```text
EntityReferenceDto carries id and name only; the row needs level, done and total, and widening it would change every reader of it
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:10

Extend

```text
Other reads of an item use the same facts and readable set; same emission
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:36

Extend

```text
Caller of the indicator; only the prop name changes
```

TeamFeatureList

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:1

Extend

```text
Caller of the indicator; only the prop name changes
```

featureColumns

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:199

Extend

```text
Caller of the indicator; only the prop name changes
```

LeafUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx\:1

CreateNew

```text
Same component under its unit-level name; no other file owns a leaf unit item list
```

FeatureDto

Lighthouse\.Backend\/openapi\/v1\.json\:14161

Extend

```text
Published API description that lists the item DTOs; kept in step with them
```

##### Impact

api\-json\-contract

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:14

Changed

```text
Adds unitsBelow to each row; existing fields unchanged
```

api\-json\-contract

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:10

Changed

```text
Adds unitsBelow; other readers (portfolio features, delivery, clients) ignore an added field
```

frontend\-schema

Lighthouse\.Frontend\/src\/models\/Feature\.ts\:117

Changed

```text
zod schema and class gain unitsBelow with default empty
```

frontend\-component

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:61

Changed

```text
Branch removed; prop renamed
```

frontend\-consumer

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:1

Migrated

```text
Only the prop name changes; its leaf-unit rows render as before
```

frontend\-consumer

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:1

Migrated

```text
Only the prop name changes
```

frontend\-consumer

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:78

Migrated

```text
Prop name changes; upper rows now show holders
```

test\-support

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx\:55

UnchangedCompatible

```text
Builders default unitsBelow to empty; the old items-below test file is replaced by the new oracle
```

test

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.itemsBelow\.test\.tsx\:1

Changed

```text
Pins the removed branch (done of total label); replaced by unit-holder cases
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:1

UnchangedCompatible

```text
New files are picked up by the project glob; no package or lock change
```

backend\-contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemsHeldByUnit\.cs\:1

Changed

```text
New value object; no consumer exists yet
```

backend\-contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/UpperItemOutlook\.cs\:10

Changed

```text
Gains a defaulted UnitsBelow member; constructors with the old arguments keep compiling and tests using them stay valid
```

backend\-application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:15

Changed

```text
Groups the children by holder; other readers of the same class (LeafUnitsWorkingOn) unchanged
```

backend\-dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:12

Changed

```text
Carries the holders; Of maps them
```

backend\-dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitBelowProgressDto\.cs\:1

Changed

```text
New wire record
```

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx\:1

Migrated

```text
TeamFeatureList renamed with its three test files and its importers TeamFeaturesView, featureListSearch.everyList.test, featureChildItemsDialog.test, levelNumberPlaces.enforcement.test
```

api\-description

Lighthouse\.Backend\/openapi\/v1\.json\:1

Changed

```text
Additive unitsBelow property on the item list row and item schemas; existing clients ignore it; the openapi-contract check sees only an addition
```

##### Agreement

unitsBelow in the item list JSON

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:14

Producer

Migrated

```text
Emits the readable holders of an upper item
```

unitsBelow in the item list JSON

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:10

Producer

Migrated

```text
Same holders on the other item reads
```

unitsBelow in the item list JSON

Lighthouse\.Frontend\/src\/models\/Feature\.ts\:117

Consumer

Migrated

```text
Parses unitsBelow, absent means empty
```

unitsBelow in the item list JSON

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:61

Consumer

Migrated

```text
Draws the holders
```

unitsBelow in the item list JSON

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:710

Consumer

UnchangedCompatible

```text
Reads the old fields; an added member breaks nothing
```

##### Not applicable

contract_tests

```text
Producer and consumer ship in one deployable and change in the same commit; the S1 oracle drives rows through the real components and the backend support test drives FeatureListRows.Of, so no separate contract test
```

architectural_tests

```text
No new dependency or boundary law is reachable: Forecasting contracts and API DTO direction is unchanged and already held by the existing architecture suite; DL13 parity is falsified by the oracle running level 2 and level 10 rows through the same component
```

##### Boundaries

```text
FeatureListRows.Of (item list read) rendered by UpperUnitFeatureList
```

###### Driven ports

```text
IUpperItemOutlookReader.OutlookOfEach
```

```text
DTO to Forecasting contract; component to Feature model
```

###### Failures

####### B2

```text
The item list could not be loaded
```

Retry

```text
The list status look shows could not load with the existing retry; no Progress cell is drawn from older data
```

##### Observations

```text
Per upper item: overall done and total of directly-below children, and for each readable holding unit its id, name, level, done and total
```

ProgressObservation\(overall\, holders\[\]\)

```text
Which child belongs to which holder; unreadable holders; children of children
```

##### Equality

unit holders

```text
Two rows are equal when overall done and total match and the readable holders match as a set by unit id with equal done and total; order is by name then id
```

##### Constructors

ItemsHeldByUnit\.Of

ItemsHeldByUnit\.Of\(Unit unit\, int total\, int done\)

Feature\.getProgressHolders

getProgressHolders\(leafUnits\: IEntityReference\[\]\)\: ProgressHolder\[\]

##### Laws

###### L2

```text
For any forest of items, each holder of an upper item has done at most total, total at least 1, and equals the number of directly-below children listing it among their holders; Overall equals the distinct directly-below children, whether or not each child has a holder
```

Invariant

Domain

UpperItemOutlooks

###### Treatment

Broad

###### Generator

```text
Forests of upper items with 0 to 8 directly-below children, each held by 0 to 3 of 4 units, each Done or not, children of children mixed in
```

children at most 8\, units at most 4\, depth at most 3

Seeded System\.Random\, seed printed on failure and replayable

###### Must include

```text
a child held by two units
```

```text
a child held by no unit
```

```text
a Done child
```

depth at most 3

```text
Explicit: drop one child, then one holder, then one level, until the failure stops
```

```text
Brute-force count over every child and every unit, written separately from the grouping code
```

```text
A mutant that counts grandchildren, or ignores Done, or builds a holder with zero children, or counts a multi-holder child twice in Overall, fails the property
```

###### Evidence

None.

###### L3

```text
A holder the reader may not open is absent from UnitsBelow while ProgressDone and ProgressTotal stay the same
```

Invariant

Application

FeatureListRowDto

###### Treatment

Finite

###### Cases

```text
two holders, one unreadable: one row, Overall unchanged
```

```text
all holders unreadable: no rows, Overall unchanged
```

```text
all readable: every holder present
```

```text
Closed readable-or-not partition over a handful of holders; examples cover it
```

###### Evidence

None.

###### L5

```text
The component follows level 2 rule: a single holder replaces Overall only when it has work and its total equals the item total, else Overall plus one linked row per readable holder (Overall only when none is readable or the only holder has no work); the icon is on Overall or the single holder only, never on rows, and lists all children; the same for a Team holder and a holder on any upper level
```

Invariant

Adapter

Feature

###### Treatment

Finite

###### Cases

```text
zero readable holders: Overall only
```

```text
one holder with work and total equal to item total: holder replaces Overall
```

```text
one holder with total below item total: Overall plus its row
```

```text
one holder without work: Overall only
```

```text
two holders: Overall plus two rows, icon on Overall only
```

```text
level 2 Team and level 10 unit rows render identically
```

```text
Six closed shapes; examples cover them
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
A reader never sees the name or link of a unit they may not open in an item Progress
```

```text
Leaks an unreadable unit name and a dead link
```

FeatureListRowDto

```text
readable upper unit ids and holders of the children
```

FeatureListRowDto\.UnitsBelow filter

FeatureProgressIndicator

```text
No row and no name for the unreadable unit; Overall still counts its children
```

```text
A reader of the raw JSON from another endpoint that does not apply the filter; FeatureDto applies the same filter
```

##### States

None.

##### Models

None.

##### Closure

```text
Holders of an upper item progress
```

Safety

Pass

DesignedNotBuilt

```text
Unreadable and zero-child holders are not built; done at most total by counting; property law on the producer
```

###### Evidence

None.

```text
Holders of an upper item progress
```

Inhabitation

Pass

DesignedNotBuilt

```text
Item with two holders, one readable, is buildable from FeatureWorkReader children with UpperUnits
```

###### Evidence

None.

```text
Holders of an upper item progress
```

PublicReachability

Pass

DesignedNotBuilt

```text
UpperItemOutlooks.OutlookOfEach to UpperItemFacts.Of to FeatureListRowDto ctor to FeatureListRows.Of to Feature.fromParsed to FeatureProgressIndicator in UpperUnitFeatureList.tsx
```

###### Evidence

None.

```text
Holders of an upper item progress
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: single synchronous read of one snapshot; nothing waits or retries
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

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Create

```text
Moved out of UpperUnitDetail.tsx by the prefactoring step; then reads the tab and refresh words of its level
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx

Extend

```text
Keeps only the route wrapper after the move
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

```text
Names the items of the list, its search placeholder and its name column with the words of the unit level
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail/UpperUnitDetail.itemsWord.test.tsx src/pages/Portfolios/Detail/UpperUnitDetail.settingsTab.test.tsx src/pages/Units/Detail/UpperUnitFeatureList.test.tsx
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Render the page of a level-3 unit whose levels answer names its items Initiatives and open its items tab; repeat on another upper level with another word
```

```text
The tab, the search placeholder and the name column header all use that unit own items word
```

```text
Reading the Feature term for any of the three, or switching on level number 3, fails the oracle
```

##### Promises

P2

P4

#### Prefactoring

```text
Split UpperUnitDetail.tsx: move the component UpperUnitOnItsLevel (and PORTFOLIO_VIEWS renamed UPPER_UNIT_VIEWS, PortfolioViewType renamed UpperUnitViewType) into UpperUnitOnItsLevel.tsx; the file holds a unit-page component and a separate route wrapper, which are not variants of one type. The pages/Portfolios/Detail folder and the Portfolio-named files this slice does not touch (PortfolioMetricsView, PortfolioDeliveryView and others) stay where they are: the folder is a legacy route home, and UpperUnitOnItsLevel.tsx and UpperUnitDetail.tsx are upper-unit names inside it. Follow-up change: the tab and refresh labels read the unit level words. UpperUnitFeatureList.tsx holds one component and is not-applicable for a split.
```

```text
Router default export, tabs, refresh and all existing behavior unchanged
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail/UpperUnitDetail.settingsTab.test.tsx src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

useLevelItemWords

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.ts\:20

Reuse

```text
Already answers the items words of any level with stand-ins until levels are read; the metrics tab uses it the same way
```

TerminologyOverride

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.tsx\:120

Reuse

```text
Lets FeatureListDataGrid, createNameColumn and the messages read the unit words without new props, as PortfolioMetricsView does
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:36

Extend

```text
Owner of the items list on every upper level
```

UpperUnitOnItsLevel

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:78

Extend

```text
Owner of the tab label and refresh label on every upper level
```

UpperUnitOnItsLevel

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:1

CreateNew

```text
Moved out of UpperUnitDetail.tsx so each file holds one component; no existing file owns it after the move
```

##### Impact

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:78

Migrated

```text
Component moves to its own file; default export of UpperUnitDetail.tsx unchanged for the router
```

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:36

Changed

```text
Terms inside the list come from the level words
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx\:1

UnchangedCompatible

```text
Imports the default export, which stays in UpperUnitDetail.tsx
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.test\.tsx\:1

UnchangedCompatible

```text
Level words fall back to the Feature terms until levels are read, so existing expectations stay
```

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:1

Migrated

```text
Content of UpperUnitDetail.tsx moved verbatim, then reads the level words
```

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:1

Changed

```text
Reduced to the route wrapper; default export and router unchanged
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract is touched: no wire, schema or config changes; the words are read from the existing levels answer
```

contract_tests

```text
No producer and consumer can change apart: one frontend deployable, one commit
```

architectural_tests

```text
No boundary or dependency law is reachable; DL13 parity is falsified by the oracle opening the tab on level 3 and on another upper level
```

##### Boundaries

```text
UpperUnitDetail route rendering the items tab through UpperUnitFeatureList
```

###### Driven ports

```text
useLevels (levels read)
```

```text
page to hook to levels service; no change
```

###### Failures

####### B1

```text
The levels could not be read
```

Indeterminate

```text
The Feature terms stand in, as on level 2 today; no word is invented
```

##### Observations

```text
The tab label, the search placeholder and the name column header of an upper unit items tab, and the refresh label
```

strings

```text
Which level the unit is on, beyond the word
```

##### Equality

items words

```text
Equal when the tab, placeholder and name column use the same plural and singular words of the unit level
```

##### Constructors

None.

##### Laws

###### L1

```text
For any upper unit, the tab, search placeholder and name column carry the items word of the unit own level; level 3 and any other upper level behave the same; before the levels are read the Feature terms stand in
```

Invariant

Adapter

UpperUnitFeatureList

###### Treatment

Finite

###### Cases

```text
level 3 with custom word: tab, placeholder, column use it
```

```text
level 10 with another word: same
```

```text
levels not yet read: Feature terms
```

```text
Three closed shapes, a handful of examples cover them
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
The three words of the items tab always come from one source, the unit level words
```

```text
A tab reads Initiatives while its column reads Feature
```

UpperUnitFeatureList

```text
the level number of the page and the levels answer
```

useLevelItemWords

tab label\, FeatureListDataGrid placeholder\, name column

```text
All three show the same custom word
```

```text
A terminology read outside the override, such as a dialog title, keeps the Feature term; none is in the items list
```

##### States

None.

##### Models

None.

##### Closure

```text
Items words of an upper unit tab
```

Safety

Pass

DesignedNotBuilt

```text
One source for the three words by TerminologyOverride scope
```

###### Evidence

None.

```text
Items words of an upper unit tab
```

Inhabitation

Pass

DesignedNotBuilt

```text
A level with a custom item word is built from the levels answer
```

###### Evidence

None.

```text
Items words of an upper unit tab
```

PublicReachability

Pass

DesignedNotBuilt

```text
useLevels to useLevelItemWords to UpperUnitOnItsLevel.tsx tab label and UpperUnitFeatureList.tsx override
```

###### Evidence

None.

```text
Items words of an upper unit tab
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: a render of already loaded words; no wait or retry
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

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperItemsReadTheirUnitsBelowTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
List a level-3 unit's items through the feature list service as a reader who can open the level-2 unit; read the children of a level-3 item and of a level-2 item through the common children read; run an ADO incremental update where only an item's parent link changed
```

```text
The level-3 item's row carries the level-2 unit that holds its child; the children read returns the level-2 items for the level-3 item and the work items for the level-2 item; the item is re-read and gets its parent
```

```text
unitsBelow is empty for the level-3 row, the children read is empty for the level-3 item, or the item keeps no parent
```

##### Promises

P5

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
