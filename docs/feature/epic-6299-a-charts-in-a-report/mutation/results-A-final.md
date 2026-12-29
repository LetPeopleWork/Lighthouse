## A, closing run, browser (two charts per page, repairs of the user-view check)

Run 2026-12-29 on branch `epic-6299-a3-paper` at `cd79c68b5`, base `07a6b9d8c`. Gate: 80 %. No server run.

| run | score | scored | killed | survived | not covered |
| --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS), first run | **66.67 %** (30/45) | 45 | 30 | 15 | 0 |
| Frontend after the kill round | **86.67 %** (39/45) | 45 | 39 | 6 | 0 |
| with the 3 mutants killed by hand | **93.33 %** (42/45) | 45 | 42 | 3 | 0 |

Configs: `stryker.6299-A-final.frontend.json`, `stryker.6299-A-final.killround.frontend.json`, and their vitest configs. The kill round
mutated only the two files with survivors to kill (23 mutants, 22 killed); its own score is not comparable.

Run notes: `MetricsReportAsPdf.test.tsx` is not in the Stryker test list, because its tests timed out in the instrumented first run on a loaded
machine. The vitest configs set `testTimeout: 60000` for the run only. No test file or limit of the project changed for that.

| file | first run | after |
| --- | --- | --- |
| `components/Common/Charts/BaseRunChart.tsx` | 1/1 | |
| `components/Common/Charts/PredictabilityScore.tsx` | 5/7 | |
| `components/Common/Charts/TotalWorkItemAgeRunChart.tsx` | 2/3 | 3/3 |
| `flow-metrics/dashboard/ChartInAFrame.tsx` | 1/1 | |
| `reports/unit/forgetOnceUnwatched.ts` | 13/22 | 21/22 |
| `reports/unit/print/PrintedMetricsReport.tsx` | 3/6 | 6/6 (by hand) |
| `reports/unit/useReportDeletion.tsx` | 1/1 | |
| `utils/charts/chartWords.ts` | 4/4 | |

Left out of `mutate` as styling only: `PrintedChart.tsx`, `WorkItemAgingChart.tsx` (margins of the legend on paper), the margin and
percentile font size of `PredictabilityScore.tsx` on paper, the `SECTION` object of `PrintedMetricsReport.tsx`. `PrintedPages.tsx` and
`ReportPrintNotes.tsx` only lost code. The changed lines of `BarRunChart.tsx`, `LoadBalanceMatrixChart.tsx`, `ThroughputBody.tsx`,
`useArrivalsChart.tsx` and `useThroughputChart.tsx` yielded no mutant (a value handed on, a word put in place).

### Closed by a new test

| test | scenario it pins |
| --- | --- |
| `forgetOnceUnwatched.test.ts`: forgets it at once when nothing shows it | a deleted report is not kept |
| `forgetOnceUnwatched.test.ts`: keeps it while anything still shows it, then forgets it and stops listening | a deleted report is not asked for again while its page shows it, is not kept for ever, and no listener stays behind |
| `forgetOnceUnwatched.test.ts`: leaves an answer asked under a longer key alone | only the answer named is dropped |
| `TotalWorkItemAgeRunChart.test.tsx`: names the chart and its age axis in the organisation's own word | the age axis has no label, or a title under the wrong word |

### Killed by hand

`PrintedMetricsReport.tsx` line 23 (the height of a chart on paper and that it is not split), 3 mutants: each was put in, 6 tests of
`MetricsReportAsPdf.test.tsx` failed each time, and the line was restored.

### Accepted survivors (3)

- `forgetOnceUnwatched.ts:21`, `event.query === query` set to `true`: the listener is only there while the answer is shown, and the event that
  ends the last watching is the answer's own, which removes it and stops listening. No other event can find it unwatched first.
- `PredictabilityScore.tsx:203` (2): the margin and centring of the explanation on screen. Styling only. That the explanation is left off paper
  is killed.
