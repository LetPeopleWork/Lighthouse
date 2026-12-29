# Mutation testing — 6964 (Forecasting moves to GraphQL)

One run per slice, on the files the slice changed. The gate is 80 % on each stack.

## S1: the manual and the new item forecast (2026-12-29)

### Backend: 87.14 %

70 mutants in 14 files: 60 killed, 1 timeout, 7 survived, 2 without coverage. Run time 5 m 45 s.

The filter takes `Tests.Acceptance.ForecastingOverGraphQl` along: it asks the schema in process, with no web host, and is the only test of the
two fields of a unit.

**Closed after the run.** Three mutants, each made by hand and seen red against the new tests; Stryker was not run again.

| Mutant | Test |
|---|---|
| `LeafUnitAsked.cs:18`, `:25`: a unit that is gone is no longer refused, or without a message | `LeafUnitAskedTest` |
| `ManualForecast.cs:15`: with nothing asked, the answer claims a filter was applied | `ManualForecastsTest`, which had compared the answer with itself |

**Left for S2.** Six in `ForecastController.cs:131-149`: the boundaries and the sentences of the refusals of a backtest. S1 did not change them. S2 moves
them into `Application`, and its tests hold every boundary and sentence.

### Frontend: 87.56 %

394 mutants in 17 files: 345 killed, 49 survived. The first run scored 78.17 % (308 killed), under the gate; one round of tests closed the gaps:
the format of the calendar fields, an answer without a forecast, removing a chosen type, the filter that is sent, an emptied input, a half
typed day, the summary of what the filter left out, and the limits of the target day.

The mutation config raises the time limit of a test to 30 seconds. Stryker's first run starts cold, and 5 seconds failed on a busy machine.

**Accepted survivors**

| Mutants | Why |
|---|---|
| Spacing and grid values in `ManualForecaster`, `NewItemForecaster`, `FeatureSelection`, `DayPicker`, `RemainingItemsInput`, `TargetDatePicker` | Looks only |
| `ManualForecaster` `:88-93`, `:109`, `:140`, `FeatureSelection` `:57`, `:83`: defaults and optional callbacks | The only page that uses the form always gives them. Making them required would remove these mutants |
| `useForecastRun:42`, `useManualForecast:68`, `FeatureSelection:56` | Equivalent, or as good as: a constant in a list of dependencies, a reporter that stays the same while the page is open, a choice that is never empty |
| `ManualForecaster:103`, `RemainingItemsInput:42`, `FeatureSelection:63`, `:70`, `DayPicker:24`, `NewItemForecaster:117` | Lower case of one word, how an emptied field is drawn, the focus after a choice, an empty row, the clear button's default, a loading look the form never uses |

## S2: the backtest and the reality check (2026-12-29)

### Backend: 95.65 %

69 mutants in 11 files: 66 killed, 3 survived. 32 more did not compile and were never tested; most are the null and refusal branches of the
two fields of a unit, which the approved tests of the slice cover. Run time 8 m 44 s.

**Accepted survivors**, all equivalent

| Mutant | Why |
|---|---|
| `BacktestPeriods.cs:44` | The value it assigns is the default |
| `ForecastRealityCheckService.cs:81` | The list is sorted afterwards, so the end it is added to does not matter |
| `ForecastRealityCheckService.cs:136` | Only for cells that were filtered out before |

### Frontend: 81.09 %

677 mutants in 24 files: 549 killed, 128 survived. The last run took 6 m 15 s and tested 110 of them again.

| Run | Score | What changed before it |
|---|---|---|
| 1 | 72.42 % (562 killed, 208 survived, 6 without coverage) | It still counted `BacktestResultDisplay.tsx`, which the slice only moved |
| 2 | 77.63 % (524 killed, 148 survived, 3 without coverage) | Tests for the answers of both reads and the conditions of the tables; the moved file no longer counts |
| 3 | 81.09 % | Tests for the forecast page; 16 old results of the word tables, which run 2 had only reused, were tested again |

A first attempt over all files, the moved ones included, was stopped after 385 of 1,185 mutants.

The round found one defect, older than this Story: a late failed settings request of the previous unit switched the forecast filter off for the
current one.

**Accepted survivors**

| Mutants | Why |
|---|---|
| Spacing, sizes, colours and positions in the tables and dialogs of the reality check, `BacktestForecaster`, `HistoricalWindowPicker`, `BacktestThroughputChart` | Looks only |
| `useBacktest:41`, `:73`, `:99`, `:100`, `useRealityCheck:30`, `:37`, `useManualForecast:62` | Equivalent: a start value that is replaced at once, a check that a later one repeats, a constant in a list of dependencies |
| `RealityCheckLevelRow:64` | The server says that a level was not evaluated exactly when no run was, and then the share is already empty |
| `BacktestThroughputChart:30`, `RealityCheckWindowBadge:33` | They draw an empty box |
| `TeamForecastView:41`, `:63` | The page always has a unit |

## S3: asking for a new forecast (2026-12-29)

### Backend: 97.67 %

43 mutants in 5 files: 42 killed, 1 survived. 23 more did not compile and were never tested. Run time 7 m.

`BacktestPeriods` is measured again, because its own test class was deleted: the tests over GraphQL kill the same mutants. The survivor is the one
accepted in S2 (`BacktestPeriods.cs:44`, the value it assigns is the default).

### Frontend: 100 %

10 mutants in 3 files, all killed. The first run scored 84.62 % (11 of 13). Its two survivors are gone: one was an option that no caller used, now
removed, and the other is caught by a new check that saving the System WIP asks for no forecast.
