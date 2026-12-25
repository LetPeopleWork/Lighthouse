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
