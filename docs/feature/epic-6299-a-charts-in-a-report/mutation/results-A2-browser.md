## A2, browser half (slice S2: create and open a metrics report)

Run 2026-12-29 on branch `epic-6299-a2-wizard` at `d43ac2bb0`, slice base `88c467aa0`. Gate: 80 %.

| run | score | scored | killed | survived | not covered | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS), first run | **86.27 %** (553/641) | 641 | 553 | 74 | 14 | 17 min 23 s |
| Frontend after the kill round | **94.38 %** (605/641) | | 605 | 31 | 5 | 6 min 32 s, 2 min 29 s and 1 min 20 s |

642 mutants were made; one, in `reportCharts.ts`, ended in a runtime error and is not scored. The after-figure adds the 52 mutants
the kill round killed to the first run. The round's own score is not comparable: it holds only the lines with survivors.
Its last two parts tested the 19 survivors of `ChartInAFrame.tsx` again, with the same config and `--mutate` on the command line,
once for each version of the new test there.

Configs: `stryker.6997-A2.frontend.json`, `stryker.6997-A2.killround.frontend.json`, and their vitest configs.

| file | first run | after the kill round |
| --- | --- | --- |
| `flow-metrics/dashboard/ChartInAFrame.tsx` | 17/36 | 35/36 |
| `flow-metrics/dashboard/largeCharts.ts` | 28/29 | |
| `flow-metrics/dashboard/WordsOfUnit.tsx` | 7/8 | 8/8 |
| `flow-metrics/reads/useAskAgain.ts` | 36/39 | 37/39 |
| `flow-metrics/charts/estimation/useEstimationChart.tsx` | 0/3 | 3/3 |
| `hooks/useNearViewport.ts` | 23/25 | 24/25 |
| `hooks/useChartHeading.ts` | 1/2 | |
| `utils/charts/chartWords.ts` | 34/34 | |
| `reports/reportAnswers.ts` | 5/6 | 6/6 |
| `reports/reportRefusalFailure.ts` | 0/4 | 4/4 |
| `reports/all/pickLimit.ts` | 21/21 | |
| `reports/unit/ReportList.tsx` | 3/7 | 7/7 |
| `reports/unit/ReportView.tsx` | 30/33 | 32/33 |
| `reports/unit/ReportsTab.tsx` | 0/1 | |
| `reports/unit/useReportEditing.tsx` | 0/5 | 2/5 |
| `reports/unit/createdReportEvent.ts`, `ReportContent.tsx` | 9/9 | |
| `reports/unit/metricsReport/MetricsReport.tsx` | 14/17 | 17/17 |
| `reports/unit/metricsReport/MetricsReportHeader.tsx` | 1/4 | |
| `reports/unit/metricsReport/metricsReportLines.ts` | 36/38 | |
| `reports/unit/metricsReport/reportCharts.ts` | 4/4 | |
| `reports/unit/print/printableReport.ts` | 6/7 | |
| `wizard/ReportWizard.tsx` | 60/64 | 62/64 |
| `wizard/TypeStep.tsx` | 11/21 | 12/21 |
| `wizard/reportInTheMaking.ts` | 26/28 | 28/28 |
| `wizard/reportTypes.ts` | 43/43 | |
| `wizard/reportRefusalCopy.ts` | 11/13 | 13/13 |
| `wizard/wholeDays.ts` | 5/8 | 8/8 |
| `wizard/metricsReport/StartStep.tsx` | 11/12 | |
| `wizard/metricsReport/daysBack.ts` | 20/21 | |
| `wizard/metricsReport/metricsReportDraft.ts` | 39/41 | |
| `wizard/metricsReport/metricsReportSections.ts` | 34/40 | 36/40 |
| `itemWordsOfUnit.ts`, `longDay.ts`, `notesInPdf.ts`, `SectionsStep.tsx`, `categoryMetadata.ts`, `usageDataReporter.ts` | 18/18 | |

### Closed by a new or longer test

| test | scenario it pins |
| --- | --- |
| `ChartInAFrame.test.tsx`: counts the outliers beside its title only while the chart itself is there (new) | a section that could not be loaded shows no number of outliers beside its title; while the next days load, the number of the days before is not told; the (i) says which chart it is about |
| `MetricsReport.test.tsx`: leaves out a chart only a later version can draw and shows the others (new) | one unknown chart does not take the whole report down |
| `metricsReportSections.test.ts`: a chart only a later version can draw is not offered (new) | the picker offers nothing it cannot name |
| `MetricsReportActions.test.tsx`: ... also while it is read again (longer) | Export PDF does not turn up while an open metrics report is read again |
| `TypeStep.test.tsx`: holds the wizard back once the unit has its one free report of every type (new) | nobody goes on with a type that is full |
| `TypeStep.test.tsx`: is open to choose unless the wizard says that it is frozen (new) | the type of a new report is not shown as frozen |
| `ReportView.editWizard.test.tsx`: opens on Sections ... (one more check) | the Type step of a report being edited marks its type |
| `reportAnswers.test.ts`: says its type, which its page and the usage data go by (new) | an opened metrics report is counted, under its own type |
| `reportRefusalFailure.test.ts` (four more reasons) | the server's four new refusals keep their own sentences |
| `useAskAgain.test.ts` (one more read) | Retry asks again only flow metrics |
| `useNearViewport.test.tsx` (one step changed) | a section scrolled past quickly still loads |

### Closed by tests that existed

The first run left out slower files. `ReportsTab.test.tsx`, `ReportView.test.tsx`, `ChartInAFrame.test.tsx`,
`MetricsTabSizeAndEstimates.test.tsx`, `ThenAndNowSectionsWithoutCheckboxes.test.tsx` and `thenAndNowDraft.test.ts` kill the rest: Export, Edit and Delete in
the list, Delete on the page, the sentence at the cap, the words of a leaf unit, the estimates, a report being edited
without a section, and an empty number of days.

### Accepted survivors (36, five of them not covered)

- Styling (10): `TypeStep.tsx` 72 and 100 (the gap, the colour of the border; the chosen type is told by its radio button),
  `MetricsReportHeader.tsx` 12, `StartStep.tsx` 31. The tests run without a layout.
- Nothing can reach them today (10). `useReportEditing.tsx` 62-63 (3): Edit is offered for Then & Now only; **the next slice makes a
  metrics report editable and has to look at these lines again**. `metricsReportSections.ts` 50-51 (2): a draft holds only charts that were
  offered, until such a report can be changed. `metricsReportSections.ts` 32-33 (2): the wizard is opened with the server's own list,
  which has the type and its charts. `metricsReportDraft.ts` 28-29 (2): the name is shown on the last step, which wrong days do not lead to.
  `metricsReportLines.ts` 10 (1): the server sends real days.
- The check is for the compiler (6): `ReportWizard.tsx` 179, `ReportsTab.tsx` 106, `TypeStep.tsx` 80 (a single type is already
  chosen, so it never changes), `useNearViewport.ts` 18, `ReportView.tsx` 35 (without a report it either loads or has failed),
  `metricsReportLines.ts` 39 (without a unit it is loading or has failed).
- Same result either way (9): the empty lists `ReportWizard.tsx` 39 and `TypeStep.tsx` 35, which the mutant fills with a type that does not exist;
  `TypeStep.tsx` 44 and `useChartHeading.ts` 22, words no caller leaves out where they are read; `daysBack.ts` 11, because null is
  not 1 or more; `useAskAgain.ts` 7 and 8, because no key of a flow metric holds null and a text has no level; `largeCharts.ts` 23,
  because no large chart is for the lowest level only; `ChartInAFrame.tsx` 155, because there is no chart yet that could be dimmed.
- `printableReport.ts` 12 (1): the code of an error no screen words differently.

### Not mutated

- Types, the texts of the GraphQL requests, `flow-metrics/index.ts` and the enum of the usage data.
- `reportCharts.ts` 5-29, the table of the stored names: `chartNamed.test.ts` holds every row.
- `SectionRow.tsx` and the styling lines of `ChartInAFrame.tsx`, `StartStep.tsx` and `TypeStep.tsx`.
- Stryker does not change text between tags, such as "No estimates to show" and "days back, ending today". Tests assert both.
- The changed lines of `ReportsApi.ts`, `BulkReportWizard.tsx`, `useBulkReportCreation.ts`, `useSelectionActions.tsx`, `CategorySelector.tsx` and
  `PortfolioMetricsView.tsx` were in scope but hold nothing Stryker changes.
