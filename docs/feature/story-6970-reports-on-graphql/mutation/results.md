# Mutation testing: 6970 (reports move to GraphQL)

The gate is 80 % per stack. Each slice has its own run on the files it changed.

## S1, open a report and export it as PDF (2026-12-25)

| Stack | First run | After the kill round |
|---|---|---|
| Backend (Stryker.NET) | 81.25 % | 89.06 % (57 of 64; the second run covered the two files with gaps, the rest is from the first) |
| Frontend (StrykerJS) | 86.77 % | 93.65 % (177 of 189) |

Configs: `stryker.6970-S1.backend.json`, `stryker.6970-S1.frontend.json`, `vitest.stryker.mutation.ts`.
The first backend run missed `UnexpectedGraphQlErrorsTest` in its filter, so its gaps in `SafeToLog` were not real.
Stryker could not compile 39 mutants of the backend (list expressions and switches); they count for nothing.

### Tests this led to

| Test | What nothing noticed before |
|---|---|
| `ReportQueriesTest`, type of a later version | A report of an unknown type would have used up the free limit |
| `ReportQueriesTest`, report that cannot be read | The log entry of a report this version cannot open |
| `askGraphQl.unusualAnswers.test.ts` | A report answered with nothing, without a reason, or without its content |
| `ReportsTab.test.tsx`, Edit after a failure | An error status of the server read as "no longer exists" |

### Survivors that stay

| Where | Why |
|---|---|
| `ReportCreationType` 11 | Equivalent: the record has only the two named fields. The committed schema shows a third one |
| `ReportQueries` 178, `UnexpectedGraphQlErrors` 47 | Wording of a log entry, and one entry below the level of an error |
| `UnexpectedGraphQlErrors` 28, 34 | Failures of a whole request before any field is read; no request we know of causes one |
| `ReportsApi` 39 and 50, `reportAnswers` 60, `reportRefusalFailure` 57 | Text no screen shows; the code decides the sentence |
| `useReportEditing` 68, 81, 90 | From before this Story. 81: the button is disabled while a report is read. 90: an empty alert against none |
| `reportRefusalCopy` 90 | From before this Story: reading no day gives no day |

## S2, create, edit and delete a report (2026-12-26)

| Stack | Score |
|---|---|
| Backend (Stryker.NET) | 89.66 % (52 of 58), run on 5c9d3e63d |
| Frontend (StrykerJS) | 91.67 % (220 of 240), run on 1c7be1fbb |

Configs: `stryker.6970-S2.backend.json`, `stryker.6970-S2.frontend.json`, `vitest.stryker.mutation.ts`.
Stryker could not compile 35 mutants of the backend; they count for nothing.
The fix c98ec417c came after the run. `SeveralReportChangesInOneRequestTest` was seen to fail before it.

### Survivors that stay, backend

| Where | Why |
|---|---|
| `UnitAccessCheck` 69, 79 | Not real: `AFieldWithTheReadRightNamesItsUnitTest` proves both, and the filter left it out |
| `UnitAccessCheck` 64 | A field with an argument `unit` of another type fails while it is read, and never lets anybody in |
| `UnitAccessCheck` 45 | Equivalent for our fields: both names lead to the same member |
| `NewReportFactory` 16 | A type of report that is missing is refused as unknown, whatever stands in for it |

### Test this led to, frontend

| Test | What nothing noticed before |
|---|---|
| `ReportView.editWizard.test.tsx`, no metric shown | Save stayed enabled when the last step of an edit counted as locked. The shortening of the component tests had dropped this test; it is back and was seen to fail with that mutant (`ReportWizard` 86). The score above is from before it |

### Survivors that stay, frontend

| Where | Why |
|---|---|
| `ReportsApi` 44 | Text no screen shows |
| `ReportsApi` 81 | The read of the choices fails either way, and the wizard says the same for every failure |
| `useReportDeletion` 59 | From before this Story: every caller names an owner |
| `useReportDeletion` 62, 68 | Equivalent: each clears the failure, so either one alone is enough |
| `useReportDeletion` 80 | Equivalent: only "deleted" and "failed" are compared |
| `useReportDeletion` 85 | The button is disabled during a delete, and there is no button without a report |
| `useReportDeletion` 101 | Equivalent: no cache entry lies below the one of a report |
| `ReportWizard` 75, 78 | The choices are read again on every opening and are not used while they are read |
| `ReportWizard` 85 | Equivalent: there is no step before the first |
| `thenAndNowDraft` 183, 186 | Equivalent: windows that lie apart name no day, and no day gives no line |
