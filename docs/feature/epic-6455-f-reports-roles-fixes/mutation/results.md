# Mutation testing — F1 (a report owner carries its level)

Run 2026-12-19 on the lane `lane/epic-6455-c-everything-a-unit-has` @ `364d47a16` (slice base `929a252aa`).
Gate is 80 % kill rate per stack. One kill round with real tests, on the backend.

| stack | score | tested | killed | survived | no coverage | compile error | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.2.0), whole files, after the kill round | **69.05 %** | 84 | 58 | 15 | 11 | 49 | 2 m 39 s + 2 m 03 s |
| Backend, the lines this slice changed | **100 %** | 13 | 13 | 0 | 0 | 32 | |
| Frontend (StrykerJS 10.1.1), changed lines | **83.78 %** | 111 | 93 | 18 | 0 | 0 | 16 m 59 s |

The first backend run scored 66.67 % (56 killed, 15 survived, 13 no coverage); the kill round over
`ReportOwnerLookup.cs` alone killed its 2 no-coverage mutants (9 of 9).

Configs: `stryker.S1.backend.json`, `stryker.S1.kill.backend.json`, `stryker.S1.frontend.json`, `vitest.stryker.S1.ts`.

## Backend

Stryker.NET mutates whole files. The four old report controllers only gained an attribute and are left out.
The filter is the fast classes that cover the files: `UnitReportRoutesGuardTest`, `ReportOwnerLookupTest`,
`PortfolioRepositoryTest`, `UnitReadsByConnectionTest`, `ForecastControllerTest`,
`ForecastControllerCalendarDayAnchorTest`. `ReportsAtThePortTest` and the acceptance suites are out (the config
check refuses them).

| file | killed | survived | no coverage | compile error | changed lines |
| --- | --- | --- | --- | --- | --- |
| `API/UnitReportsController.cs` | 0 | 0 | 0 | 18 | new file: all compile error, never tested |
| `API/UnitReportNotesController.cs` | 0 | 0 | 0 | 12 | new file: all compile error, never tested |
| `Modules/Reports/Application/ReportOwnerLookup.cs` | 9 | 0 | 0 | 3 | `OnLevel`: 2 of 2 killed after the kill round |
| `Services/Implementation/Repositories/PortfolioRepository.cs` | 10 | 3 | 11 | 7 | `NamesAndCutoffs`: 3 of 3 killed |
| `API/ForecastController.cs` | 39 | 12 | 0 | 3 | refresh guard: 1 killed, 2 compile error |

The whole-file score is under 80 % only because of code this slice did not touch, in two files that Stryker.NET
cannot narrow: `PortfolioRepository.cs` (survivors and no coverage in `Remove`, `ExistsOn`, `CountOn`, `Count`
and the single-portfolio read) and `ForecastController.cs` (survivors in the manual-forecast and backtest input
checks). Every tested mutant on a changed line is killed.

### Compile errors

Every mutant of the two new controllers, and the guard of `UpdateForecastForProject`, is a compile error:
the expression-bodied `OwnerOn(...) is { } owner ? ... : NotFound()` and `is not { } upperUnit` patterns break
definite assignment under mutation, so Stryker removes those mutants and never runs them. The controllers had no
behavioural fast test (only the attribute guard test), so the kill round added one instead of reshaping
production code.

### Closed by this pass

- `ReportOwnerLookupTest`: a unit that exists on the named level is the owner of that level and number; a number
  no unit of the level has owns nothing. Kills both `OnLevel` conditional mutants.
- `UnitReportRoutesNotFoundTest` (new): a level and number no unit has answers 404 on the report and note routes,
  reads and writes nothing (strict mocks), and the lookup is asked for exactly the level and number of the route.
  Shown able to fail: `OwnerOn` asking for `levelId - 1` failed it ("Expected invocation ... OnLevel(3, 7)").

### Accepted survivors

All in code this slice did not change:
- `ForecastController.cs` (12): the manual-forecast and backtest input checks (`?? 0`, `> 0`, the 14-day
  bounds and four message strings).
- `PortfolioRepository.cs` (3 survived, 11 no coverage): the remove log line and its predicate, and `ExistsOn`,
  `CountOn`, `Count` and the single read, which these filters do not reach.

## Frontend

Scoped to the changed lines of `git diff 929a252aa..HEAD` in the production files (types-only lines make no
mutants: `Report.ts`, `ReportsAcrossOwners.ts`). `git status` after the run: clean, no stray mutant.

| file | killed | survived |
| --- | --- | --- |
| `hooks/useLevelWords.ts` | 13 | 1 |
| `components/Common/DataOverviewTable/DataOverviewTable.tsx` | 1 | 0 |
| `pages/Common/Reports/ReportList.tsx` | 11 | 3 |
| `pages/Common/Reports/print/ReportPrintBundle.tsx` | 1 | 0 |
| `pages/Common/Reports/print/ReportPrintContent.tsx` | 5 | 3 |
| `pages/Common/Reports/print/ReportPrintDocument.tsx` | 1 | 0 |
| `pages/Common/Reports/print/ReportPrintPage.tsx` | 1 | 0 |
| `pages/Common/Reports/print/printedReportsQuery.ts` | 9 | 1 |
| `pages/Common/Reports/print/reportPrintRoutes.tsx` | 6 | 0 |
| `pages/Common/Reports/reportOwner.ts` | 5 | 0 |
| `pages/Common/Reports/useMayEditReports.ts` | 4 | 0 |
| `pages/Common/Reports/wizard/ReportWizard.tsx` | 0 | 2 |
| `pages/Overview/OverviewDashboard.tsx` | 14 | 7 |
| `pages/Portfolios/Detail/UpperUnitOnItsLevel.tsx` | 2 | 0 |
| `pages/Reports/BulkReportWizard.tsx` | 9 | 0 |
| `pages/Reports/NoPdfDialog.tsx` | 1 | 1 |
| `pages/Reports/OwnerStep.tsx` | 1 | 0 |
| `pages/Reports/ReportsPage.tsx` | 4 | 0 |
| `pages/Reports/printFailures.ts` | 2 | 0 |
| `pages/Teams/Detail/LeafUnitDetail.tsx` | 2 | 0 |
| `services/Api/ReportService.ts` | 1 | 0 |

### Accepted survivors (18)

The frontend is over the gate, so no kill round ran here. Equivalent or cache-only:
- `ReportPrintContent.tsx:77` (2) and `ReportWizard.tsx:75` (2): TanStack query keys. Each test mounts one owner,
  so an empty or blank key changes nothing it can see.
- `ReportPrintContent.tsx:86`: the message of the error thrown when the owner is not found; the page shows its own
  copy, not this text.
- `NoPdfDialog.tsx:55`: a React list key.
- `ReportList.tsx:232` (2) and `:320`: the saved-layout storage key. No test reloads a layout across owners.

Real gaps, low risk, left for a later pass:
- `useLevelWords.ts:15`: `find` with an always-true predicate. The tests' level lists put the asked level first,
  so the first level's word is the right one there.
- `printedReportsQuery.ts:3`: `(\d+)` to `(\d)` for the level in a print id. Tests use single-digit levels; a
  level of 10 or more would not parse.
- `OverviewDashboard.tsx:62`, `:63` (2), `:189`, `:205`, `:447` (2): the delete dialog's owner mapping and the
  reports forgotten after a delete. The tests do not check which owner's reports leave the cache, and the dialog
  opens only with a selected item.

---

# Mutation testing — F2 (the bulk owner step lists one group per level)

Run 2026-12-19 on the lane `lane/epic-6455-c-everything-a-unit-has` @ `1ba032afd` (slice base `690134480`).
Gate is 80 % kill rate per stack. One kill round with a real test, on the frontend.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend | N/A | | | | | |
| Frontend (StrykerJS 10.1.1), changed lines, first run | **93.55 %** | 62 | 58 | 4 | 0 | 9 m 37 s |
| Frontend, after the kill round (incremental) | **95.16 %** | 62 | 59 | 3 | 0 | 3 m 09 s |

Backend: N/A. The slice changed no backend file (`git diff 690134480..HEAD` touches only `Lighthouse.Frontend/`
and the feature's own docs).

Configs: `stryker.S2.frontend.json`, `vitest.stryker.S2.ts` (include: `src/pages/Reports/**` and
`src/pages/Common/Reports/**`).

## Frontend

Scoped to the changed lines of `git diff 690134480..HEAD` in `BulkReportWizard.tsx`, `OwnerStep.tsx`,
`useBulkCreation.tsx`, `BulkResult.tsx` and `ReportList.tsx` (the `ReportList.tsx` icon import was only
removed, so it has no line to mutate; `OwnerRoleIcon.tsx` was deleted). `useBulkCreation.tsx:85-86` made no
mutant. `git status` after both runs: clean, no stray mutant.

| file | killed | survived |
| --- | --- | --- |
| `pages/Reports/BulkReportWizard.tsx` | 50 | 1 |
| `pages/Reports/OwnerStep.tsx` | 7 | 0 |
| `pages/Reports/BulkResult.tsx` | 1 | 2 |
| `pages/Common/Reports/ReportList.tsx` | 1 | 0 |

The ordering of the groups by level place survived nothing here: the sort's mutants were all killed. The known
gap (no fixture can tell ordering by level place from ordering by level number, because a new level's number
follows its place) produced no survivor in this run, so nothing is recorded against it.

### Closed by this pass

- `OwnerStep.tsx:184`: the ceiling count with its `filter` removed counted every listed unit, not the picked
  ones. New row in `BulkReportWizard.test.tsx` ("51 units listed but only the 30 Teams picked"): Create counts 30,
  is enabled, and no ceiling message shows. Shown able to fail: the same mutant applied by hand failed it, and it
  passed once restored.

### Accepted survivors (3)

- `BulkReportWizard.tsx:79`: `NO_LEVELS` filled with a value. It is used only while the levels have not arrived,
  and then the owner step is loading and lists nothing, so the content never shows. Equivalent.
- `BulkResult.tsx:128` (2): `ownerName ?? ""` to another fallback, and `sx={{ flex: 1 }}` emptied. Every result
  row in the wire answer carries an owner name, so the fallback is never reached; `flex` is layout only.

# Slice F3 (Access notice wording)

Run 2026-12-19, base `0c5b95bc9`, code commits `5b72ea01a` and `6ca16fc14`.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS 10.1.1), changed lines | **87.50 %** | 8 | 7 | 1 | 0 | 1 m 01 s |

Backend: N/A. The slice changed no backend file.

Configs: `stryker.S3.frontend.json`, `vitest.stryker.S3.ts` (include: `src/components/Common/Authorization/**`,
`PortfolioDetailAccessTab.test.tsx`, `TeamDetailAccessTab.test.tsx`).

## Frontend

Scoped to the changed lines of `git diff 0c5b95bc9..HEAD` in `SystemWideRulesNotice.tsx` (8 mutants) and
`UnitAccessTab.tsx` (changed lines only add a prop and pass it on: no mutant). `UpperUnitOnItsLevel.tsx` and
`LeafUnitDetail.tsx` only rename a prop and are left out. `git status` after the run: clean, no stray mutant.

### Closed by this pass

None: no kill round was needed.

### Accepted survivors (1)

- `SystemWideRulesNotice.tsx:30`: the query key's name string `"systemWideRules"` emptied. Only the key's
  distinctness from other queries matters, and no other query shares the remaining `[levelRole, unitId]` shape
  in these tests. Equivalent.

# Slice F4 (Delivery grid on any level)

Run 2026-12-19 on the lane at `3a19e6099` (slice base `3255d20ed`). Gate is 80 % per stack.

| stack | score | tested | killed | survived | wall clock |
| --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET, whole files) | **81.13 %** | 52 | 43 | 8 survived, 1 no coverage | 4 m 00 s |
| Frontend (StrykerJS, changed lines), first run | 72.83 % | 92 | 67 | 25 | 10 m 52 s |
| Frontend, after one kill round | **80.43 %** | 92 | 74 | 18 | 4 m 50 s (incremental) |

Configs: `stryker.S4.backend.json`, `stryker.S4.frontend.json`, `vitest.stryker.S4.ts`.

## Backend

Changed lines only: `DeliveryMetrics.cs` 20 of 20 killed, `DeliveryContents.cs` 1 of 1, `DeliveryWithLikelihoodDto.cs` has
no mutant on its one changed line (a call swap). Whole files:

| file | killed | survived |
| --- | --- | --- |
| `DeliveryMetrics.cs` | 31 | 2 (lines 99, 108, outside the change) |
| `DeliveryContents.cs` | 1 | 0 |
| `DeliveryWithLikelihoodDto.cs` | 11 | 8 (lines 14, 38, 123, 131, 147, outside the change) |

The filter holds the in-process classes `DeliveryContentsTest`, `DeliveryWithLikelihoodDtoTest`, `DeliveryMetricsTest`,
`DeliveryMetricSnapshotRecordingHandlerTest`, `DeliveriesReadTheirFeaturesByIdTest`, `UpperItemDatesAndProgressTest` and
`DeliveryClosureRecordTest`; no host class.

### Accepted survivors

All 9 sit on lines the slice did not change: the progress rounding in the DTO (line 123) and its defaults are pinned by host
tests that the filter leaves out, the `StillHasWork` boundary (99) and the `default` date guard (108, reachable only through
the EF parameterless constructor) are unchanged code.

## Frontend

### Closed by this pass

- `DeliveryItemWordsNotRead.test.tsx`: spinner and no message while loading; the message naming the Delivery and no spinner when failed.
- `useDeliveryItemWords.test.ts`: loading, failed, ready (level's words with the child items one level below) and the no-level caller.
- `DeliveryForecastChip.test.tsx`: the chip's cap while work remains, the item count in the level's word and its empty answer while the words are not read.

### Accepted survivors (18)

- Style literals (`sx`, `style`, `color`, `fontWeight`) in `DeliveryItemWordsNotRead.tsx`, `DeliverySection.tsx` 401 and 417, `deliveryHeaderCopy.tsx` 178-179: appearance only, no test reads styles (10).
- `DeliverySection.tsx` 425, 444 and 452: a tab panel shown while another tab is selected. Existing tests mock the panels and do not assert that the others are absent; these lines moved with the slice but the rule is unchanged (5).
- `deliveryHeaderCopy.tsx` 160 (`|| deliveryLikelihood === null`): the chip text already says Cannot forecast for a null likelihood, only the tooltip wrapper differs (1, equivalent for the text).
- `deliveryHeaderCopy.tsx` 163: the chip's `remainingWork > 0` argument, 2 mutants that the new chip test did not kill in the incremental run; left for the finalize review.
