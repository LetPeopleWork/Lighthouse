## B2, server half (slice S2: the settings of all other charts)

Run 2026-12-29 on branch `epic-6299-b` at `2a34bfafb`, slice diff `6b8769da2..63a0e451f`. Gate: 80 %.

| run | whole files | lines the slice changed | tested | wall clock |
| --- | --- | --- | --- | --- |
| First run, 3 files | **99.48 % (193/194)** | **100 % (41/41)** | 194 | 27 min 41 s |

No kill round: the gate is met and the one survivor was accepted before. No test was added.

Config: `stryker.6999-B2.backend.json` (the B1 config, with `OtherChartSettingsTests` and `OtherChartSettingsRulesTest` added to
the filter; 108 tests in the initial run).

| file | whole file | changed lines |
| --- | --- | --- |
| `MetricsReportChartSettings.cs` | 83/84 | 20/20 |
| `MetricsReportSections.cs` | 54/54 | 3/3 |
| `ReportChartCatalog.cs` | 56/56 | 18/18 |

Whole files, because Stryker.NET ignores line ranges; the second column counts the mutants on the lines the slice added.

Not scored: mutants that did not compile. Six of them are on changed lines (`MetricsReportChartSettings.cs` 74 and 118,
`MetricsReportSections.cs` 107 and 108). Each replacement leaves an `out` or pattern variable unassigned where it is read, so
it is not valid C# and there is nothing for a test to catch.

Not in scope: the GraphQL input and details records the slice also changed.

### Accepted survivor

`MetricsReportChartSettings.cs:138`, the text that stands in for a state that is no word. It was accepted in B1: any text that is
no state is refused the same way. Equivalent.
