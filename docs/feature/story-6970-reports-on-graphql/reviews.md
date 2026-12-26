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

## S3, the notes of a report (2026-12-26, backend half, commits a9adec0c0 to e3f754b98)

The reviewer (haiku) found no blocker, no major and three minor points. The host checked every point against the code:

| Point | Result |
|---|---|
| No test notices when two fields of one request each read the profile | Confirmed. `ReportCallerRightsTest` proves the one read, and was seen to fail without it. It also proves that a request nobody was named for fails and never counts as anonymous |
| No test notices when "who asks" is judged before "is the note there" | Refuted. `ReportNoteChangeScenarios`, "a note that is gone is found missing before anything else is judged", asks with somebody nobody can name |
| REST and GraphQL each resolve who writes; the day of a note is mapped twice | Known. Both ask `ReportNoteCallers.Of`, which holds the rule; the rest is the shape of each adapter, and the REST side goes with the REST addresses |

Not verified by the reviewer: fields that run in parallel on a real database.

### S3, frontend half (commits f0eaf4a2e, 3df9bb5f7, 9f60343d7)

The reviewer (haiku) found no blocker, no major and four minor points. The host checked every point against the code:

| Point | Result |
|---|---|
| A list of notes read just before a save and answered just after it hides the new note until the next read | True, and it was so over REST. The note is saved; only the list is behind. Left for the maintainer as a bug of its own: only cancelling the read would leave a list with one note when somebody saves during the first load |
| A note deleted elsewhere reads "couldn't be deleted" on Delete, and stays listed | As before. This Story changes no words |
| No test shows a value of few Work Items and their count in one render | Refuted. The two are drawn by separate parts. `thenNowComparison.test.ts` proves the value, and `ReportView.test.tsx` proves that the summary shows the count |
| The answer's shape is no longer checked with zod | Known. The server's schema and the types generated from it take that place, as in S1 and S2 |

The host compared the whole table of moved tests with the code, the rows the reviewer did not open included.

## S4, the page of all reports (2026-12-26, commits ee4f83f69 to 1af64d6b9)

Two fresh reviewers (haiku), one per half. After the fixes each of them judged only what had changed, and accepted.

| Point, backend | Result |
|---|---|
| A run writes a log line although GraphQL should write none | Refuted. The line belongs to the run and is older than this Story; X14 |
| The words for a missing right are not in the answer | Refuted. The page says them, `reportRefusalCopy.ts` |
| Two unit checks of one request could use one database connection at once | Not so today: each has a scope of its own. Nothing guarded it, and with shared services the whole request fails. `AccessChecksOfOneRequestTest` proves it now, and was seen to fail |
| `RightsOf` fetched by hand without a reason | The reason is stated |
| Four notes: a failed lookup is shared by the fields that asked, the place of the deprecation test, one mock set-up, names on an allow-list | Stay |

| Point, frontend | Result |
|---|---|
| No page test proved that Export PDF is disabled with nothing picked, and says why | Confirmed; the test is back |
| A report whose unit has no name was listed with a blank one, where REST counted it as a bad answer | Confirmed, fixed in 4e11c20d0 with a test |
