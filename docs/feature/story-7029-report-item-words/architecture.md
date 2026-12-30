# Architecture brief: story\-7029\-report\-item\-words

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowSummary\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowSummary\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/chartLabel\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.words\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/useShownSections\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ReportPanels\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/thenNowComparison\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.lists\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/summaryLines\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/summaryLines\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.choices\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/settingChoice\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/unitChoices\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx

Extend

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

Scripts\/examine\/metrics\-reports\-show\.py

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/reportItemWords.test.tsx
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Open a Then & Now report, and a metrics report with the size measure, of a unit on a level whose items are called Initiatives
```

```text
The closed line, the Throughput and Arrivals totals and the notes about missing items say Initiative or Initiatives, and the size measure reads Initiatives Size as the size chart is named; a unit of the lowest level keeps its own level's words
```

```text
Any of these places says Work Items, or Feature, for a unit whose level calls its items Initiatives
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
