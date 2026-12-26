# Reviews of the slices

The verdicts below are early feedback per slice. The review of the whole candidate comes after the last slice.

## S1, open a report and export it as PDF (2026-12-25, commits 924a7d835 and 2e4e9e1b7)

The reviewer (haiku) answered "rejected"; the record could not be closed. The host checked every point against the code:

| Point | Result |
|---|---|
| Two new test files are not in the recorded oracle | Refuted. They belong to the refactoring and prove rules that whole screens proved before |
| Export tests for the unit's name, the terms, the fonts and the Lighthouse mark are gone | Refuted. The export draws the same content component; `ReportPrintPage.test.tsx`, `ReportPrintPage.lighthouseMark.test.tsx` and `printPageState.test.ts` prove each of them |
| "No Export PDF" for a report that is gone or too new | Refuted. The button depends on whether there is a report, not on why there is none |
| `ReportCreationType` exposes a domain type | Refuted. It names each field itself, as `ReportSummaryType` does |
| Screens use today's models and not generated types | Refuted. The design keeps the models; `ReportsApi` maps to them |
| `Creation` repeats a rule of `CalendarOf` | Refuted. Both only ask whether the unit exists |
| `NOT_ADMIN` reads as 403, REST answered 400 | Refuted. REST never sent this code as an answer of its own, only inside the rows of a change of many |
| No evidence of the runs | Host-side: 62 of 62, 3,304 of 3,304 and 5,707 of 5,707 |

Not looked at by the reviewer: running the tests, the REST code line by line. The host ran a break of `earliestStart` that no test had
noticed, and added `reportRefusalFailure.test.ts`.

## S2, create, edit and delete a report (2026-12-26, backend half, commits 9fe403f4c to 10821ece4)

The reviewer (haiku) answered "rejected". The host checked every point against the code:

| Point | Result |
|---|---|
| After an edit refused as outdated, a later change in the same request fails | Confirmed with a failing test, fixed in c98ec417c. `SeveralReportChangesInOneRequestTest` proves it. The app sends one change per request, so no user met it |
| Level 0 answers "not found" to somebody without rights | Refuted. Level 0 names no level for anybody, so the answer tells nothing. An approved test of the Epic says so |
| `earliestStart` is decided in the GraphQL and in the REST adapter | Known. Both ask `ReportRefusalCodes.NamesEarliestStart`; the REST side goes with the REST addresses |
| `NEEDS_PREMIUM` and `TOO_MANY` have no producer yet | Known, choice X4: the enum is complete from the start, S4 uses them |
| The row "may not even read" repeats "may only read" | Stays. It is approved, and it is the case with no role at all |

The host also went through the 33 tests that left `ReportsTab.createWizard.test.tsx`: each rule is proven elsewhere.

### S2, frontend half (commits 9fe403f4c to b4a4ae079)

The reviewer (haiku) found no blocker, one major and four minor points. The host checked every point against the code:

| Point | Result |
|---|---|
| `getTemplates` casts the answer, where the REST answer was parsed | Refuted. The GraphQL schema makes every member required, so the server cannot leave `minimumLengthDays` out. The cast only narrows the type and metric keys, which the server names as text |
| A refusal whose `earliestStart` is null lost the null | Confirmed, fixed in 1c7be1fbb with a test that failed first. It showed only when the unit stopped cutting off its history between the refusal and the read of the day |
| The delete row of "keeps the general words" checks a sentence the delete dialog never shows | True for that one line. The row stays: it is approved, and it also proves the error's code and that a delete is not sent twice. `ReportsTab.test.tsx` proves the dialog's own sentence |
| Three refusals of a save are no longer shown on a screen | The functions prove the sentences; the stale save proves on screen that the wizard shows what they return. The mutation run of `ReportWizard.tsx` showed one other loss, Save without a metric; that test is back |
| Names in tests | The one test named after a Team is renamed. `reportService` in the test kit goes with the last REST slice |
