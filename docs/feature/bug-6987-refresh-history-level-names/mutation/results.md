# Mutation run: Refresh History names units by their level

Run once, at the end, on the rebased candidate (maintainer decision D3). Limit: 80 % per stack.

## Frontend

`stryker.6987.frontend.json`, 295 mutants, 33 tests.

| File | Score of the run |
|---|---|
| `refreshHistoryDataset.ts` | 100.00 % |
| `refreshHistoryFigures.ts` | 95.60 % |
| `refreshHistoryUnits.ts` | 95.00 % |
| `RefreshHistorySection.tsx` | 67.67 % |
| `RefreshHistoryChart.tsx` | 65.22 % |
| **All** | **80.68 %** (238 of 295) |

One survivor was a real gap: a renamed unit must read the name of its newest refresh. The new test in
`refreshHistoryUnits.test.ts` fails when that rule is broken by hand and passes again once restored. With that mutant
counted as killed the score is **81.02 %** (239 of 295); Stryker was not run again for it.

Left as they are:

- Most of the survivors in the two components are layout (`sx`, margins) and what the chart library is handed (axis
  ids, sides, series labels). The library draws nothing measurable in jsdom; the bars, axes and captions were read in a
  real browser during the user check.
- The rest change nothing a reader sees: the console text of a failed request, the starting values before the first
  answer, an empty line where there is no "as of" date, and guards for a unit without refreshes. The units are listed
  from the refreshes themselves, so a listed unit always has one.

## Backend

`stryker.6987.backend.json`, whole files, 33 mutants counted: 30 killed, 2 survived, 1 not covered, **90.91 %**.

The first run scored 68.29 % (28 of 41). Two things changed after it:

- Eight survivors were log lines. The config now leaves `LogDebug` and `LogInformation` out of the count, as most
  earlier configs do. It names the two calls rather than `*Log*`, which would also hide methods of this service such as
  `GetRefreshLogs`.
- An older gap was closed: nothing proved that pruning old refreshes is saved. `RefreshLogServiceTest` now asks for the
  second save, and both mutants on it are killed.

Left as they are:

- `RefreshLogService` 60: the stored level is always set from the row's kind, so asking the kind instead gives the same
  answer.
- `RefreshLogDto` 21: the starting value of the name, always replaced by the real one.
- `RefreshLogService` 95, not covered: the branch for a kind of refresh that does not exist.
