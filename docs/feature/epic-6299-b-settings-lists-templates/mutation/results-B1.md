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

## Browser (StrykerJS): first run only, GATE NOT MET, kill round still to do

| run | score | mutants | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| First run, changed line ranges | **61.5 %** | 820 | 504 | 196 | 120 | 27 min 24 s |

Nothing was left out of the scope yet; styling and text tables are still in the figure.

Configs: `stryker.6999-B1.frontend.json`, `vitest.stryker.6999-B1.mutation.ts` (copy it into `Lighthouse.Frontend/` before a run).

Unkilled mutants by file, largest first: `unitChoices.tsx` 63, `sectionName.ts` 49, `ownChoices.tsx` 49, `SectionsStep.tsx` 20,
`CycleTimeScatterplot.tsx` 17, `CycleTimeScatterPlotChart.tsx` 16, `FeatureSizeScatterPlotChart.tsx` 12,
`metricsReportSections.ts` 12, `CumulativeStateTimeChart.tsx` 10. Not triaged.
