# Architecture brief: epic\-6455\-f\-reports\-roles\-fixes

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented (CLAUDE.md). Backend hexagonal; driving port is the application service (IReportQueries with IReportOwnerLookup, the deliveries read service holding DeliveryContents) in the in-process ServicePortHarness; frontend components and hooks own view decisions. Each fix extends the owner that already decides the fact; the only new production files are the two level-aware report controllers of S1, thin driving adapters over the existing report services.
```

#### D2

```text
Claim to checker: the three shared laws are pure mappings over stored units, report owners and Delivery item outlooks, with no multi-step protocol, concurrency or crash window, so one Quint state model checks them as state invariants while a step adds leaf and upper units, picks a report owner (stored or not) and reads a Delivery item. Each law is a fixed definition plus a mutant definition that encodes today's defect (_N1 stamps level 2 on every upper row; _N2 builds the path from the kind alone, every upper owner going to level 2; _N3 reads every item's chance from its own work); the fixed invariants hold and each mutant is violated under quint run and quint verify. No TLA+ or Agda: no temporal or fairness claim and no proof over types. The model abstracts WhenForecast.GetLikelihood to a date step and does not cover HTTP routing, the zod parse or EF; the port and component oracles carry those.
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
Wire fields ownerKind and OwnerKind stay, deprecated; the frontend stops reading them. The /teams/{n}/reports and /portfolios/{n}/reports routes and their /notes routes stay unchanged and deprecated (listed deprecated in the API description) for the CLI and MCP; the app calls only /levels/{level}/units/{n}/reports and its /notes. Removing the old routes is the later contract step.
```

#### K3

```text
Touched Portfolio- or Team-named frontend code is renamed to leaf-unit or upper-unit names in its own refactor commit; user words stay Terminology terms; stored columns, routes and wire names stay.
```

#### K4

```text
Changed views keep their loading and failure looks and never show a level-2 word as current: the report page keeps UpperUnitOnItsLevel's loading animation and unavailable or could-not-load states; the all-reports page and the owner step keep their query status with Retry, and the owner step treats an unread levels list like unread owners (its spinner, no group heading) and a failed levels read like failed owners (its could-not-load with Retry); the Access notice keeps checking and could-not-check; the Delivery grid and header treat unread levels like isLoadingFeatures (grid loading overlay, no items word, count chip withheld) and a failed levels read as the unit page's could-not-load state, never the Feature or Work Item terms.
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
Every owner row names a unit stored on that level: the stamp of an upper row is the unit's own level.
```

PortfolioRepository\.NamesAndCutoffs

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:68

pathLeadsToOwner

Invariant

```text
A report path built for a stored owner lands on that owner's page, on its own level.
```

ownerPathOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts\:16

upperChanceFollowsBlend

Invariant

```text
An item above the Teams takes its chance from its blended outlook, never 100 when that runs past the Delivery date.
```

DeliveryMetrics\.ItemLikelihood

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:102

apiOwnerOnItsLevel

Invariant

```text
For every requested (level, n), the report API owner is the unit numbered n on that level when one exists, else not found; never a unit on another level.
```

ReportOwnerLookup\.OnLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:16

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

Action

pickOwner

ownerOfReport

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.ts\:8

None.

Action

addUpper

PortfolioRepository\.Add

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:68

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

###### N7

```text
apiOwnerOnItsLevel_N4: the upper unit numbered n on whichever level it sits, ignoring the requested level (today's Find and UpperUnitNumbered).
```

###### Kills

apiOwnerOnItsLevel

###### N8

```text
rowsCarryOwnLevel_N1: owner rows stamp level 2 on every upper unit (today's UnitId.ForPortfolio in PortfolioRepository.cs:71).
```

###### Kills

rowsCarryOwnLevel

###### N9

```text
pathLeadsToOwner_N2: report path built from the kind alone, every upper owner landing on level 2 (today's ownerPathOf plus OldUnitLink).
```

###### Kills

pathLeadsToOwner

###### N10

```text
upperChanceFollowsBlend_N3: every item's chance read from its own work (today's ItemOutlook.LikelihoodOn).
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
Page route /levels/{level}/units/{n}/reports/{id} exists; API routes /levels/{level}/units/{n}/reports and /notes resolve the owner on the requested level through IReportOwnerLookup.OnLevel; checked by the model property apiOwnerOnItsLevel.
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
Quint model with a state-exploring step: quint run (3000 samples, 8 steps) and quint verify (Apalache, 4 steps) find no violation of the three fixed invariants; quint run and quint verify each report a violation of the three mutant definitions. Model evidence only; runtime is not built.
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
Every app report call names (level, n) and reaches only the unit numbered n on that level.
```

```text
A request naming a level where no unit has that number answers 404.
```

```text
A report call reaching another level's unit.
```

```text
Only the deprecated /teams and /portfolios report and notes routes, used by the CLI and MCP, still resolve an upper unit by number alone; they go in the contract step.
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

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintContent\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintPage\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintBundle\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/printedReportsQuery\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/panels\/reportWindowPresets\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/useMayEditReports\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/ReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/reportTypes\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx

Extend

```text
Icon by role, role from the level.
```

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

Create

```text
Level-aware report routes; thin adapter over the report services.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs

Create

```text
Level-aware report notes routes; thin adapter over the note services.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerLookup\.cs

Extend

```text
OnLevel(level, n) resolves the owner on the requested level.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs

Extend

```text
Implements OnLevel through IUnitReader.Exists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportsController\.cs

Extend

```text
Actions marked ReplacedByUnitRoute; routes and answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportsController\.cs

Extend

```text
Actions marked ReplacedByUnitRoute; routes and answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportNotesController\.cs

Extend

```text
Actions marked ReplacedByUnitRoute; routes and answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportNotesController\.cs

Extend

```text
Actions marked ReplacedByUnitRoute; routes and answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ReportsAtThePortTest
pnpm --dir Lighthouse.Frontend vitest run src/pages/Portfolios/Detail/PortfolioDetail.reportsTab.test.tsx src/pages/Common/Reports/reportOwner.test.ts src/services/Api/ReportService.test.ts
pnpm --dir Lighthouse.Frontend vitest run src/pages/Common/Reports src/pages/Reports
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ReportsWireContractTest|FullyQualifiedName~ReportNotesWireContractTest
pnpm --dir Lighthouse.EndToEndTests exec playwright test tests/specs/units/UnitOnAnyLevel.spec.ts
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.reportsTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.test\.ts

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportsWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportNotesWireContractTest\.cs

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

None.

None.

#### Public oracle

```text
Port: a level-3 unit 8 owns report 14 readable by the caller, and a level-2 upper unit numbered differently exists; resolve the owner with IReportOwnerLookup.OnLevel(level 3, 8), get report 14 through IReportQueries, and list reports across owners; also resolve OnLevel(level 2, 8). Frontend: on level-3 unit 8's reports tab, open report 14. Wire: GET /api/latest/levels/{level}/units/{n}/reports/{id} and its /notes.
```

```text
OnLevel(3, 8) gives the owner and report 14 is read; OnLevel(2, 8) is not found; the listing holds report 14 with owner level 3, number 8; the page shows report 14 at /levels/3/units/8/reports/14, never 'This portfolio is unavailable'; the API call goes to /levels/3/units/8/reports/14; each new route prefix answers 200 for a stored unit's report and 404 for a number not on that level.
```

```text
Today no /levels report route exists, the listing omits the report (its row says level 2), the link goes to /portfolios/8/reports/14 and lands on level 2, and resolution by number alone would answer the level-3 unit for a level-2 request.
```

##### Promises

P1

P2

P8

P9

#### Prefactoring

```text
L1 renames, one refactor commit before the behaviour change, follow-up: the owner carries its level. OwnerKindIcon -> OwnerRoleIcon (file OwnerKindIcon.tsx -> OwnerRoleIcon.tsx, prop kind -> role); ownerKindWord -> ownerWordOf (ReportList.tsx); REPORT_WINDOW_PRESETS keys team/portfolio -> leaf/upper (reportWindowPresets.ts); IReportCreationOptions.templates[].metricKeysByOwnerKind -> metricKeysByRole with keys leaf/upper, the zod transform mapping the wire's Team/Portfolio keys (ReportsAcrossOwners.ts, reportTypes.ts:125-126); PrintRouteProps.kind and ReportPrintPage kind -> role; the support PortfolioDetail.reportsTab.test.tsx -> UpperUnitDetail.reportsTab.test.tsx (acceptance designer's path). ReportOwnerKind is then deleted with the behaviour change, not renamed. Per file: OwnerKindIcon.tsx, reportWindowPresets.ts, reportOwner.ts, ReportService.ts, PortfolioRepository.cs, ForecastController.cs hold one type or one function family, not-applicable; Report.ts and ReportsAcrossOwners.ts hold the report schema family, kept together; useRbac's isTeamAdmin/isPortfolioAdmin are not touched (only called), not renamed.
```

```text
Paths, calls, presets, icons and words for leaf and level-2 owners.
```

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend vitest run src/pages/Common/Reports src/pages/Reports
```

#### Records

##### Decisions

```text
W18 root cause: PortfolioRepository.NamesAndCutoffs (PortfolioRepository.cs:71) stamps UnitId.ForPortfolio(id), level 2, on every upper unit; ReportOwnerLookup.All rows say level 2 for a level-3 unit and ReportQueries.ListAcross (ReportQueries.cs:53-62) never matches its report, whose OwnedBy is level 3. Fix: stamp UnitId.Of(portfolio).
```

```text
Sweep of kind-only owner sites, each a target with an impact row: ReportList.tsx:187 owner link (unitAddress) and :311 grid id (by role); ReportPrintContent.tsx:73-81; ReportPrintPage.tsx:32 and reportPrintRoutes.tsx:31; ReportPrintBundle.tsx:36 and printedReportsQuery.ts:27 keys; reportWindowPresets.ts:12; useMayEditReports.ts:12; ReportWizard.tsx:75 key; reportTypes.ts:125-126 metric keys; BulkResult.tsx:133 icon; OwnerKindIcon by role; printFailures.ts:9; NoPdfDialog.tsx:56; ReportsPage.tsx:31 sort (top level first by level); OwnerStep.tsx:25 key and :43 settings path; BulkReportWizard.tsx:56-66 and :212; owner constructors LeafUnitDetail.tsx:552/557 (TEAM_LEVEL), UpperUnitOnItsLevel.tsx:495/500 (its unitLevel), DataOverviewTable.tsx:217 (the table's own level: its level prop, else levelOfCollection(api), the level every row of that table sits on) and OverviewDashboard.tsx:181/435 (deleteLevel for an upper unit, TEAM_LEVEL for a Team; OwnerDeleteDialog takes the same owner). Stay, other concepts: LeafUnitDetail.tsx:98 and useFeatureList/FeatureListOwner (feature-list owner, already level-aware), the MetricsView and chart ownerKind props, usageDataFeaturesHeld OwnerKind (usage-data names). Backend note decided: ForecastController.cs:46 is reached from a level-3 unit page (UpperUnitOnItsLevel.tsx:222 refreshForecastsForPortfolio posts /forecast/update/{n}); Exists(UnitId.ForPortfolio(n)) asks level 2 and answers 404 for a level-3 unit, the W18 root cause, so S1 resolves the upper unit by number (IUnitReader.FindUpperUnit) and invalidates UnitId.Of(unit). PortfolioController.cs:53 (/portfolios/{n}/size) stays: the frontend reads a unit's size through UnitService's /levels/{level}/units/{n}/size, so no unit page reaches it.
```

```text
W17 root cause and the owner schema S1 owns: IReportOwner is {kind, id} (Report.ts:6) and ownerPathOf builds /{kind}s/{id} (reportOwner.ts:16), which OldUnitLink sends to level 2. Fix: IReportOwner becomes {level, id}; every frontend owner schema reads ownerLevel and none reads ownerKind after S1 alone: ReportListItemSchema and ReportSchema (Report.ts), the all-reports rows, IReportCreationOwner, IReportCreationOutcome and the bulk request's owners (ReportsAcrossOwners.ts, ReportService.ts:159 sends ownerLevel, which NewReportsForOwnersRequest already reads first). ownerOfReport reads ownerLevel; ownerPathOf, reportsPathOf and reportPathOf use unitAddress(level, id); reportsQueryKeyOf, ownerReportQueryKeysOf, reportQueryKeyOf, the print keys and the wizard's template key carry the level. reportsOf (ReportService.ts:74), the one builder every report, template and notes call goes through, returns /levels/{level}/units/{id}/reports for every owner, as FeatureService builds /levels/{level}/units/{id}/items; the choice of /teams or /portfolios leaves the app. Leaf versus upper stays a role of the level (level === TEAM_LEVEL), never a level-number branch: ownerTermKeyOf becomes the level's singular word from useLevelWords; mayEditReportsOf picks isTeamAdmin or isPortfolioAdmin by the role; reportWindowPresetsFor and metricKeysByRole use roleOfOwner, now derived from the level; ReportPrintContent reads the owner's name by the role and keys its query by level and id; the print page takes the level from PrintRouteOfLevel's route. The bulk wizard keeps its two groups in S1 (Teams, and every upper unit), split by the role of ownerLevel with level:id keys; S2 regroups per level.
```

```text
Level-aware report routes (DL70). New driving adapters UnitReportsController (api/v1 and api/latest /levels/{levelId}/units/{unitId}/reports: templates, list, get, create, edit, delete) and UnitReportNotesController (/levels/{levelId}/units/{unitId}/reports/{reportId}/notes: list, add, change, delete) inherit ReportsControllerBase and ReportNotesControllerBase, so every report and note rule stays in IReportQueries, IReportCommands, IReportNoteQueries and IReportNoteCommands, the services the old controllers call. Each action resolves its owner through IReportOwnerLookup.OnLevel(LevelId.FromNumber(levelId), unitId): ReportOwner? is the owner of the unit numbered unitId on that level (IUnitReader.Exists on UnitId(level, n)), null answers 404 before any service call. The level route resolves leaf or upper by the level's role (LevelId == Team or IsUpper), never a level number. RBAC: RbacGuard TeamRead for reads and TeamWrite for writes with LevelRouteKey levelId and ScopeIdRouteKey unitId, as UnitController does, so the guard checks Team or Portfolio scope on the unit's number by the level's role, the same scope the old routes check. The old TeamReportsController, PortfolioReportsController, TeamReportNotesController and PortfolioReportNotesController keep their routes, answers and guards; each action gets [ReplacedByUnitRoute] so the API description lists it deprecated. The old controllers are not rerouted through OnLevel: they keep UpperUnitNumbered and the CLI and MCP keep their answers.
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

ownerWordOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx\:235

Extend

```text
Owner word from the level's words.
```

ownerLevel

Lighthouse\.Frontend\/src\/pages\/Reports\/NoPdfDialog\.tsx\:55

Extend

```text
Key by level and id.
```

ownerLevel

Lighthouse\.Frontend\/src\/pages\/Reports\/printFailures\.ts\:9

Extend

```text
Match owners by level and id.
```

ownerLevel

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.tsx\:31

Extend

```text
Sort owners top level first by level.
```

reportsOf

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:74

Extend

```text
Sole builder of every report, template and notes API path; returns /levels/{level}/units/{id}/reports, no role pick.
```

useOwnerName

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintContent\.tsx\:73

Extend

```text
Owns this owner read; Owner name and its query key by role and level.
```

ReportPrintPage

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintPage\.tsx\:32

Extend

```text
Owns this owner read; Owner built from the route level.
```

keyOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintBundle\.tsx\:35

Extend

```text
Owns the bundle part key; key by level and id.
```

printedReportsOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/printedReportsQuery\.ts\:22

Extend

```text
Owns the bundle query parse; each named report carries its owner's level and id instead of a kind, and the key does too.
```

reportWindowPresetsFor

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/panels\/reportWindowPresets\.ts\:12

Extend

```text
Owns this owner read; Presets keyed by leaf or upper role.
```

mayEditReportsOf

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/useMayEditReports\.ts\:12

Extend

```text
Owns this owner read; Admin check by the level role.
```

ReportWizard

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/ReportWizard\.tsx\:75

Extend

```text
Owns this owner read; Template query key by level and id.
```

metricKeysByRole

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/reportTypes\.ts\:125

Extend

```text
Owns this owner read; metric keys by role, role from the level.
```

OwnerRoleIcon

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx\:7

Extend

```text
Owns this owner read; icon by role, role from the level.
```

BulkResult

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx\:133

Extend

```text
Owns this owner read; Outcome owner from ownerLevel.
```

ownerKeyOf

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx\:25

Extend

```text
Owns this owner read; Key level:id; settings path by level.
```

useOwnersToCreateOn

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:56

Extend

```text
Owns this owner read; Split by role of ownerLevel; request sends ownerLevel.
```

LeafUnitDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:552

Extend

```text
Owns this owner read; Owner on TEAM_LEVEL.
```

UpperUnitOnItsLevel

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:495

Extend

```text
Owns this owner read; Owner on its unitLevel.
```

DataOverviewTable

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:217

Extend

```text
Owns this owner read; Owner on the table level.
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:181

Extend

```text
Owns this owner read; Owner on deleteLevel or TEAM_LEVEL.
```

FindUpperUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:10

Reuse

```text
Resolves an upper unit by its shared number on any level.
```

UpdateForecastForProject

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:44

Extend

```text
Owns the refresh-forecast check; finds the upper unit by number on any level.
```

ReportsControllerBase

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsControllerBase\.cs\:9

Reuse

```text
Answers every report request whichever address it came through; the new controller inherits it, no duplicated rules.
```

ReportNotesControllerBase

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportNotesControllerBase\.cs\:1

Reuse

```text
Answers every notes request; the new notes controller inherits it.
```

IReportOwnerLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerLookup\.cs\:11

Extend

```text
Already resolves report owners from unit facts for the Reports module; OnLevel adds resolution on a named level beside UpperUnitNumbered.
```

Exists

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:23

Reuse

```text
Answers whether UnitId(level, n) is stored; UnitController uses it for the same check.
```

LevelRouteKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs\:31

Reuse

```text
Maps a Team requirement to the level's role; the unit routes guard the same way.
```

ReplacedByUnitRouteAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedByUnitRouteAttribute\.cs\:8

Reuse

```text
Existing marker that lists an old Team or Portfolio route as deprecated in the API description.
```

UnitController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:22

Reuse

```text
Pattern for the level route and guards; not extended, because it owns the unit's own resource and reports belong to the Reports module's services.
```

UnitReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs\:1

CreateNew

```text
No controller serves reports on /levels/{level}/units/{n}; the old ones bind a Team or Portfolio route that must stay for the clients.
```

UnitReportNotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs\:1

CreateNew

```text
No controller serves report notes on /levels/{level}/units/{n}; same reason.
```

ReportOwnerLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:7

Extend

```text
Implements IReportOwnerLookup over IUnitReader; OnLevel joins Find and UpperUnitNumbered.
```

TeamReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportsController\.cs\:15

Extend

```text
Kept for the clients; actions only gain the ReplacedByUnitRoute marker.
```

PortfolioReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportsController\.cs\:14

Extend

```text
Kept for the clients; actions only gain the ReplacedByUnitRoute marker.
```

TeamReportNotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportNotesController\.cs\:1

Extend

```text
Kept for the clients; actions only gain the ReplacedByUnitRoute marker.
```

PortfolioReportNotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportNotesController\.cs\:17

Extend

```text
Kept for the clients; actions only gain the ReplacedByUnitRoute marker.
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

api\-client

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:74

Changed

```text
Every report, template and notes call goes to /levels/{level}/units/{id}/reports.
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

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintContent\.tsx\:73

Changed

```text
Owner name and its query key by role and level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintPage\.tsx\:32

Changed

```text
Owner built from the route level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/ReportPrintBundle\.tsx\:36

Changed

```text
Key by level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/printedReportsQuery\.ts\:27

Changed

```text
Key by level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/panels\/reportWindowPresets\.ts\:12

Changed

```text
Presets keyed by leaf or upper role.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/useMayEditReports\.ts\:12

Changed

```text
Admin check by the level role.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/ReportWizard\.tsx\:75

Changed

```text
Template query key by level and id.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/wizard\/reportTypes\.ts\:125

Changed

```text
Metric keys by role.
```

component

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx\:7

Changed

```text
Icon by role, role from the level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx\:133

Changed

```text
Outcome owner from ownerLevel.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.tsx\:25

Changed

```text
Key level:id; settings path by level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:56

Changed

```text
Split by role of ownerLevel; request sends ownerLevel.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:552

Changed

```text
Owner on TEAM_LEVEL.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:495

Changed

```text
Owner on its unitLevel.
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:217

Changed

```text
Owner on the table level.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:181

Changed

```text
Owner on deleteLevel or TEAM_LEVEL.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:46

Changed

```text
Refresh of a level-3 unit finds it and invalidates its own UnitId.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Reports\/useBulkReportRemoval\.ts\:38

UnchangedCompatible

```text
Calls ownerOfReport; owner shape changes with it.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Reports\/useReportsPdfExport\.ts\:41

UnchangedCompatible

```text
Calls ownerOfReport; owner shape changes with it.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Reports\/useSelectionActions\.tsx\:34

UnchangedCompatible

```text
Calls ownerOfReport; owner shape changes with it.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx\:33

UnchangedCompatible

```text
Takes IReportOwner unchanged in use.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx\:16

UnchangedCompatible

```text
Takes IReportOwner unchanged in use.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs\:1

Changed

```text
New level-aware report routes, v1 and latest.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs\:1

Changed

```text
New level-aware notes routes, v1 and latest.
```

application\-port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerLookup\.cs\:11

Changed

```text
Adds OnLevel; existing members unchanged.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:7

Changed

```text
Implements OnLevel.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportsController\.cs\:10

UnchangedCompatible

```text
Same routes and answers for the CLI and MCP; listed deprecated.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportsController\.cs\:10

UnchangedCompatible

```text
Same routes and answers for the CLI and MCP; listed deprecated.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportNotesController\.cs\:1

UnchangedCompatible

```text
Same routes and answers for the CLI and MCP; listed deprecated.
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportNotesController\.cs\:13

UnchangedCompatible

```text
Same routes and answers for the CLI and MCP; listed deprecated.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportsWireContractTest\.cs\:417

Changed

```text
One row for the /levels report route prefix; old-route rows stay for the clients.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportNotesWireContractTest\.cs\:1

Changed

```text
One row for the /levels notes route prefix; old-route rows stay.
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts\:1

Changed

```text
Path expectations move to /levels/{level}/units/{id}/reports.
```

e2e

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts\:1

Changed

```text
One level-3 report path through the UI on the new routes.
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

report routes \/levels\/\{level\}\/units\/\{n\}\/reports and \/notes

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs\:1

Producer

Migrated

```text
Serves the same report bodies as the old routes, owner resolved on its level.
```

report routes \/levels\/\{level\}\/units\/\{n\}\/reports and \/notes

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs\:1

Producer

Migrated

```text
Serves the same note bodies as the old routes.
```

report routes \/levels\/\{level\}\/units\/\{n\}\/reports and \/notes

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:74

Consumer

Migrated

```text
The app calls only the level routes.
```

report routes \/teams\/\{n\} and \/portfolios\/\{n\} reports and notes

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportsController\.cs\:10

Producer

UnchangedCompatible

```text
Kept for the CLI and MCP until the contract step; no app caller remains.
```

##### Not applicable

None.

##### Boundaries

```text
Application service: IReportOwnerLookup.OnLevel then IReportQueries and IReportCommands (notes: IReportNoteQueries, IReportNoteCommands), in the in-process ServicePortHarness; HTTP adapters UnitReportsController and UnitReportNotesController; frontend ReportService and the report pages.
```

###### Driven ports

```text
IUnitReader (OrganisationSetup contract) for unit existence and names
```

```text
Frontend ReportService -> /levels/{level}/units/{n}/reports HTTP adapters -> Reports application services and IReportOwnerLookup -> IUnitReader; the Reports module never reads unit storage directly.
```

###### Failures

####### B1

```text
No unit with that number on the requested level
```

Refusal

```text
404 on every report and notes action, before any report service call.
```

##### Observations

None.

##### Equality

None.

##### Constructors

OnLevel

IReportOwnerLookup\.OnLevel\(LevelId level\, int number\) \-\> ReportOwner\?

##### Laws

###### L4

```text
The report API owner for a requested (level, n) is the unit numbered n on that level when it exists, else not found; never a unit on another level.
```

Invariant

Application

ReportOwnerLookup

###### Treatment

Finite

###### Cases

```text
leaf unit on the Teams level
```

```text
upper unit on the level right above the Teams
```

```text
upper unit on a higher level, requested on its own level
```

```text
that upper unit requested on the level right above the Teams: not found
```

```text
a number no unit has: not found
```

```text
Finite set of level roles and stored or not; the model checks it over all levels and numbers.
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

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx

Extend

```text
OwnerLink drops the owner icon; the owner name and level word stay.
```

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx

Extend

```text
OutcomeLine drops the owner icon; the owner name stays.
```

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx

Extend

```text
Deleted: no caller is left once the two lists drop the icon. It has no test file of its own.
```

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.reading\.test\.tsx

Extend

```text
Delete the case that pins a Team icon and a Portfolio icon on report rows; it asserts what the icon removal takes away.
```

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
Render the Create reports owner step for an Admin of units on level 3, the level above the Teams and the Teams level; also with the levels read pending, and with it failed.
```

```text
Three groups top level first, each headed by its level's plural word with its own Select all; footer and ceiling as promised; picking a level-3 unit sends ownerLevel 3. Levels pending: the step's spinner and no group heading. Levels failed: the step's could-not-load with Retry and no group heading.
```

```text
Today: two groups, the level-3 unit under Portfolios; with levels unread, headings in the default Team and Portfolio words.
```

##### Promises

P3

P10

#### Prefactoring

None.

#### Records

##### Decisions

```text
S2 is only the owner step's grouping per level and its copy; the owner schema, level:id keys and the ownerLevel request are S1's. OwnerStep takes the creation owners instead of teams and portfolios props (OwnerStep.tsx:79-81) and BulkReportWizard.useOwnersToCreateOn groups them by ownerLevel: one OwnerGroup per level, top level first by useLevels ordinal, heading useLevelWords(level).unitPlural with its own Select all; footer 'Only the units you are Admin of are listed.'; ceiling 'Pick at most 50.'. Loading and failure: while the levels list or the owners are unread, the step shows its existing spinner and no group heading; when either read fails, its existing could-not-load with Retry, which refetches both; never a heading in a Team or Portfolio word.
```

```text
No owner icon in the report lists: the Reports page list (ReportList OwnerLink) and the bulk result list (BulkResult OutcomeLine) show the owner name with no leaf/upper icon; OwnerRoleIcon is deleted with its imports; the level word says what the owner is. roleOfOwner stays, it has other callers (useMayEditReports, reportWindowPresets, ReportPrintContent, the saved layout key).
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

useOwnersToCreateOn

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:54

Extend

```text
Groups owners by level.
```

OwnerLink

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx\:183

Extend

```text
Owner cell of the Reports page list; loses its icon only.
```

OutcomeLine

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx\:126

Extend

```text
Owner line of the bulk result list; loses its icon only.
```

OwnerRoleIcon

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx\:7

Replace

```text
Removed with no successor: its only two callers drop the icon, and the level word replaces it.
```

GroupsIcon

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.reading\.test\.tsx\:152

Extend

```text
The existing reading test keeps every case but the owner-icon case, which is deleted.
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

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/ReportList\.tsx\:190

Changed

```text
OwnerRoleIcon element and import removed.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkResult\.tsx\:134

Changed

```text
OwnerRoleIcon element and import removed.
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/OwnerRoleIcon\.tsx\:7

Changed

```text
File deleted; the two imports above were its only consumers (grep of Lighthouse.Frontend/src and Lighthouse.EndToEndTests).
```

test

Lighthouse\.Frontend\/src\/pages\/Reports\/ReportsPage\.reading\.test\.tsx\:138

Changed

```text
The icon case asserts GroupsIcon and FolderSpecialIcon on report rows; it contradicts the removal and is deleted. No other test or E2E page object looks for these icons.
```

##### Agreement

bulk report owners

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs\:14

Consumer

UnchangedCompatible

```text
Already reads OwnerLevel.
```

##### Not applicable

prefactoring

```text
Per file: OwnerStep.tsx and BulkReportWizard.tsx each hold one component with private parts; nothing moves. ReportList.tsx holds one exported component, its two props interfaces and private cells; nothing moves. BulkResult.tsx holds the BulkRun sum type (pending, error, success variants stay together) and its render functions; nothing moves. OwnerRoleIcon.tsx is deleted. ReportsPage.reading.test.tsx is a test file losing one case; nothing moves.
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
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~DeliveryContentsTest|FullyQualifiedName~DeliveryWithLikelihoodDtoTest|FullyQualifiedName~DeliveryMetricsTest'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryContentsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryMetricsTest\.cs

None.

None.

#### Public oracle

```text
Port: a level-3 Delivery dated before the blended completion of its item above the Teams, read through DeliveryContents; the grid's row built by DeliveryWithLikelihoodDto.FromDelivery over that DeliveryContents (DeliveryWithLikelihoodDtoTest) and the metrics per-item breakdown from DeliveryContents.Metrics (DeliveryMetricsTest). Frontend: render DeliverySection for a level-3 Delivery with 2 level-2 items holding 6 Work Items, for a level-2 Delivery, and for a level-3 Delivery with the levels read pending and failed.
```

```text
FromDelivery's per-item chance and the metrics per-item chance of that item are below 100 and equal the chance of its blended dates; grid, search, hide-completed and header use the level-3 items word and read 2 items with the level-2 items word in brackets; no Team column on either level. Levels pending: grid loading overlay, no items word, no count chip. Levels failed: the could-not-load state, no Feature or Work Item word.
```

```text
Today: chance 100 from FromDelivery (ItemOutlook.LikelihoodOn at DeliveryWithLikelihoodDto.cs:154) and on the metrics tab (DeliveryMetrics.cs:102); 'Epic Name', '2 Epics (6 Work Items)', a Team column; Feature words while levels are unread.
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

```text
Loading and failure of the level words: DeliverySection reads useLevelItemWords only once the levels read is ready. While it is pending, the grid shows its isLoadingFeatures loading overlay and the header withholds its count chip and items word; when it fails, the Delivery tab shows the unit page's existing could-not-load state. Never the Feature or Work Item terms as current on a Delivery whose level words are unread.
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
