# Architecture brief: epic\-6455\-b\-units\-on\-any\-level

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelIntroduced\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/LevelIntroducedUpperItemForecastCleanupHandler\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAllowance\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataLevelPlace\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/Level\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Domain\/FreeTierLimits\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventShapes\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

None.

docs\/settings\/usagedata\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventReported\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/UsageData\/UsageData\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AddLevelAnywhereTest"
pnpm --dir Lighthouse.Frontend test src/pages/Settings/Organization/LevelsBox.addLevel.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureWithoutLevelsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAboveBeforeTheUpgradeTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataEventShapesTests\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
Through ILevelAdministration.AddLevelAbove(LevelId below, LevelNames names) on the in-process SQLite harness, with ILicenseService standing in as Premium (PortDoubles.PremiumLicence) as a System Admin: add a named level above the Portfolios (below 2), then insert a named one above the Teams (below 1); then, with a licence double answering no Premium, add a level above the highest; two admins add a level at once against one version. In the browser (LevelsBox.addLevel.test.tsx): press + on a row
```

```text
Each added level gets the next level id (3, then 4), sits directly above the given level with the given names and no ticked types; positions are renumbered in one save and the Portfolios keep their id 2, settings and history; LevelIntroduced(Level, RightAboveTheLeaf) is published once per saved add; items held by units no longer on place 2 have no FeatureWork (IFeatureWorkReader.FeaturesWithTheirWork) and no forecast rows (IItemForecastReader.ForecastsOf); the set-up sentence lists every level; without Premium the add answers LevelWriteOutcome.NeedsPremium, nothing is published and the levels read back unchanged; of two concurrent adds against one version, one answers ChangedMeanwhile. In the browser, LevelAdded is reported with levelPlace Third, then Second, and LevelRemoved with the place of the removed top level; UsageDataEventShapes fits both only with a place
```

```text
The structure keeps its limit of two, a level id is reused while held or follows the position, an inserted level changes a unit's key or settings, the add succeeds without Premium or publishes on a refusal, an item no longer on place 2 still has per-Team work or forecast rows after the add or its unit's refresh, or a usage event carries a name, id or count, or LevelAdded or LevelRemoved fits without its place
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

None.

### S2

#### Targets

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitDetail\.tsx

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts

Extend

None.

docs\/settings\/usagedata\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitOnALevelAboveTest"
pnpm --dir Lighthouse.Frontend test src/pages/Overview/OverviewDashboard.everyLevel.test.tsx src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.anyLevel\.test\.tsx

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

Lighthouse\.EndToEndTests\/tests\/models\/overview\/OverviewPage\.ts

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/UnitPages\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/RbacGuardAttributeTest\.cs

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with three levels (Teams, Epics on level 2, Changes on level 3) and a Jira and an Azure DevOps connection whose mapping ticks the Change type on level 3: create a unit on level 3 through IUnitLifecycle, refresh it through the refresh port, read it and its items through the unit services, and ask the rights check for /levels/3/units/{unit} as a user with upper-unit rights and as one without
```

```text
The level-3 unit gets a number from the one counter, refreshes, and lists the Changes its query returns; the same works on a fourth level; the user with upper-unit rights opens it and the other one is refused, as for a level-2 unit; the Overview shows one table per level, highest first, each with its own Add button, and the unit page shows its items; while loading a spinner, on failure the message of the level whose list failed, never an empty list
```

```text
A unit on level 3 cannot be created, refreshed or listed, the level-3 route answers not found or ignores rights, a unit on level 3 is read as a Portfolio, or a failed level list shows as empty
```

##### Promises

P4

#### Prefactoring

None.

#### Records

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/CompletionOutlook\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryCompletionForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/AggregatedWhenForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryDateFromCompletionOutlookTest|FullyQualifiedName~CompletionOutlookLawsTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

None.

None.

#### Public oracle

```text
On the in-process SQLite harness, read the forecast of Deliveries through the Delivery service port: one whose Features all have Work Items and Team forecasts, one holding an open Feature with no Work Items and default size off, one holding a done Feature without children, one where a Team beneath has no forecast
```

```text
The first Delivery's date and likelihoods are the same as before; the second has no date and names the reason (a Feature has no Work Items); the done Feature without children counts as nothing left; the third keeps its date; the fourth has no date and names the Team without a forecast. The generated laws hold: grouping and order do not matter, blending twice changes nothing, nothing left changes nothing, reasons are never lost, more items never give an earlier date, never nothing left while a Work Item beneath remains
```

```text
A Feature without Work Items is still ignored, an item without per-Team work reads as finished, a reason is dropped when blending, a Team's histograms are combined before display, or an unchanged Delivery's date moves
```

##### Promises

P5

#### Prefactoring

None.

#### Records

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/ItemProgress\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyOwnersReadFeatureWorkArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/CompletionOutlook\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UpperItemDatesAndProgressTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.test\.tsx

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with Changes on level 3 and Epics on level 2: refresh and forecast the Teams, then read the level-3 unit's items through the unit services: CH-1 with 4 Epics (3 Done, the fourth with all Work Items finished but open), CH-2 with no Epics, CH-3 whose Epics sit with a Team that has no forecast
```

```text
CH-1 shows 3 of 4 Epics and the date today; CH-2 shows - and No forecast: has no Epics; CH-3 shows 0 of 3 Epics and No forecast: 1 Team has no Throughput; a Change's date equals the date of blending all Features beneath it directly; no default size appears above level 2; level-2 progress still counts Work Items; on the unit page the dates and progress arrive with the rows
```

```text
An upper item with no per-Team work shows finished or 100 %, progress counts Work Items above level 2, a reason is missing or names a unit the reader may not see, or a level-3 date differs from the directly blended one
```

##### Promises

P6

P7

#### Prefactoring

None.

#### Records

None.

### S5

#### Targets

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.tsx

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingRecord\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/ParentSourceSelector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ParentSourcePerLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ParentSourcePerLevelTest"
pnpm --dir Lighthouse.Frontend test src/pages/Units/Detail/ItemsWithoutParentNote.test.tsx src/components/Common/ConnectionDefault/ParentSourcesList.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMappingTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensionsParentSourcesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/ParentSourceSelectorTest\.cs

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with three levels: through the connection mapping service, read the parent sources of a Jira and an Azure DevOps connection, set one for level 3, override it on one unit; refresh the units and read each unit's count of items without a parent on the next level up
```

```text
Levels 1 and 2 read today's Team and Portfolio values; level 3 uses its own; the unit override wins; Epics whose parent field names no Change are counted on the level-2 unit and nothing is hidden; the settings are disabled while read and say so when not editable; the note shows nothing while loading, never 0, and one line with Retry on failure
```

```text
A level reads another level's parent source, the override is ignored, an item without a parent is dropped or not counted, or the count shows 0 while it loads
```

##### Promises

P8

P9

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
