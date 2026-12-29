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
