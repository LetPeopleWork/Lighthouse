## A2b, browser half (slice S4: change a metrics report)

Run 2026-12-29 on branch `epic-6299-a2b` at `2f0b52969`, slice base `970f05dc9`. Gate: 80 %.

| run | score | scored | killed | survived | not covered | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS), first run | **95.39 %** (207/217) | 217 | 207 | 8 | 2 | 6 min 38 s |
| Frontend after the kill round | **99.08 %** (215/217) | | 215 | 2 | 0 | 20 s |

The after-figure adds the 8 mutants the kill round killed to the first run. The round's own score is not comparable: it holds only the
lines with survivors, and only three test files. Three mutants that survive there were killed in the first run by tests the round leaves out.

Configs: `stryker.6997-A2b.frontend.json`, `stryker.6997-A2b.killround.frontend.json`, and their vitest configs.

| file | first run | after the kill round |
| --- | --- | --- |
| `reports/ReportsApi.ts` | 2/2 | |
| `reports/unit/ReportView.tsx` | 10/14 | 14/14 |
| `reports/unit/useReportEditing.tsx` | 19/23 | 22/23 |
| `wizard/ReportWizard.tsx` | 15/15 | |
| `wizard/reportInTheMaking.ts` | 25/26 | 26/26 |
| `wizard/reportRefusalCopy.ts` | 7/7 | |
| `wizard/reportTypes.ts` | 21/21 | |
| `wizard/reportWizardRules.ts` | 1/1 | |
| `wizard/sections/sectionsStepOf.ts` | 24/24 | |
| `wizard/metricsReport/metricsReportDraft.ts` | 65/66 | |
| `wizard/metricsReport/metricsReportSections.ts` | 18/18 | |

### Closed by a new test

| test | scenario it pins |
| --- | --- |
| `reportInTheMaking.test.ts`: has no frozen step, neither its days nor its sections (new) | a frozen step counts as complete; if Start or Sections were frozen on an edit, a metrics report could be saved with wrong days or without a name |
| `useReportEditing.test.tsx`: says that the reader may not see the report ... (new) | Edit on a report the reader has lost access to says so; before, no test noticed when it said "couldn't be loaded, try again" instead |

### Closed by a test that existed

The first run left out `ReportView.test.tsx`. It kills the four mutants of Delete on the report page (`ReportView.tsx` 83).

### Accepted survivors (2)

- `useReportEditing.tsx` 68, `exact: true`: without it the notes of a report that no longer exists are forgotten together with the report.
  They are kept below its entry, and nobody can open them any more.
- `metricsReportDraft.ts` 129, the empty list for a report that was never stored: only a report being changed is asked what it sends. For a new report
  the function only decides whether something differs from what is stored, and its days always do.

### Not mutated

- Types (`models/Report.ts`, `models/metricsReport.ts`, `reportTypeDefinition.ts`, `reportTypeSections.ts`) and the changed type in `thenAndNowDraft.ts`.
- The ranges hold the whole functions around the changed lines, not the changed lines alone, so the figures also count older lines, such as
  the failures of `useReportEditing.tsx` and Delete in `ReportView.tsx`.
