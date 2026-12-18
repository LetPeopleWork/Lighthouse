# Architecture brief: epic\-6455\-c\-everything\-a\-unit\-has

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Ports and adapters, object-oriented. Units are (level, number); a unit number is unique across levels (UnitCounter), so the legacy /portfolios/{number} routes and IUnitReader.FindUpperUnit(number) already resolve an upper unit on any level. Feature C keeps those routes as the driving adapters of every upper unit and adds no unit-address controller; design.md section 9 (one controller under the unit address, old class forwards) is stale against today's code: the frontend calls /portfolios/{number}/... for every upper unit and a forwarder adds no observable value.
```

#### D2

```text
A stored reference to an upper unit names its level in a shadow column built by UnitLevelColumn.ForUpperUnit (Data/UnitLevelColumn.cs), which defaults to level 2 when a writer sets only the number. Every writer a slice touches sets the level from the unit it names (the ItemHolderStore idiom), never from the default. A reference still built with UnitLevelColumn.For(..., LevelId.Portfolio) (check constraint level = 2) is remapped with ForUpperUnit through the CreateMigration script, expand-only. This is the cause of both 500s: Delivery (W5) is written with the default level 2 for a level-3 number, Report.PortfolioId (W6) is mapped to level 2 only.
```

#### D3

```text
Carriers and owners: UnitId (Models/UnitId.cs) carries (level, number) through every application port C touches; LevelPosition (OrganisationSetup/Contracts) is the only owner of where a level sits; UnitRefreshEligibility (WorkItems/Application/Refresh) owns the free-tier refresh decision; EffectiveAccess (Access/Domain) owns what a role reaches; Delivery (Models) owns its items and owner; the metrics history snapshots own their (owner, level, day) row. Errors stay in today's refusal records (RefusedWithCode, UnitSaveOutcome, LicenseGuard); no new exception type.
```

#### D4

```text
Event: PortfolioFeaturesRefreshed is renamed UnitItemsRefreshed and carries the UnitId, in S1's refactor commit before behavior, because history recording for a level-3 unit needs its level. Its handlers (BlockedCountSnapshotRecordingHandler, DemoBlockedHistoryBackfillHandler, the percentile, process-behavior and within-SLE recorders, DeliveryMetricSnapshotRecordingHandler) move with it. No new event; no new usage-data event (existing events cover a unit's metrics, Delivery and report use; DO5's level events cover levels).
```

#### D5

```text
Formal verification: the free-tier-by-position rule and the role-reach rule are checked by the Quint model docs/feature/epic-6455-c-everything-a-unit-has/models/unit_reach_and_freeze.qnt with the Quint simulator (quint run), because Apalache is not installed, so quint verify cannot run; the simulator is bounded evidence, not proof. Liveness is not applicable: every slice is a synchronous request or a timer-driven refresh whose progress the existing refresh scheduler already owns; C adds no waiting state. Size one level below, blended dates and progress below reuse the shipped UpperItemOutlooks and level-3 page-fixes models (models/upper_items_below.qnt) unchanged.
```

#### D6

```text
Feature answers. Context map (ADR-270): C touches Organisation Setup (levels, free tier), Access (roles), Reports, Promises (Deliveries), Flow Metrics (history) and Forecasting (read only); new term 'upper unit' is already in the glossary; the only event change is the rename to UnitItemsRefreshed, which updates ADR-270's event list and ARCHITECTURE.md section 4 in S1. UI surfaces (ADR-271): Metrics, Access, Reports and Deliveries are tabs of the unit's page; the Ranking page and the Overview stay where they are; the view-everything switch is Access (Settings, Access); the freeze notice is System (Settings, Structure & terms). Loading and failure looks: today's (WidgetShell for metrics, the tabs' existing LoadingAnimation and error lines); the freeze notice is static from the licence status already loaded and has no loading look of its own. RBAC: all decisions stay in IRbacAdministrationService and EffectiveAccess; the UI gates only through useRbac(). Usage data: N/A, existing events already show metrics, reports and Deliveries in use.
```

#### D7

```text
Open rigor item resolved by DL45: S1, S2, S3 thorough; S4, S5 standard.
```

### Constraints

#### K1

```text
DL13: no code, screen or test branches on a level number or id; a rule tied to the place right above the Teams asks LevelPosition.IsRightAboveTheLeaf. The free tier asks the position too.
```

#### K2

```text
DL14: a Portfolio- or Team-named type, file, component, prop or hook a slice touches is renamed to upper unit or leaf unit in its own refactor commit before behavior; legacy /portfolios and /teams routes, stored column names and literal tracker values are exempt.
```

#### K3

```text
User-facing words are the Terminology terms of the unit's own level (useLevelWords, the levels read); never a tracker word, never the level-2 word on another level.
```

#### K4

```text
Migrations are expand-only and generated with the CreateMigration script for every provider; the old admin-team and admin-portfolio summary lists and legacy routes stay for clients.
```

#### K5

```text
Tests: backend scenarios drive the application-service port on the in-process ServicePortHarness; screens use Vitest and React Testing Library; no new test starts a web host or container; no nWave scenario tags.
```

#### K6

```text
DL13: there are only leaf units (Teams) and upper units (every other level); nothing branches on a level number or id, except a rule tied to the place right above the Teams, asked by position.
```

#### K7

```text
DL14: Portfolio and Team are old code names; whatever a slice touches is renamed to leaf unit or upper unit in its own refactor commit and checked for a two-level assumption; user-facing words stay the Terminology terms.
```

#### K8

```text
DL22: an upper unit's Metrics tab is today's Portfolio Metrics tab with the same widgets and states; on level 3 and up Size counts the items one level below, titled with that level's word.
```

#### K9

```text
DL23: Access and Reports tabs as today on every upper unit; pickers list units under their level; a role reaches no unit below or above; a page never names a unit the reader cannot open; the admin-team and admin-portfolio summary lists are marked deprecated.
```

#### K10

```text
DL24: a Delivery without a date shows the Cannot-forecast chip with its reasons in the tooltip, in the Deliveries tab too; Deliveries by rule and from the tracker need nothing new, today's screens work on any level.
```

#### K11

```text
DL25: only the top level above the Teams can be removed, and only while it holds no unit.
```

#### K12

```text
DL26: when Premium lapses, level 2 keeps its one free unit; every unit higher up stays readable and deletable but cannot be changed or refreshed; the level stays, is removable when empty, and no level can be added; a frozen unit's date may still move.
```

#### K14

```text
DL40: the top-bar page named after the level-2 items becomes '{level-2 plural} Ranking', in the organization's words.
```

#### K15

```text
DL41: on the Overview each upper level's table counts its own level's items in its own words; the Teams table keeps the level-2 item word.
```

#### K16

```text
DL42: a unit's Access tab offers the roles 'Viewer' and 'Admin' on every level, the Teams level included, with no unit word in the role name.
```

#### K17

```text
DL43: the Settings → Access switch reads 'Everyone signed in can view everything'.
```

#### K18

```text
DL44: DL26's freeze stands unchanged, plus a notice under Settings → Structure & terms saying why the units above level 2 are frozen.
```

#### K19

```text
DL27 as amended by DL45: C1, C2 and C3 thorough (opus crafts, sonnet reviews); C4 and C5 standard (sonnet crafts, haiku reviews)
```

#### K20

```text
DL45: C1 is thorough (opus crafts, sonnet reviews), as DL36 said; this amends DL27.
```

#### K21

```text
DL46: metrics snapshots that level-3 units recorded before C1 are stored under level 2 and are kept as they are, with no repair migration; from C1 on, snapshots carry the unit's own level.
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
Every producer and consumer C changes ships in this one deployable and the same commit; the separately released clients keep the legacy routes and the deprecated summary lists unchanged, so no party changes apart.
```

### Boundaries

```text
HTTP controllers (PortfolioMetricsController, PortfolioReportsController, DeliveriesController, LevelsController, RBAC controllers) and the React unit page tabs, Overview, Header and Settings
```

#### Driven ports

```text
IUnitReader, IPortfolioRepository, IDeliveryRepository, IReportCommands writer, snapshot repositories, ILicenseService, IOrganisationStructureQuery, IRbacAdministrationService
```

```text
Adapters to application services to domain; Access and Licensing decide through their ports; no controller decides a level rule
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
A stored reference to an upper unit names the level of the unit it points at
```

```text
A Delivery or Report of a level-3 unit fails to save (500) or attaches to a missing level-2 row
```

Data\/UnitLevelColumn\.cs

```text
UnitId of an existing upper unit
```

UnitLevelColumn\.ForUpperUnit plus the writer setting the shadow level from the unit

DeliveryRepository\, ReportCommands writer

```text
POST /deliveries/portfolio/{n} and POST /portfolios/{n}/reports answer 200/201 for a level-3 unit and read back under it
```

```text
A writer that sets only the number still gets the level-2 default; the database check refuses only a leaf level, and the FK refuses a missing (level, number)
```

### States

None.

### Models

Quint

docs\/feature\/epic\-6455\-c\-everything\-a\-unit\-has\/models\/unit\_reach\_and\_freeze\.qnt

##### Properties

noFrozenWrite

Invariant

```text
Without Premium no unit above place 2 is refreshed or changed
```

UnitRefreshEligibility\.For

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Refresh\/UnitRefreshEligibility\.cs

placeTwoKeepsItsFreeUnit

Invariant

```text
Without Premium a lone unit right above the Teams still refreshes and can be changed
```

UnitRefreshEligibility\.For

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Refresh\/UnitRefreshEligibility\.cs

noUnitAboveTop

Invariant

```text
Removing the top level never leaves a unit on a level that no longer exists
```

LevelsController\.RemoveLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

roleReachesOnlyItsUnit

Invariant

```text
A role on one unit reaches no other unit, below or above
```

EffectiveAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs

##### Atoms

Action

refresh

PortfolioUpdater\.Update

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

None.

Action

removeTopLevel

LevelsController\.RemoveLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

None.

State

grants

RoleInScope

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs

None.

State

premium

ILicenseService\.CanUsePremiumFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Contracts\/ILicenseService\.cs

None.

##### Assumptions

```text
Bounded: places 1-4, three unit numbers, two users; simulator with 3000 samples, 12 steps, seed 7
```

```text
Only unit-scoped Admin roles are modelled; System and all-units rules are unchanged
```

##### Mutants

###### N1

```text
Free tier counts every upper unit together with the place-2 limit, as PortfolioUpdater does today with AllPortfolios().Count; a lone level-3 unit refreshes without Premium
```

###### Kills

noFrozenWrite

placeTwoKeepsItsFreeUnit

###### N2

```text
A role on a unit also reaches the units one level below
```

###### Kills

roleReachesOnlyItsUnit

### Closure

```text
free tier by position and role reach
```

Safety

Pass

DesignedNotBuilt

```text
Quint simulator: four invariants hold on the design, both mutants killed (runs/quint_run.txt)
```

##### Evidence

docs\/feature\/epic\-6455\-c\-everything\-a\-unit\-has\/models\/runs\/quint\_run\.txt

```text
every upper unit reaches its tabs
```

PublicReachability

Pass

DesignedNotBuilt

```text
Legacy /portfolios/{number} routes resolve any upper unit through FindUpperUnit(number); UpperUnitDetail renders every tab for any level
```

##### Evidence

None.

```text
level-3 unit data
```

Inhabitation

Pass

DesignedNotBuilt

```text
UnitsOnAnyLevel acceptance tests already build a level-3 unit with items on the ServicePortHarness
```

##### Evidence

None.

```text
feature C
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: synchronous requests and the existing timer-driven refresh; C adds no waiting or retry state
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
Assumption: every writer sets the upper unit's level. Negated: a writer sets only the number
```

```text
The row is refused by the FK, never attached to another unit
```

```text
A 500 on that one write
```

```text
A row naming a level-2 unit that does not own it
```

```text
Writers not touched by C (ForecastFingerprint, FeatureBlockedTransition, Feature-Portfolio join) keep the default; each slice's oracle covers its writers
```

nw\-solution\-architect

#### Y2

Stressor

```text
Assumption: Premium is on. Negated: the licence lapses with units on level 3
```

```text
Level-3 units stay readable and deletable
```

```text
No refresh, no change, notice shown
```

```text
A level-2 unit frozen while alone on its level; a level-3 unit refreshed
```

```text
A frozen unit's date still moves from refreshed items below (accepted, DL26)
```

nw\-solution\-architect

#### Y3

Stressor

```text
Second set, walkthrough: two refreshes of different levels record history on the same day
```

```text
One snapshot row per (owner, level, day)
```

```text
The later overwrites the earlier
```

```text
A level-3 snapshot stored under level 2
```

```text
Old level-3 rows recorded with level 2 before S1 stay as they are (no data repair)
```

nw\-solution\-architect

### Architectural tests

#### T1

```text
Only LevelPosition compares level positions; no code C touches compares level ids or places itself (DL13)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/UnitItemsRefreshed\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/FeatureSizePercentilesWidget\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FilterBar\/FilterBar\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/UnitsOfLevelTable\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemSizes\.cs

Create

```text
Owns the size of an item as the metrics read it: its own Work Items right above the Teams, its children one level below further up
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Feature.Size stays the Work Item count of an item right above the Teams; the doc says so and the metrics stop reading it for higher items
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
The size-chart route hands the ItemSizes answer to the scatter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Its Size is set from ItemSizes on the size-chart route through the existing init setter
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

#### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail src/pages/Overview src/components/App/Header src/pages/Common/MetricsView
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx

None.

None.

#### Public oracle

```text
On the ServicePortHarness, a three-level organization with a level-3 unit whose closed items have level-2 children (one with 3 children, one with 2) and Work Items under those children; refresh the level-3 unit (UnitItemsRefreshed) and read through the metrics application service behind /portfolios/{number}/metrics its history, size percentiles and size scatter. Screens: render the level-3 unit's Metrics tab, the Header and the Overview with a renamed Terminology.
```

```text
Snapshots of the level-3 unit are stored with its own level and read back as its history; the size percentiles and scatter of the level-3 unit report sizes 3 and 2 (children one level below), and a level-2 unit still reports its Work Item counts; every title and chip says the level-3 item word ('Initiatives in Progress', 'Size (Epics)'), no 'Portfolio & Features'; the top bar reads '{level-2 plural} Ranking', the search box 'Search'; each Overview upper table counts its own items in its own word and the Teams table keeps the level-2 word.
```

```text
Today: snapshots of a level-3 unit carry level 2, Feature.Size of a level-3 item is 0 (no FeatureWork) so its sizes are empty, widgets say the level-2 word, the menu says the level-2 plural and the search box 'Search by Portfolio or Team name (Ctrl+F)'.
```

##### Promises

P1

#### Prefactoring

```text
Own refactor commits before behavior: rename PortfolioFeaturesRefreshed to UnitItemsRefreshed carrying UnitId (and its handler PortfolioFeaturesRefreshedMetricsInvalidationHandler to UnitItemsRefreshedMetricsInvalidationHandler); per touched file: every touched file holds one type (not-applicable for split), except categoryMetadata.ts and widgetViewData.ts which are data modules of one concept (not-applicable). Follow-up made easier: recording the snapshot level from the event's UnitId.
```

```text
Every existing metrics, snapshot and widget test stays green unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/PercentilesOverTime

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

```text
Size path: PortfolioMetricsService asks ItemSizes (FlowMetrics/Application, new, one type per file) for the sizes of a unit's items. Position: ItemSizes reads StructureRead once from IOrganisationStructureQuery and asks each item Feature.IsAboveTheItemsOfLeafUnits(StructureRead.IsRightAboveTheLeaf), the predicate UpperItemOutlooks already uses (LevelPosition itself has only IsRightAboveTheLeaf; no member is added and no level id is compared). An item whose children are Work Items keeps Feature.Size; an item above that gets UpperItemOutlook.ItemsBelow from IUpperItemOutlookReader.OutlookOfEach. Async read: the size-reading metrics (size percentiles, size scatter, baseline filter) pre-read the sizes with one await of ItemSizes before calling GetFromCacheIfExists, and the synchronous cache factory receives the already-read sizes; the cache key is unchanged because the sizes are a function of the unit's items and their children, which the existing invalidation on UnitItemsRefreshed already clears for the refreshed unit and, through the same event, for the units above it.
```

```text
the size scatter takes each item's size from ItemSizes, Feature.Size unchanged
```

##### Constraints

None.

##### Reuse

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Reuse

```text
Its 39 routes already resolve any upper unit by number; no unit-address controller
```

UpperItemOutlooks

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:13

Reuse

```text
Already reads the items one level below by parent link for Size
```

useLevelWords

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.ts\:1

Reuse

```text
The one owner of a level's Terminology words on screens
```

StoredUnitKind

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:1

Extend

```text
Snapshot level comes from the unit's UnitId instead of OwnerType
```

UnitItemsRefreshed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/UnitItemsRefreshed\.cs\:5

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

BlockedCountSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:13

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

PercentilesOverTimeRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:12

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ProcessBehaviorRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:12

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

WithinSleRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:12

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UnitItemsRefreshedMetricsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs\:8

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

OverTimeFillTarget

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:22

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UpperUnitUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:25

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

categoryMetadata

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:214

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

buildWidgetNodes

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:226

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

buildViewData

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:68

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

FeatureSizePercentilesWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/FeatureSizePercentilesWidget\.tsx\:18

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

FeatureSizeScatterPlotChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx\:250

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

LineRunChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx\:19

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:10

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UnitSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx\:10

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx\:33

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

FilterBar

Lighthouse\.Frontend\/src\/components\/Common\/FilterBar\/FilterBar\.tsx\:16

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UnitsOfLevelTable

Lighthouse\.Frontend\/src\/pages\/Overview\/UnitsOfLevelTable\.tsx\:19

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ItemSizes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:20

CreateNew

```text
New sizing owner split out of the upper unit metrics service
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:9

Reuse

```text
OutlookOfEach already counts the children one level below (UpperItemOutlook.ItemsBelow)
```

Size

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:77

Reuse

```text
Unchanged count for items right above the Teams
```

ItemSizes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemSizes\.cs\:1

CreateNew

```text
New owner of the size path; see the CreateNew row against PortfolioMetricsService.cs:525
```

GetAllFeaturesForSizeChart

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:266

Extend

```text
Existing size-chart route; it awaits ItemSizes for the chart's items and sets each FeatureDto's Size from the answer
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:89

Reuse

```text
Size already has an init setter; no new field
```

##### Impact

domain\-event

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/UnitItemsRefreshed\.cs\:5

Migrated

```text
Renamed with UnitId; every handler and the publisher move in one commit
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:22

UnchangedCompatible

```text
Routes and payload shapes unchanged; values now right for level 3
```

screen

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:1

Changed

```text
Words come from the unit's level
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:7

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:13

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:12

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:12

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:12

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs\:8

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:22

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:25

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:214

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:226

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:68

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/FeatureSizePercentilesWidget\.tsx\:18

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx\:250

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx\:19

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx\:10

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx\:33

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/FilterBar\/FilterBar\.tsx\:16

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Overview\/UnitsOfLevelTable\.tsx\:19

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:20

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemSizes\.cs\:1

Changed

```text
New owner of the size path
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:77

UnchangedCompatible

```text
Value unchanged; only higher-level readers stop using it
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:266

Changed

```text
The size scatter takes each item's size from ItemSizes; payload shape unchanged
```

http\-payload

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:89

UnchangedCompatible

```text
Same field and type; only the value on the size-chart route of an upper unit above the Teams' level changes
```

##### Agreement

None.

##### Not applicable

agreement

```text
The event and snapshot rows have producer and consumers in this deployable and commit; HTTP payloads unchanged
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
A snapshot recorded for a unit is stored under and read back for that unit's own (level, number), for any level
```

Invariant

Application

StoredUnitKind

###### Treatment

Finite

###### Cases

```text
level-2 unit
```

```text
level-3 unit
```

```text
level-4 unit, two units with equal day
```

```text
Levels are a closed small set in a test organization; examples cover leaf-above and higher
```

###### Evidence

None.

###### L2

```text
Size percentiles and the size scatter of a unit on place 3 or higher, read through the metrics port, use for each closed item the number of its children on the level one below; on place 2 they use the Work Item count
```

Invariant

Application

ItemSizes

###### Treatment

Finite

###### Cases

```text
level-3 item with 0 children (excluded as size 0)
```

```text
level-3 item with 3 children of which one is done (size 3)
```

```text
level-2 item with 5 Work Items (size 5)
```

```text
Finite examples through the metrics application service distinguish children from Work Items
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

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/Report\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ReportRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserAuthorizationSummary\.cs

Extend

None.

Lighthouse\.Frontend\/src\/models\/Authorization\/RbacModels\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useRbac\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedMembershipManager\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedGroupMappingManager\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/EveryoneSignedInSection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportOwner\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportBulkOutcomes\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportMetric\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ReportMetricCatalog\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WindowedReportMetric\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ScopeRowList\.tsx

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Frontend\/src\/pages\/Reports\/useBulkCreation\.tsx

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts

Extend

```text
Report owner becomes a unit (level, number), or the API-key picker lists units under their level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/AdminUnit\.cs

Create

```text
One admin unit on the wire: level number and unit number
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

#### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail src/pages/Settings/Rbac src/components/Common/Authorization src/pages/Settings/ApiKeys
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedGroupMappingManager\.test\.tsx

Lighthouse\.Frontend\/src\/hooks\/useRbac\.test\.ts

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/EffectiveAccessTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/RoleInScopeTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RowsSayTheLevelOfTheirUnitTest\.cs

None.

None.

#### Public oracle

```text
On the in-process ServicePortHarness, a three-level organization (Teams, level 2, level 3): create a report on a level-3 unit through the report commands port and read it back through the report queries; grant Admin on one level-3 unit and one level-2 unit and ask IRbacAdministrationService for access on every unit and for the my-summary; upgrade a SQLite database holding one Team report and one Portfolio report from the migration before the owner columns, following RowsSayTheLevelOfTheirUnitTest. Screens (Vitest): the Teams' and an upper unit's Access tab role pickers, Settings Access switch, the API-key scope picker.
```

```text
The report saves and reads back with OwnerLevel 3 and its unit number, and its deprecated OwnerKind reads Portfolio; after the upgrade the Team report reads owner (leaf level, its TeamId) and the Portfolio report (level 2, its PortfolioId); a role on one unit grants nothing on any unit below or above; the summary's AdminUnits lists (3, n) and (2, m), while the deprecated AdminPortfolioIds still lists n and m; the OpenAPI document marks adminTeamIds, adminPortfolioIds and ownerKind deprecated; both Access tabs offer exactly 'Admin' and 'Viewer'; the switch reads 'Everyone signed in can view everything'; the API-key scope picker lists the level-3 unit under the level-3 unit word.
```

```text
Today the level-3 report save fails on the check that PortfolioLevelId is 2, ReportOwnerKindOf throws on a level-3 unit, the summary has no AdminUnits, the role picker reads 'Team Admin' or 'Portfolio Admin', the switch reads 'view all Teams and Portfolios', and the scope picker offers only System, Team and Portfolio.
```

##### Promises

P2

#### Prefactoring

```text
Own refactor commit before behavior: rename ReportOwnerKind.Portfolio and Report.For's Portfolio branch to the upper-unit owner, and the frontend ScopedRbacRole values TeamAdmin and PortfolioAdmin keep their stored wire values but their labels move to one Admin label; per touched file: each holds one type (not-applicable for split). Follow-up made easier: the remapped report owner.
```

```text
Existing Reports and Access tests stay green
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

```text
DL54, report owner: ReportOwner is record ReportOwner(UnitId Unit); the factories Team(int) and UpperUnit(int) go, every caller passes a UnitId. ReportOwnerKind leaves the domain: IReportMetric.AppliesTo, IReportTemplate.MetricKeysFor and ReportMetricCatalog.For take the owner's LevelRole (UnitId.Role, Leaf or upper); TeamReportMetricSeries and UpperUnitReportMetricSeries ask owner.Unit.IsUpper instead of the kind. No code compares a level number (DL13). Touched Team-named types are renamed in the refactor commit (TeamReportMetricSeries to LeafUnitReportMetricSeries) per DL14.
```

```text
DL54, storage (expand-only, generated with Lighthouse.Backend/Create-Migration.ps1 for SQLite and Postgres): Reports gains OwnerLevelId (int, not null) and OwnerUnitId (int, not null) with one composite foreign key (OwnerLevelId, OwnerUnitId) to the units table, cascade delete, and no level check, so any level holds a report. The migration fills them from the old columns: OwnerUnitId = COALESCE(TeamId, PortfolioId); OwnerLevelId = TeamLevelId where TeamId is set, else PortfolioLevelId (Team gives the leaf level, Portfolio gives level 2, read from the stored level columns, not a literal). It drops CK_Reports_ExactlyOneOwner and the level-2 check on PortfolioLevelId. TeamId, PortfolioId and their level columns and foreign keys stay as nullable shadow columns that new code no longer writes, for a later contract step. Report's CLR type exposes OwnerLevelId and OwnerUnitId; Report.For writes them from owner.Unit, OwnedBy reads them; ReportRepository filters by the (level, number) pairs.
```

```text
DL54, wire: ReportSummary, ReportRead, ReportCreationOwner and ReportOwnerOutcome gain OwnerLevel (int, the level number). Their OwnerKind stays as a positional record parameter marked [property: Obsolete], filled by StoredUnitKind.ReportOwnerKindOf, which now answers by leaf or upper (Team for the leaf unit, Portfolio for every upper unit, as OwnerTypeOf does) and no longer throws on level 3. NewReportsForOwnersRequest.ReportOwnerRequest gains OwnerLevel (int?); with it the owner is (OwnerLevel, OwnerId); without it an old client's OwnerKind Team means the leaf unit and Portfolio means the upper unit with that number, whose level is read from the units (upper units share one number counter). ReportCreationTemplate.MetricKeysByOwnerKind keeps its Team and Portfolio keys, built from LevelRole at the read model, so the CLI, MCP and the wizard keep working. Frontend Report models read ownerLevel; useBulkCreation reads adminUnits.
```

```text
Summary list: UserAuthorizationSummary gains AdminUnits, IReadOnlyList<AdminUnit>, where AdminUnit is a new record in Models/Authorization: AdminUnit(int Level, int Number) with From(UnitId). JSON: adminUnits: [{level, number}]. RbacAdministrationService writes only AdminUnits. AdminTeamIds and AdminPortfolioIds stay, marked [Obsolete] with a message naming AdminUnits, as get-only properties derived from AdminUnits (leaf units, and upper units of every level, asked through LevelId.IsUpper), so production needs no pragma and the old lists cannot disagree with the new one. Tests that read the old lists wrap that read in #pragma warning disable CS0618 with a one-line reason (the deprecated list is still served to clients). Frontend: UserAuthorizationSummary gets adminUnits: { level: number; number: number }[]; the old fields stay optional with @deprecated; useRbac answers isUnitAdmin(level, number) from adminUnits.
```

```text
OpenAPI deprecation: the committed document Lighthouse.Backend/openapi/v1.json is pinned by OpenApiCommittedDocumentTest (fast, no web host). Swashbuckle marks a property with [Obsolete] as deprecated: true in its schema; the oracle adds one row to OpenApiExactDocumentTest asserting adminTeamIds and adminPortfolioIds of UserAuthorizationSummary, and ownerKind of the report answers, carry deprecated: true, and that adminUnits is listed. Open point for the crafter: if the built document lacks deprecated on those properties, add a schema filter beside ReplacedRoutesAreDeprecatedFilter in API/Swagger that sets Deprecated for [Obsolete] members, then regenerate v1.json with LIGHTHOUSE_WRITE_OPENAPI=1.
```

```text
Role words, Teams included: the role picker of ScopedMembershipManager and ScopedGroupMappingManager labels TeamAdmin and PortfolioAdmin both 'Admin' and Viewer 'Viewer' (one label table in RbacModels.ts getRoleLabel; the stored wire values TeamAdmin and PortfolioAdmin stay). The Teams' Access tab is pinned by TeamDetailAccessTab.test.tsx (its expected list ['Team Admin', 'Viewer'] becomes ['Admin', 'Viewer']); the upper unit's by PortfolioDetailAccessTab.test.tsx.
```

```text
Pickers under their level: the only unit picker is the API-key scope picker (ScopeRowList in ApiKeysSettings). Its 'Scope type' select lists System, then one option per level, in level order, named by the level's unit word from useLevels (leaf level first); the target select lists that level's units from useUnitsOfLevelQuery. The chosen level maps to the existing wire scopeType by leaf or upper (Team for the leaf level, Portfolio for any upper level) with the unit number; the key scope wire is unchanged, since upper unit numbers are unique. The scopes column names a unit by its own level's word. Group rules have no unit picker: ScopedGroupMappingManager adds a rule for the Access tab's own unit, so the rule carries that unit's level; only its role words change. Pinned by F_FE_1_CreateApiKeyDialogScope.test.tsx (a level-3 unit listed under the level-3 word) and ScopedGroupMappingManager.test.tsx (roles Admin and Viewer).
```

```text
Kept behaviors, GREEN today and listed as regression supports, not RED: a role on one unit grants nothing on another unit (EffectiveAccessTest, RoleInScopeTest, law L3); upper units share one number counter, so a number names one upper unit on any level (RowsSayTheLevelOfTheirUnitTest). The oracle may restate them on a level-3 unit only as part of its RED scenario chain, not as separate rows.
```

##### Constraints

None.

##### Reuse

EffectiveAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs\:118

Extend

```text
AdminRoleOn already chooses the stored role by unit; the choice moves to LevelPosition and stays the one owner
```

ReportCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs\:36

Reuse

```text
Cap policy unchanged; the writer sets the owner's level
```

ScopedMembershipManager

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedMembershipManager\.tsx\:1

Extend

```text
Today's Access tab control; only the role labels change
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:29

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

Report

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/Report\.cs\:1

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ReportRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ReportRepository\.cs\:8

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

RoleInScope

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs\:11

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

RbacAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:17

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UserAuthorizationSummary

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserAuthorizationSummary\.cs\:3

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

RbacStatus

Lighthouse\.Frontend\/src\/models\/Authorization\/RbacModels\.ts\:3

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

useRbac

Lighthouse\.Frontend\/src\/hooks\/useRbac\.ts\:51

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ScopedGroupMappingManager

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedGroupMappingManager\.tsx\:24

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ApiKeysSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx\:366

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

EveryoneSignedInSection

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/EveryoneSignedInSection\.tsx\:38

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

BulkReportWizard

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:313

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

ReportOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportOwner\.cs\:3

Extend

```text
The one owner value; it carries a UnitId instead of a kind
```

UnitKeyDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitKeyDto\.cs\:6

Reuse

```text
Considered for the summary list; not used because Models must not depend on API/DTO, so AdminUnit is its model twin
```

AdminUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserAuthorizationSummary\.cs\:3

CreateNew

```text
No model type writes a unit as plain level and number on the wire; UnitId serializes its LevelId as a nested object
```

ScopeRowList

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ScopeRowList\.tsx\:101

Extend

```text
Today's two-select scope picker; the scope type select lists levels
```

useUnitsOfLevelQuery

Lighthouse\.Frontend\/src\/hooks\/useUnitLists\.ts\:44

Reuse

```text
Units of one level for the picker's target list
```

UnitLevelColumn

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/UnitLevelColumn\.cs\:12

Reuse

```text
Not used for the new owner pair: it fixes or checks a level; the owner holds any level, guarded by the foreign key alone
```

ReportOwnerKindOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:25

Extend

```text
Answers the deprecated wire kind by leaf or upper
```

ReportSummary

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs\:47

Extend

```text
Report answers gain OwnerLevel; OwnerKind deprecated
```

ReportOwnerOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportBulkOutcomes\.cs\:26

Extend

```text
Bulk outcome gains OwnerLevel; OwnerKind deprecated
```

ReportOwnerRequest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs\:11

Extend

```text
Request gains OwnerLevel; OwnerKind alone still resolves
```

ReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs\:30

Extend

```text
Groups owners by unit instead of by kind
```

IReportMetric

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportMetric\.cs\:11

Extend

```text
AppliesTo takes the owner's LevelRole
```

ReportMetricCatalog

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ReportMetricCatalog\.cs\:11

Extend

```text
Filters by LevelRole
```

WindowedReportMetric

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WindowedReportMetric\.cs\:19

Extend

```text
AppliesTo signature follows IReportMetric
```

IReportTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs\:12

Extend

```text
MetricKeysFor takes LevelRole
```

ThenAndNowTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs\:20

Extend

```text
MetricKeysFor takes LevelRole
```

ReportCreationTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs\:83

Extend

```text
Builds the deprecated kind-keyed metric lists from LevelRole
```

TeamReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs\:45

Extend

```text
Asks owner.Unit.IsUpper; renamed to the leaf unit under DL14
```

UpperUnitReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs\:46

Extend

```text
Asks owner.Unit.IsUpper
```

ReportOwnerLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:7

Extend

```text
Rows carry the owner's UnitId
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1
```

UserAuthorizationSummary

Lighthouse\.Backend\/openapi\/v1\.json\:20850

Extend

```text
Committed API description, regenerated
```

useBulkCreation

Lighthouse\.Frontend\/src\/pages\/Reports\/useBulkCreation\.tsx\:1

Extend

```text
Reads adminUnits; sends ownerLevel
```

ownerKind

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:1

Extend

```text
Frontend report model gains ownerLevel
```

ownerKind

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:1

Extend

```text
Groups owners by level
```

UserAuthorizationSummary

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserAuthorizationSummary\.cs\:3

CreateNew

```text
AdminUnit.cs is new: no model type writes a unit as flat level and number; UnitKeyDto lives in API/DTO, which Models must not depend on
```

AdminUnit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/AdminUnit\.cs\:1

CreateNew

```text
No model type writes a unit as flat level and number
```

##### Impact

persistence\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:934

Migrated

```text
Report.PortfolioId remapped with UnitLevelColumn.ForUpperUnit; expand migration via CreateMigration relaxes the check to any upper level
```

http\-payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/UserAuthorizationSummary\.cs\:26

Changed

```text
Adds the admin units as (level, number); AdminTeamIds and AdminPortfolioIds marked [Obsolete] and deprecated in the OpenAPI description, values unchanged
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/Report\.cs\:1

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs\:10

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ReportRepository\.cs\:8

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs\:13

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs\:11

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:17

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/models\/Authorization\/RbacModels\.ts\:3

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/hooks\/useRbac\.ts\:51

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedMembershipManager\.tsx\:21

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedGroupMappingManager\.tsx\:24

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx\:366

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/EveryoneSignedInSection\.tsx\:38

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.tsx\:313

Changed

```text
Changed by this slice; its existing tests move with it
```

persistence\-migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Migrated

```text
Owner columns added and filled; two checks dropped; old columns kept
```

persistence\-migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Migrated

```text
Same migration for Postgres
```

http\-payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs\:47

Changed

```text
OwnerLevel added; OwnerKind deprecated, still filled
```

http\-payload

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs\:11

Changed

```text
OwnerLevel accepted; OwnerKind alone still works
```

api\-description

Lighthouse\.Backend\/openapi\/v1\.json\:20850

Changed

```text
Regenerated: adminUnits, ownerLevel; deprecated marks
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ScopeRowList\.tsx\:40

Changed

```text
Scope type options per level
```

source

Lighthouse\.Frontend\/src\/pages\/Reports\/useBulkCreation\.tsx\:1

Changed

```text
Reads adminUnits and sends ownerLevel
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:1

Migrated

```text
Reads of the old lists get the narrow CS0618 pragma or move to AdminUnits
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportOwner\.cs\:3

Changed

```text
Carries a UnitId; kind factories removed, callers pass a UnitId
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportBulkOutcomes\.cs\:26

Changed

```text
OwnerLevel added; OwnerKind deprecated
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:25

Changed

```text
ReportOwnerKindOf answers by leaf or upper
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs\:30

Changed

```text
Owners grouped by unit; request resolves OwnerLevel or the old kind
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportMetric\.cs\:11

Changed

```text
AppliesTo(LevelRole); every implementation follows
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ReportMetricCatalog\.cs\:11

Changed

```text
For(LevelRole)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WindowedReportMetric\.cs\:19

Changed

```text
AppliesTo(LevelRole)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs\:12

Changed

```text
MetricKeysFor(LevelRole)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs\:20

Changed

```text
MetricKeysFor(LevelRole)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs\:83

Changed

```text
Kind-keyed wire lists built from LevelRole
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs\:45

Changed

```text
Leaf test via owner.Unit; renamed under DL14
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs\:46

Changed

```text
Upper test via owner.Unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:7

Changed

```text
Rows carry UnitId
```

source

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:1

Changed

```text
ownerLevel added; ownerKind kept
```

source

Lighthouse\.Frontend\/src\/models\/Reports\/ReportsAcrossOwners\.ts\:1

Changed

```text
Owners keyed by level and number
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/AdminUnit\.cs\:1

Changed

```text
New wire record of the summary list
```

##### Agreement

my\-summary payload \(UserAuthorizationSummary\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:469

Producer

Migrated

```text
Adds the unit list; keeps the deprecated lists filled
```

my\-summary payload \(UserAuthorizationSummary\)

Lighthouse\.Frontend\/src\/hooks\/useRbac\.ts\:1

Consumer

Migrated

```text
useRbac reads the unit list; the only UI consumer
```

report answers \(owner\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs\:47

Producer

Migrated

```text
Adds OwnerLevel; OwnerKind stays, deprecated, filled by leaf or upper
```

report answers \(owner\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportBulkOutcomes\.cs\:26

Producer

Migrated

```text
Adds OwnerLevel; OwnerKind stays, deprecated, filled by leaf or upper
```

report answers \(owner\)

Lighthouse\.Frontend\/src\/models\/Reports\/Report\.ts\:1

Consumer

Migrated

```text
Reads ownerLevel; the CLI and MCP keep reading ownerKind, still filled
```

new reports request \(owner\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Reports\/NewReportsForOwnersRequest\.cs\:11

Consumer

Migrated

```text
Accepts OwnerLevel; without it the old OwnerKind still resolves the unit
```

new reports request \(owner\)

Lighthouse\.Frontend\/src\/pages\/Reports\/useBulkCreation\.tsx\:1

Producer

Migrated

```text
Sends ownerLevel with the owner number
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

###### L3

```text
No rule on one unit gives anything on another unit, below or above
```

Invariant

Domain

EffectiveAccess

###### Treatment

Broad

###### Generator

```text
Organizations of 2-4 levels, 1-3 units per level, unit-scoped Viewer or Admin grants
```

at most 12 units\, 6 grants

fixed seed per run\, printed on failure

###### Must include

```text
a grant on a level-3 unit with level-2 children
```

None.

```text
drop grants, then units, then levels
```

```text
Access computed as grant-on-exactly-this-unit or a System or all-units rule
```

```text
A role on a unit reaches the units one level below (model mutant 2)
```

###### Evidence

docs\/feature\/epic\-6455\-c\-everything\-a\-unit\-has\/models\/runs\/quint\_run\.txt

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDeliveryView\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

#### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios/Detail src/utils/forecast
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDeliveryView\.test\.tsx

None.

None.

#### Public oracle

```text
On the ServicePortHarness, a three-level organization: add a Delivery by hand of two level-3 items on a level-3 unit through the Delivery application path behind POST /deliveries/portfolio/{number}; one item has level-2 children with forecasts, one has none; raise a refresh of a level-2 unit below. Screen: the level-3 unit's Deliveries tab.
```

```text
The Delivery saves and reads back under the level-3 unit; with every item forecast it shows the blended date and chance; otherwise no date and the Cannot-forecast chip whose tooltip lists every reason in the organization's words; progress, burndown and burnup count the level-2 items below; one metric snapshot per Delivery and day is recorded for the level-3 unit's Deliveries when a unit below refreshes.
```

```text
Today the save fails with 500: DeliveryRepository writes PortfolioId only, so PortfolioLevelId defaults to 2 and the (2, number) foreign key is missing.
```

##### Promises

P3

#### Prefactoring

```text
Own refactor commit before behavior: rename Delivery.PortfolioId's accessors and DeliveryRepository.GetByPortfolioAsync/GetRecordableByPortfolio to upper-unit names (stored column and route unchanged); PortfolioDeliveryView to UpperUnitDeliveryView; per touched file: each holds one type (not-applicable for split). Follow-up made easier: the writer sets the owner's level.
```

```text
Existing Delivery tests stay green
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDeliveryView\.test\.tsx

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

UpperItemOutlooks

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:13

Reuse

```text
Blends the items' outlooks and gives the reasons for any level
```

cannotBeForecast

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts\:15

Reuse

```text
Today's chip and tooltip for the DL17 reasons
```

DeliveryMetricSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:12

Extend

```text
Also records for the units above the refreshed unit; one row per Delivery and day
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:9

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:25

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

PortfolioDeliveryView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDeliveryView\.tsx\:13

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

##### Impact

persistence\-write

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Changed

```text
Sets the shadow PortfolioLevelId from the unit's level
```

http\-route

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:138

UnchangedCompatible

```text
Route and payload unchanged; succeeds for level 3
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:12

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDeliveryView\.tsx\:13

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/utils\/forecast\/cannotForecast\.ts\:24

Changed

```text
Changed by this slice; its existing tests move with it
```

##### Agreement

None.

##### Not applicable

agreement

```text
The Delivery payload gains no field; reasons already travel in DeliveryWithLikelihoodDto since B4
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
A Delivery of upper items whose every item has children equals, in date and progress, a Delivery of all their children
```

Algebraic

Domain

UpperItemOutlooks

###### Treatment

Finite

###### Cases

```text
two level-3 items each with forecast children
```

```text
one item without children gives no date and a reason
```

```text
Finite examples on a three-level tree; the blend itself is covered by the shipped blend check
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

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

#### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On the ServicePortHarness, a three-level organization: a level-3 unit with a Delivery by rule and one from a Release source (fake connector); run the unit's refresh step that recomputes rule-based Deliveries and syncs sources.
```

```text
Both Deliveries hold exactly the level-3 unit's own matching items, as on level 2; an item leaving the unit leaves them.
```

```text
Matching reads level-2 items or none for a level-3 unit.
```

##### Promises

P4

#### Prefactoring

```text
Own refactor commit: rename RecomputeRuleBasedDeliveries' Portfolio parameter and DeliverySourceResolver's Portfolio-named members to upper unit; both files hold one type (not-applicable for split). Follow-up: matching on any upper unit.
```

```text
Existing rule and source tests stay green
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:10

Reuse

```text
Reads the unit's items and connection fields; nothing level-specific (DL24)
```

DeliverySourceResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:8

Reuse

```text
Narrows the Release's members to the unit's items
```

##### Impact

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:10

UnchangedCompatible

```text
Behavior on level 2 unchanged; renames only
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:8

Changed

```text
Changed by this slice; its existing tests move with it
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes; today's screens and payloads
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
A rule or source fills a Delivery only with items held by the Delivery's unit
```

Invariant

Application

DeliveryRuleService

###### Treatment

Finite

###### Cases

```text
level-3 unit, matching item held
```

```text
matching item held by another unit
```

```text
Two examples distinguish own items from others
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

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Refresh\/UnitRefreshEligibility\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/UnitChangeEligibility\.cs

Create

```text
Owns whether a unit may be changed without Premium, by LevelPosition
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
UnitChangeEligibility joins the LicensingApplication list that AccessAndLicensingMembershipArchUnitTest requires
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

#### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs

None.

None.

#### Public oracle

```text
On the ServicePortHarness without Premium: an organization with one level-2 unit and one level-3 unit; ask UnitRefreshEligibility and UnitChangeEligibility for both units, read the level-3 unit, delete it, and try to add a level. Screen: Settings, Structure & terms without Premium and a level above 2 holding units.
```

```text
The level-2 unit refreshes and may change; the level-3 unit is skipped and its change refused with the free-tier reason; its read and delete succeed; adding a level is refused; the notice says the units above the level right above the Teams are frozen because Premium lapsed. Removing the emptied top level stays as today (regression support, not RED).
```

```text
Today a lone level-3 unit is changed through UnitController (the guard checks level 2 only), PortfolioUpdater counts every upper unit together so the level-2 unit freezes once a level-3 unit exists, and no application owner answers the change question.
```

##### Promises

P5

#### Prefactoring

```text
Own refactor commit: rename PortfolioUpdater's project variables and the LicenseGuard CheckPortfolioConstraint/PortfolioLimitOverride to upper-unit names (attribute arguments on legacy controllers keep working); each touched file holds one type (not-applicable for split). Follow-up: eligibility takes LevelPosition.
```

```text
Existing licensing and refresh tests stay green
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

##### Verification

```text
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Records

##### Decisions

```text
Change decision: UnitChangeEligibility (Licensing/Application, new) answers May or Refused(FreeTierExceeded) for a unit from premium, the unit's LevelPosition and the unit count of its own level: leaf keeps its limit, right above the Teams keeps one free unit, above that refused. LicenseGuardAttribute keeps only the HTTP translation and calls it; its LevelId.Team / LevelId.Portfolio branches and the all-upper-units count go. Read and delete do not consult it.
```

##### Constraints

None.

##### Reuse

UnitRefreshEligibility

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Refresh\/UnitRefreshEligibility\.cs\:8

Extend

```text
The one refresh rule; takes LevelPosition and the count of the unit's own level
```

RemoveLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:56

Reuse

```text
Already removes only the top level and refuses level-holds-units (DL25 shipped); not premium-gated
```

AddLevelOnTop

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:81

Reuse

```text
Already refuses a new level without Premium
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Extend

```text
The Structure & terms table gets the notice above it
```

UpperUnitUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:25

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

LicenseGuardAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:11

Extend

```text
Existing owner of this responsibility; extended in place for any upper level (renamed under DL14 where Portfolio- or Team-named)
```

UnitChangeEligibility

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:62

CreateNew

```text
Today the decision sits in an HTTP filter branching on LevelId.Team and LevelId.Portfolio and counting all upper units; UnitRefreshEligibility owns refresh only; a port-level owner lets the oracle see the refusal and removes the level-id branches (DL13)
```

UnitChangeEligibility

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/UnitChangeEligibility\.cs\:1

CreateNew

```text
New application owner of the change decision; see the CreateNew row against LicenseGuardAttribute.cs:62
```

LicensingApplication

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:86

Extend

```text
The membership list owns which types may live in Licensing/Application
```

##### Impact

policy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:62

Changed

```text
Without Premium a write to a unit above place 2 is refused; place 2 keeps its limit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Refresh\/UnitRefreshEligibility\.cs\:8

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:25

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:211

Changed

```text
Changed by this slice; its existing tests move with it
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/UnitChangeEligibility\.cs\:1

Changed

```text
New application owner the attribute and the unit save path call
```

architecture\-rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:86

Changed

```text
Adds UnitChangeEligibility to LicensingApplication so the membership rule stays green
```

##### Agreement

None.

##### Not applicable

agreement

```text
Refusal shape and licence status payload unchanged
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

###### L6

```text
Without Premium no unit above place 2 refreshes or changes, and a lone place-2 unit does
```

Invariant

Domain

UnitRefreshEligibility

###### Treatment

Finite

###### Cases

```text
place 2, one unit
```

```text
place 2, two units
```

```text
place 3, one unit
```

```text
place 4, one unit, Premium on
```

```text
Closed set of positions by count; Quint model covers the state space
```

###### Evidence

docs\/feature\/epic\-6455\-c\-everything\-a\-unit\-has\/models\/runs\/quint\_run\.txt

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
