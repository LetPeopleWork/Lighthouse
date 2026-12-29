## A3, browser (slice S3: a metrics report as PDF, Story 6998)

Run 2026-12-29 on branch `epic-6299-a3` at `e384ee0b0`, slice base `origin/main`. Gate: 80 %. No server run: the slice changes no server code.

| run | score | scored | killed | survived | not covered | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS), first run | **84.33 %** (452/536) | 536 | 452 | 82 | 2 | 20 min 58 s |
| Frontend after the kill round | **90.86 %** (487/536) | | 487 | 48 | 1 | 4 min 9 s |

538 mutants were made; 2 of them (`printFailureLook.ts`) end in a runtime error when the file loads and are not scored. The after-figure adds to
the first run the 33 mutants the kill round killed and 2 in `ReportView.tsx` that were killed by hand: the test was written after the round, the
condition was set to `false` (which is what both mutants amount to), the test failed, and the line was put back. The round's own score is not
comparable: it holds only lines with survivors, and only 15 test files.

Configs: `stryker.6998-A3.frontend.json`, `stryker.6998-A3.killround.frontend.json`, and their vitest configs.

| file | first run | after the kill round |
| --- | --- | --- |
| `components/Common/Charts/BarRunChart.tsx` | 0/1 | 1/1 |
| `components/Common/Charts/BlockedItemsOverTimeChart.tsx` | 0/1 | 1/1 |
| `components/Common/Charts/PredictabilityScore.tsx` | 0/4 | 3/4 |
| `components/Common/Charts/ProcessBehaviourChart.tsx` | 1/1 |  |
| `components/Common/Charts/WorkDistributionChart.tsx` | 15/17 |  |
| `hooks/useLevelItemWords.ts` | 2/2 |  |
| `flow-metrics/charts/cycleTimes/useCycleTimeScatterplot.tsx` | 0/1 | 1/1 |
| `flow-metrics/charts/overTime/useChosenRecord.ts` | 3/3 |  |
| `flow-metrics/charts/sleRisk/sleRiskOfUnit.ts` | 4/5 |  |
| `flow-metrics/charts/useChartUnit.ts` | 5/16 | 12/16 |
| `flow-metrics/charts/workDistribution/useWorkDistributionChart.tsx` | 36/40 |  |
| `flow-metrics/dashboard/PrintedChart.tsx` | 13/15 | 14/15 |
| `flow-metrics/dashboard/withoutItsOwnTitle.ts` | 3/4 |  |
| `flow-metrics/reads/PrintedCharts.tsx` | 1/1 |  |
| `flow-metrics/reads/blackoutPeriodsRead.ts` | 2/5 |  |
| `flow-metrics/reads/forgivenRead.ts` | 5/9 | 9/9 |
| `flow-metrics/reads/metricRead.ts` | 7/10 |  |
| `flow-metrics/reads/parentNamesRead.ts` | 9/10 |  |
| `flow-metrics/reads/printedSince.ts` | 15/18 |  |
| `flow-metrics/reads/useMetricRead.ts` | 6/7 |  |
| `reports/all/NoPdfDialog.tsx` | 3/3 |  |
| `reports/all/useReportsPdfExport.ts` | 5/6 |  |
| `reports/unit/ReportView.tsx` | 7/9 | 9/9 (by hand) |
| `reports/unit/exportOffer.ts` | 12/12 |  |
| `reports/unit/metricsReport/chartLabel.ts` | 6/6 |  |
| `reports/unit/metricsReport/reportCharts.ts` | 8/9 | 9/9 |
| `reports/unit/print/PrintFrameHost.tsx` | 17/25 |  |
| `reports/unit/print/PrintedMetricsReport.tsx` | 14/17 | 16/17 |
| `reports/unit/print/PrintedPages.tsx` | 4/5 | 5/5 |
| `reports/unit/print/ReportPrintBundle.tsx` | 4/4 |  |
| `reports/unit/print/ReportPrintContent.tsx` | 32/43 | 38/43 |
| `reports/unit/print/ReportPrintDocument.tsx` | 1/1 |  |
| `reports/unit/print/ReportPrintNotes.tsx` | 2/2 |  |
| `reports/unit/print/bundleLook.ts` | 39/46 | 41/46 |
| `reports/unit/print/printFailureLook.ts` | 8/9 |  |
| `reports/unit/print/printPageState.ts` | 84/85 |  |
| `reports/unit/print/printTheme.ts` | 5/5 |  |
| `reports/unit/print/printableReport.ts` | 6/7 |  |
| `reports/unit/print/printedReports.ts` | 11/11 |  |
| `reports/unit/print/reportPrintRoutes.tsx` | 1/1 |  |
| `reports/unit/print/timeAFrameIsGiven.ts` | 7/7 |  |
| `reports/unit/print/useNotesToPrint.ts` | 8/8 |  |
| `reports/unit/print/usePrintedSections.ts` | 15/18 | 17/18 |
| `reports/unit/wizard/itemWordsOfUnit.ts` | 6/7 | 7/7 |
| `reports/unit/wizard/reportTypes.ts` | 1/1 |  |
| `utils/charts/chartAxisUtils.ts` | 19/19 |  |

### Closed by a new test

| test | scenario it pins |
| --- | --- |
| `useChartUnit.test.ts`: is what Retry does once it could not be read | Retry asks again for a unit whose settings failed; no test noticed when it asked nothing |
| `useChartUnit.test.ts`: is what the next printed page does when the one before it was never answered | a second export does not wait for the first one's unanswered question |
| `useChartUnit.test.ts`: keeps two units on one printed page apart | charts of one unit are not drawn with the settings of another in one PDF |
| `useChartUnit.test.ts`: leaves the unit before it on screen until the new one has arrived | the screen keeps its own way of asking |
| `usePrintedSections.test.ts` (new file) | a chart that has not said anything yet counts as on its way, so the page is not printed before it is in |
| `PrintFrameHost.test.tsx` (new file): lays the report out while its typeface is on its way | a chart in the hidden frame has room to draw itself in |
| `PrintFrameHost.test.tsx`: offers no Retry for a report that no longer exists | Retry is not offered where asking again changes nothing |
| `PrintedMetricsReport.test.tsx` (new file) | the sentence that no chart is known stands on paper only when that is so |
| `PrintedPages.test.tsx` (new file) | the notes of a Then & Now report stay on its last sheet, as before |
| `bundleLook.test.ts`: names the report that no longer exists (new row) | a report of a selection that is gone is named |
| `MetricsReportActions.test.tsx`: is not to export it when it could not be loaded | a report that could not be read offers no export |
| `useCycleTimeCharts.test.ts`: the scatterplot whose blackout periods cannot be read | on screen it is drawn without them; paper hears that something is missing |
| `PrintedChart.test.tsx`: the room for the list arrives after the chart | the list of the work distribution is not lost |
| `PredictabilityScore.test.tsx`: no height of its own on paper | the chart fits the height it is given |
| `BarRunChart.test.tsx`, `BlockedItemsOverTimeChart.test.tsx`: writes the day below its bar | the days do not vanish from the axis |

### Closed by a test that existed

The first run left them out: `ReportPrintPage.lighthouseMark.test.tsx` (Retry asks for the mark again) and `CreatingAMetricsReport.test.tsx` (the
item words of the unit in the wizard).

### Accepted survivors (49)

The reasons are read off the code; where they say that nothing changes, that was not run.

- `PrintFrameHost.tsx` 125 to 131 (8): stopping the clock once the dialog is asked for. The export is settled by then and is told nothing more, so a
  clock that runs on changes nothing a reader sees. The remembered `tell` always belongs to the same attempt.
- `ReportPrintContent.tsx` 180 (2): asking the charts again also when none failed. That call resets only reads that failed, so it asks nothing.
  205 (3): the document is there exactly when the report is; the second check is for the type.
- `bundleLook.ts` 14 and 44 (4): the Retry of a PDF that has not failed, which nobody reads. 54 (1): a failed part always brings its list.
- `useChartUnit.ts` 69 and 85, `metricRead.ts` 128, `blackoutPeriodsRead.ts` 17 (4): a word in a key; the keys still differ from each other.
- `useChartUnit.ts` 75 and 76, `blackoutPeriodsRead.ts` 20, `parentNamesRead.ts` 23 (4): the log of a failure. Without the whole block in 75 the read
  still fails, because it then answers nothing.
- `blackoutPeriodsRead.ts` 18 (1): spreading nothing is the same as spreading an empty object.
- `metricRead.ts` 54 (1): taking the signal is what makes the question go with its page; the late answer has nobody left to reach. 127 (1): with no
  time to stay fresh, an answer is asked for again on arrival anyway.
- `printedSince.ts` 31 (3): on screen every answer is later than "no moment", and a question on its way stays on its way.
- `useMetricRead.ts` 32 (1): an older answer that stands in is only drawn while the chart is loading or has failed, and neither is ever printed. A
  printed chart also shares no older answers with the screen.
- `useWorkDistributionChart.tsx` 58 (2): stands in only until both answers are there, and nothing is drawn before. 31 (1): the reference is never
  missing by its type. 75, `PrintedChart.tsx` 70, `sleRiskOfUnit.ts` 34 (3): any word but "loading" and "error" combines to ready.
- `WorkDistributionChart.tsx` 77 (2): no parent is called "No Parent", so the fallback gives the same words.
- `printPageState.ts` 60 (1): any word but "failed" and "loaded" keeps the page preparing.
- `usePrintedSections.ts` 21, `PrintedMetricsReport.tsx` 62 (2): dependencies that do not change while the section stands.
- `useReportsPdfExport.ts` 94 (1): an unknown failed report matches none of the picked ones.
- `printFailureLook.ts` 9 (1): "conjunction" is the default. `printableReport.ts` 8 (1): the code is not shown, and no rule asks for it.
- `PredictabilityScore.tsx` 129, `withoutItsOwnTitle.ts` 7 (2): styling.

### Not mutated

- Lines that only moved: most of `PrintedPages.tsx`, `ReportPrintDocument.tsx`, `ReportPrintContent.tsx`, `ReportPrintBundle.tsx`, `ReportPrintPage.tsx`,
  `useLevelItemWords.ts`, and the table in `WorkDistributionChart.tsx`.
- Styling (the `sx` objects of the printed pages): real paper is checked in a browser.
- Types. `useAgingChart.tsx`, `LineRunChart.tsx` and `TotalWorkItemAgeRunChart.tsx` are in the config, but their changed
  lines make no mutants.
- `PrintedPages.tsx`, `metricRead.ts`, `useChartUnit.ts` and others hold some unchanged lines within a range, so the figures count a few older lines too.
