# Mutation testing, 6999 B1 (titles and chart settings per section)

Run 2026-12-29 on branch `epic-6299-b` at `907a9d576`, slice base `20f8eb433`. Gate: 80 % per stack.

## Server (Stryker.NET)

| run | whole files | lines the slice changed | tested | wall clock |
| --- | --- | --- | --- | --- |
| First run, 3 files | 96.08 % (147/153) | 94.1 % (95/101) | | 18 min 58 s |
| After the kill round | **99.35 % (152/153)** | **99.0 % (100/101)** | | |

The second row adds the 5 mutants the kill round killed to the first run. The kill round covered 2 files (112 mutants,
7 min 32 s); its own score is not the result. 39 mutants did not compile (35 of them in `MetricsReportSections.cs`) and were
not checked by hand.

Configs: `stryker.6999-B1.backend.json`, `stryker.6999-B1.killround.backend.json`.

| file | first run | after the kill round |
| --- | --- | --- |
| `MetricsReportChartSettings.cs` (new) | 59/64 | 63/64 |
| `MetricsReportSections.cs` | 50/51 | 51/51 |
| `ReportChartCatalog.cs` | 38/38 | |

### Closed by this pass (`MetricsReportChartSettingsRulesTest`)

| test | what it pins |
| --- | --- |
| `The_choice_a_chart_starts_with_can_be_named` (2 rows) | "Cycle Time" can be asked for by name for the age lines and for the size |
| `States_are_a_list_of_words` (2 rows) | states that are no list, or hold no word, are refused |
| `A_chart_nobody_knows_is_refused_before_its_settings_are_looked_at` | which reason is answered |

### Accepted survivor

`MetricsReportChartSettings.cs:111`, the text that stands in for a state that is no word: any text that is no state is refused
the same way. Equivalent.

## Browser (StrykerJS)

| run | score | mutants | killed | not killed | wall clock |
| --- | --- | --- | --- | --- | --- |
| First run, changed line ranges | 61.5 % | 820 | 504 | 316 (196 survived, 120 no coverage) | 27 min 24 s |
| After the kill round, all mutants | 82.8 % | 820 | 679 | 141 | |
| **After the kill round, without styling and word tables** | **85.8 %** | 791 | 679 | 112 | |

The kill round ran 7 files with 367 mutants in 7 min 39 s; the last two rows add what it killed to the first run (matched by
place, mutator and replacement). No mutant was run a second time for the other files. Its include list also names tests that
exist already and were missing from the first one (the section picker, section order and wizard tests).

Configs: `stryker.6999-B1.frontend.json`, `stryker.6999-B1.killround.frontend.json`, `vitest.stryker.6999-B1.mutation.ts`,
`vitest.stryker.6999-B1.killround.mutation.ts` (copy the one in use into `Lighthouse.Frontend/`).

Left out of the score: 29 mutants.

- Styling (`sx`, spacing, MUI layout props), 20: `ownChoices.tsx` 6, `CumulativeStateTimeChart.tsx` 4, `ChartSettingsPanel.tsx` 2,
  `unitChoices.tsx` 2, `SectionRow.tsx` 2, `FeatureSizeScatterPlotChart.tsx`, `SectionsStep.tsx`, `PercentileLegend.tsx` and
  `WorkItemAgingChart.tsx` 1 each.
- Constant word tables, 9: `reportRefusalCopy.ts` 5, `reportRefusalFailure.ts` 4.

### Closed by this pass

| test file | what it pins |
| --- | --- |
| `sectionName.words.test.ts` | every setting in words, lines sorted, states in their order, equal copies counted, blank and own titles |
| `useShownSections.test.tsx` | a copy is named by its own Cycle Time on the report page and in the wizard; a row's title stays apart |
| `ChartSettingsPanel.choices.test.tsx` | Cycle Time choice (Default stored as none, none of its own, license pending or unread), size choice by level and estimation field, what each box shows and stores, last state kept, disabled while saving |

Two rows for the SLE line box (ticked on the scatterplot, unticked on Work Item Aging) and a sharper license-pending test were
added after the kill round. They are not in the figures; each failed on a deliberate break of its line, then the line was put back.

### Not killed, 112 (not each judged)

`CycleTimeScatterplot.tsx` 17, `CycleTimeScatterPlotChart.tsx` 16, `FeatureSizeScatterPlotChart.tsx` 11, `ChartSettingsPanel.tsx` 7,
`metricsReportDraft.ts` 7, `unitChoices.tsx` 7, `CumulativeStateTimeChart.tsx` 6, `WorkItemAgingChart.tsx` 6, `ownChoices.tsx` 5
(4 are the SLE line rows above), `SectionsStep.tsx` 5, `PercentileLegend.tsx` 5, `useFeatureSizeCharts.tsx` 5, `chartSettings.ts` 4,
`metricsReportSections.ts` 3, `reportRefusalCopy.ts` 3, `sectionName.ts` 2, `useShownSections.ts` 2, `LegendChip.tsx` 1.

- The three charts and `CycleTimeScatterplot.tsx` got no new test and were not triaged one by one. A reader could meet some of
  them; this is the open part of the run.
- `useShownSections.ts:22`: no test asks for a heading that names a Cycle Time before the unit has arrived.
