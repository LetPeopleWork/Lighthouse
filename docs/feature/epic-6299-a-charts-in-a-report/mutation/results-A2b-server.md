## A2b, server half (slice S4: change a metrics report)

Run 2026-12-29 on branch `epic-6299-a2b` at `00063ea32`, slice base `970f05dc9`. Stryker.NET 5.2.0. Gate: 80 %.

| run | whole files | lines the slice changed | tested | wall clock |
| --- | --- | --- | --- | --- |
| First run, 7 files | 91.30 % (168/184) | 98.04 % (50/51) | 180 | 11 min 32 s |
| After the kill round | **96.74 % (178/184)** | **98.04 % (50/51)** | | |

The scores count the 4 mutants without coverage as not killed. The second row adds the 10 mutants the kill round killed to the
first run. The kill round covered `ReportCommands.cs` alone, 52 mutants in 5 min 36 s; its own score (96.15 %) is not the result.

Configs: `stryker.6997-A2b.backend.json`, `stryker.6997-A2b.killround.backend.json`.

| file | first run | after the kill round | changed lines, after |
| --- | --- | --- | --- |
| `MetricsReportSections.cs` | 32/32 | | 22/22 |
| `MetricsReportRange.cs` | 12/12 | | 1/1 |
| `MetricsReportPayload.cs` | 3/4 | | 3/4 |
| `MetricsReportTemplate.cs` | 7/9 | | 3/3 |
| `ReportChangeFields.cs` | 33/33 | | 21/21 |
| `ReportCommands.cs` | 40/52 | 50/52 | none |
| `ReportQueries.cs` | 41/42 | | none |

The filter names classes only, GraphQL ones among them. They run in process without a host or a container, and the config check
accepts them. The mutants only the oracle can kill were not separated from the others.

### Closed by this pass

| test | what it pins |
| --- | --- |
| `ReportLoggingTest.A_created_metrics_report_logs_what_it_holds_and_never_the_name` (new, 2 rows) | one log line per created metrics report, with its days and number of charts and without its name; ten seconds is not slow yet, eleven is |

It kills all 10 that were closed. They stood in the log of a created metrics report, which came after the run of the slice before.

### Checked by hand, because Stryker could not compile the mutant

124 mutants did not compile, 40 of them on changed lines, most on conditions that declare a variable. 20 breaks were built into the
product code behind a switch, run against 105 tests (the classes of this type, `ReportCommandsTest` and `ReportLoggingTest`), and taken
out again.

| break | tests that fail |
| --- | --- |
| A request that mixes two types is let through | 4 |
| The metrics of an edit are dropped | 17 |
| The id of a named section is dropped | 10 |
| The choice about notes is dropped | 2 |
| A row that names a member twice, or whose sections are no list, is changed all the same | 3 |
| Only the check that the sections are a list is missing | 1 |
| A range without days back is taken as 90 days | 1 |
| New days are ignored | 5 |
| Named sections are ignored | 14 |
| The range is written anew, without what a later version keeps there | 6 |
| The row is written anew, without what a later version keeps there | 7 |
| A refusal of the sections is ignored | 11 |
| A named stored section is made anew and loses its settings | 6 |
| New ids are counted from 1 | 5 |
| New ids are counted over the shown sections only | 3 |
| A section with a chart the level lacks is shown | 7 |
| The second of two sections with one id is shown | 2 |
| Sections this version does not show are lost | 4 |
| The ids of those sections are lost | 8 |
| An id with a number behind another letter than `s` counts too | none, see below |

The last break only makes a new section skip numbers. Its id is still one no other section has, so no test was added.
The other mutants that did not compile are not measured.

### Accepted survivors (6)

- `MetricsReportPayload` 35 (1, the only one on a changed line): the emptied `catch`. Stryker ends such a method with a default
  return, which is the same null. Equivalent.
- Texts of exceptions that only reach the log (2): `MetricsReportTemplate` 94, 97.
- The text of a log line (1): `ReportQueries` 192.
- `ReportCommands` 145 (2): the length of Now in a log line. A Now of another length than Then is refused before, so both sides
  of the `??` are the same number.

### Not mutated

GraphQL inputs, records that only hold data, and interfaces.
