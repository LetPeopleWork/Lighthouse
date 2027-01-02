# Mutation testing — 6966 part A, what changed after the slices' own runs

Run 2027-01-02 against the code of `58c61f1511`: the marked days of the Cycle Time Scatterplot, the organisation's words in the
unit settings, and a change of data freshness that another save overtakes. Gate is 80 % kill rate on each module, on both stacks.
The set-up models that became plain types have no code left to mutate.

| module | first run | after the kill round | survived or uncovered |
| --- | --- | --- | --- |
| Backend, Organisation set-up | 77.78 % (7 of 9) | **88.89 %** (8 of 9) | 1 |
| Frontend, `src/components/Common` | 64.62 % (42 of 65) | **85.19 %** (46 of 54) | 8 |
| Frontend, `src/modules/flow-metrics` | 92.00 % (23 of 25) | not repeated | 2 |
| Frontend, `src/modules/organisation` | 100 % (5 of 5) | not repeated | 0 |
| Frontend, all together | 73.68 % (70 of 95) | **88.10 %** (74 of 84) | 10 |

Configs: `stryker.6966-A-final.backend.json`, `stryker.6966-A-final.frontend.json`, `vitest.stryker.6966-A-final.mutation.ts`.
The frontend kill round mutated only `TimeBlackoutOverlay` and `CycleTimesEditor`, with their own two test files. The backend had one
mutant left to kill; it was put in by hand (1 of 3 tests failed) and taken out again (3 of 3 passed).

## Closed by this pass

- `TimeBlackoutOverlay`: a marked day before or after the axis draws no band. The old row could not fail, because its stand-in for
  the scale gave no place to a moment outside the axis, and the chart's own scale does. A day that only touches the axis
  counts as outside now; it drew a band without width before.
- `TimeBlackoutOverlay`: two checks that could never matter are gone (no days at all, which the check for no bands covers, and a
  place that is missing, which the scale never gives).
- `CycleTimesEditor`: names are compared without blanks and capitals, and a name of blanks only is no name.
- `BlackoutCalendarFields`: a range of one day is answered.

## Accepted survivors

- `SetDataFreshnessField` line 30, the message for a developer who adds an outcome without an answer.
- `TimeBlackoutOverlay` line 25, four times: which grey the hatching has in the dark theme.
- `CycleTimeScatterPlotChart` line 295: a mark on a day that is no date draws nothing.
- `CycleTimesEditor` lines 127 and 128, `FlowMetricsConfigurationComponent` line 583: widths and margins.
- `useCycleTimeScatterplot` line 102: the state of a named cycle time that was not asked for. `blackoutDaysRead` line 16: a console message.
