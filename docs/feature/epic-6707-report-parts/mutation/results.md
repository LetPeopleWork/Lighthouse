# Mutation testing: 6707 (choose what a report shows)

The gate is 80 % per stack. Each slice has its own run on the files it changed.

## S1, choose the numbers of each section (Story 6956, 2026-12-26)

First runs against `main` @ `4d8226844`; the kill rounds ran on the same production code plus the tests below.

| Stack | Run | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|---|
| Backend (Stryker.NET 5.2.0) | First, 15 files | 91.00 % | 289 | 263 | 19 | 7 | 15 m 28 s |
| Backend | After the kill round | **92.04 %** | 289 | 266 | 16 | 7 | 6 m 53 s |
| Frontend (StrykerJS 10.2.0) | First, 20 files | 93.41 % | 1002 | 936 | 62 | 4 | 38 m 52 s |
| Frontend | After the kill round | **94.51 %** | 1002 | 947 | 53 | 2 | 5 m 26 s |

On the lines S1 changed (`git diff -U0 beff3ed18 HEAD`):

| Stack | First run | After the kill round |
|---|---|---|
| Backend | 98.73 % (78 of 79) | 100 % (79 of 79) |
| Frontend | 91.09 % (327 of 359) | 93.59 % (336 of 359) |

How to read the second rows:

- **Backend.** The kill round covered three files with a smaller filter, so the row is the first run plus the three mutants
  the round killed. The round's own score is 91.60 % (109 of 119). In it seven mutants of `ReportSections.cs` look open,
  only because the smaller filter leaves out the two `ReportSections…` acceptance classes. The first run killed all 48.
- **Frontend.** Stryker printed 94.71 %. One of those kills was a test that ran out of time under load, on the width of the
  summary's box. Another was a row for `resolvedThenDays`, taken out again because only tests call that function. Both
  are counted here as survivors.
- Stryker.NET could not compile 32 mutants of `ReportSections.cs` (patterns and switches). They were not tested and count
  for nothing.

Configs: `stryker.6707-S1.backend.json`, `stryker.6707-S1.frontend.json`, the two `stryker.6707-S1.kill-round.*.json` and
`vitest.stryker.mutation.ts`.

### Closed by this pass

| Test | What nothing noticed before |
|---|---|
| `UsageDataEventShapesTests`, a section off the list beside one on it | An event with one good and one unknown section was let through. The row replaces the one with only an unknown section |
| `ReportCommandsTest`, a name as long as a name may be | A name of exactly the longest length would have been refused |
| `UsageDataControllerTests` (already there, now in the filter) | A level's place outside its limits |
| `ThenAndNowSummary.test.tsx` | A warning icon and a line under every report without a warning; a header that breaks for a report without Cycle Time |
| `reportTypes.test.ts`, `templatesForOwnersOf` | For several units, a metric only one kind of unit offers would have gone missing |
| `sectionsDraft.test.ts`, `offeredNumbersOf` | An older browser tab: a number without a word shown as a nameless box, a later metric that breaks the wizard |

Not from a mutant, but from the slice review: `ReportSectionsTest` now checks settings and numbers stored in a shape this
version cannot read. They stay until somebody changes the numbers of that section; then the new numbers take their place
and a setting beside them stays. Three deliberate breaks of `ReportSections.cs`, one for each of these, turned it red.

### Survivors that stay, on lines of S1

| Where | Why |
|---|---|
| `SectionRow` (10), `MetricNumbersChoice` 55, `ThenAndNowSummary` 64 to 70 (5), `CycleTimePanel` 29, `ThroughputPanel` 83 (2) | Spacing, layout, colour and weight |
| `sectionsDraft` 43, 98, 106 | Equivalent: the filler word is no metric and no number, so it is dropped before anybody sees it |
| `reportPanelRegistry` 94 | Equivalent: a title is only asked for a metric that has a panel |

### Survivors that stay, from before S1

| Where | Why |
|---|---|
| `ReportCommands` 139 (2) | Equivalent: a Now of another length than Then is refused, so both sides are the same number |
| `ReportQueries` 186, `ThenAndNowTemplate` 100 to 201 (5) | Wording of a log entry and of exceptions |
| `UsageDataEventShapes` 150 | A level on place 100 exactly. No organisation has one |
| `PostHogUsageDataPublisher` (14) | Default key, registration, address checks. S1 changed one mutant here and it is killed. The host tests under `Integration/UsageData` send through this class; the filter leaves them out, so whether they kill these is not measured |
| `ThenAndNowSummary` 32, 49, 96 (3), 109, 118 | Layout, and an empty line where there is nothing to say |
| `reportPanelRegistry` 55 | A word the type does not allow; it does not compile |
| `summaryLines` 26 | The percentiles of one side are missing for the same reason, never for different ones |
| `thenAndNowDraft` (9) | Guards whose other path ends in the same answer, and a side only `then` can have |
| `thenAndNowDraft` 198 | Dead code: no screen calls `resolvedThenDays`, only its tests do. It can go, with them |
| `reportRefusalCopy` 98, 171, 213 | Equivalent: nothing is no day and no known code |
| `reportRefusalCopy` 99 (2), 103 (2) | **Open gap:** no test reads the sentences for a refusal without a kept day or without a length |
| `usageDataReporter` 130, 134 | **Open gap:** no report or reporter test notices when the reporter says wrongly whether an event went. A report opened before consent arrives could then be counted wrongly |
| `reportAnswers` 126 and 164, `reportRefusalFailure` 61, `useBulkReportCreation` 54 | An empty code, text no screen shows, and reading more lists again than needed |
