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

## S3, the notes of a report (2026-12-26)

| Stack | Score |
|---|---|
| Backend (Stryker.NET) | 81.61 % (71 of 87), run on 9f60343d7 with `ReportCallerRightsTest` |
| Frontend (StrykerJS) | 87.21 % (259 of 297), run on 9f60343d7 |

Configs: `stryker.6970-S3.backend.json`, `stryker.6970-S3.frontend.json`, `vitest.stryker.mutation.ts`.
Stryker could not compile 51 mutants of the backend; they count for nothing.
`ReportNotesControllerBase` was left out: only tests with a web host reach it, and `ReportNotesWireContractTest` pins its answers.

**The run showed a mistake.** Four tests of the access check failed before any mutant was in place, and Stryker leaves such tests out
without a word. The refactoring had made the clock a parameter of the notes field, which the schema built without an app took for an
argument. The clock is read from the request again; the 100 tests of the GraphQL folder and of the declared rights pass.

### Test this led to, backend

| Test | What nothing noticed before |
|---|---|
| `ReportCallerRightsTest`, sign-in off | Somebody was looked up although sign-in is off, which creates a profile when there is none |

### Survivors that stay, backend

| Where | Why |
|---|---|
| `UnitAccessCheck` 72 to 87 | Proven by the four tests that did not run, and by `EveryActionDeclaresItsAccessArchitectureTest`. One of them was broken by hand afterwards, and both noticed |
| `UnitAccessCheck` 39 to 43 | Every field that checks for itself sits below a checked unit today, where it is already known who asks. The fields across all units of S4 need this step, and their tests have to prove it |
| `UnitAccessCheck` 53 | Equivalent for our fields: both names lead to the same member |
| `RequestCaller` 13, `ReportNotesField` 30 | Wording for a developer, and of a report removed while the request runs |

### Tests this led to, frontend

Written after the run, so the score is from before them. Each was seen to fail with its rule broken by hand.

| Test | What nothing noticed before |
|---|---|
| `ThroughputPanel.test.tsx`, why a side reads as dashes | The explanation below the Throughput panel could be missing, or give no reason |
| `summaryLines.test.ts`, no percentile captured, no total to show, a day that cannot be read | "0 closed" for a count that was never captured, and a line without its fallback |
| `useReportNotes.test.ts` | One cache entry for the notes of every report |

### Survivors that stay, frontend

| Where | Why |
|---|---|
| `ReportsApi` 71, 90, 118, 160 | An answer without a unit or a note and without a reason, which the server never gives; no screen shows the text |
| `ReportNotes` 42, 63 | Save is disabled while a save runs, and a note is added to a list that was read |
| `ReportNotes` 81, 104 | From before this Story: the count and the dimmed list while the notes are read again |
| `ThenAndNowSummary` 84, 90, `summaryLines` 39, 95, `useReportNotes` 21 | A guard for a member that is there in every case we can build |
| `ThenAndNowSummary` 30, 50, 74, 87, 96, `ThroughputPanel` 74, `ReportNotes` 126 | Look only: spacing, weight, borders |
| `summaryLines` 25, "some" against "every" | Equivalent: a side with nothing finished has that reason on every percentile |

## S4, the page of all reports (2026-12-26)

| Stack | Score |
|---|---|
| Backend (Stryker.NET) | 98.51 % (66 of 67), run on d62d044ad, 6 minutes |
| Frontend (StrykerJS) | 92.10 % (338 of 367), run on ee02c97e3, 9 minutes |

Configs: `stryker.6970-S4.backend.json`, `stryker.6970-S4.frontend.json`, `vitest.stryker.mutation.ts`.

### Test this led to

| Test | What nothing noticed before |
|---|---|
| `reportAnswers.test.ts`, a type this version has no steps for | The choices could offer a report type the wizard cannot make. Seen to fail with the rule broken by hand |

### Survivors that stay

| Where | Why |
|---|---|
| `ReportSummaryType` 12 | The name in the published schema; `CommittedGraphQlSchemaTest` proves it and was not in the run |
| `ReportsApi` 114, 142, 184 | An answer without a unit or a note and without a reason, which the server never gives |
| `BulkResult` 40, 149, 150 | Look only; the empty name is a guard, every picked unit has one |
| `BulkResult` 136 | The words are used only for a unit nobody names, which cannot happen after a pick; `BulkResult.test.ts` proves the line |
| `BulkResult` 151 | Equivalent: a created report has a number and no other has one |
| `bulkWizardSteps` 34 | Equivalent: there is no step of the type before the first or after the last |
| `useBulkReportCreation` 49, `useBulkReportRemoval` 55 | Equivalent on this page: every list is read again instead of the lists of reports |
| `useBulkReportRemoval` 20 | Equivalent: only a removed or an already gone report has this status, and the reason sorts out the second |
| `useBulkReportRemoval` 36 | `ReportsPage.removal.test.tsx` proves the numbers sent and was not in the run |
| `useBulkReportRemoval` 45, 48 | Only picked reports are answered; no cache entry lies below the one of a report |
| `useReportCreationOptions` 16 | From before this Story |
| `reportAnswers` 124 | Equivalent: no reason reads as no code |
| `reportAnswers` 162 | Text no screen shows |
