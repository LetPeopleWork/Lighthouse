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

## S2, order the sections and choose the numbers of Arrivals (Story 6957, 2026-12-27)

First runs against `main` @ `6a8f5b4fc`; the kill rounds ran on the same production code.

| Stack | Run | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|---|
| Backend (Stryker.NET 5.2.0) | First, 6 files | 98.04 % | 51 | 50 | 1 | 0 | 5 m 32 s |
| Backend | After the kill round | **100 %** | 51 | 51 | 0 | 0 | 2 m 44 s |
| Frontend (StrykerJS 10.2.0) | First, 9 files | 90.22 % | 501 | 452 | 49 | 0 | 19 m 1 s |
| Frontend | After the kill round | **90.62 %** | 501 | 454 | 47 | 0 | 5 m 56 s |

On the lines S2 changed (`git diff -U0 e261a9531 HEAD`):

| Stack | First run | After the kill round |
|---|---|---|
| Backend | 87.50 % (7 of 8) | 100 % (8 of 8) |
| Frontend | 85.06 % (131 of 154) | 85.06 % (131 of 154) |

How to read the second rows:

- Each is the first run plus what the narrowed round killed: `ReportTemplatesDetails.cs` in the backend (3 of 3) and
  `sectionsDraft.ts` in the frontend (136 of 141, 96.45 %).
- 17 of the 23 open mutants on changed frontend lines are the layout of `SectionRow`, which no test in jsdom can see.
- Stryker.NET could not compile 31 mutants of `ReportSections.cs`. They were not tested and count for nothing.
  `ReportSection.cs`, `OfferedSection.cs` and `ReportSectionDetails.cs` had no mutant to test.

Configs: `stryker.6707-S2.backend.json`, `stryker.6707-S2.frontend.json`, the two `stryker.6707-S2.kill-round.*.json` and
`vitest.stryker.mutation.ts`.

### Closed by this pass

| Test | What nothing noticed before |
|---|---|
| `ReportChangesOverGraphQlTest` (already there, now in the kill round's filter) | A listed metric that nothing offers must be answered with empty lists, not fail the whole read. No new test |
| `sectionsDraft.test.ts`, `everyShownMetricHasANumber` | A metric offering only numbers an older browser tab has no word for would have asked for a number nobody can tick, and blocked the report. Arrivals was the metric without numbers that covered this until S2 |

### Survivors that stay, on lines of S2

| Where | Why |
|---|---|
| `SectionRow` (17) | The grid, the column width, the place of the buttons and the order on a narrow screen. Styling; it is checked by eye against the approved sketch, not by a test |
| `MoveButtons` 40 | Differs only for a list that applies a move later than the press. Both lists that use the buttons apply it at once |
| `MoveButtons` 44 | Equivalent: an unchanged place has already returned one line above |
| `MoveButtons` 45 | Equivalent: both buttons exist whenever the effect runs |
| `SectionsStep` 75 | Equivalent: every direction that is not `up` moves down |
| `SectionsStep` 79 (2) | An empty, invisible group for a metric offering no number this browser has a word for. No shipped metric does that |

### Survivors that stay, from before S2

| Where | Why |
|---|---|
| `ParentSourcesList` 63 to 66, 82 to 86, 208 to 211 (13), `SectionRow` 34, 61 | Spacing, layout and colour |
| `ParentSourcesList` 133, 143 | Equivalent: the field never hands on an empty choice, and a key only has to be unique |
| `reportPanelRegistry` 63 | Equivalent: every direction that is not `lower` counts as higher |
| `reportPanelRegistry` 106 | Equivalent: a title is only asked for a metric that has a panel |
| `sectionsDraft` 43, 98, 106 | Equivalent: the filler word is no metric and no number, so it is dropped |
| `sectionsDraft` 83, 105 | A metric offering no numbers, or a section answered without settings. The server does neither: every shipped metric has numbers and it always answers them |
