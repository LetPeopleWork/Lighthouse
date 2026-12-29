# Mutation testing, 6999 B2, browser (settings of the other charts, no control on a report's chart)

Run 2026-12-29 on branch `epic-6299-b` at `00b84e34d`, slice base `97a727201`, with `useLostSource.tsx` and
`useTimePerStateChart.test.tsx` taken from `93ed874e3` (`useLicenseRestrictions.ts` is back to its state before the
slice, so it is not in scope). StrykerJS. Gate: 80 %.

| run | score | mutants | killed | not killed | wall clock |
| --- | --- | --- | --- | --- | --- |
| First run, changed lines and the open B1 lines | 43.8 % | 381 | 167 | 214 | about 22 min |
| After the kill round, all mutants | **80.6 %** | 381 | 307 | 74 | about 23 min |
| After the kill round, without styling, word tables and moved lines | 81.7 % | 306 | 250 | 56 | |

The score is run 1 with the verdicts of the kill round put in (matched by place, mutator and replacement). The kill round
ran the survivors' lines only: 23 files, 275 mutants, concurrency 2.

The first run is low mainly because its include list missed the oracle `MetricsReport.otherSettings.test.tsx`: it reaches
the charts through a kit and the whole app, which the importer search did not follow. The kill round's list
(`vitest.stryker.6999-B2.killround.mutation.ts`) names it.

Configs: `stryker.6999-B2.frontend.json`, `stryker.6999-B2.killround.frontend.json`, `vitest.stryker.6999-B2.mutation.ts`,
`vitest.stryker.6999-B2.killround.mutation.ts` (copy the one in use into `Lighthouse.Frontend/`).

Left out of the last row, 75 mutants:

- Lines that only moved in, 35.
- Constant word tables (`reportChartSettings.ts`: settings per chart, percentile subjects, measures), 27.
- Styling (the chip in `LineRunChart.tsx`, the toggle group in `FeatureSizeScatterPlotChart.tsx`), 13.
- `reportContentFragment.ts` (query text) and the sample JSON were not mutated.

## Closed by this pass

| test file | newly killed | what it pins |
| --- | --- | --- |
| `MetricsReport.otherSettings.test.tsx` (oracle, unchanged, added to the list) | 68 | charts follow their settings, the sentences on a source that is gone |
| `ChartSettingsPanel.choices.test.tsx` (new rows) | 50 | WIP limit line and trend line boxes, percentiles, horizon and measure choices, Feature Size only above the leaf level |
| `sectionName.words.test.ts` (new rows) | 15 | the words that tell copies of the other charts apart |
| `LineRunChart.test.tsx` (new test) | 7 | a WIP limit of one can be hidden and shown on the Metrics tab |

## Left, the open survivors of B1 in the three charts

| place | reason |
| --- | --- |
| `CycleTimeScatterPlotChart.tsx:330` | the handler is only reachable where the selector is drawn, which needs it: equivalent |
| `CycleTimeScatterPlotChart.tsx:597` | open, for the next slice (whether the outlier switch is offered) |
| `FeatureSizeScatterPlotChart.tsx:481`, `485` | open, for the next slice (which setting the percentile lines and states listen to) |
| `FeatureSizeScatterPlotChart.tsx:731` | an exclusive toggle pressed again sends null; open, for the next slice |
| `FeatureSizeScatterPlotChart.tsx:750`, `752` (5) | open, for the next slice (name of the estimation button without a unit) |

## Left, this slice

| place | reason |
| --- | --- |
| `unitChoices.tsx:190` (2) | **open, for the next slice, a user would notice**: no test ticks "Filtered Throughput" and reads what is stored |
| `unitChoices.tsx:171`, `177`, `179` (12) | open, for the next slice (the box while the licence loads or cannot be read) |
| `unitChoices.tsx:164`, `213` | a section is only opened once the unit is there: defensive |
| `useLostSource.tsx:49`, `63`, `64` (8) | open, for the next slice (loading and failure look of a section whose licence is not there yet) |
| `useLostSource.tsx:13`, `14`, `23`, `25` | open, for the next slice (status and dimming of those views) |
| `useLostSource.tsx:31`, `35` | open, for the next slice |
| `CycleTimeScatterplot.tsx:23`, `usePredictabilityChart.tsx:70`, `ThroughputChart.tsx:21` | the check also asked on the Metrics tab, where no test lacks the source: open, for the next slice |
| `ProcessBehaviourChart.tsx:251`, `252` (4) | open, for the next slice (which causes the plain legend names) |
| `LineRunChart.tsx:100` | open, for the next slice (no chip without a limit) |
| `LineRunChart.tsx:133`, `134` | cursor shape: styling |
| `WorkItemAgingChart.tsx:372` | open, for the next slice (which setting the age lines listen to) |
| `metricsReportDraft.ts:122` (2) | open, for the next slice (order of states when a change is detected) |
| `PbcOverTimeWidget.tsx:209`, `WithinSleOverTimeWidget.tsx:51` | a selected measure is always among the tabs; the handler is only reachable where the selector is drawn: equivalent |

Added by the host after the run: two rows in ChartSettingsPanel.choices.test.tsx tick and untick "Filtered Throughput" and read what is stored (unitChoices.tsx:190). They are not counted in the score above.
