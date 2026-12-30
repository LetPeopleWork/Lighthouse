## B3, server half (slice S3: the lists)

Run 2026-12-30 on `main`: the first run at `74d8337a9`, the kill round at `236083216`. Gate: 80 %.

| run | whole files | lines the slice changed | tested | wall clock |
| --- | --- | --- | --- | --- |
| First run, 4 files | **88.76 %** (229/258) | 81.1 % (99/122) | 255 | 27 min 16 s |
| Kill round, 2 files, 3 test classes | see below | **98.4 % (120/122)** with the first run | 149 | 13 min 13 s |

Configs: `stryker.7000-B3.backend.json`, `stryker.7000-B3.killround.backend.json`.

| file | changed lines, first run | after the kill round |
| --- | --- | --- |
| `ReportChangeFields.cs` | 3/3 | 3/3 (not run again) |
| `MetricsReportList.cs` | 32/38 | 38/38 |
| `MetricsReportSections.cs` | 24/26 | 24/26 (not run again) |
| `ReportChartCatalog.cs` | 40/55 | 55/55 |

The kill round's own score, 73.8 %, says nothing: it asks three test classes only, so the settings table of the earlier slices
in `ReportChartCatalog.cs` looks untested there. The first run kills those mutants with the acceptance tests.

### Closed by this pass

- `ReportChartCatalogTest`: the exact table of the columns every chart offers per level.
- `MetricsReportSectionsTest`: what can still be read of a damaged stored list, and a count that is removed.

### Accepted survivors

`MetricsReportSections.cs:109`, twice: the order in which the refusals of one section are asked. A section with two faults is
refused either way; only which of the two is named first would change, and nothing promises that.
