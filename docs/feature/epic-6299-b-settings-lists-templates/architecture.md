# Architecture brief: epic\-6299\-b\-settings\-lists\-templates

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Carriers: a section's stored title and settings are owned by MetricsReportSections (server); which chart takes which setting, list and column by ReportChartCatalog; the settings of a drawn chart by the ChartSettings context in components/Common/Charts; the name of a section by sectionNameOf in modules/reports. Refusals are codes in ReportRefusalCodes returned as ReportOutcome. No per-process state.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
No formal model: every new rule is a pure function of one draft, one row or one list of answered items; no new shared state, protocol, retry or crash window, and two savers stay held apart by ConcurrencyToken. Laws are checked by fast-check properties in the browser and finite cases on the server, which has no property library.
```
Governed slices: S1, S2, S3, S4

#### D3

```text
Cross-layer algebra: wire input -> For (refuse or value) -> stored node (merge: sent members replace, unsent stay, unknown kept) -> read (unknown skipped, absent = default) -> ChartSettings context -> drawn chart. Equality is that of stored section and drawn list. Round trips owed by the representation change: an old row read and saved unchanged is byte-equal as parsed JSON; sent settings stored and read back are equal. Failure: a refusal stores nothing; a lost source is said; a failed read is could not load.
```
Governed slices: S1, S2, S3, S4

#### D4

```text
Self-falsification (by reading, nothing run): 'the server item lacks tags and field values' was false (FlowItemType.cs:37-38); 'S2 covers every switch' did not name the delivery chart, item picker or scope select; 'CreateNew' rows for files an earlier slice creates were wrong. Still unproven: that every control is reached by the setter rule, checked only by the S2 oracle over all 23 charts.
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
No type, member, route, field or test is named after Team or Portfolio. No migration, no new permission, no REST change; the GraphQL schema only adds. Constructors keep at most 7 parameters. A slice edits no oracle or support of an earlier slice or of the first half of the feature, with two named exceptions the host approved: ReportsModuleBoundariesArchUnitTest.cs gains new type names (S1, S3), and S4 retires one row of MetricsReportsOverGraphQlTest.cs. Comments cite no internal reference. All files LF; frontend files Biome-formatted.
```
Governed slices: S1, S2, S3, S4

#### K2

```text
New backend scenarios run at the application-service port or through the schema in process: no web host, container or E2E test. Every backend filter ends with the five connector exclusions. layerBoundaries.enforcement.test.ts runs after a frontend file is added or moved; bodies in components/ import nothing from modules/ or pages/.
```
Governed slices: S1, S2, S3, S4

#### K3

```text
A report stores what to show and never a number; the range stays 1 to 3650 days ending on the server's today. One chart has two hosts: no chart, read or title is copied. The Metrics tab keeps its own state and controls.
```
Governed slices: S1, S2, S3, S4

#### K10

```text
ADR-299: a new Reports type is listed in ReportsMembership.cs and ReportsModuleBoundariesArchUnitTest.cs; an unknown or unreadable stored value never makes a report unreadable and is kept until changed. ADR-304: chart is hook plus body; bodies and frames fetch nothing and the frame belongs to the place. ADR-305: the server holds the closed list of charts, columns and settings and refuses the rest; the print page reads charts, unit, blackout periods, parent names and field names, changes nothing, and prints when every section answered.
```
Governed slices: S1, S2, S3, S4

#### K11

```text
docs/ci-learnings.md: new request members are nullable, never JsonRequired; no collection is sized from a request, long lists are refused; cognitive complexity at most 15; a removed or renamed control is searched in Lighthouse.EndToEndTests page objects and screenshot specs in the same edit; a server null arrives as null, so the browser reads new members as nullish and sends no title or settings when unset; copy is pinned against literals.
```
Governed slices: S1, S2, S3, S4

#### K12

```text
test-writing: server scenarios drive ServicePortHarness under Tests/Acceptance/<Feature>/, the OverGraphQl files are wire contracts through the schema; a Stryker run names those namespaces; rules are tested on functions, one render per wiring; a new view pins its loading and failure looks; no timeout or retry; a new test file stays under 2 s (.test.tsx) or 0.7 s (.test.ts).
```
Governed slices: S1, S2, S3, S4

#### K13

```text
Frozen first-half lists stay unedited: chartReads.enforcement (new reads go through useMetricRead and name neither ApiServiceContext nor useQuery), reportPrint.enforcement (new modules do not import usageDataReporter), sample report-charts.json.
```
Governed slices: S1, S2, S3, S4

#### K14

```text
All decisions M1 to M21 and E1 to E16 of docs/feature/epic-6299-metrics-report/feature-delta.md hold, with V1 to V16 of its last section winning (maintainer, 2026-12-26 to 2026-12-29)
```
Governed slices: S1, S2, S3, S4

#### K15

```text
The table 'Which chart has which setting' there, as changed by V10 to V15, is the closed list of settings (maintainer, 2026-12-26 and 2026-12-29)
```
Governed slices: S1, S2, S3, S4

#### K16

```text
The sketches under 'Approved sketches' are binding for layout and wording, without the button that adds a percentile (maintainer, 2026-12-29)
```
Governed slices: S1, S2, S3, S4

#### K17

```text
Templates to start from are a matter of any report type, not of the metrics report (maintainer, 2026-12-29)
```
Governed slices: S1, S2, S3, S4

#### K18

```text
The three templates hold the charts of V16 (maintainer, 2026-12-29)
```
Governed slices: S1, S2, S3, S4

#### K19

```text
Notes in the PDF are a setting of every report, whatever its type (maintainer, 2026-12-29)
```
Governed slices: S1, S2, S3, S4

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

architectural_tests

```text
The general laws layerBoundaries.enforcement and chartReads.enforcement already cover the boundaries these slices touch (bodies below modules, reports importing only the flow-metrics entry, reads declared). No new costly boundary; no row.
```

### Boundaries

```text
GraphQL: createReport, editReport, report.metrics, unit report templates; browser: the wizard, the report page and the print page
```

#### Driven ports

```text
Flow metrics reads already used by the charts
```

```text
Reports table via ReportRepository
```

```text
reports -> flow-metrics public entry -> components/hooks; never the reverse; server Domain depends on nothing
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

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/chartSettings\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LegendChip\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/PercentileLegend\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CycleTimeScatterPlotChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/WorkItemAgingChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useAgingBackground\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useChartVisibility\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx

Create

None.

Lighthouse\.Frontend\/src\/utils\/charts\/outlierWording\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json

Create

None.

docs\/reports\/metrics\.md

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsReportSettingsTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/metricsReport/MetricsReport.settings.test.tsx src/modules/reports/unit/metricsReport/sectionName.test.ts
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.test\.ts

None.

None.

#### Public oracle

```text
Create a metrics report over GraphQL with a title and settings per chart, the same chart twice; open its page; edit it sending one section without settings; ask for a setting the chart lacks
```

```text
Each section reads back and draws as set under its title or distinguishing name, with no control or clickable legend; the unsent section is unchanged; the wrong setting is refused and nothing is stored; a deleted named Cycle Time is said in its section; hidden outliers are counted in the body on page and paper
```

```text
A control on a report chart, a default drawn over a setting, a lost unknown member, or a stored wrong setting
```

##### Promises

P1

P2

P3

P4

P13

#### Prefactoring

```text
Legend entries accept no toggle and every chart state in the table is read through useChartChoice; names the follow-up: the report provides settings. no file is split Per file (split/move decision): ReportChartCatalog.cs: none (at most one type); MetricsReportSections.cs: none (MetricsReportSections, StoredEntry: helper, row or props types of the file's one owner; this slice adds members, none changes owner); MetricsReportSection.cs: none (at most one type); AskedMetricsSection.cs: none (at most one type); ReportRefusalCodes.cs: none (at most one type); ReportRefusalReason.cs: none (at most one type); ReportRefusalReasons.cs: none (at most one type); MetricsReportSectionInput.cs: none (at most one type); MetricsReportSectionEditInput.cs: none (at most one type); MetricsReportSectionDetails.cs: none (at most one type); MetricsReportInput.cs: none (at most one type); MetricsReportEditInput.cs: none (at most one type); ReportTemplateChartDetails.cs: none (at most one type); ReportTemplateDetails.cs: none (at most one type); LegendChip.tsx: none (at most one type); PercentileLegend.tsx: none (at most one type); CycleTimeScatterPlotChart.tsx: none (IGroupedWorkItem, CycleTimeScatterplotSettings, NamedMeasure, CycleTimeScatterPlotChartProps, OutlierHandling: helper, row or props types of the file's one owner; this slice adds members, none changes owner); WorkItemAgingChart.tsx: none (IPaceBandRect, PaceBandGeometryConfig, ScatterMarkerProps, IGroupedWorkItem, ScatterMarkerConfig, PercentileSource, WorkItemAgingChartProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); FeatureSizeScatterPlotChart.tsx: none (SizedItem, IGroupedFeature, ScatterDatum, ScatterPropsExtended, MarkerOptions, BubbleText, BubbleDescriber, FeatureSizeScatterPlotChartProps, ChartMode, SeriesDataPointOptions, YAxisLabelOptions: helper, row or props types of the file's one owner; this slice adds members, none changes owner); useAgingBackground.ts: none (AgingBackground, UseAgingBackgroundResult: helper, row or props types of the file's one owner; this slice adds members, none changes owner); useChartVisibility.ts: none (at most one type); CycleTimeScatterplot.tsx: none (at most one type); ChartInAFrame.tsx: none (ChartInAFrameProps, InsideTheFrameProps, ChartOfUnitProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); PrintedChart.tsx: none (Tell, DrawnChartProps, PrintedChartProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); index.ts: none (at most one type); outlierWording.ts: none (OutlierTerms, AboveAxisLine, OutlierRuleTerms, OutlierWording: helper, row or props types of the file's one owner; this slice adds members, none changes owner); MetricsReport.tsx: none (at most one type); PrintedMetricsReport.tsx: none (at most one type); metricsReportSections.ts: none (at most one type); SectionsStep.tsx: none (at most one type); SectionRow.tsx: none (at most one type); metricsReport.ts: none (IMetricsReportSection, IMetricsReportChange, IMetricsReportContent: helper, row or props types of the file's one owner; this slice adds members, none changes owner); reportCharts.ts: none (at most one type); metricsReportDraft.ts: none (PickedChart, MetricsReportDraft: helper, row or props types of the file's one owner; this slice adds members, none changes owner); reportTypeSections.ts: none (SectionsContext, OfferedSection, SectionInReport, SectionSettingsProps, ReportTypeSections: helper, row or props types of the file's one owner; this slice adds members, none changes owner); reportContentFragment.ts: none (at most one type). Files a slice creates hold one type from the start.
```

```text
Metrics tab and report behave as before
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics src/components/Common/Charts
```

#### Records

##### Decisions

```text
One mechanism for every chart: components/Common/Charts/chartSettings.ts holds a ChartSettings context and useChartChoice(member, own state). Without a provider (Metrics tab) it answers the own state and its setter; with one (report) it answers the given value, else the default, and no setter. Every control is drawn only when there is a setter; a legend without setter draws plain labels of what is drawn (no button role, hidden entries left out). ChartInAFrame and PrintedChart take the settings and provide the context above the component calling useChart, so page and paper are the same. Hover and click-for-items are untouched.
```

```text
Closed table, first part (member: values, default = a fresh Metrics tab). cycle-time-scatterplot: sleLine on|off, on; percentileLines subset of 50 70 85 95, default = the tab's (of equal values only the highest); hideOutliers on|off, on; namedCycleTime id, none = default Cycle Time. work-item-aging: sleLine, off; percentileLines; ageLinesFrom cycle-time|work-item-age, cycle-time; background off|pace-percentiles, off (a report ignores the browser's remembered choice). feature-size: percentileLines; sizeAgainst estimate|cycle-time|closed-date, estimate when estimation is ready else cycle-time; states non-empty subset of to-do doing done, done. The other charts take no setting in this slice and keep their controls until S2; every section takes a title.
```

```text
On scatterplot, aging and Feature Size the controls no setting covers are drawn as the tab starts and become plain legend in a report: item-type chips all shown. The outlier chip lives in the widget header, which paper does not offer: with a settings provider the chart offers no chip to the header and draws a plain line in the body, the same on page and paper: '3 outliers are not drawn on the chart.' or '1 outlier is not drawn on the chart.' (number and words from utils/charts/outlierWording.ts), no line when there are none or when outliers are shown.
```

```text
Wire and stored form: one flat object MetricsReportChartSettings with every member nullable (input and output), checked against the catalog's per-chart table. Chosen over a union per chart: GraphQL has no input union, 23 types would repeat shared members, and the query stays one object per section with no resolver and no nested list. Stored flat in the section's settings object beside chart; title is a member of the section. Absent member = default. An edit that sends a section without settings (or title) leaves them; with settings it sets the sent members, removes readable ones not sent, and keeps unreadable and unknown ones. Title: trimmed, empty removes it. A stored report without settings reads as all defaults and is never rewritten.
```

```text
Refusals: setting-not-on-this-chart (a member the chart does not take), unknown-selection (value outside the closed list, or a non-positive id), percentile-out-of-bounds (not 50 70 85 95; narrower than the earlier 1 to 99 design), nothing-selected (empty states), title-too-long (over Report.LongestName). Whether a named Cycle Time id exists, or Premium and a forecast filter hold, is not checked when saving: Reports does not read those; the section says it when shown.
```

```text
A chart that cannot show what it is set to draws a sentence in its place, never a default, and counts as ready so the PDF prints it. Exact words with the configured term: 'The {Cycle Time} chosen for this section no longer exists.'; 'The {Cycle Time} "{name}" cannot be worked out until its states are fixed.'; 'Estimates are no longer set up, so this chart cannot be drawn against them.' While the unit or the definitions load the section shows loading; if they fail, could not load.
```

```text
sectionNameOf(title, chartName, section, sections, words) is the only namer, used by step, page, popover label and PDF: a title wins; else the chart name, and only when the report holds that chart more than once, ' (' + the values of the members that differ among the copies, in the table's order, in the user's words + ')'; copies that do not differ get ' 2', ' 3' in report order. The step row always shows the chart name with that suffix, and the title beside it when there is one. ChartInAFrame and PrintedChart take the heading as a prop. Example: 'Cycle Time Scatterplot (Lead Time)'. A title is stored, sent and drawn for every chart from this slice on, converted or not.
```

```text
Settings UI: the section row of SectionsStep opens one panel at a time under the row through the type's existing Settings; a chart without settings still offers the title field and so a settings button. Offer of choices comes from ReportTemplate.charts.settings (server list) and the unit: named Cycle Times of the unit, percentiles 50 70 85 95, sizeAgainst estimate only with estimation.
```

```text
Accepted interim (host): after S1 the 20 other charts still have their controls in a report; S2 follows directly and removes them.
```

##### Constraints

```text
Behaviour-free commits first: (1) LegendChip, PercentileLegend and CompletionLegendButton accept no toggle; (2) every state named in the first part of the settings table is read through useChartChoice with no provider. Supports the acceptance designer may add so tests compile: chartSettings.ts (context type, provider, hook returning own state), sectionName.ts (returns chartName), records MetricsReportChartSettingsInput and Details, optional Settings and Title on AskedMetricsSection, MetricsReportSection and the section inputs.
```

##### Reuse

ReportChartCatalog

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Extend

```text
owns the closed list of charts; gains the settings each takes
```

MetricsReportChartSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs\:1

CreateNew

```text
no owner of a chart's settings values and refusals exists
```

MetricsReportSections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs\:13

Extend

```text
owns stored form and edits; keeps unknown members
```

MetricsReportSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs\:4

Extend

```text
carries title and settings
```

AskedMetricsSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs\:4

Extend

```text
carries asked title and settings
```

ReportRefusalCodes

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs\:4

Extend

```text
new refusal codes
```

ReportRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs\:3

Extend

```text
wire names of the new codes
```

ReportRefusalReasons

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs\:3

Extend

```text
maps the new codes
```

MetricsReportChartSettingsInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs\:1

CreateNew

```text
flat wire input
```

MetricsReportChartSettingsDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs\:1

CreateNew

```text
flat wire output
```

MetricsReportSectionInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs\:3

Extend

```text
carries title, settings or the offered setting names
```

MetricsReportSectionEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs\:4

Extend

```text
carries title, settings or the offered setting names
```

MetricsReportSectionDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:7

Extend

```text
carries title, settings or the offered setting names
```

MetricsReportInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs\:3

Extend

```text
carries title, settings or the offered setting names
```

MetricsReportEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs\:4

Extend

```text
carries title, settings or the offered setting names
```

ReportTemplateChartDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs\:6

Extend

```text
carries title, settings or the offered setting names
```

ReportTemplateDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs\:6

Extend

```text
carries title, settings or the offered setting names
```

chartSettings

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/chartSettings\.ts\:1

CreateNew

```text
no carrier gives a body its settings from outside; PaperContext owns only paper layout
```

LegendChip

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LegendChip\.tsx\:13

Extend

```text
draws its control only with a setter; plain legend otherwise
```

PercentileLegend

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/PercentileLegend\.tsx\:17

Extend

```text
draws its control only with a setter; plain legend otherwise
```

CycleTimeScatterPlotChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CycleTimeScatterPlotChart\.tsx\:228

Extend

```text
draws its control only with a setter; plain legend otherwise
```

WorkItemAgingChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/WorkItemAgingChart\.tsx\:347

Extend

```text
draws its control only with a setter; plain legend otherwise
```

FeatureSizeScatterPlotChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx\:393

Extend

```text
draws its control only with a setter; plain legend otherwise
```

useAgingBackground

Lighthouse\.Frontend\/src\/hooks\/useAgingBackground\.ts\:44

Extend

```text
background comes from the setting in a report
```

useChartVisibility

Lighthouse\.Frontend\/src\/hooks\/useChartVisibility\.ts\:156

Extend

```text
starting visibility can be given from outside
```

CycleTimeScatterplot

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx\:24

Extend

```text
reads the named Cycle Time through useChartChoice; says a lost one
```

ChartInAFrame

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx\:116

Extend

```text
takes heading and settings, provides the context
```

PrintedChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx\:90

Extend

```text
takes heading and settings, provides the context
```

ChartInAFrame

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:37

Extend

```text
takes heading and settings, provides the context
```

sectionName

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

CreateNew

```text
no namer of copies or titles exists
```

reportChartSettings

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts\:1

CreateNew

```text
browser table: stored names and values to the context, choices per chart
```

ChartSettingsPanel

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

CreateNew

```text
settings and title of one section
```

outlierWording

Lighthouse\.Frontend\/src\/utils\/charts\/outlierWording\.ts\:37

Extend

```text
words of the outlier line
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
ADR-299 lists every Reports type: MetricsReportChartSettings, its Input and Details
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:41

Extend

```text
layer list gains MetricsReportChartSettings, its Input and Details; first-half oracle, host renews approval
```

MetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx\:9

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

PrintedMetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx\:75

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

metricsReportSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts\:27

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

SectionsStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx\:28

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

SectionRow

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx\:17

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

IMetricsReportChange

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

chartNamesOn

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts\:40

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

MetricsReportDraft

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts\:24

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

SectionsContext

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts\:6

Extend

```text
carries or shows title and settings; a changed title or setting counts as a change
```

ReportContent

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts\:5

Extend

```text
asks title and settings of a section
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
the checked-in schema follows the server's new members
```

report\-chart\-settings

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

CreateNew

```text
the first-half sample report-charts.json is frozen; settings per chart need their own sample read by both sides
```

metrics

docs\/reports\/metrics\.md\:1

Extend

```text
user docs of the metrics report say what this slice adds
```

##### Impact

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Changed

```text
owns the closed list of charts; gains the settings each takes
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs\:1

Changed

```text
no owner of a chart's settings values and refusals exists
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs\:13

Changed

```text
owns stored form and edits; keeps unknown members
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs\:4

Changed

```text
carries title and settings
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs\:4

Changed

```text
carries asked title and settings
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs\:4

Changed

```text
new refusal codes
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs\:3

Changed

```text
wire names of the new codes
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs\:3

Changed

```text
maps the new codes
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs\:1

Changed

```text
flat wire input
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs\:1

Changed

```text
flat wire output
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs\:3

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs\:4

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:7

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs\:3

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs\:4

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs\:6

Changed

```text
carries title, settings or the offered setting names
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs\:6

Changed

```text
carries title, settings or the offered setting names
```

interface

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/chartSettings\.ts\:1

Changed

```text
no carrier gives a body its settings from outside; PaperContext owns only paper layout
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LegendChip\.tsx\:13

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/PercentileLegend\.tsx\:17

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CycleTimeScatterPlotChart\.tsx\:228

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/WorkItemAgingChart\.tsx\:347

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/FeatureSizeScatterPlotChart\.tsx\:393

Changed

```text
draws its control only with a setter; plain legend otherwise
```

hook

Lighthouse\.Frontend\/src\/hooks\/useAgingBackground\.ts\:44

Changed

```text
background comes from the setting in a report
```

hook

Lighthouse\.Frontend\/src\/hooks\/useChartVisibility\.ts\:156

Changed

```text
starting visibility can be given from outside
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx\:24

Changed

```text
reads the named Cycle Time through useChartChoice; says a lost one
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx\:116

Changed

```text
takes heading and settings, provides the context
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx\:90

Changed

```text
takes heading and settings, provides the context
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:37

Changed

```text
takes heading and settings, provides the context
```

rule

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

Changed

```text
no namer of copies or titles exists
```

rule

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts\:1

Changed

```text
browser table: stored names and values to the context, choices per chart
```

ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

Changed

```text
settings and title of one section
```

body

Lighthouse\.Frontend\/src\/utils\/charts\/outlierWording\.ts\:37

Changed

```text
words of the outlier line
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Changed

```text
ADR-299 lists every Reports type: MetricsReportChartSettings, its Input and Details
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:41

Changed

```text
layer list gains MetricsReportChartSettings, its Input and Details; first-half oracle, host renews approval
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx\:9

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx\:75

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts\:27

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx\:28

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx\:17

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts\:40

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts\:24

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts\:6

Changed

```text
carries or shows title and settings; a changed title or setting counts as a change
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts\:5

Changed

```text
asks title and settings of a section
```

contract

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
the checked-in schema follows the server's new members
```

contract

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

Changed

```text
the first-half sample report-charts.json is frozen; settings per chart need their own sample read by both sides
```

documentation

docs\/reports\/metrics\.md\:1

Changed

```text
user docs of the metrics report say what this slice adds
```

##### Agreement

report GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:1

Producer

Migrated

```text
adds nullable title and settings
```

report GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts\:1

Consumer

Migrated

```text
asks the new members in the same commit
```

stored metrics payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs\:1

Producer

Migrated

```text
writes optional members beside chart
```

stored metrics payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs\:1

Consumer

UnchangedCompatible

```text
rows without the members read as defaults; an older version ignores them and keeps the node
```

chart catalog sample

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

Producer

Migrated

```text
new sample of the settings per chart, read by both sides; the first-half sample report-charts.json is not edited
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL: createReport, editReport, report.metrics, unit report templates; browser: the wizard, the report page and the print page
```

###### Driven ports

None.

```text
reports -> flow-metrics public entry -> components/hooks; never the reverse; server Domain depends on nothing
```

###### Failures

####### B1

```text
chart read or unit read fails
```

Indeterminate

```text
Could not load with Retry in that section only
```

####### B2

```text
setting the chart does not take
```

Refusal

```text
setting-not-on-this-chart and nothing stored
```

##### Observations

```text
The section as read back over GraphQL: title and settings; refusal code
```

MetricsReportSection

```text
An absent member from a default chosen explicitly once the browser has applied it
```

```text
The drawn report page: headings, plain legend entries, lines, controls present
```

DOM

```text
Colours and pixel geometry of the chart
```

##### Equality

stored section

```text
Same id, chart, title and the same JSON members with equal values; order of members ignored
```

##### Constructors

MetricsReportSections\.Edited

\(asked sections\) \-\> ReportOutcome\<MetricsReportSections\>

MetricsReportChartSettings\.For

\(chart\, asked members\) \-\> ReportOutcome\<MetricsReportChartSettings\>

sectionNameOf

\(title\, chartName\, section\, sections\, words\) \-\> string

##### Laws

###### L1

```text
Reading what an edit stored gives back the sent title and members; members the sender could not name are still stored; an edit sending neither title nor settings stores the section byte-equal as parsed JSON
```

RoundTrip

Domain

MetricsReportSections

###### Treatment

Finite

###### Cases

```text
each member set and reset
```

```text
unknown member and unreadable value kept
```

```text
section sent without settings
```

```text
report without any settings saved unchanged
```

```text
closed finite table of charts and members
```

###### Evidence

None.

###### L2

```text
A member is accepted iff the catalog's table gives it to that chart and its value is in the closed list; otherwise the request is refused and nothing is stored
```

Invariant

Domain

ReportChartCatalog

###### Treatment

Finite

###### Cases

```text
every chart with every member it takes
```

```text
each refusal code once
```

```text
closed finite table of charts and members
```

###### Evidence

None.

###### L3

```text
Without a title, two sections of one report never get the same name, and a chart that is there once is named as on the Metrics tab; with a title the name is the title
```

Invariant

Domain

sectionNameOf

###### Treatment

Broad

###### Generator

```text
reports of the offered charts with random valid settings and titles
```

1 to 8 sections

fast\-check random seed\, printed on failure

###### Must include

```text
identical copies
```

```text
copies differing in one member
```

```text
one chart once
```

1

```text
fast-check default
```

```text
set size of names; equality with the plain chart name
```

```text
two copies with equal names, or a suffix on a single chart
```

###### Evidence

None.

###### L4

```text
In a report no chart draws a switch, selector, toggle or clickable legend, for scatterplot, aging and Feature Size at every level; on the Metrics tab each control is as before
```

Invariant

Adapter

chartSettings

###### Treatment

Finite

###### Cases

```text
the three charts in a report
```

```text
each chart with a control on the tab (existing tests)
```

```text
closed finite table of charts and members
```

###### Evidence

None.

##### Refuted

```text
One optional member named selection per section is enough
```

```text
Several charts have more than one control
```

```text
work-item-aging: SLE line, percentiles, line source and background at once
```

##### Claims

###### C1

```text
The PDF shows each section with the same settings as the page
```

```text
A reader gets a different chart on paper
```

ChartSettings

```text
a stored section
```

MetricsReportSections\.Edited

ChartInAFrame and PrintedChart

```text
print page and report page draw the same legend and heading
```

```text
A future host of a chart that provides no context draws the tab's controls
```

###### C5

```text
A member is stored only on a chart that takes it and only with a listed value
```

```text
A report draws something its author could not have set
```

ReportChartCatalog

```text
asked members of createReport or editReport
```

MetricsReportChartSettings\.For

MetricsReportSections\.Edited

```text
refusal code and nothing stored
```

```text
a row written outside the service; reading skips it
```

###### C6

```text
No two sections of a report bear the same name unless the user typed it
```

```text
A reader takes one copy for the other
```

sectionNameOf

```text
title, chart and settings of each section
```

sectionNameOf

step\, page\, popover label and PDF

```text
headings on the report and print pages
```

```text
two equal titles typed by the user are kept
```

###### C9

```text
L1: what an edit stores reads back as sent, members it cannot name are kept, and a section nobody changed is not rewritten
```

```text
Settings or members of a later version are lost by an edit, or a report nobody changed is rewritten
```

MetricsReportSections

```text
asked sections of editReport over a stored row, with or without title and settings
```

MetricsReportSections\.Edited

report\.metrics and the saved Reports row

```text
editReport then report.metrics returns the sent title and settings; after an edit sending neither, or saving a report without settings unchanged, the stored section is equal as parsed JSON and unknown members are still there
```

```text
a row written outside the service; an unreadable value is skipped when read and kept
```

###### C10

```text
L4: Cycle Time Scatterplot, Work Item Aging and Feature Size have no switch, selector or clickable legend in a report or on paper, and keep them on the Metrics tab
```

```text
The page shows something the report does not say, and page and PDF differ
```

chartSettings

```text
a section of one of the three charts, with or without settings
```

useChartChoice

ChartInAFrame\, PrintedChart and the Metrics tab

```text
on the report and print pages none of the three charts has a switch, toggle, select or button-role legend entry; on the Metrics tab each still has them
```

```text
a control added later without asking for a setter
```

##### States

Excluded

```text
a stored setting a chart does not take, written by this version
```

None.

Admitted

```text
a stored namedCycleTime whose definition was deleted
```

the report section

Unknown

```text
a setting stored by a later version
```

MetricsReportSections

##### Models

None.

##### Closure

```text
settings from wizard to page and PDF
```

Safety

Pass

DesignedNotBuilt

```text
closed catalog table refused at save
```

###### Evidence

None.

```text
settings from wizard to page and PDF
```

Inhabitation

Pass

DesignedNotBuilt

```text
every value of the table is offered by the Settings panel
```

###### Evidence

None.

```text
settings from wizard to page and PDF
```

PublicReachability

Pass

DesignedNotBuilt

```text
createReport/editReport -> report.metrics -> ChartInAFrame/PrintedChart
```

###### Evidence

None.

```text
settings from wizard to page and PDF
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: synchronous functions; loading and failure end states are the existing frame's
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption 'a named Cycle Time stays' negated
```

```text
report opens, other sections drawn
```

```text
that section says it is gone
```

```text
another Cycle Time shown silently
```

```text
user picks again
```

report section

###### Y2

Bypass

```text
Older version after rollback edits the report
```

```text
stored members
```

```text
draws defaults
```

```text
settings lost
```

```text
members kept by the stored node
```

MetricsReportSections

###### Y3

Stressor

```text
Second walk, not used to design: browser holds a remembered aging background or has another theme
```

```text
settings decide
```

```text
theme colours differ
```

```text
two readers see different lines or bands
```

```text
report reads no localStorage; a metrics report saved before this slice stops showing a reader's remembered pace bands
```

useAgingBackground

###### Y4

Stressor

```text
Outlier chip lives in the header slot, which paper does not offer
```

```text
same data
```

```text
chip placed inside the chart on paper
```

```text
page hides outliers and paper does not say so
```

```text
crafter checks the print of the scatterplot with outliers hidden
```

PrintedChart

##### Architectural tests

None.

##### Contract tests

###### T1

```text
Server table and browser table give the same settings per chart, and the browser's documents are answered by the schema
```

GraphQL report sections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl

Lighthouse\.Frontend\/src\/modules\/reports

```text
setting names per chart and a settings round trip
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsOverGraphQlTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsReportSettingsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/StackedAreaChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ProcessBehaviourChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CumulativeStateTimeChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ThroughputChart\/ThroughputChartFilterToggle\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json

Extend

None.

docs\/reports\/metrics\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OtherChartSettingsTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/metricsReport/MetricsReport.otherSettings.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

None.

None.

#### Public oracle

```text
Create a report with each remaining setting set, among them filtered throughput; open and print it; then remove the unit's filter and open it again
```

```text
Each chart draws as set with plain legends and no control; the filtered section then says why in place of the chart
```

```text
A control on any report chart, a default over a setting, or unfiltered numbers in a filtered section
```

##### Promises

P1

P2

P3

P4

P13

#### Prefactoring

```text
Legend entries of these charts accept no toggle and their chart state is read through useChartChoice with no provider; follow-up: the report provides these settings. no file is split Per file (split/move decision): ReportChartCatalog.cs: none (at most one type); LineRunChart.tsx: none (at most one type); StackedAreaChart.tsx: none (AreaChartItem, StackedAreaChartProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); ProcessBehaviourChart.tsx: none (SpecialCauseMarkContextValue, ProcessBehaviourChartType, ProcessBehaviourChartProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); CumulativeStateTimeChart.tsx: none (CumulativeStateTimeChartProps, BarTooltipData, CompletionLegendButtonProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); ThroughputChartFilterToggle.tsx: none (at most one type); useProcessBehaviourOverTimeChart.tsx: none (at most one type); usePercentilesOverTimeChart.tsx: none (at most one type); useWithinSleOverTimeChart.tsx: none (at most one type); usePredictabilityChart.tsx: none (at most one type); ThroughputChart.tsx: none (at most one type); useProcessBehaviourChart.tsx: none (ProcessBehaviourSettings, MetricWords, ListAsked, BehaviourMetric: helper, row or props types of the file's one owner; this slice adds members, none changes owner); useTimePerStateChart.tsx: none (at most one type); PbcOverTimeWidget.tsx: none (at most one type); PercentilesOverTimeWidget.tsx: none (RecordedDay, PercentilesOverTimeWidgetProps, SelectionChip: helper, row or props types of the file's one owner; this slice adds members, none changes owner); WithinSleOverTimeWidget.tsx: none (at most one type); metricsReport.ts: none (IMetricsReportSection, IMetricsReportChange, IMetricsReportContent: helper, row or props types of the file's one owner; this slice adds members, none changes owner). Files a slice creates hold one type from the start.
```

```text
Metrics tab and report behave as before
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics src/components/Common/Charts
```

#### Records

##### Decisions

```text
Closed table, second part, on the same carriers as S1. throughput, predictability-score, throughput-process-behaviour: filtered on|off, off. work-in-progress-over-time: wipLimitLine, on. cumulative-flow: trendLine, on. time-per-state: namedCycleTime. percentiles-over-time: percentilesOf work-item-age|cycle-time-30|cycle-time-60|cycle-time-90, cycle-time-30. within-sle-over-time: horizonDays 30|60|90, 30. process-behaviour-over-time: metric = the metric types of the tab, its default. The other 11 charts have no setting and no control to remove.
```

```text
Now no chart of a report has a control: Completed and Ongoing of time per state become plain legend, both shown; its item picker is hidden; the special-cause chips of the six process behaviour charts keep the tab's default highlight, named in a plain legend. A report draws no RAG or trend, so filtered throughput changes no rating. filtered is offered only with Premium and a forecast filter on the unit.
```

```text
Sentences in place of a chart, with the configured terms: 'There is no forecast filter any more, so filtered {Throughput} cannot be shown.'; 'Filtered {Throughput} needs a Premium licence.'; for a deleted or broken named Cycle Time of time per state the two sentences of S1.
```

```text
DeliveryPredictabilityChart is out: it is a chart of a delivery, not one of the 23 report charts.
```

```text
All controls of the 23 charts (chart key: control = fate, slice; default = what the Metrics tab starts with, under components/Common/Charts unless a path is given). A click on a point, bar, slice or row that opens items stays on the page everywhere, as does the enlarge button.
cycleScatter: hide outliers = setting hideOutliers S1, on (flow-metrics/charts/cycleTimes/CycleTimeScatterplot.tsx:14); Cycle Time select = setting namedCycleTime S1, none (same file:13); percentile chips = setting percentileLines S1, highest of equal values (hooks/useChartVisibility.ts:24-27); SLE chip = setting sleLine S1, on (CycleTimeScatterPlotChart.tsx:304); item-type chips = gone S1, all shown (hooks/useChartVisibility.ts:94); outlier chip = gone S1, replaced by the plain line.
aging: background = setting S1, off (hooks/useAgingBackground.ts:45); line source = setting ageLinesFrom S1, cycle time (WorkItemAgingChart.tsx:365); percentile chips = setting S1; SLE chip = setting S1, off (hooks/useChartVisibility.ts:68); type chips = gone S1, all shown.
featureSize: percentile chips = setting S1; y-axis toggle = setting sizeAgainst S1, estimate when ready else cycle time (FeatureSizeScatterPlotChart.tsx:425); state chips = setting states S1, Done (same file:472).
throughput, predictabilityScoreDetails, throughputPbc: filtered switch = setting filtered S2, off (flow-metrics/charts: throughput/ThroughputChart.tsx:13, predictability/usePredictabilityChart.tsx:23, processBehaviour/useProcessBehaviourChart.tsx:236).
wipOverTime: WIP limit chip = setting wipLimitLine S2, on when a limit is set (LineRunChart.tsx:46-48). stacked: trend switch = setting trendLine S2, on (StackedAreaChart.tsx:37).
stateTimeCumulative: scope select = setting namedCycleTime S2, none (flow-metrics/charts/timePerState/useTimePerStateChart.tsx:31); item picker = gone S2, all items (same file:30); Completed/Ongoing toggles = gone S2, both shown (CumulativeStateTimeChart.tsx:301).
percentilesOverTime: selector = setting percentilesOf S2, cycle time 30 (flow-metrics/charts/overTime/usePercentilesOverTimeChart.tsx:48). withinSleOverTime: horizon = setting horizonDays S2, 30 (overTime/useWithinSleOverTimeChart.tsx:48). pbcOverTime: metric selector = setting metric S2, DEFAULT_PROCESS_BEHAVIOR_METRIC_TYPE (overTime/useProcessBehaviourOverTimeChart.tsx:54-55).
throughputPbc, arrivalsPbc, wipPbc, totalWorkItemAgePbc, cycleTimePbc, featureSizePbc: special-cause chips = gone S2, the default highlight stays, first present cause by priority (ProcessBehaviourChart.tsx:230-232).
totalWorkItemAgeOverTime, arrivals, loadBalanceMatrix, blockedCountHistory, workDistribution, estimationVsCycleTime: no control.
```

##### Constraints

None.

##### Reuse

ReportChartCatalog

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Extend

```text
gains the settings of the other charts
```

LineRunChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx\:32

Extend

```text
draws its control only with a setter; plain legend otherwise
```

StackedAreaChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/StackedAreaChart\.tsx\:30

Extend

```text
draws its control only with a setter; plain legend otherwise
```

ProcessBehaviourChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ProcessBehaviourChart\.tsx\:187

Extend

```text
draws its control only with a setter; plain legend otherwise
```

CumulativeStateTimeChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CumulativeStateTimeChart\.tsx\:283

Extend

```text
draws its control only with a setter; plain legend otherwise
```

ThroughputChartFilterToggle

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ThroughputChart\/ThroughputChartFilterToggle\.tsx\:14

Extend

```text
draws its control only with a setter; plain legend otherwise
```

useProcessBehaviourOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx\:23

Extend

```text
reads its choice through useChartChoice; says a lost source
```

usePercentilesOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx\:20

Extend

```text
reads its choice through useChartChoice; says a lost source
```

useWithinSleOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx\:20

Extend

```text
reads its choice through useChartChoice; says a lost source
```

usePredictabilityChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx\:19

Extend

```text
reads its choice through useChartChoice; says a lost source
```

ThroughputChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx\:21

Extend

```text
reads its choice through useChartChoice; says a lost source
```

useProcessBehaviourChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx\:127

Extend

```text
reads its choice through useChartChoice; says a lost source
```

useTimePerStateChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx\:24

Extend

```text
reads its choice through useChartChoice; says a lost source
```

PbcOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx\:132

Extend

```text
selector drawn only with a setter
```

PercentilesOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx\:85

Extend

```text
selector drawn only with a setter
```

WithinSleOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx\:35

Extend

```text
selector drawn only with a setter
```

IMetricsReportChange

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Extend

```text
carries the other members
```

MetricsReportChartSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: gains the other members and their values
```

MetricsReportChartSettingsInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: gains the other members
```

MetricsReportChartSettingsDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: gains the other members
```

reportChartSettings

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: choices and names of the other charts; filtered only where the unit allows
```

sectionName

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

CreateNew

```text
not a second owner: S1 creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet)
```

ChartSettingsPanel

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: choices and names of the other charts; filtered only where the unit allows
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
the checked-in schema follows the server's new members
```

report\-chart\-settings

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); S1 creates the sample and this slice adds to it
```

metrics

docs\/reports\/metrics\.md\:1

Extend

```text
user docs of the metrics report say what this slice adds
```

##### Impact

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Changed

```text
gains the settings of the other charts
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LineRunChart\.tsx\:32

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/StackedAreaChart\.tsx\:30

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ProcessBehaviourChart\.tsx\:187

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CumulativeStateTimeChart\.tsx\:283

Changed

```text
draws its control only with a setter; plain legend otherwise
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ThroughputChart\/ThroughputChartFilterToggle\.tsx\:14

Changed

```text
draws its control only with a setter; plain legend otherwise
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx\:23

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx\:20

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx\:20

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx\:19

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx\:21

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx\:127

Changed

```text
reads its choice through useChartChoice; says a lost source
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx\:24

Changed

```text
reads its choice through useChartChoice; says a lost source
```

body

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx\:132

Changed

```text
selector drawn only with a setter
```

body

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx\:85

Changed

```text
selector drawn only with a setter
```

body

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx\:35

Changed

```text
selector drawn only with a setter
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Changed

```text
carries the other members
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportChartSettings\.cs\:1

Changed

```text
gains the other members and their values
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsInput\.cs\:1

Changed

```text
gains the other members
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs\:1

Changed

```text
gains the other members
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.ts\:1

Changed

```text
choices and names of the other charts; filtered only where the unit allows
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

Changed

```text
choices and names of the other charts; filtered only where the unit allows
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

Changed

```text
choices and names of the other charts; filtered only where the unit allows
```

contract

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
the checked-in schema follows the server's new members
```

contract

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

Changed

```text
not an independent new owner: S1 creates the sample and this slice adds to it
```

documentation

docs\/reports\/metrics\.md\:1

Changed

```text
user docs of the metrics report say what this slice adds
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/DeliveryPredictabilityChart\.tsx\:397

UnchangedCompatible

```text
out: a chart of a delivery, not one of the 23 report charts; its How Likely/When switch stays
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CumulativeStateTimeItemPicker\.tsx\:121

UnchangedCompatible

```text
not edited: useTimePerStateChart renders the picker only with a setter, so a report does not draw it
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/CumulativeStateTimeScopeControl\.tsx\:35

UnchangedCompatible

```text
not edited: useTimePerStateChart renders the select only with a setter; its value is the namedCycleTime setting
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/ChartLegend\.tsx\:67

UnchangedCompatible

```text
out: used by DeliveryEpicSizeChart and DeliveryFeverChart only, none of the 23 (useLegendFilter likewise)
```

body

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/EnlargeableChart\.tsx\:46

UnchangedCompatible

```text
stays on the page: enlarging does not change the picture
```

##### Agreement

report GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportChartSettingsDetails\.cs\:1

Producer

Migrated

```text
adds nullable members
```

report GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts\:1

Consumer

Migrated

```text
asks them in the same commit
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL: createReport, editReport, report.metrics, unit report templates; browser: the wizard, the report page and the print page
```

###### Driven ports

None.

```text
reports -> flow-metrics public entry -> components/hooks; never the reverse; server Domain depends on nothing
```

###### Failures

####### B3

```text
filter or licence lost after saving
```

Indeterminate

```text
the sentence in place of the chart, page and PDF
```

##### Observations

```text
The drawn report page of the remaining charts: lines, plain legend entries, controls present
```

DOM

```text
Colours and pixel geometry
```

##### Equality

stored section

```text
Same id, chart, title and the same JSON members with equal values; order of members ignored
```

##### Constructors

MetricsReportChartSettings\.For

\(chart\, asked members\) \-\> ReportOutcome\<MetricsReportChartSettings\>

##### Laws

###### L5

```text
Every chart with a setting draws the set value, else the Metrics tab's start, and no chart of either level draws a switch, selector, toggle or clickable legend in a report
```

Invariant

Adapter

chartSettings

###### Treatment

Finite

###### Cases

```text
each of the 23 charts in a report
```

```text
each setting of the second part set and unset
```

```text
closed list of charts
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
A report shows what its settings say on every chart
```

```text
A reader changes or sees something the author did not set
```

ChartSettings

```text
a stored section
```

MetricsReportSections\.Edited

ChartInAFrame and PrintedChart

```text
plain legends and no control on the report and print pages; a chart without a setting starts as a fresh Metrics tab does
```

```text
a new chart that adds a control without asking for a setter
```

##### States

Admitted

```text
filtered stored for a unit that lost filter or Premium
```

the report section

Excluded

```text
a setting of the second part stored on a chart that does not take it
```

None.

##### Models

None.

##### Closure

```text
remaining settings from wizard to page and PDF
```

Safety

Pass

DesignedNotBuilt

```text
closed catalog table refused at save
```

###### Evidence

None.

```text
remaining settings from wizard to page and PDF
```

Inhabitation

Pass

DesignedNotBuilt

```text
every value is offered by the Settings panel
```

###### Evidence

None.

```text
remaining settings from wizard to page and PDF
```

PublicReachability

Pass

DesignedNotBuilt

```text
editReport -> report.metrics -> chart frames
```

###### Evidence

None.

```text
remaining settings from wizard to page and PDF
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: synchronous functions; read end states are the frame's
```

###### Evidence

None.

##### Risks

###### Y5

Stressor

```text
Assumption 'a forecast filter stays' negated
```

```text
report opens, other sections drawn
```

```text
that section says why
```

```text
unfiltered numbers under a filtered name
```

```text
user restores the filter or unsets the choice
```

report section

##### Architectural tests

None.

##### Contract tests

###### T2

```text
The other settings round-trip through the schema and both tables name the same settings per chart
```

GraphQL report sections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl

Lighthouse\.Frontend\/src\/modules\/reports

```text
setting names per chart and a round trip
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OtherChartSettingsTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportList\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListInput\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListDetails\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitItemFieldsField\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemFieldsRead\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/listColumns\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemColumns\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/ItemListTable\.tsx

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

docs\/reports\/metrics\.md

Extend

None.

docs\/metrics\/metrics\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/MetricsReportListsTests\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsReportListsTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/metricsReport/MetricsReport.lists.test.tsx src/modules/reports/unit/metricsReport/itemList.test.ts
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/ItemListsOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

None.

None.

#### Public oracle

```text
Create a report with a chart and list, a list alone and a list of blocked items; open and print it; ask for a list on a chart without one and a section with neither
```

```text
Rows equal the chart's items in the picked order with missing values last, cut to N with the total; hidden items counted; header row repeats on paper; both bad requests refused with nothing stored; blocked over time has View Data with the same items
```

```text
A row the chart does not stand on, a missing value first, a silent cut, or a stored refused list
```

##### Promises

P2

P4

P5

P6

P7

P8

P9

P13

#### Prefactoring

```text
Column value and text rules move into listColumns, used by the dialog; follow-up: report lists sort by the same rules. no file is split Per file (split/move decision): ReportChartCatalog.cs: none (at most one type); MetricsReportSections.cs: none (MetricsReportSections, StoredEntry: helper, row or props types of the file's one owner; this slice adds members, none changes owner); MetricsReportSection.cs: none (at most one type); AskedMetricsSection.cs: none (at most one type); ReportRefusalCodes.cs: none (at most one type); ReportRefusalReason.cs: none (at most one type); ReportRefusalReasons.cs: none (at most one type); MetricsReportSectionInput.cs: none (at most one type); MetricsReportSectionEditInput.cs: none (at most one type); MetricsReportSectionDetails.cs: none (at most one type); MetricsReportInput.cs: none (at most one type); MetricsReportEditInput.cs: none (at most one type); ReportTemplateChartDetails.cs: none (at most one type); flowItemFields.ts: none (at most one type); workItemColumns.tsx: none (WorkItemRow, CatalogueColumnSettings, CatalogueEntry, ServerDate, ContextGridLayout: helper, row or props types of the file's one owner; this slice adds members, none changes owner); useBlockedCharts.tsx: none (at most one type); ChartInAFrame.tsx: none (ChartInAFrameProps, InsideTheFrameProps, ChartOfUnitProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); PrintedChart.tsx: none (Tell, DrawnChartProps, PrintedChartProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); index.ts: none (at most one type); metricsReport.ts: none (IMetricsReportSection, IMetricsReportChange, IMetricsReportContent: helper, row or props types of the file's one owner; this slice adds members, none changes owner); MetricsReport.tsx: none (at most one type); PrintedMetricsReport.tsx: none (at most one type); printReadPort.ts: none (at most one type); metricsReportDraft.ts: none (PickedChart, MetricsReportDraft: helper, row or props types of the file's one owner; this slice adds members, none changes owner); closedItemsRead.ts: none (at most one type); itemsInProgressRead.ts: none (at most one type); itemsPerDay.ts: none (at most one type); blockedRead.ts: none (at most one type); featureSizesRead.ts: none (at most one type); processBehaviourItemsRead.ts: none (at most one type); estimationRead.ts: none (at most one type). Files a slice creates hold one type from the start.
```

```text
Dialog shows and sorts as before
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemsDialogContexts\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/WorkItemsDialog
```

#### Records

##### Decisions

```text
A section carries showChart and an optional list {columns, orderBy, descending, first}; no list means none, no first means all; a stored section without showChart shows its chart. Server: ReportChartCatalog owns which charts have a list and the columns per chart and level: id, name, type, state, tags, the item dialog's catalogue ids of that chart's list context, and field:<definitionId>. SLE risk only on the leaf level for items in progress; age for items in progress, started items and items in progress on any day of the range; blocked since only for Work Items; size and forecasts only for Features. Refusals section-shows-nothing, chart-has-no-list, unknown-column, order-by-column-not-shown, count-out-of-bounds (1 to 500). Additional field ids are not checked for existence; unknown stored columns are skipped and kept.
```

```text
Lists by chart: finished items (cycle time scatterplot, throughput, their process behaviour charts, estimate against cycle time); in progress today (work item aging); in progress on any day of the range (WIP over time, total work item age over time, their process behaviour charts); started (arrivals and its process behaviour chart); both (cumulative flow, work distribution); features (feature size and its process behaviour chart); blocked today (blocked over time); none (load balance, time per state, predictability score, percentiles / SLE share / process behaviour over time). The items are the viewData the chart's own hook hands over, so list and chart cannot differ and nothing new is asked.
```

```text
One pure function per column in components/Common/WorkItemsDialog/listColumns.ts gives the sort value and the text; the dialog's columns use the same functions. Sorting: no value last in both directions; a field:<id> column compares as numbers when every present value is a number, as days when every one is a date, else natural text; ties keep the hook's order; then cut to first. The line above the table says shown of total, the order, and how many the reader may not open (viewData.hiddenCount). Empty says 'No <Work Items> match'.
```

```text
The list is a plain table (not DataGridBase), one component for page and paper, below the chart. ChartInAFrame and PrintedChart take a render prop for what stands below, given the hook's viewData, so flow-metrics knows nothing of list settings. With showChart off the hook still runs and only the heading and list are drawn. On paper the table is outside the chart's fixed height and outside the side room, thead repeats and a row does not split. A list showing SLE risk or age band is ready only when those reads are. Item names link as in the dialog.
```

```text
Unit.itemFields {id name} is the only new server member (FlowMetrics module, open to whoever may read the unit). FlowItem already exposes tags and additionalFieldValues (FlowItemType.cs:37-38); only the browser does not ask for them. A new fragment FlowItemListedFields {tags additionalFieldValues} in reads/flowItemFields.ts is spread only by the documents behind a chart that has a list: closedItemsRead, itemsInProgressRead, itemsPerDay, blockedRead, featureSizesRead, processBehaviourItemsRead, estimationRead. FlowItemFields itself stays, so tiles, time per state and featuresWorkedOn lists stay as small. The print page's read port allows itemFields and parent names. A deleted field leaves its column out; a failed itemFields read says could not load in the header and is never treated as deleted.
```

```text
Blocked over time: its hook hands over viewData with the items blocked today (the blocked read the tile uses), which gives View Data on the Metrics tab and the list in a report.
```

```text
Settings panel: Show chart, Show list, Columns, Order by (offers picked columns), Descending or Ascending, All or First N. A new list starts with name, state and the chart's own measure (finished: cycle time; in progress and started: work item age, plus SLE risk where offered; features: size; blocked: blocked since), ordered by that measure descending, first 10. No column about a person is in a default. The section name's copy suffix gains 'list' or 'chart and list' when copies differ only in that.
```

##### Constraints

```text
first is 1 to 500; columns non-empty, no duplicates, no upper bound beyond those offered. Behaviour-free commit first: the dialog's columns take value and text from listColumns. Supports the acceptance designer may add: listColumns.ts and itemList.ts with empty signatures, list input and details records, itemFields field returning none.
```

```text
Columns are refused before any of them is used when a name is unknown or repeated, so no collection is sized from the request. Lists are drawn on the report page as in the PDF.
```

##### Reuse

ReportChartCatalog

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Extend

```text
list kinds and columns per chart and level
```

MetricsReportList

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportList\.cs\:1

CreateNew

```text
no owner of a list's columns, order and count
```

MetricsReportSections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs\:13

Extend

```text
stores showChart and list beside settings
```

MetricsReportSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs\:4

Extend

```text
stores showChart and list beside settings
```

AskedMetricsSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs\:4

Extend

```text
stores showChart and list beside settings
```

ReportRefusalCodes

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs\:4

Extend

```text
list refusals
```

ReportRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs\:3

Extend

```text
carries list and columns
```

ReportRefusalReasons

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs\:3

Extend

```text
carries list and columns
```

MetricsReportSectionInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs\:3

Extend

```text
carries list and columns
```

MetricsReportSectionEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs\:4

Extend

```text
carries list and columns
```

MetricsReportSectionDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:7

Extend

```text
carries list and columns
```

MetricsReportInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs\:3

Extend

```text
carries list and columns
```

MetricsReportEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs\:4

Extend

```text
carries list and columns
```

ReportTemplateChartDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs\:6

Extend

```text
carries list and columns
```

MetricsReportListInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListInput\.cs\:1

CreateNew

```text
wire input of a list
```

MetricsReportListDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListDetails\.cs\:1

CreateNew

```text
wire output of a list
```

UnitItemFieldsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitItemFieldsField\.cs\:1

CreateNew

```text
field names are only on admin connection settings today
```

outlookReasonKinds

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts\:117

Extend

```text
asks and maps the new item members
```

itemFieldsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemFieldsRead\.ts\:1

CreateNew

```text
read of field names
```

listColumns

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/listColumns\.ts\:1

CreateNew

```text
value and text rules move out of the column builders
```

CatalogueColumnSettings

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemColumns\.tsx\:56

Extend

```text
uses listColumns
```

blockedTileReads

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx\:21

Extend

```text
hands over blocked items as viewData
```

ChartInAFrame

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx\:116

Extend

```text
draws what stands below a chart from viewData; may hide the chart
```

PrintedChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx\:90

Extend

```text
draws what stands below a chart from viewData; may hide the chart
```

ChartInAFrame

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:37

Extend

```text
draws what stands below a chart from viewData; may hide the chart
```

itemList

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.ts\:1

CreateNew

```text
sort, cut and count of a report list
```

ItemListTable

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/ItemListTable\.tsx\:1

CreateNew

```text
plain table for page and paper; DataGridBase draws only rows in view
```

IMetricsReportChange

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Extend

```text
carries, shows or prints the list
```

MetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx\:9

Extend

```text
carries, shows or prints the list
```

sectionName

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: carries, shows or prints the list
```

PrintedMetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx\:75

Extend

```text
carries, shows or prints the list
```

PrintReadPort

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts\:5

Extend

```text
carries, shows or prints the list
```

ChartSettingsPanel

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); an earlier slice of this feature creates it and this slice adds to it: carries, shows or prints the list
```

MetricsReportDraft

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts\:24

Extend

```text
carries, shows or prints the list
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
ADR-299: MetricsReportList, its Input and Details
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:41

Extend

```text
layer list gains MetricsReportList, its Input and Details; first-half oracle, host renews approval
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
the checked-in schema follows the server's new members
```

report\-chart\-settings

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

CreateNew

```text
not a second owner: an earlier slice of this feature creates the file and this slice extends it (nwdes refuses Extend on a file that does not exist yet); S1 creates the sample and this slice adds to it
```

metrics

docs\/reports\/metrics\.md\:1

Extend

```text
user docs of the metrics report say what this slice adds
```

metrics

docs\/metrics\/metrics\.md\:1

Extend

```text
blocked over time gains View Data on the Metrics tab
```

FlowItemClosedFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts\:20

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemProgressFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts\:12

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts\:14

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts\:49

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemForecastedFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts\:21

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemForecastedFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts\:24

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

FlowItemForecastedFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts\:94

Extend

```text
spreads FlowItemListedFields: its items can stand in a report list
```

##### Impact

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs\:9

Changed

```text
list kinds and columns per chart and level
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportList\.cs\:1

Changed

```text
no owner of a list's columns, order and count
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs\:13

Changed

```text
stores showChart and list beside settings
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs\:4

Changed

```text
stores showChart and list beside settings
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs\:4

Changed

```text
stores showChart and list beside settings
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs\:4

Changed

```text
list refusals
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs\:3

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs\:3

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs\:3

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionEditInput\.cs\:4

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:7

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs\:3

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportEditInput\.cs\:4

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs\:6

Changed

```text
carries list and columns
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListInput\.cs\:1

Changed

```text
wire input of a list
```

contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportListDetails\.cs\:1

Changed

```text
wire output of a list
```

read

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitItemFieldsField\.cs\:1

Changed

```text
field names are only on admin connection settings today
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts\:117

Changed

```text
asks and maps the new item members
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemFieldsRead\.ts\:1

Changed

```text
read of field names
```

rule

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/listColumns\.ts\:1

Changed

```text
value and text rules move out of the column builders
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemsDialog\/workItemColumns\.tsx\:56

Changed

```text
uses listColumns
```

chart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx\:21

Changed

```text
hands over blocked items as viewData
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx\:116

Changed

```text
draws what stands below a chart from viewData; may hide the chart
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx\:90

Changed

```text
draws what stands below a chart from viewData; may hide the chart
```

chart\-host

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:37

Changed

```text
draws what stands below a chart from viewData; may hide the chart
```

rule

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.ts\:1

Changed

```text
sort, cut and count of a report list
```

ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/ItemListTable\.tsx\:1

Changed

```text
plain table for page and paper; DataGridBase draws only rows in view
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts\:9

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx\:9

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.ts\:1

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx\:75

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts\:5

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChartSettingsPanel\.tsx\:1

Changed

```text
carries, shows or prints the list
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts\:24

Changed

```text
carries, shows or prints the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Changed

```text
ADR-299: MetricsReportList, its Input and Details
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:41

Changed

```text
layer list gains MetricsReportList, its Input and Details; first-half oracle, host renews approval
```

contract

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
the checked-in schema follows the server's new members
```

contract

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-chart\-settings\.json\:1

Changed

```text
not an independent new owner: S1 creates the sample and this slice adds to it
```

documentation

docs\/reports\/metrics\.md\:1

Changed

```text
user docs of the metrics report say what this slice adds
```

documentation

docs\/metrics\/metrics\.md\:1

Changed

```text
blocked over time gains View Data on the Metrics tab
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts\:20

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts\:12

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts\:14

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts\:49

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts\:21

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts\:24

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

read

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts\:94

Changed

```text
spreads FlowItemListedFields: its items can stand in a report list
```

##### Agreement

report GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs\:1

Producer

Migrated

```text
adds showChart and list
```

FlowItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs\:37

Producer

UnchangedCompatible

```text
tags and additionalFieldValues are already exposed
```

FlowItem

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts\:1

Consumer

Migrated

```text
asks the two existing members, only for the reads of charts with a list
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL: createReport, editReport, report.metrics, unit report templates; browser: the wizard, the report page and the print page
```

###### Driven ports

None.

```text
reports -> flow-metrics public entry -> components/hooks; never the reverse; server Domain depends on nothing
```

###### Failures

####### B4

```text
SLE risk, itemFields or parent names fail
```

Indeterminate

```text
that section or column says could not load; print names it and offers Retry
```

##### Observations

```text
Table headers, rows in order, count line, refusal code
```

ItemList

```text
Ties among equal values beyond the chart's order
```

##### Equality

drawn list

```text
Same headers, same row texts in the same order, same count line
```

##### Constructors

ItemList\.Of

\(items\, list settings\, columns\) \-\> \{rows\, total\, hidden\}

##### Laws

###### L6

```text
The rows are a permutation-prefix of the chart's items: total equals the item count, shown equals min(first, total), ordered by the column with missing values last in both directions
```

Invariant

Domain

sortAndCut

###### Treatment

Broad

###### Generator

```text
item lists with missing, numeric, date and text values
```

0 to 40 items

fast\-check random seed\, printed on failure

###### Must include

```text
all values missing
```

```text
mixed numbers and text
```

```text
first larger than total
```

1

```text
fast-check default
```

```text
multiset of ids and pairwise order
```

```text
missing value first, lost or invented row
```

###### Evidence

None.

###### L7

```text
A list is accepted iff the chart has one for the level, every column is offered, orderBy is among the columns and first is 1 to 500, and the section shows a chart or a list
```

Invariant

Domain

ReportChartCatalog

###### Treatment

Finite

###### Cases

```text
each refusal code once
```

```text
count 0, 1, 500, 501
```

```text
closed table
```

###### Evidence

None.

##### Refuted

```text
The wire already carries what a list may show
```

```text
FlowItem has no tags and no additional field values
```

```text
a list with column tags or field:12
```

##### Claims

###### C3

```text
A list shows exactly the items behind its chart
```

```text
Report and Metrics tab disagree
```

ItemList\.Of

```text
viewData of the chart hook
```

ItemList\.Of

the list table

```text
same ids as View Data on the tab
```

```text
a chart hook that hands over two viewData over time
```

###### C8

```text
A stored list names only columns its chart and level offer, shown in the order column
```

```text
A list shows a column that means nothing there or an order the reader cannot see
```

ReportChartCatalog

```text
asked list of createReport or editReport
```

MetricsReportList

the list table

```text
refusal code and nothing stored
```

```text
a column of a deleted field is skipped when drawn
```

###### C11

```text
L6: the rows are the chart's items in the chosen order, a missing value last, cut to the first N with 'N of total' said
```

```text
Items are missing and nobody is told
```

sortAndCut

```text
viewData of the chart hook with the section's order column, direction and first
```

ItemList\.Of

the list table on the report page and in the PDF

```text
with more items than N the table has N rows and the line says N of total; a missing value is the last in both directions; without first every item of the chart is a row
```

```text
none in the report; items the reader may not open are counted as hidden, not listed
```

##### States

Excluded

```text
a section with neither chart nor list
```

None.

Unknown

```text
a column of a later version or a deleted field
```

MetricsReportSections

##### Models

None.

##### Closure

```text
list from settings to PDF
```

Safety

Pass

DesignedNotBuilt

```text
closed columns refused at save
```

###### Evidence

None.

```text
list from settings to PDF
```

Inhabitation

Pass

DesignedNotBuilt

```text
every offered column has a value function
```

###### Evidence

None.

```text
list from settings to PDF
```

PublicReachability

Pass

DesignedNotBuilt

```text
editReport -> report.metrics -> hook viewData -> table
```

###### Evidence

None.

```text
list from settings to PDF
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: pure functions; read end states are loaded or failed
```

###### Evidence

None.

##### Risks

###### Y6

Stressor

```text
Assumption 'items are few' negated: all items of 3650 days
```

```text
report opens
```

```text
slow long table and long PDF
```

```text
silently cut rows
```

```text
user sets first N
```

list table

###### Y7

Stressor

```text
Second walk: the reader may not open some items; a field holds a person's name
```

```text
access rules of the reads
```

```text
count of hidden items
```

```text
a hidden item's values or a person shown unpicked
```

```text
defaults hold no field column
```

ReportChartCatalog

##### Architectural tests

None.

##### Contract tests

###### T3

```text
The browser documents get tags and field values from the unchanged item type, and itemFields names those field ids, only to a reader of the unit
```

Unit\.itemFields and FlowItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads

```text
names and values through the schema with the real access rules
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/ItemListsOverGraphQlTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ItemListsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S4

#### Targets

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.tsx

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportStarts\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickedReports\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs

Extend

None.

docs\/reports\/metrics\.md

Extend

None.

docs\/reports\/reports\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsTests\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsReportsForSeveralUnitsTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/StartFrom.test.tsx src/modules/reports/unit/wizard/metricsReport/metricsReportStarts.test.ts
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportStarts\.test\.ts

None.

None.

#### Public oracle

```text
Pick each start for a unit of each level and with a made-up report type; create a metrics report for several units, one already holding its free report
```

```text
Days, sections and name filled and editable; no control for a type without starts; only charts every unit has; the full unit refused with the reason, the others created
```

```text
A chart the level lacks, a start shown for a type without any, or one refusal stopping the rest
```

##### Promises

P10

P11

P12

P13

#### Prefactoring

```text
none needed beyond an optional starts member; rules of the bulk wizard the slice touches move to pickedReports functions with tests; follow-up: offering only shared charts. no file is split Per file (split/move decision): reportTypeDefinition.ts: none (at most one type); reportTypes.ts: none (DraftByType, ReportByType, ReportTypeOfWizard, DefinitionByType: helper, row or props types of the file's one owner; this slice adds members, none changes owner); ReportWizard.tsx: none (at most one type); StartStep.tsx: none (at most one type); metricsReportSections.ts: none (at most one type); BulkReportWizard.tsx: none (IsAdmin, StepContentProps, ReadyWizardProps, CouldNotLoadProps, BulkReportWizardProps: helper, row or props types of the file's one owner; this slice adds members, none changes owner); useReportCreationOptions.ts: none (at most one type); pickedReports.ts: none (at most one type); useBulkReportCreation.ts: none (at most one type); reportsAcrossUnitsDocuments.ts: none (at most one type); MetricsReportTemplate.cs: none (at most one type). Files a slice creates hold one type from the start.
```

```text
Bulk creation of Then & Now unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/BulkReportsUsageEventTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BulkReportsUsageEventTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
A report type hands in starts in its ReportTypeDefinition: {key, name, draft(context)}. The word is start, since templateKey already means the type. One shared control StartFrom, knowing no type, stands on top of the first step after Type and is left out for a type with none; Empty is its own choice. Choosing fills days, sections and name of the draft, replacing what was there without asking; the report does not remember it; not offered when editing.
```

```text
DECIDED (V16) metrics templates. Daily, 30 days, name 'Daily': Work Item Aging with the SLE line and a list (name, state, age, SLE risk) of the 5 items with the highest SLE risk; Blocked over time as a list only (name, blocked since ascending: longest blocked first); WIP over time (limit line); Work Items Completed (throughput). Are we predictable?, 90 days, that name: Cycle Time Scatterplot with the SLE line, Within SLE over time (30), process behaviour of Throughput and of Cycle Time, Predictability Score. How are we doing?, 90 days, that name: Work Items Completed, Arrivals, Cycle Time Scatterplot, Cumulative Time per State (time-per-state, not Cumulative Flow), Total Work Item Age over time, Work Distribution, and above the leaf level the process behaviour chart of Feature Size. Percentiles 50 and 85. SLE risk and its order fall back to age above the leaf level. A chart or column the level lacks is dropped.
```

```text
Several units: MetricsReportTemplate.IsForOneUnitOnly becomes false; the bulk wizard offers the charts and columns every picked unit's level has, no named Cycle Time, no field column, filtered throughput only when every picked unit allows it; a start drops what is not offered. ReportBulkCommands creates one report per unit with the same layout; the existing one-free-report-per-type policy refuses a unit with the reason while the others are created.
```

```text
Verified for several units: ReportBulkCommands needs no change. Changes: MetricsReportTemplate.IsForOneUnitOnly false (MetricsReportTemplateTest may state the old value and is edited with it); useBulkReportCreation sends metrics and the notes choice, not only templateKey and shownMetricKeys; reportsAcrossUnitsDocuments asks charts, settings and columns of the templates.
```

##### Constraints

```text
Usage event names keep numbers 0 to 20 when the bulk usage event test moves off the host; sections of a metrics report are not sent. Supports the acceptance designer may add: the start type and an optional starts member on ReportTypeDefinition, an empty StartFrom.
```

```text
S4 retires the row A_metrics_report_is_neither_offered_nor_made_for_several_units_at_once of Tests/Acceptance/ReportSections/MetricsReportsOverGraphQlTest.cs (first half, examined and closed before S4 starts); the S4 oracle states the opposite: a metrics report is offered and made for several units.
```

##### Reuse

StartFrom

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.tsx\:1

CreateNew

```text
no shared start control
```

metricsReportStarts

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportStarts\.ts\:1

CreateNew

```text
the three starts of this type
```

ReportTypeDefinition

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts\:11

Extend

```text
offers starts and several units
```

reportTypes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts\:54

Extend

```text
offers starts and several units
```

ReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx\:58

Extend

```text
offers starts and several units
```

StartStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx\:15

Extend

```text
offers starts and several units
```

metricsReportSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts\:27

Extend

```text
offers starts and several units
```

BulkReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx\:354

Extend

```text
offers starts and several units
```

useReportCreationOptions

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts\:9

Extend

```text
offers starts and several units
```

pickedReports

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickedReports\.ts\:5

Extend

```text
offers starts and several units
```

useBulkReportCreation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts\:28

Extend

```text
offers starts and several units
```

allReportsQuery

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts\:3

Extend

```text
offers starts and several units
```

MetricsReportTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs\:13

Extend

```text
may be made for several units
```

A\_metrics\_report\_is\_neither\_offered\_nor\_made\_for\_several\_units\_at\_once

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs\:262

Replace

```text
states the opposite of E16; retired with the host's approval
```

metrics

docs\/reports\/metrics\.md\:1

Extend

```text
user docs of the metrics report say what this slice adds
```

reports

docs\/reports\/reports\.md\:1

Extend

```text
user docs of reports say templates and several units
```

##### Impact

ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.tsx\:1

Changed

```text
no shared start control
```

rule

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportStarts\.ts\:1

Changed

```text
the three starts of this type
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts\:11

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts\:54

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx\:58

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx\:15

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts\:27

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx\:354

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts\:9

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickedReports\.ts\:5

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts\:28

Changed

```text
offers starts and several units
```

report\-ui

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts\:3

Changed

```text
offers starts and several units
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs\:13

Changed

```text
may be made for several units
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

Changed

```text
one row retired
```

documentation

docs\/reports\/metrics\.md\:1

Changed

```text
user docs of the metrics report say what this slice adds
```

documentation

docs\/reports\/reports\.md\:1

Changed

```text
user docs of reports say templates and several units
```

##### Agreement

report creation for several units

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkCommands\.cs\:1

Consumer

UnchangedCompatible

```text
verified: BulkReportChangeFields.CreateReports passes LayoutChoiceOf, metrics included, to each unit; the only gate is templateKeysForOneUnitOnly
```

report creation for several units

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts\:1

Producer

Migrated

```text
the mutation sends the whole NewReport; its templates query gains charts with settings and columns
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL: createReport, editReport, report.metrics, unit report templates; browser: the wizard, the report page and the print page
```

###### Driven ports

None.

```text
reports -> flow-metrics public entry -> components/hooks; never the reverse; server Domain depends on nothing
```

###### Failures

####### B5

```text
unit at its free report limit or deleted during the run
```

Refusal

```text
that unit listed with the reason, others created
```

##### Observations

```text
Start choices per type, filled draft, per-unit creation outcomes
```

BulkCreationPayload

```text
Which start a stored report came from
```

##### Equality

filled draft

```text
Same days, name and sections with equal settings, ids ignored
```

##### Constructors

ReportStart\.draft

\(context\) \-\> TDraft

##### Laws

###### L8

```text
Every draft a start makes for a level is accepted by the server for that level
```

Invariant

Application

metricsReportStarts

###### Treatment

Finite

###### Cases

```text
each of 3 starts on each level
```

```text
several units of both levels
```

```text
closed lists on both sides, compared through shared sample
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C4

```text
A later change of a start changes no report
```

```text
Stored reports change under the user
```

ReportStart

```text
a start key
```

ReportStart\.draft

createReport

```text
stored sections are spelled out, no start key
```

```text
none: the input has no start member
```

###### C7

```text
A started draft holds only charts and columns the level of every picked unit has
```

```text
Creation is refused for a choice the user never made
```

metricsReportStarts

```text
a start key and the picked units
```

ReportStart\.draft

createReport and bulk creation

```text
each unit created, none refused chart-not-on-this-level
```

```text
a unit that changes level before creation is refused by the server
```

##### States

Excluded

```text
a chart offered for several units that one picked unit lacks
```

None.

##### Models

None.

##### Closure

```text
start and several units
```

Safety

Pass

DesignedNotBuilt

```text
server refuses per unit
```

###### Evidence

None.

```text
start and several units
```

Inhabitation

Pass

DesignedNotBuilt

```text
each start yields a non-empty draft on each level
```

###### Evidence

None.

```text
start and several units
```

PublicReachability

Pass

DesignedNotBuilt

```text
wizard -> createReport / bulk creation
```

###### Evidence

None.

```text
start and several units
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: bulk run is bounded by the picked units, unchanged
```

###### Evidence

None.

##### Risks

###### Y8

Stressor

```text
Assumption 'picked units share a connection' negated
```

```text
each report opens
```

```text
fewer choices offered
```

```text
a named Cycle Time or field of one unit stored on another
```

```text
user adds them per report
```

BulkReportWizard

###### Y9

Stressor

```text
Second walk: a unit changes level between picking and creating
```

```text
other units created
```

```text
that unit refused chart-not-on-this-level
```

```text
half-made report
```

```text
retry
```

ReportBulkCommands

##### Architectural tests

None.

##### Contract tests

###### T4

```text
Creation for several units takes a metrics report and refuses per unit
```

bulk creation GraphQL

Lighthouse\.Frontend\/src\/modules\/reports

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports

```text
created and refused units
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsOverGraphQlTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsReportsForSeveralUnitsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## ADRs

None.
