# Architecture brief: rights\-on\-answers

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Every answer that names a unit takes the reader's rights as a value the caller must hand in. The optional readable-ids arguments go, because an omitted one silently meant 'show everything'. A place that forgets the rights no longer compiles.
```

#### D2

```text
Rights come only from IRbacAdministrationService (GetReadableTeamIdsAsync, GetReadableUpperUnitIdsAsync), asked once per request with all ids together, never per row. With rights or sign-in switched off, and for a system admin, it returns every id asked for, so those readers see exactly what they see today.
```

#### D3

```text
Filtering happens when an answer is built. Stored numbers, stored closure records, progress and forecasts are not touched and stay computed over all children and all Teams.
```

#### D4

```text
Checker choice: Quint covers every claim of this design (docs/feature/rights-on-answers/models, check_models.sh). One answer is a pure function of what is stored and what the reader may open, so quint verify over the initial states covers every combination within the bounds. TLA+ and Agda are not used: there is no order of events and no unbounded proof to give.
```

#### D5

```text
Code facts in this design are lexical (text search and reading), because code-fact is not run on this machine. The mandatory constructor argument makes the compiler the check that no caller was missed.
```

#### D6

```text
The command-line and MCP clients are not considered, by decision of 2026-12-22: they will be removed or reworked soon.
```

#### D7

```text
No usage-data event: nothing new is offered that could be counted.
```

### Constraints

#### K1

```text
Out of scope by M52: connection names in the levels overview, the refresh status by unit number, and telling whether a Delivery exists by its number.
```

#### K2

```text
A page never names a unit the reader cannot open, and a role reaches neither the units below nor above (DL23). A read above the Teams stays one common read for all levels (DL52, DL59).
```

#### K3

```text
An item that belongs to no unit stays readable by every signed-in reader; this is the existing rule of FeatureReadability and is not changed.
```

#### K4

```text
No answer may ask for rights per row; the number of rights calls and queries of a request does not grow with its rows.
```

#### K5

```text
No new web host, container or host-starting test; no nWave scenario tags in test code.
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
The application-service port: the controllers under Lighthouse.Backend/API called in-process with a rights service that answers for one reader; on the page, the React components with the API service replaced.
```

#### Driven ports

```text
IRbacAdministrationService (which ids may this reader read)
```

```text
IUnitReader.NamesOf (names of Teams by id)
```

```text
IFeatureWorkReader.ChildrenOf (children of an item)
```

```text
API and API/DTO depend on Modules/Access and Modules/OrganisationSetup contracts. No module depends on API. The archived read path depends on no module, service or data type.
```

#### Failures

None.

### Observations

```text
The children answer of an item for one reader: which children are listed and how many are hidden
```

\{items\, hiddenCount\}

```text
which children are hidden, their names, or which units they belong to
```

```text
The line under the children dialog's table, and whether the text 'No items to display' shows
```

text or nothing

```text
the reasons why an item cannot be opened
```

```text
The unit names in an answer: involved Teams, Owning Team, other units of an item, Teams without a forecast
```

set of names

```text
that a further unit takes part, where the answer carries no count
```

```text
Whether an item or Delivery reads as not forecastable, with the count of Teams that hold it back
```

yes or no with a count

```text
the names of the Teams the reader may not read
```

### Equality

O1\, O2\, O3\, O4

```text
Two answers are equal when they list the same children, give the same hidden count, name the same set of units and agree on not forecastable with the same Team count. Order of names and the look of the page are not part of it.
```

### Constructors

None.

### Laws

None.

### Refuted

```text
A page can tell that an item is held back by a Team from the names of the Teams without a forecast.
```

```text
The names carry two facts: that a Team holds the item back, and which one. Filtering the second destroys the first.
```

```text
One Team without a forecast that the reader may not read: no names are left and five places on the page would treat the item as forecastable. The count in the outlook reason now carries the first fact.
```

### Claims

None.

### States

Admitted

```text
A list with some children and a hidden count above zero
```

None.

Admitted

```text
No listed children and a hidden count above zero
```

None.

Admitted

```text
A Team reason with a count higher than the number of names
```

None.

Excluded

```text
An answer whose hidden count and list come from two different rules or two requests
```

None.

Excluded

```text
An answer that names units and was built without the reader's rights
```

None.

### Models

Quint

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

##### Properties

ListsOnlyOpenable

Invariant

```text
Every listed child is one the reader may open.
```

FeatureReadability\.IsReadableBy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs

HidesOnlyWhatIsNotOpenable

Invariant

```text
Every child left out is one the reader may not open.
```

FeatureReadability\.IsReadableBy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs

EveryChildIsListedOrCounted

Invariant

```text
Listed children and hidden count add up to all children.
```

ItemChildrenDto\.HiddenCount

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ItemChildrenDto\.cs

HiddenChildrenNeverBecomeTeamWork

Invariant

```text
An item with children never falls through to Team work items, also when all children are hidden.
```

FeaturesController\.GetFeatureWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

NeverSaysNoItemsWhenSomeAreHidden

Invariant

```text
The dialog says there are no items only when nothing was hidden.
```

WorkItemsDialog

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/WorkItemsDialog\.tsx

NamesOnlyReadableTeams

Invariant

```text
Every Team named is one the reader may read.
```

UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

StaysNotForecastable

Invariant

```text
The page says not forecastable exactly when some Team has no forecast, whoever reads.
```

isHeldBackByATeam

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts

NothingHiddenWhenEverythingIsReadable

Invariant

```text
A reader of everything sees all children, all names and no hidden line.
```

UnitsOpenToReaderLookup\.For

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

##### Atoms

State

children

IFeatureWorkReader\.ChildrenOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

None.

State

unitsOf

Feature\.UpperUnits

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

None.

State

readableUnits

IRbacAdministrationService\.GetReadableUpperUnitIdsAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IRbacAdministrationService\.cs

None.

State

readableTeams

IRbacAdministrationService\.GetReadableTeamIdsAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IRbacAdministrationService\.cs

None.

State

everythingReadable

RbacAdministrationService \(rights off or system admin\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

None.

State

teamsWithoutForecast

NoForecastReason\.TeamHasNoForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemOutlook\.cs

None.

State

hasTeamWorkItems

WorkItemRepository\.ItemsWithParent

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

None.

State

answer

ItemChildrenDto and OutlookReasonDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

None.

Action

init

FeaturesController\.GetFeatureWorkItems and the answers built from UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

```text
One request builds one answer from one read of the rights.
```

##### Assumptions

```text
At most 3 children, 2 upper units and 3 Teams: the rules treat ids alike, so larger sets add no new case; this is an argument, not a checked claim.
```

```text
The rights service answers for the reader and moment of the request; its own correctness is outside the model.
```

```text
Names stand for their ids; two Teams of the same name are treated in the design text, not in the model.
```

##### Mutants

###### N1

```text
K1: list every child
```

###### Kills

ListsOnlyOpenable

###### N2

```text
K2: hide children that belong to no unit
```

###### Kills

HidesOnlyWhatIsNotOpenable

###### N3

```text
K3: count hidden children with a second rule that forgets items in no unit
```

###### Kills

EveryChildIsListedOrCounted

###### N4

```text
K4: decide on the filtered list whether to answer with Team work items
```

###### Kills

HiddenChildrenNeverBecomeTeamWork

###### N5

```text
K5: say 'No items to display' without looking at the hidden count
```

###### Kills

NeverSaysNoItemsWhenSomeAreHidden

###### N6

```text
K6: name every Team without a forecast
```

###### Kills

NamesOnlyReadableTeams

###### N7

```text
K7: decide not forecastable on the names left after filtering
```

###### Kills

StaysNotForecastable

###### N8

```text
K8: filter names also for a reader of everything
```

###### Kills

NothingHiddenWhenEverythingIsReadable

### Closure

```text
Answers name only what the reader may open
```

Safety

Pass

DesignedNotBuilt

```text
quint verify and quint run of All: no violation; all eight mutants violated their invariant. Runtime is not built.
```

##### Evidence

docs\/feature\/rights\-on\-answers\/models\/check\_models\.sh

```text
A reader with some rights gets a list and a count, and a partly named reason
```

Inhabitation

Pass

DesignedNotBuilt

```text
The witnesses NeverAllHidden and NeverPartlyNamed are violated as wanted, so both states can be reached.
```

##### Evidence

docs\/feature\/rights\-on\-answers\/models\/check\_models\.sh

```text
From the rights service through the answer to the page
```

PublicReachability

Pass

DesignedNotBuilt

```text
rights service -> UnitsOpenToReaderLookup.For / FeatureReadability -> answer types -> API service -> dialog, chips, timeline and export. Each step is an existing site or a target of S1 or S2.
```

##### Evidence

docs\/feature\/rights\-on\-answers\/models\/check\_models\.sh

```text
Eventual progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: each answer is computed once inside its request; nothing has to happen later.
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
A new answer type or call site that names a unit without asking for rights
```

```text
Names shown today to readers of everything
```

```text
None
```

```text
A constructor or factory that names units and still has a default for the rights
```

```text
Someone may pass unitReader.NamesOf(...) by hand into a new kind of answer; review has to catch that
```

nw\-software\-crafter

#### Y2

Stressor

```text
Assumption negated: the reader's rights change while a page is open
```

```text
The next read answers with the new rights
```

```text
A list already on screen keeps what it shows until it is read again
```

```text
A cached answer of one reader handed to another; there is no output or response cache in the backend today (text search)
```

```text
The page on screen
```

maintainer

#### Y3

Stressor

```text
Second set, walked through, not run: a unit with 100 items whose Teams the reader may not read
```

```text
Counts of Teams, one rights call for Teams and one for upper units
```

```text
Reasons that show only a count
```

```text
A rights call per item or per Team
```

```text
None
```

nw\-software\-crafter

#### Y4

Stressor

```text
Second set, walked through, not run: a stored Delivery names a Team that was renamed or deleted
```

```text
The count of Teams at closing time
```

```text
The old name is shown only to a reader who may read every Team; others see only the count
```

```text
The old name shown to a reader without rights to it
```

```text
When no Team exists at all any more, the old name is shown to whoever may open the Delivery
```

maintainer

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ItemChildrenDto\.cs

Create

```text
The answer: the rows and the number of children left out
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
GetFeatureWorkItems filters children with one rights call and counts the rest
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated with LIGHTHOUSE_WRITE_OPENAPI=1; the answer turns from a list into an object
```

Lighthouse\.Frontend\/src\/models\/ItemChildren\.ts

Create

```text
Shape and type of the answer
```

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts

Extend

```text
getFeatureWorkItems parses and returns items and hiddenCount
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemsDialogRows\.ts

Extend

```text
The loading, failed and ready decision becomes a function of its own, so an answer that is not a list can use it
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/useFeatureChildItems\.ts

Extend

```text
Hands out hiddenCount; zero while loading or failed
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/WorkItemsDialog\.tsx

Extend

```text
Optional hidden count: the line under the table, and no 'No items to display' when all are hidden
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx

Extend

```text
Passes the hidden count to the dialog
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

```text
Passes the hidden count to the dialog
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx

Extend

```text
Passes the hidden count to the dialog
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Acceptance.RightsOnAnswers.ChildrenTheReaderMayOpenTest
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/FeatureListDataGrid/featureChildItemsDialog.hiddenItems.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
A reader who may open only the level-3 unit opens the children of an item: four children, one in a unit they may open, one in no unit, two only in units they may not open. Repeat with the parent item in no unit, with all children hidden, with one hidden child, and with rights switched off.
```

```text
The answer lists the two children they may open and says hiddenCount 2. The dialog shows them and under the table: 2 more items you can't open (1 more item you can't open for one). All hidden: an empty list with the full count, no Team work items, and only the line, without 'No items to display'. Rights off: all four and no line. The item's progress stays that of all children.
```

```text
Any name or reference of a hidden child in the answer; a count that does not add up with the list to four; Team work items or 'No items to display' when all children are hidden; a child in no unit missing; a rights call per child.
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
The hidden count travels in the answer itself: {items, hiddenCount} (ItemChildrenDto), not in a header or a second request. List and count come from the same filter over the same children, so they cannot disagree, and the page gets both at once. This changes the shape of GET features/{id}/workitems.
```

```text
Whether the item has children is decided on all children, before filtering. An item whose children are all hidden answers with an empty list and the count; it never falls through to the work items of Teams.
```

```text
A child is openable by the rule that already guards the parent: FeatureReadability.IsReadableBy, over one batched rights call for the upper units of all children.
```

```text
The branch that lists the work items of Teams for an item without children stays unfiltered with hiddenCount 0, as released. Filtering it would empty the dialog for people who may read a higher unit but none of its Teams. Asked back to the maintainer; recommendation: leave it for this fix.
```

```text
The commit that changes the shape carries the trailer 'API-Breaking-Change: GET features/{featureId}/workitems answers with items and hiddenCount instead of a list', because the CI comparison of the OpenAPI file refuses it otherwise.
```

```text
The oracle reads the answer as JSON from the controller's result, so it compiles before ItemChildrenDto exists and fails on the missing count and the hidden names.
```

```text
Host-starting test of this slice: WorkItemEstimateApiIntegrationTest (27 cases, 13.7 s in the latest CI timings) has one row on this route, FeatureChildItems_EachCarriesTheEstimateOfItsOwnTeam. Remove it: FeatureChildItemsShowTheInheritedEstimateTest already shows the estimate at the port; add the row without an estimate there if it is missing.
```

##### Constraints

```text
Loading and failure looks of the dialog stay as they are; the line shows only in the ready state and only when the count is above zero. It is plain text under the table, no link and no icon.
```

##### Reuse

IsReadableBy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs\:13

Reuse

```text
Already decides whether a reader may open an item, including items in no unit; same rule as for the parent
```

ItemChildrenDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ItemChildrenDto\.cs

CreateNew

```text
No existing answer holds a list of WorkItemDto with a count; FeatureListDto holds other rows and other facts
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:28

Extend

```text
Already owns this responsibility. GetFeatureWorkItems filters children with one rights call and counts the rest
```

paths

Lighthouse\.Backend\/openapi\/v1\.json\:7

Extend

```text
The committed document is written by OpenApiDocumentWriter; no second description
```

ItemChildren

Lighthouse\.Frontend\/src\/models\/ItemChildren\.ts

CreateNew

```text
The page has no shape for a list with a hidden count
```

getFeatureWorkItems

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts\:12

Extend

```text
Already owns this responsibility. getFeatureWorkItems parses and returns items and hiddenCount
```

dialogRowsOf

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemsDialogRows\.ts\:16

Extend

```text
Already owns this responsibility. The loading, failed and ready decision becomes a function of its own, so an answer that is not a list can use it
```

useFeatureChildItems

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/useFeatureChildItems\.ts\:26

Extend

```text
Already owns this responsibility. Hands out hiddenCount; zero while loading or failed
```

WorkItemsDialog

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/WorkItemsDialog\.tsx\:119

Extend

```text
Already owns this responsibility. Optional hidden count: the line under the table, and no 'No items to display' when all are hidden
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx\:81

Extend

```text
Already owns this responsibility. Passes the hidden count to the dialog
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:40

Extend

```text
Already owns this responsibility. Passes the hidden count to the dialog
```

LeafUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx\:35

Extend

```text
Already owns this responsibility. Passes the hidden count to the dialog
```

##### Impact

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ItemChildrenDto\.cs

Changed

```text
The answer: the rows and the number of children left out
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Changed

```text
GetFeatureWorkItems filters children with one rights call and counts the rest
```

Interface

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
Regenerated with LIGHTHOUSE_WRITE_OPENAPI=1; the answer turns from a list into an object
```

Implementation

Lighthouse\.Frontend\/src\/models\/ItemChildren\.ts

Changed

```text
Shape and type of the answer
```

Implementation

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts

Changed

```text
getFeatureWorkItems parses and returns items and hiddenCount
```

Implementation

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemsDialogRows\.ts

Changed

```text
The loading, failed and ready decision becomes a function of its own, so an answer that is not a list can use it
```

Implementation

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/useFeatureChildItems\.ts

Changed

```text
Hands out hiddenCount; zero while loading or failed
```

Implementation

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/WorkItemsDialog\.tsx

Changed

```text
Optional hidden count: the line under the table, and no 'No items to display' when all are hidden
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx

Changed

```text
Passes the hidden count to the dialog
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Changed

```text
Passes the hidden count to the dialog
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx

Changed

```text
Passes the hidden count to the dialog
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Migrated

```text
Four tests read the answer as a list; they read its items
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Migrated

```text
Reads the items of the new answer
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

Migrated

```text
Reads the items of the new answer
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

Migrated

```text
Reads the items of the new answer
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

Migrated

```text
Reads the items of the new answer; takes over what the host row showed
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs

Changed

```text
Its row on this route is removed; the port test shows the same
```

Consumer

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.test\.tsx

Migrated

```text
The replaced service answers with items and hiddenCount
```

Consumer

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

Migrated

```text
As above, with the other DeliverySection tests that replace getFeatureWorkItems
```

Consumer

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.test\.tsx

Migrated

```text
As above
```

Consumer

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.test\.tsx

Migrated

```text
As above, with UpperUnitFeatureList.unitsBelow.test.tsx
```

Consumer

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useStateDrillDown\.ts

UnchangedCompatible

```text
Uses dialogRowsOf, whose result does not change
```

##### Agreement

GET \/api\/v1\/features\/\{featureId\}\/workitems

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Producer

Migrated

```text
Answers with items and hiddenCount
```

GET \/api\/v1\/features\/\{featureId\}\/workitems

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.ts

Consumer

Migrated

```text
Ships in the same release as the backend
```

##### Not applicable

architectural_tests

```text
No dependency, layer or ownership rule changes: the controller already uses FeatureReadability and the rights service, and the existing architecture suite covers the API folder.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/ItemChildrenDto.cs: new file with one type.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/FeaturesController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/openapi/v1.json: generated by OpenApiDocumentWriter.
```

prefactoring

```text
Lighthouse.Frontend/src/models/ItemChildren.ts: new file with one type.
```

prefactoring

```text
Lighthouse.Frontend/src/services/Api/FeatureService.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/components/Common/WorkItemsDialog/workItemsDialogRows.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/components/Common/FeatureListDataGrid/useFeatureChildItems.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/components/Common/WorkItemsDialog/WorkItemsDialog.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliverySection.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Units/Detail/UpperUnitFeatureList.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Teams/Detail/LeafUnitFeatureList.tsx: one main type or component; nothing in it eases this change by moving.
```

##### Boundaries

```text
FeaturesController.GetFeatureWorkItems, in-process; WorkItemsDialog opened from a feature list.
```

###### Driven ports

```text
IFeatureWorkReader.ChildrenOf
```

```text
IRbacAdministrationService.GetReadableUpperUnitIdsAsync
```

```text
FeaturesController uses FeatureReadability of Modules/Access; the page uses only the API service.
```

###### Failures

####### B1

```text
The item does not exist or the reader may not open it
```

Refusal

```text
O1
```

####### B2

```text
The children cannot be loaded
```

Refusal

```text
O2
```

##### Observations

None.

##### Equality

None.

##### Constructors

ItemChildrenDto

record ItemChildrenDto\(IReadOnlyList\<WorkItemDto\> Items\, int HiddenCount\)

##### Laws

###### L1

```text
For every reader, the listed children are exactly the children of the item the reader may open, and listed plus hiddenCount equals all children.
```

Invariant

Application

FeaturesController\.GetFeatureWorkItems

###### Treatment

Finite

###### Cases

```text
child in an openable unit
```

```text
child in no unit
```

```text
child only in units that are not openable
```

```text
child in one openable and one other unit
```

```text
all children hidden
```

```text
rights off
```

```text
A child falls into one of these cases whatever its number; the Quint model covers all combinations of three children and two units.
```

###### Evidence

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

###### L2

```text
The dialog shows the line exactly when the answer is ready and hiddenCount is above zero, and then never says there are no items.
```

Invariant

Adapter

WorkItemsDialog

###### Treatment

Finite

###### Cases

```text
count 0 with rows
```

```text
count 0 without rows
```

```text
count 1
```

```text
count 3 with rows
```

```text
count 3 without rows
```

```text
loading
```

```text
failed
```

```text
Closed set of states of the dialog.
```

###### Evidence

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

##### Refuted

None.

##### Claims

###### C1

```text
A list of children cannot be answered without saying how many were left out.
```

```text
A reader takes a shortened list for the whole, or sees names they have no right to.
```

ItemChildrenDto

```text
All children of the item and the ids of the upper units the reader may open
```

ItemChildrenDto\(items\, hiddenCount\)

FeatureService\.getFeatureWorkItems

```text
The dialog's rows and line
```

```text
Code could pass a wrong count; the oracle checks the sum.
```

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

###### T1

```text
The committed OpenAPI file describes the answer the code builds.
```

GET \/api\/v1\/features\/\{featureId\}\/workitems

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Lighthouse\.Backend\/openapi\/v1\.json

```text
O1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

Create

```text
The value: which upper units may be named, and the names of the Teams that may be named
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

Create

```text
The one place that asks the rights service and reads the names, batched
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registers the lookup beside FeatureListRows
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Takes UnitsOpenToReader; no optional rights
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
Takes UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Names through UnitsOpenToReader; fills the reasons of each item likelihood
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs

Extend

```text
Gains outlookReasons, holding only the Team reason
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

Extend

```text
A factory for the Team reason from a count and names, also usable for archived Deliveries
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryDto\.cs

Extend

```text
Gains outlookReasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs

Extend

```text
Takes the set of stored names the reader may see; keeps the count of all stored names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Extend

```text
CreateInvolvedTeamDtos takes UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
Takes UnitsOpenToReader; no optional rights
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

```text
Takes UnitsOpenToReader for involved Teams and Owning Team
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
Takes UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
The readable upper units become mandatory
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs

Extend

```text
Holds UnitsOpenToReader instead of names and two id sets
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
Names only readable Teams, also Teams beneath upper items
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

```text
Filters Team names through the rights of the read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs

Extend

```text
Carries a required question 'which of these Teams may the reader read'
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs

Extend

```text
Hands that question over for its user
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

```text
Reading and saving settings share one filtered answer, Owning Team included
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs

Extend

```text
The answer to creating a unit filters its Owning Team; the overview uses the new value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Active and archived Deliveries name only readable Teams; the closure record keeps all names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
The preview names only readable units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
The preview names only readable units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Three item lists name only readable units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Items in progress name only readable units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
Filters Team names too
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs

Extend

```text
Loses the unfiltered names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs

Extend

```text
Stops reading names
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated; two answers gain outlookReasons
```

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts

Extend

```text
isHeldBackByATeam: names, or a Team reason with a count
```

Lighthouse\.Frontend\/src\/utils\/forecast\/featureLikelihoodLabel\.ts

Extend

```text
Asks isHeldBackByATeam
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ForecastedStartCell\.tsx

Extend

```text
Decides and explains with the Team reason
```

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx

Extend

```text
Explains with the Team reason; never a blank tooltip
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx

Extend

```text
Hands the reasons to the chip
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryExportTable\.ts

Extend

```text
Decides with isHeldBackByATeam
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/deliveryTimelineModel\.ts

Extend

```text
Lists the item as not placeable, with the reason in words
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/DeliveryTimelineTab\.tsx

Extend

```text
The same decision for its controls; passes the Team words to the model
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/ArchivedDeliveriesSection\.tsx

Extend

```text
Explains with the Team reason
```

Lighthouse\.Frontend\/src\/models\/Delivery\.ts

Extend

```text
Item likelihoods carry outlookReasons
```

Lighthouse\.Frontend\/src\/models\/Delivery\/ArchivedDelivery\.ts

Extend

```text
Carries outlookReasons, empty when absent
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Extend

```text
Hands the mandatory value to the unit answers it builds for tests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~Acceptance.RightsOnAnswers.NamesTheReaderMayReadTest|FullyQualifiedName~UpperItemDatesAndProgressTest'
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail/Components/DeliveryGrid/teamsTheReaderMayNotRead.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ArchivedDeliveryReadPathArchUnitTest|FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest'
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

None.

None.

#### Public oracle

```text
Two Teams, Atlas (readable) and Comet (not readable), work on an item that sits in a readable and a not readable higher unit; neither Team has throughput; Comet owns the readable unit. The reader saves the unit's settings, creates a unit owned by Comet, reads the four item lists of the metrics, both Delivery previews, the item lists, the item details, the active Deliveries and an archived Delivery that stored both names. Repeat with only Comet lacking throughput, and with rights off.
```

```text
No answer holds the name Comet or the name of the other higher unit. Saving answers with the same involved Teams and Owning Team as reading. Every Team reason counts 2 and names Atlas (count 1 and no name when only Comet lacks throughput). On the page such an item or Delivery still says it cannot be forecast in the start column, likelihood chip, timeline list, export, Delivery header and archived Delivery, with a tooltip that is never blank. The stored closure record still holds both names and the stored Owning Team is kept. Rights off: every name as today.
```

```text
The text Comet anywhere in an answer; a Team count that shrinks with the names; an item with only unreadable Teams drawn on the timeline or shown with a start date or a blank tooltip; a save that clears the Owning Team; a rights double that is handed an already filtered list of Teams.
```

##### Promises

P3

P4

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
One value, UnitsOpenToReader, replaces the pair of all names and an optional set of ids. It holds the readable upper unit ids and the names of readable Teams only, so an answer type cannot name another Team even by mistake.
```

```text
One owner builds it: UnitsOpenToReaderLookup.For(user, upperUnitIds, teamIds) asks once for upper units and once for Teams, then reads the names of the readable Teams only. Upper units and Teams beneath upper items are handed in with the rest. FeatureListRows builds the same value from the read it is given, because FeatureListService already knows its user.
```

```text
FeatureListRead gets a required ReadableTeamsAmong question. Required, because the optional one it stands beside would again let a forgotten right mean 'all names'.
```

```text
FeatureForecastContext loses its names: a contract of Forecasting cannot know the reader, and only the two metrics controllers used them.
```

```text
Saving settings answers through the same filtered method as reading them. The Owning Team the reader may not read is kept in the store and left out of the answer; the existing rule that a missing owner means 'keep' covers the next save. Creating a unit filters its Owning Team the same way, or a reader could learn a Team's name by sending its number.
```

```text
teamsWithoutForecast stays in the answers with readable names only. The fact that Teams hold an item back travels in outlookReasons with the full count; item likelihoods and archived Deliveries gain that field, both limited to the Team reason.
```

```text
On the page one question, isHeldBackByATeam, is true when a Team is named or a Team reason counts one or more. The start column, likelihood chip, timeline, export and archived section ask it. It looks at Team reasons only, so an item that merely has no work items keeps today's look there. Tooltips use the existing outlookReasonLines.
```

```text
Archived Deliveries store names without ids. A stored name is shown when the reader may read a current Team of that name, or may read every Team (rights off, system admin); otherwise it is only counted. The Teams are looked up once, and only when a listed archived Delivery holds names. The stored record is not rewritten.
```

```text
The recorders (DeliveryMetricValuesProjector, DeliveryMetricSnapshotRecordingHandler, the closure record) keep all names; they write facts, not answers.
```

```text
Open for the maintainer: when only some Teams are readable, the reason says 'No throughput history for Atlas.' today, which reads as if Atlas were the only one. Recommendation: 'No throughput history for Atlas and 2 more Teams.' Until answered the words stay as they are and no test fixes them; the count is in the answer either way.
```

```text
UpperItemDatesAndProgressTest hands in a list of Teams that is already filtered, so its two rights rows cannot fail. They get all Teams and a rights service that refuses Comet.
```

```text
Host-starting tests of the touched subjects, with the time in the latest CI timings: WorkItemEstimateApiIntegrationTest 13.7 s: move its remaining rows to the port in a test lane beside this slice; PortfolioOwningTeamSaveIntegrationTest 1.6 s: moved with the tests of this slice, its three cases now live at the port in NamesTheReaderMayReadTest and the class is deleted; RunChartPayloadContractIntegrationTest 17.0 s: stays, it pins the wire envelope of routes whose fields do not change; DeliveriesWireContractTest 3.5 s: stays, a named wire contract; ArchivedDeliveryReadStabilityIntegrationTest 3.1 s and DeliveriesControllerIntegrationTest 2.0 s: test lane, after the slice; DeliveryFeatureSelectionScopeIntegrationTest 2.0 s and PortfolioConcurrencyTokenIntegrationTest 0.7 s: not this subject, left alone. Moved classes leave HostUsersStillToMove.
```

##### Constraints

```text
The sum of Teams in a reason, the likelihoods, dates, progress and warnings of an item or Delivery are the same for every reader.
```

##### Reuse

GetReadableTeamIdsAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IRbacAdministrationService\.cs\:14

Reuse

```text
The one owner of rights, already batched
```

UnitNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UnitNames\.cs\:7

Reuse

```text
Skips ids it does not hold, so holding only readable Teams is the filter
```

outlookReasonLines

Lighthouse\.Frontend\/src\/utils\/forecast\/outlookReasonLines\.ts\:52

Reuse

```text
Already words a Team reason without names as a count
```

UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

CreateNew

```text
UnitNames knows no upper units and no reader; FeatureReadability decides whether an item opens, not which units may be named. It replaces three optional arguments
```

UnitsOpenToReaderLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

CreateNew

```text
Six controllers repeat or miss the two rights calls today; none of them can own it for the others
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1302

Extend

```text
Already owns this responsibility. Registers the lookup beside FeatureListRows
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:10

Extend

```text
Already owns this responsibility. Takes UnitsOpenToReader; no optional rights
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:14

Extend

```text
Already owns this responsibility. Takes UnitsOpenToReader
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:10

Extend

```text
Already owns this responsibility. Names through UnitsOpenToReader; fills the reasons of each item likelihood
```

FeatureLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs\:3

Extend

```text
Already owns this responsibility. Gains outlookReasons, holding only the Team reason
```

OutlookReasonDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs\:11

Extend

```text
Already owns this responsibility. A factory for the Team reason from a count and names, also usable for archived Deliveries
```

ArchivedDeliveryDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryDto\.cs\:12

Extend

```text
Already owns this responsibility. Gains outlookReasons
```

ArchivedDeliveryProjection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs\:12

Extend

```text
Already owns this responsibility. Takes the set of stored names the reader may see; keeps the count of all stored names
```

DtoExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs\:7

Extend

```text
Already owns this responsibility. CreateInvolvedTeamDtos takes UnitsOpenToReader
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:8

Extend

```text
Already owns this responsibility. Takes UnitsOpenToReader; no optional rights
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:8

Extend

```text
Already owns this responsibility. Takes UnitsOpenToReader for involved Teams and Owning Team
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:9

Extend

```text
Already owns this responsibility. Takes UnitsOpenToReader
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:8

Extend

```text
Already owns this responsibility. The readable upper units become mandatory
```

FeatureDtoReadings

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs\:8

Extend

```text
Already owns this responsibility. Holds UnitsOpenToReader instead of names and two id sets
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:28

Extend

```text
Already owns this responsibility. Names only readable Teams, also Teams beneath upper items
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Extend

```text
Already owns this responsibility. Filters Team names through the rights of the read
```

FeatureListRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs\:13

Extend

```text
Already owns this responsibility. Carries a required question 'which of these Teams may the reader read'
```

FeatureListService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:13

Extend

```text
Already owns this responsibility. Hands that question over for its user
```

UpperUnitEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:30

Extend

```text
Already owns this responsibility. Reading and saving settings share one filtered answer, Owning Team included
```

UpperUnitCollectionEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:23

Extend

```text
Already owns this responsibility. The answer to creating a unit filters its Owning Team; the overview uses the new value
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:26

Extend

```text
Already owns this responsibility. Active and archived Deliveries name only readable Teams; the closure record keeps all names
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:24

Extend

```text
Already owns this responsibility. The preview names only readable units
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:24

Extend

```text
Already owns this responsibility. The preview names only readable units
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Already owns this responsibility. Three item lists name only readable units
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:28

Extend

```text
Already owns this responsibility. Items in progress name only readable units
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:28

Extend

```text
Already owns this responsibility. Filters Team names too
```

FeatureForecastContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs\:11

Extend

```text
Already owns this responsibility. Loses the unfiltered names
```

FeatureForecastContextReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs\:9

Extend

```text
Already owns this responsibility. Stops reading names
```

paths

Lighthouse\.Backend\/openapi\/v1\.json\:7

Extend

```text
The committed document is written by OpenApiDocumentWriter; no second description
```

cannotBeForecast

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts\:15

Extend

```text
Already owns this responsibility. isHeldBackByATeam: names, or a Team reason with a count
```

featureLikelihoodLabel

Lighthouse\.Frontend\/src\/utils\/forecast\/featureLikelihoodLabel\.ts\:12

Extend

```text
Already owns this responsibility. Asks isHeldBackByATeam
```

ForecastedStartCell

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ForecastedStartCell\.tsx\:39

Extend

```text
Already owns this responsibility. Decides and explains with the Team reason
```

FeatureLikelihoodChip

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx\:14

Extend

```text
Already owns this responsibility. Explains with the Team reason; never a blank tooltip
```

FeatureLikelihoodChip

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:210

Extend

```text
Already owns this responsibility. Hands the reasons to the chip
```

cannotBeForecast

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryExportTable\.ts\:15

Extend

```text
Already owns this responsibility. Decides with isHeldBackByATeam
```

buildDeliveryTimeline

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/deliveryTimelineModel\.ts\:164

Extend

```text
Already owns this responsibility. Lists the item as not placeable, with the reason in words
```

DeliveryTimelineTab

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/DeliveryTimelineTab\.tsx\:85

Extend

```text
Already owns this responsibility. The same decision for its controls; passes the Team words to the model
```

ArchivedDeliveriesSection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/ArchivedDeliveriesSection\.tsx\:54

Extend

```text
Already owns this responsibility. Explains with the Team reason
```

IFeatureLikelihood

Lighthouse\.Frontend\/src\/models\/Delivery\.ts\:10

Extend

```text
Already owns this responsibility. Item likelihoods carry outlookReasons
```

ArchivedDelivery

Lighthouse\.Frontend\/src\/models\/Delivery\/ArchivedDelivery\.ts\:85

Extend

```text
Already owns this responsibility. Carries outlookReasons, empty when absent
```

UnitSettingsForms

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs\:15

Extend

```text
Already owns this responsibility. Hands the mandatory value to the unit answers it builds for tests
```

##### Impact

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

Changed

```text
The value: which upper units may be named, and the names of the Teams that may be named
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

Changed

```text
The one place that asks the rights service and reads the names, batched
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Registers the lookup beside FeatureListRows
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Changed

```text
Takes UnitsOpenToReader; no optional rights
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Changed

```text
Takes UnitsOpenToReader
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Changed

```text
Names through UnitsOpenToReader; fills the reasons of each item likelihood
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs

Changed

```text
Gains outlookReasons, holding only the Team reason
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

Changed

```text
A factory for the Team reason from a count and names, also usable for archived Deliveries
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryDto\.cs

Changed

```text
Gains outlookReasons
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs

Changed

```text
Takes the set of stored names the reader may see; keeps the count of all stored names
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Changed

```text
CreateInvolvedTeamDtos takes UnitsOpenToReader
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Changed

```text
Takes UnitsOpenToReader; no optional rights
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Changed

```text
Takes UnitsOpenToReader for involved Teams and Owning Team
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Changed

```text
Takes UnitsOpenToReader
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Changed

```text
The readable upper units become mandatory
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs

Changed

```text
Holds UnitsOpenToReader instead of names and two id sets
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Changed

```text
Names only readable Teams, also Teams beneath upper items
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Changed

```text
Filters Team names through the rights of the read
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs

Changed

```text
Carries a required question 'which of these Teams may the reader read'
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs

Changed

```text
Hands that question over for its user
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Changed

```text
Reading and saving settings share one filtered answer, Owning Team included
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs

Changed

```text
The answer to creating a unit filters its Owning Team; the overview uses the new value
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Changed

```text
Active and archived Deliveries name only readable Teams; the closure record keeps all names
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Changed

```text
The preview names only readable units
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Changed

```text
The preview names only readable units
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
Three item lists name only readable units
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
Items in progress name only readable units
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Changed

```text
Filters Team names too
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs

Changed

```text
Loses the unfiltered names
```

Implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs

Changed

```text
Stops reading names
```

Interface

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
Regenerated; two answers gain outlookReasons
```

Implementation

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts

Changed

```text
isHeldBackByATeam: names, or a Team reason with a count
```

Implementation

Lighthouse\.Frontend\/src\/utils\/forecast\/featureLikelihoodLabel\.ts

Changed

```text
Asks isHeldBackByATeam
```

Implementation

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ForecastedStartCell\.tsx

Changed

```text
Decides and explains with the Team reason
```

Implementation

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx

Changed

```text
Explains with the Team reason; never a blank tooltip
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx

Changed

```text
Hands the reasons to the chip
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryExportTable\.ts

Changed

```text
Decides with isHeldBackByATeam
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/deliveryTimelineModel\.ts

Changed

```text
Lists the item as not placeable, with the reason in words
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/DeliveryTimelineTab\.tsx

Changed

```text
The same decision for its controls; passes the Team words to the model
```

Implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/ArchivedDeliveriesSection\.tsx

Changed

```text
Explains with the Team reason
```

Implementation

Lighthouse\.Frontend\/src\/models\/Delivery\.ts

Changed

```text
Item likelihoods carry outlookReasons
```

Implementation

Lighthouse\.Frontend\/src\/models\/Delivery\/ArchivedDelivery\.ts

Changed

```text
Carries outlookReasons, empty when absent
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Migrated

```text
Passes the mandatory value
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs

Migrated

```text
With FeatureListRowsAboveTheTeamsTest and FeatureListRowsUnitsBelowTest: the read carries the Team question
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Migrated

```text
The controller takes the lookup
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Migrated

```text
The controller takes the lookup
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Migrated

```text
The controller takes the lookup; also DeliveriesControllerArchiveTest and DeliveriesControllerUtcTest
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Migrated

```text
The controller takes the lookup
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Migrated

```text
The controller takes the lookup; also DeliverySourceRefusalTest
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

Migrated

```text
With the other tests that build FeatureDto or a Delivery answer
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ArchivedDeliveryProjectionTest\.cs

Migrated

```text
Passes the names the reader may see
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

Migrated

```text
No names in the context
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs

Migrated

```text
Deleted: its three cases live at the port in NamesTheReaderMayReadTest
```

Consumer

Lighthouse\.Frontend\/src\/tests\/ArchivedDeliveryFixture\.ts

Migrated

```text
Carries outlookReasons
```

Consumer

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx

UnchangedCompatible

```text
Already looks at outlookReasons
```

Consumer

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryHeaderCopy\.tsx

UnchangedCompatible

```text
Already looks at outlookReasons
```

Consumer

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/columns\.tsx

UnchangedCompatible

```text
Already looks at outlookReasons
```

Consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

UnchangedCompatible

```text
Writes stored facts with all names
```

##### Agreement

FeatureLikelihoodDto and ArchivedDeliveryDto in the Delivery list

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Producer

Migrated

```text
Adds outlookReasons; names may be fewer
```

FeatureLikelihoodDto and ArchivedDeliveryDto in the Delivery list

Lighthouse\.Frontend\/src\/models\/Delivery\/ArchivedDelivery\.ts

Consumer

Migrated

```text
Reads outlookReasons, empty when absent
```

FeatureLikelihoodDto and ArchivedDeliveryDto in the Delivery list

Lighthouse\.Frontend\/src\/models\/Delivery\.ts

Consumer

Migrated

```text
Reads outlookReasons of each item
```

Stored closure record \(TeamsWithoutForecastJson\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Producer

UnchangedCompatible

```text
Still written with all names
```

Stored closure record \(TeamsWithoutForecastJson\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs

Consumer

UnchangedCompatible

```text
Reads the same list, shows part of it
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/UnitsOpenToReader.cs: new file with one type.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/UnitsOpenToReaderLookup.cs: new file with one type.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs: one top-level type, the start-up registrations only.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/FeatureDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/FeatureListRowDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/DeliveryWithLikelihoodDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/FeatureLikelihoodDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/OutlookReasonDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/Archived/ArchivedDeliveryDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/Archived/ArchivedDeliveryProjection.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/DtoExtensions.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/PortfolioDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DTO/PortfolioSettingDto.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/Helpers/PortfolioExtensions.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/Helpers/TeamExtensions.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/FeatureDtoReadings.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/FeaturesController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/FeatureListRows.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Services/Interfaces/FeatureListRead.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Services/Implementation/FeatureListService.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/UpperUnitEndpoints.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/UpperUnitCollectionEndpoints.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DeliveriesController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DeliveryRulesController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/DeliverySourcesController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/PortfolioMetricsController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/TeamMetricsController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/TeamFeatureSizeMetricsController.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Forecasting/Contracts/FeatureForecastContext.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Forecasting/Application/FeatureForecastContextReader.cs: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Backend/openapi/v1.json: generated by OpenApiDocumentWriter.
```

prefactoring

```text
Lighthouse.Frontend/src/utils/forecast/cannotForecast.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/utils/forecast/featureLikelihoodLabel.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/components/Common/FeatureListDataGrid/ForecastedStartCell.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/components/Common/Forecasts/FeatureLikelihoodChip.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/deliveryFeatureRow.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/deliveryExportTable.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/timeline/deliveryTimelineModel.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/timeline/DeliveryTimelineTab.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/pages/Portfolios/Detail/Components/DeliveryGrid/ArchivedDeliveriesSection.tsx: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/models/Delivery.ts: one main type or component; nothing in it eases this change by moving.
```

prefactoring

```text
Lighthouse.Frontend/src/models/Delivery/ArchivedDelivery.ts: one main type or component; nothing in it eases this change by moving.
```

##### Boundaries

```text
The unit, features, metrics, Delivery and Delivery preview controllers, in-process; on the page the feature rows, timeline, export and archived Deliveries.
```

###### Driven ports

```text
IRbacAdministrationService
```

```text
IUnitReader.NamesOf and AllUnitNamesAndCutoffs
```

```text
Controllers ask UnitsOpenToReaderLookup (API) and hand UnitsOpenToReader to the answer types. FeatureListRead stays free of API types and carries a question instead. ArchivedDeliveryProjection receives plain names only.
```

###### Failures

####### B3

```text
The rights service fails
```

Refusal

```text
O3
```

####### B4

```text
A Team id has no stored name any more
```

Indeterminate

```text
O4
```

##### Observations

None.

##### Equality

None.

##### Constructors

UnitsOpenToReader

UnitsOpenToReader\(IReadOnlySet\<int\> upperUnitIds\, UnitNames namesOfReadableTeams\)

UnitsOpenToReaderLookup\.For

Task\<UnitsOpenToReader\> For\(ClaimsPrincipal user\, IEnumerable\<int\> upperUnitIds\, IEnumerable\<int\> teamIds\, CancellationToken cancellationToken\)

##### Laws

###### L3

```text
Every unit named in an answer is one the reader may read, in every answer listed in the stimulus.
```

Invariant

Application

UnitsOpenToReaderLookup

###### Treatment

Finite

###### Cases

```text
readable Team
```

```text
not readable Team
```

```text
readable and not readable upper unit
```

```text
Owning Team not readable
```

```text
Team beneath an upper item
```

```text
rights off
```

```text
system admin
```

```text
Names are filtered by membership of an id set; each kind of answer is one case. The Quint model covers every combination of three Teams.
```

###### Evidence

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

###### L4

```text
The Team count of a reason and 'cannot be forecast' do not depend on the reader.
```

Invariant

Application

OutlookReasonDto

###### Treatment

Finite

###### Cases

```text
no Team lacks a forecast
```

```text
only readable Teams lack one
```

```text
only not readable Teams lack one
```

```text
both
```

```text
Closed set of cases at each place the page decides.
```

###### Evidence

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

###### L5

```text
An archived Delivery counts all stored names and shows a stored name only to a reader of a current Team of that name or of every Team.
```

Invariant

Application

ArchivedDeliveryProjection

###### Treatment

Finite

###### Cases

```text
stored name of a readable Team
```

```text
stored name of a not readable Team
```

```text
stored name of a deleted or renamed Team
```

```text
reader of every Team
```

```text
no stored names
```

```text
Closed set of cases for one stored name.
```

###### Evidence

docs\/feature\/rights\-on\-answers\/models\/rights\_on\_answers\.qnt

##### Refuted

None.

##### Claims

###### C2

```text
An answer that names units cannot be built without the reader's rights.
```

```text
The name of a Team or higher unit reaches someone without a right to it, unnoticed, because an argument was left out.
```

UnitsOpenToReader

```text
The user, the upper unit ids and the Team ids of the answer
```

UnitsOpenToReaderLookup\.For

FeatureDto\, FeatureListRowDto\, DeliveryWithLikelihoodDto\, PortfolioDto\, PortfolioSettingDto

```text
The names in each answer
```

```text
A caller can build the value from unfiltered ids itself; only the lookup and FeatureListRows construct it in production, and review checks that.
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
The archived read path still reaches no module, service or data type it could recalculate from.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ArchivedDeliveryReadPathArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ArchivedDeliveryReadPathArchUnitTest
```

###### T3

```text
The metrics controllers hold only HTTP concerns and still gather forecasts through the feature forecast context.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

##### Contract tests

###### T4

```text
The committed OpenAPI file describes the two added fields.
```

FeatureLikelihoodDto and ArchivedDeliveryDto in the Delivery list

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Lighthouse\.Backend\/openapi\/v1\.json

```text
O4
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest
```

## ADRs

None.
