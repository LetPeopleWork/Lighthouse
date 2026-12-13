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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelRemoved\.cs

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

None.

None.

#### Public oracle

```text
Through ILevelAdministration on the in-process SQLite harness, as a Premium System Admin: add a level on top of Teams and Portfolios, then insert one between the Teams and the Portfolios; then, without Premium, add a level above the second; two admins add a level at once
```

```text
Each added level gets the next level id (3, then 4), its place, its names and no ticked types; positions are renumbered in one save and the Portfolios keep their id, settings and history; LevelIntroduced is published and LevelAdded is queued with the place only (3, then 2); items that leave level 2 lose their per-Team work and forecast rows; the set-up sentence lists every level; without Premium the add is refused naming Premium and the levels read back unchanged; of two concurrent adds against one version, one is refused by the version check
```

```text
The structure keeps its limit of two, a level id is reused or follows the position, an inserted level changes a unit's key or settings, the add succeeds without Premium, an item no longer on level 2 still has per-Team work after its unit's refresh, or the usage event carries a name or id
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
