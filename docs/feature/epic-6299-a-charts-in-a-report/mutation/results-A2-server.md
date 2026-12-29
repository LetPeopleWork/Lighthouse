## A2, server half (slice S2: create and open a metrics report)

Run 2026-12-29 on branch `epic-6299-a2-oracle` at `23ed00f37`, slice base `d43db54b6`. Stryker.NET 4.14.1. Gate: 80 %.

| run | whole files | lines the slice changed | tested | wall clock |
| --- | --- | --- | --- | --- |
| First run, 14 files | 84.70 % (227/268) | 95.40 % (83/87) | 242 | 9 min 49 s |
| After the kill round | **95.90 % (257/268)** | **96.55 % (84/87)** | | |

The second row adds the 30 mutants the kill round killed to the first run. The kill round covered 5 files with 142 mutants in
9 min 28 s; its own score (96.50 %) is not the result. No mutant killed in the first run survived in it.

Configs: `stryker.6997-A2.backend.json`, `stryker.6997-A2.killround.backend.json`.

| file | first run | after the kill round | changed lines, after |
| --- | --- | --- | --- |
| `ReportChartCatalog.cs` (new) | 24/24 | | 24/24 |
| `MetricsReportSections.cs` (new) | 17/17 | | 17/17 |
| `MetricsReportRange.cs` (new) | 12/12 | | 12/12 |
| `StoredNotesChoice.cs` (new) | 0/1 | | 0/1 |
| `MetricsReportTemplate.cs` (new) | 6/9 | 7/9 | 7/9 |
| `ReportQueries.cs` | 40/42 | 41/42 | 6/6 |
| `ReportCommands.cs` | 37/41 | 39/41 | 2/2 |
| `ReportBulkCommands.cs` | 31/31 | | 2/2 |
| `ThenAndNowTemplate.cs` | 35/40 | | 1/1 |
| `ReportChangeFields.cs` | 16/25 | 25/25 | 13/13 |
| `BulkReportChangeFields.cs` | 9/26 | 26/26 | none |

`MetricsReportPayload.cs`, `ReportLayout.cs` and `UnitReportTemplatesField.cs` were in scope and gave no mutant that could be scored.

The filter names the GraphQL oracle `MetricsReportsOverGraphQlTest` and two classes at the service port. They start no host and no
container, and the config check accepts them. The mutants only the oracle can kill were not separated from the others.

### Closed by this pass

| test | what it pins |
| --- | --- |
| `MetricsReportTemplateTest.With_its_days_and_its_charts_both_wrong_a_new_report_is_refused_for_its_days` (new) | which reason is answered when the days and the charts are both wrong |

The other 29 were in older code whose tests the first filter left out. The GraphQL classes added for the kill round
(`ReportChangesOverGraphQlTest`, `ReportsAcrossUnitsOverGraphQlTest`, `SeveralReportChangesInOneRequestTest`,
`CallersMistakeOverGraphQlTest`, `ReportSectionsOverGraphQlTest`, `UnitReportsOverGraphQlTest`) exist already and kill them, so
they needed no new test.

### Checked by hand, because Stryker could not compile the mutant

136 mutants of the first run did not compile, most of them on conditions that declare a variable. Nine breaks were built into the product code behind
a switch, run against the `MetricsReport*` classes and `ReportCommandsTest` (66 tests), and taken out again.

| break | result |
| --- | --- |
| A stored range that is no object is read | 4 tests fail |
| Days back that are no number are read | 1 fails |
| A section of another kind is read as a chart | 2 fail |
| A section or its settings that are no object are read | 3 fail |
| An id or a chart that is no text is read | 2 fail |
| The refusal of the charts is answered before that of the days | the new test fails |
| A request that mixes two types is let through | 5 fail |
| `ReportCommands`: the status is not looked at on creating, and the same on editing (two breaks) | none fails. Equivalent: a refused outcome holds no content, and the check beside it refuses that |

The other mutants that did not compile are not measured.

### Accepted survivors (11)

- Texts of exceptions that only reach the log (8): `ThenAndNowTemplate` 104, 106, 127, 129, 206; `MetricsReportTemplate` 81, 84;
  `StoredNotesChoice` 26. The last three are the only survivors on changed lines.
- The text of a log line (1): `ReportQueries` 190.
- `ReportCommands` 139 (2): the length of Now in a log line. A Now of another length than Then is refused before, so both sides
  of the `??` are the same number.

### Not mutated

GraphQL records and enums, registrations, interfaces, constants, and `ThenAndNowPayload.cs`, which only lost a member.
