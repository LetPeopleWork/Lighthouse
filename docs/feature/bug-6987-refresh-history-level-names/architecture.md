# Architecture brief: bug\-6987\-refresh\-history\-level\-names

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshHistoryUnits\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshHistoryUnits\.test\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshHistoryFigures\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshHistoryFigures\.test\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/refreshHistoryDataset\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/refreshHistoryDataset\.test\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/RefreshHistoryEntry\.cs

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/SystemInfo\/RefreshLog\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.findings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/RefreshHistoryChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/systemInfoPanels\.test\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IRefreshLogService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RefreshLogDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/SystemInfoController\.cs

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/RefreshLogDtoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/SystemInfoControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs

Extend

None.

docs\/settings\/refreshhistory\.md

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Settings/SystemInfo/RefreshHistorySection
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefreshHistorySaysTheLevelTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshHistorySaysTheLevelTest\.cs

None.

None.

#### Public oracle

```text
An organisation with renamed levels, one of them above the second level, refreshes units on every level and a System Admin opens Refresh History
```

```text
The Entity list and the bars of the overview read '<level word>: <unit name>', from the lowest level up with the forecasts last, and the figures and sentences of one unit use its level's word for an item
```

```text
An entry reads Team or Portfolio although the level is named otherwise, a unit above the second level carries the second level's word, or fixed names show while the level names are on their way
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
