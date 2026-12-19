# Architecture brief: epic\-6455\-f\-reports\-roles\-fixes

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented (CLAUDE.md). Backend hexagonal; driving port is the application service (IReportQueries, the deliveries read service holding DeliveryContents) in the in-process ServicePortHarness; frontend components and hooks own view decisions. Each fix extends the owner that already decides the fact; no new production files.
```

#### D2

```text
Claim to checker: the three shared laws are pure mappings with no shared mutable state, no multi-step protocol and no concurrency or crash window, so one Quint state model checks them as invariants over nondeterministic stored units, owners and outlooks (quint run sampled, quint verify with Apalache to depth 1), and one mutant per law shows each invariant can fail. No TLA+ or Agda: no temporal or fairness claim and no proof over types. The model abstracts WhenForecast.GetLikelihood to a date step and does not cover HTTP routing, the zod parse or EF; native port and component oracles carry those.
```

#### D3

```text
Report owner carries its level (W17, DL66): a level-3 unit's report opened /levels/2/units/8/reports/14 and said 'This portfolio is unavailable' because the frontend built report paths and API calls from the owner kind only. Every report path and call uses the owner's (level, number). The frontend stops reading ownerKind now; the wire field stays, deprecated.
```

#### D4

```text
Reproduce the all-reports root cause first (W18): a level-3 report is missing from the all-reports page. Its root cause is reproduced first, inside F1, before the fix. Lead to check: the report listing's owners did not list a level-3 unit in the service-port harness with the structure-not-built stub; check how readable owners and unit names are read for level-3 units.
```

#### D5

```text
Owner step one group per level (DL62, W19): the bulk Create reports owner step has one group per level, top level first; each heading is the level's plural word with its own Select all; footer 'Only the units you are Admin of are listed.'; ceiling 'Pick at most 50.'
```

#### D6

```text
Access notice says access to everything (DL63, W20): 'Also reachable through access to everything' / 'Checking access to everything...' / 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.' where {unit} is the unit's level singular word.
```

#### D7

```text
Delivery grid uses level's items word (W21): a level-3 Delivery's Work Items grid and header use the level's own items word, not 'Epic Name', 'Search Epics', 'Hide Completed Epics', '2 Epics (6 Work Items)', 'All Epics by ...'; the count in brackets counts the items one level below, not Work Items.
```

#### D8

```text
Per-item chance blended from items below (W22): the per-item chance of an item above the Teams is blended from the items below, like its dates; today it reads 100 % from the item's own empty Work Items.
```

#### D9

```text
No Team column on any level (DL68, W23): the Team column is removed from the Delivery Work Items grid on every level, level 2 included; the Progress cell already names the units that hold the children.
```

#### D10

```text
Sweep and one level-3 E2E report path (DL64, DL67): a sweep of kind-based owner paths runs first, inside F1; one level-3 report path is added to the end-to-end tests; no release from main until this fix is in (the maintainer's call; noted, not enforced).
```

#### D11

```text
Four slices, each shippable alone (DL69): F1 report owner carries its level (W17, W18, the sweep, the E2E path); F2 owner step per level (DL62); F3 Access notice wording (DL63); F4 the Delivery grid on any level (W21, W22, DL68); in this order; rigor thorough.
```

#### D12

```text
No level-number branch (DL13): only leaf units (Teams level) and upper units; level 2 and level 10 look and behave the same; position-tied rules go through the level position, never a level id.
```

### Constraints

#### K1

```text
No level-number branch: leaf units (Teams level) and upper units only; level 2 and level 10 behave the same; a position-tied rule goes through LevelPosition, never a level id.
```

#### K2

```text
Wire fields ownerKind and OwnerKind stay, deprecated; the frontend stops reading them. Routes /teams/{n}/reports and /portfolios/{n}/reports stay; upper units of every level share one number counter, so /portfolios/{n} reaches an upper unit on any level through IReportOwnerLookup.UpperUnitNumbered.
```

#### K3

```text
Touched Portfolio- or Team-named frontend code is renamed to leaf-unit or upper-unit names in its own refactor commit; user words stay Terminology terms; stored columns, routes and wire names stay.
```

#### K4

```text
Changed views keep their loading and failure looks: report page keeps UpperUnitOnItsLevel's loading animation and unavailable or could-not-load states; all-reports page and owner step keep their query status with retry; the Access notice keeps checking and could-not-check; the Delivery grid keeps isLoadingFeatures and the header chip's cannot-forecast state.
```

#### K5

```text
Bound kept: at most 50 owners per bulk run (ReportBulkRun.MostPerRun). No new stored input or range.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Frontend and backend ship in one deployable and change in the same commit; the wire already carries OwnerLevel.
```

### Boundaries

```text
Backend application-service port in ServicePortHarness (IReportQueries.ListAcross; deliveries read through DeliveryContents). Frontend page components and hooks.
```

#### Driven ports

```text
IUnitReader.AllUnitNamesAndCutoffs
```

```text
IReportService HTTP calls
```

```text
Controllers and components depend inward on application services and models; Reports reads units only through IUnitReader; Promises reads forecasts only through Forecasting contracts.
```

#### Failures

None.

### Observations

```text
The owner a listed report names
```

\(level\, number\)

```text
Whether the caller may write it.
```

### Equality

owner

```text
Two owners are equal when level and number are equal; kind is never compared.
```

### Constructors

None.

### Laws

#### L1

```text
Every owner row read from the units carries the unit's own level: AllUnitNamesAndCutoffs holds UnitId(Level(u), u.Id) for every stored unit u.
```

Invariant

Adapter

PortfolioRepository

##### Treatment

Finite

###### Cases

```text
leaf unit
```

```text
upper unit right above the Teams
```

```text
upper unit on a level above that
```

```text
Finite set of level roles.
```

##### Evidence

None.

#### L2

```text
A report path built for an owner names its level and number: ownerPathOf(level, n) = unitAddress(level, n).
```

Algebraic

Application

reportOwner\.ts

##### Treatment

Finite

###### Cases

```text
leaf owner
```

```text
upper owner right above the Teams
```

```text
upper owner on a higher level whose number is on no level-2 unit
```

```text
Pure path function over a finite set of level roles.
```

##### Evidence

None.

#### L3

```text
For an item above the Teams, its chance on the Delivery date equals the chance read from its blended outlook's dates; 100 only when that outlook has nothing left or the Delivery has no date.
```

Algebraic

Application

DeliveryContents

##### Treatment

Finite

###### Cases

```text
blended dates past the Delivery date
```

```text
blended dates before it
```

```text
a child without forecast
```

```text
nothing left
```

```text
Outlook variants form a closed sum.
```

##### Evidence

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

Quint

docs\/feature\/epic\-6455\-f\-reports\-roles\-fixes\/models\/report\_owner\_and\_item\_chance\.qnt

##### Properties

rowsCarryOwnLevel

Invariant

```text
Every owner row carries the unit's own level.
```

PortfolioRepository\.NamesAndCutoffs

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:68

pathLeadsToOwner

Invariant

```text
A report path built for a stored owner leads to that owner's page.
```

ownerPathOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts\:16

upperChanceFollowsBlend

Invariant

```text
An item above the Teams takes its chance from its blended outlook, never 100 when that runs past the Delivery date.
```

DeliveryContents\.LikelihoodOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:9

##### Atoms

State

upperLevelOf

Portfolio\.LevelId

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:71

None.

State

owner

IReportOwner

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:6

None.

State

blended

UpperItemOutlook\.Outlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:17

None.

State

ownRemaining

Feature\.FeatureWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:32

None.

##### Assumptions

```text
Upper units of every level share one number counter.
```

```text
An item above the Teams holds no Work Items of its own.
```

```text
The chance from dates is abstracted to a step: done by the date is 100, after it 0.
```

##### Mutants

###### N1

```text
Owner rows stamp level 2 on every upper unit (today's PortfolioRepository.cs:71).
```

###### Kills

rowsCarryOwnLevel

###### N2

```text
Report path built from the kind alone: every upper owner lands on level 2 (today's ownerPathOf plus OldUnitLink).
```

###### Kills

pathLeadsToOwner

###### N3

```text
Item chance always read from its own work (today's ItemOutlook.LikelihoodOn for every item).
```

###### Kills

upperChanceFollowsBlend

### Closure

```text
report owner level
```

Safety

Pass

DesignedNotBuilt

```text
Owner identity is (level, number) on both ends; kind-only builders removed.
```

##### Evidence

None.

```text
report owner level
```

PublicReachability

Pass

DesignedNotBuilt

```text
Route /levels/{level}/units/{n}/reports/{id} exists; /portfolios/{n}/reports resolves any upper level.
```

##### Evidence

None.

```text
all slices
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: synchronous reads and pure view mappings.
```

##### Evidence

None.

```text
pure-function laws
```

Inhabitation

Pass

DesignedNotBuilt

```text
Quint model checked: quint run 20000 samples and quint verify depth 1 report no violation of the three invariants; each mutant violates its invariant.
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
Assumption negated: the server sends ownerLevel.
```

```text
A report opens on its own level.
```

```text
A missing ownerLevel fails the schema parse and shows could-not-load.
```

```text
Falling back to the kind and landing on level 2.
```

```text
The bundled backend always sends OwnerLevel.
```

solution\-architect

#### Y2

Stressor

```text
Assumption negated: upper unit numbers are unique across levels.
```

```text
API calls by /portfolios/{n} reach the right unit.
```

```text
None.
```

```text
A report call reaching another level's unit.
```

```text
If the counter is ever split per level, /levels/{level}/units/{n} report routes are needed (DL66 contract step).
```

maintainer

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

None.

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/printFailures\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/NoPdfDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ReportsAtThePortTest
pnpm --dir Lighthouse.Frontend vitest run src/pages/Portfolios/Detail/PortfolioDetail.reportsTab.test.tsx src/pages/Common/Reports/reportOwner.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.reportsTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.test\.ts

None.

None.

#### Public oracle

```text
Port: level-3 unit 8 owns report 14, readable by the caller; list reports across owners. Frontend: on level-3 unit 8's reports tab, open report 14.
```

```text
The listing holds report 14 with owner level 3, number 8; the page shows report 14 at /levels/3/units/8/reports/14, never 'This portfolio is unavailable'; the call goes to /portfolios/8/reports/14.
```

```text
Today the listing omits it (row says level 2) and the link goes to /portfolios/8/reports/14, redirected to level 2.
```

##### Promises

P1

P2

P8

P9

#### Prefactoring

```text
L1 rename in its own refactor commit of the report-owner kind field to a level-based owner (follow-up: the level fix). Per file: Report.ts and ReportsAcrossOwners.ts hold the report schema family, sum-type, stay; reportOwner.ts, ReportService.ts and PortfolioRepository.cs hold one type each, not-applicable.
```

```text
Paths and calls for leaf and level-2 owners.
```

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Common/Reports/reportOwner.test.ts
```

#### Records

##### Decisions

```text
W18 root cause: PortfolioRepository.NamesAndCutoffs (PortfolioRepository.cs:71) stamps UnitId.ForPortfolio(id), level 2, on every upper unit; ReportOwnerLookup.All rows say level 2 for a level-3 unit and ReportQueries.ListAcross (ReportQueries.cs:53-62) never matches its report, whose OwnedBy is level 3. Fix: stamp UnitId.Of(portfolio).
```

```text
W17 root cause: IReportOwner is {kind, id} (Report.ts:6); ownerPathOf builds /{kind}s/{id} (reportOwner.ts:16), which OldUnitLink (App.tsx:85) sends to level 2, so the report page loads level-2 unit 8 and shows UpperUnitUnavailable. Fix: IReportOwner becomes {level, id}; schemas in Report.ts and ReportsAcrossOwners.ts read ownerLevel; ownerPathOf uses unitAddress(level, id); reportsOf (ReportService.ts:76) picks /teams or /portfolios by the leaf or upper role of the level; query keys and owner words key on level. Sweep: ReportService.ts:159, ReportsPage.tsx:31 (sort by level, top first), printFailures.ts:9, NoPdfDialog.tsx:56, reportPrintRoutes.tsx kind prop, ReportList.tsx ownerKindWord, ReportsTestKit and BulkReportsTestKit. The chart ownerKind (WorkItemsDialogOwnerKind) is another concept and stays. Wizard reads move in S2. One level-3 report path is added to the E2E tests.
```

##### Constraints

None.

##### Reuse

Of

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:20

Reuse

```text
Derives (level, number) from a unit.
```

NamesAndCutoffs

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:68

Extend

```text
Owns the owner rows; the defect is here.
```

unitAddress

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:10

Reuse

```text
The one builder of a unit page path on any level.
```

ownerPathOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts\:16

Extend

```text
Sole owner of report paths and keys.
```

useLevelWords

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.ts\:8

Reuse

```text
Owner word per level.
```

ReportsAcrossOwnersSchema

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:21

Extend

```text
Listing rows read ownerLevel.
```

ReportListItemSchema

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:164

Extend

```text
Schemas read ownerLevel; owner is level and id.
```

PrintRouteProps

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx\:30

Extend

```text
Print route names the owner by level.
```

ownerKindWord

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx\:230

Extend

```text
Owner word from the level's words.
```

ownerKind

Lighthouse\.Frontend\/src\/pages\/Reports\/NoPdfDialog\.tsx\:56

Extend

```text
Key by level and id.
```

ownerKind

Lighthouse\.Frontend\/src\/pages\/Reports\/printFailures\.ts\:9

Extend

```text
Match owners by level and id.
```

ownerKind

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.tsx\:31

Extend

```text
Sort owners top level first by level.
```

reportsOf

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:74

Extend

```text
Route from the level's leaf or upper role.
```

##### Impact

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:72

UnchangedCompatible

```text
Reads only IsTeam, IsUpper and Number.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:71

Changed

```text
Stamps the unit's own level.
```

interface

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:6

Changed

```text
IReportOwner becomes level and id; consumers migrate in the slice.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:76

Changed

```text
Route picked from the level's role.
```

implementation

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:21

Changed

```text
Listing rows read ownerLevel.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx\:30

Changed

```text
Print route names the owner by level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx\:230

Changed

```text
Owner word from the level's words.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts\:16

Changed

```text
Paths and keys from level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/NoPdfDialog\.tsx\:56

Changed

```text
Key by level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/printFailures\.ts\:9

Changed

```text
Match owners by level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.tsx\:31

Changed

```text
Sort owners top level first by level.
```

##### Agreement

report wire ownerLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs\:50

Producer

UnchangedCompatible

```text
Already sends OwnerLevel.
```

report wire ownerLevel

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:145

Consumer

Migrated

```text
Reads ownerLevel, stops reading ownerKind.
```

##### Not applicable

None.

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

None.

##### Architectural tests

###### T1

```text
Reports module reads units only through IUnitReader.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ReportsModuleBoundariesArchUnitTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Reports
```

#### Supports

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

None.

None.

#### Public oracle

```text
Render the Create reports owner step for an Admin of units on level 3, the level above the Teams and the Teams level.
```

```text
Three groups top level first, each headed by its level's plural word with its own Select all; footer and ceiling as promised; picking a level-3 unit sends ownerLevel 3.
```

```text
Today: two groups, the level-3 unit under Portfolios.
```

##### Promises

P3

P10

#### Prefactoring

None.

#### Records

##### Decisions

```text
OwnerStep takes teams and portfolios props (OwnerStep.tsx:79-81); BulkReportWizard.useOwnersToCreateOn filters by ownerKind (BulkReportWizard.tsx:54-66). Replace with one OwnerGroup per level from ownerLevel, top level first by useLevels ordinal, heading useLevelWords(level).unitPlural with its own Select all; footer 'Only the units you are Admin of are listed.'; ceiling 'Pick at most 50.'. Owner keys become level:id; the bulk request sends ownerLevel (already read first by NewReportsForOwnersRequest). Admin check stays per leaf or upper role.
```

##### Constraints

None.

##### Reuse

OwnerGroup

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx\:107

Reuse

```text
One headed group with Select all, rendered once per level.
```

useLevels

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

Reuse

```text
Level order for top-first grouping.
```

IReportCreationOwner

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:27

Extend

```text
Creation owners and outcomes carry ownerLevel.
```

useOwnersToCreateOn

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:54

Extend

```text
Groups owners by level.
```

createReportsInBulk

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:47

Extend

```text
Sends ownerLevel.
```

##### Impact

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx\:75

Changed

```text
Props become owners grouped per level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:54

Changed

```text
Groups by level; sends ownerLevel.
```

implementation

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:27

Changed

```text
Creation owners and outcomes carry ownerLevel.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:47

Changed

```text
Sends ownerLevel.
```

##### Agreement

bulk report owners

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs\:14

Consumer

UnchangedCompatible

```text
Already reads OwnerLevel.
```

bulk report owners

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:159

Producer

Migrated

```text
Sends ownerLevel instead of ownerKind.
```

##### Not applicable

prefactoring

```text
OwnerStep.tsx and BulkReportWizard.tsx each hold one component with private parts; nothing moves.
```

architectural_tests

```text
No dependency or owner law reachable by a grouping change inside one component.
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

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/UnitAccessTab\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/components/Common/Authorization
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Render a level-3 unit's Access tab with the system-wide check pending, answered, then failed.
```

```text
'Checking access to everything...', 'Also reachable through access to everything', then the could-not-check text naming the level-3 singular word.
```

```text
Today's copy names all Teams and Portfolios and the Portfolio word.
```

##### Promises

P4

P11

#### Prefactoring

None.

#### Records

##### Decisions

```text
SystemWideRulesNotice.tsx:39-71 names all Teams and Portfolios. It takes unitWord from UnitAccessTab (the level's singular word) and reads 'Also reachable through access to everything', 'Checking access to everything...', 'Could not check access to everything. More people may reach this {unitWord} than listed below. Reload the page to try again.' Its own unit getTerm is dropped; the unitKind prop is renamed to the leaf or upper role in its own refactor commit.
```

##### Constraints

None.

##### Reuse

unitWord

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/UnitAccessTab\.tsx\:13

Reuse

```text
Level singular word already passed in.
```

SystemWideRulesNotice

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.tsx\:23

Extend

```text
Owner of the copy.
```

##### Impact

implementation

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.tsx\:17

Changed

```text
Takes unitWord; copy changes.
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/UnitAccessTab\.tsx\:7

Changed

```text
Passes unitWord to the notice.
```

##### Agreement

None.

##### Not applicable

agreement

```text
Copy only; no shared contract.
```

prefactoring

```text
SystemWideRulesNotice.tsx holds one component.
```

architectural_tests

```text
No dependency law reachable by a copy change.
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

None.

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryHeaderCopy\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryHeader\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Portfolios/Detail/Components/DeliveryGrid
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~DeliveryContents
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryContentsTest\.cs

None.

None.

#### Public oracle

```text
Port: a level-3 Delivery dated before the blended completion of its item above the Teams; read the Delivery and its metrics. Frontend: render DeliverySection for a level-3 Delivery with 2 level-2 items holding 6 Work Items, and for a level-2 Delivery.
```

```text
On the grid and in the metrics per-item breakdown the item's chance is below 100 and equals the chance of its blended dates; grid, search, hide-completed and header use the level-3 items word, read 2 items with the level-2 items word in brackets; no Team column on either level.
```

```text
Today: chance 100 on the grid and the metrics tab, 'Epic Name', '2 Epics (6 Work Items)', a Team column.
```

##### Promises

P5

P6

P7

P12

P13

#### Prefactoring

```text
L1 rename in its own refactor commit of the touched Portfolio-named delivery props to upper-unit names (follow-up: the level's words). Per file: DeliveryContents.cs, DeliveryWithLikelihoodDto.cs, DeliverySection.tsx, deliveryFeatureRow.tsx, deliveryHeaderCopy.tsx each hold one type or one component family, not-applicable.
```

```text
Level-2 Delivery grid words.
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Portfolios/Detail/Components/DeliveryGrid
```

#### Records

##### Decisions

```text
W22 root cause: DeliveryWithLikelihoodDto.CalculateFeatureLikelihoods (DeliveryWithLikelihoodDto.cs:154) calls ItemOutlook.LikelihoodOn on the item's own FeatureWork; an item above the Teams has none, so ItemForecast.LikelihoodOn (ItemForecast.cs:32-36) returns 100. Fix: DeliveryContents gains LikelihoodOf(feature, today, blackoutPeriods): for an item in its upper item outlooks it takes OutlookDates.Build(outlook, forecasts), the blend its dates use; null when that is null, 100 when nothing is left or the Delivery has no date, else WhenForecast.GetLikelihood over working days to the Delivery date (as DeliveryMetrics.LikelihoodOf does); otherwise ItemOutlook.LikelihoodOn. The DTO calls it.
```

```text
W21 and DL68: DeliverySection reads FEATURE, FEATURES, WORK_ITEMS terms (DeliverySection.tsx:137-140). It takes the unit level from UpperUnitDeliveryView and uses useLevelItemWords(level): item words for the name column, search, hide-completed, header count and the joint chip; the bracket word is sizedBy.plural or the Work Items term when the level below is the Teams; the bracket number is already counted one level below by DeliveryContents.Work. featureColumns (deliveryFeatureRow.tsx:197-226) drops the owningTeam column on every level; the export table keeps its own columns.
```

```text
Host decision: the Delivery metrics tab's per-item chance (DeliveryMetrics.cs:102, forecast.LikelihoodOn on the item's own FeatureWork) is the same defect and is fixed in this slice through the same owner. DeliveryMetrics already holds the forecasts and upper item outlooks DeliveryContents gives it, so it owns the per-item rule as ItemLikelihood(feature, today, blackoutPeriods); DeliveryContents.LikelihoodOf exposes it to the grid DTO, and the per-feature metric at line 102 calls it. One rule, two readers.
```

##### Constraints

None.

##### Reuse

OutlookDates\.Build

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:43

Reuse

```text
The date blend the chance must follow.
```

DeliveryContents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:9

Extend

```text
Holds upper item outlooks and forecasts; owns the per-item choice.
```

useLevelItemWords

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.ts\:20

Reuse

```text
Level items word and the word one level below.
```

featureColumns

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:197

Extend

```text
Owner of the grid columns.
```

CalculateFeatureLikelihoods

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:69

Extend

```text
Reads the per-item chance from DeliveryContents.
```

class DeliveryMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:8

Extend

```text
Owns the per-item rule with the upper outlooks it holds.
```

whatTheHeaderChipSays

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryHeaderCopy\.tsx\:93

Extend

```text
Level items word in the joint chip.
```

DeliveryHeader

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryHeader\.tsx\:7

Extend

```text
Count words from the level.
```

DeliverySectionProps

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx\:63

Extend

```text
Takes the unit level; words from it.
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.tsx\:11

Extend

```text
Passes the unit level.
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:154

Changed

```text
Reads the chance from DeliveryContents.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:102

Changed

```text
Per-feature metric reads the blended per-item chance.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx\:63

Changed

```text
Takes the unit level; words from it.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryExportTable\.ts\:1

UnchangedCompatible

```text
Export keeps its own columns.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:9

Changed

```text
Gains LikelihoodOf exposing the per-item rule.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryFeatureRow\.tsx\:199

Changed

```text
Drops the Team column.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/deliveryHeaderCopy\.tsx\:93

Changed

```text
Level items word in the joint chip.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryHeader\.tsx\:7

Changed

```text
Count words from the level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.tsx\:11

Changed

```text
Passes the unit level.
```

##### Agreement

None.

##### Not applicable

agreement

```text
FeatureLikelihoodDto shape unchanged; only its value.
```

architectural_tests

```text
Existing Promises-to-Forecasting boundary rule already covers the change; DeliveryContents keeps using Forecasting contracts only.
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

###### Y3

Stressor

```text
DeliveriesControllerIntegrationTest (HostUsersStillToMove) asserts feature likelihoods through a web host.
```

```text
Its rows keep passing.
```

```text
Its per-item chance rows move down to the port in their own test commit inside S4.
```

```text
A new host test.
```

```text
Other Delivery and report host classes on the list do not change subject and stay; CI timing cost not measured.
```

crafter

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
