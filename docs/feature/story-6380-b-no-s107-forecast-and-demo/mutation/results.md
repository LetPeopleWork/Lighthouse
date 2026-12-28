# Mutation testing: Story 6380, part B

Backend only; no frontend file changes in part B. One run per slice, on its frozen code, in a copy of the committed state. Gate: 80 % kill rate.

## B1: which mappings write back, and the value of a field

Run 2026-12-28 at `61b1a8492`, config `stryker.6380-b1.backend.json`, 3 fast test classes, 3 min 13 s.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `WriteBackTriggerService.cs` | 38 | 0 | 2 |
| `WriteBackValueCalculator.cs` | 24 | 1 | 11 |
| **All** | **62 (98.4 %)** | **1** | **13** |

**Accepted:** the text of the exception for a source that is no forecast. Only forecast sources reach that line.

**Compile errors, never tested by the run:** four of them are the table from a source to its percentile. Four of its eight sources (70 % and 95 %, completion
and start) had no test at all, so a mix-up would have written a wrong date unseen. They have a row each now; swapping 70 and 95 by hand fails all four.
They came after this run, in tests only; the two classes are the same since.
The other nine change code that can never compile: an update without its required fields (2), a value read only when it was found (2), a method
or a guard without its body (2) and a pattern turned round (3). The lines they sit in are run by the rows on the risk, the start dates and the dates
beyond the horizon.

## B2: the forecast service and its parts

Run 2026-12-28 at `dd2fff2e7`, config `stryker.6380-b2.backend.json`, 13 fast test classes, about 9 min. The commits after it change tests and documents only.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `ForecastService.cs` | 11 | 0 | 0 |
| `ForecastInputGatherer.cs` | 7 | 0 | 0 |
| `HowManySimulation.cs` | 9, two of them by timeout (a loop that counts down) | 0 | 0 |
| `SimulationRuns.cs` | 40 | 3 | 8 |
| **All** | **67 (95.7 %)** | **3** | **8** |

An earlier run tested the undivided service by mistake (the copy was still on `61b1a8492`) and gave the same 67 of 70 with the same three left over.
So the split lost no protection.

**Accepted, all three make no difference to an answer (read from the code):** the days written down latest first instead of earliest first, for starts and for
completions, because a forecast sorts its days when it is read; and the early return for a round without work, which only saves empty runs.

**Compile errors, never tested by the run:** the flags of the throughput on a forecast (3), the starts of an item the run could not forecast (2), a start at
the grain of a leaf unit (1) and two methods without their body. All of these lines are pinned by rows of `ForecastServiceTest` and
`ForecastServiceStartDayTest`, among them `AFeatureTheRunCannotForecast_HasItsStartDistributionsCleared`.

## B3: the demo's blocked history

Run 2026-12-28 at `a6c98b9a2`, config `stryker.6380-b3.backend.json`, 3 fast test classes, 4 min 17 s.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `DemoBlockedHistory.cs` | 25 | 3 | 1 |
| `DemoBlockedHistoryBackfillHandler.cs` | 17 | 0 | 5 |
| **All** | **42 (93.3 %)** | **3** | **6** |

**Two real gaps, older than the split, closed after this run:** no test reached the return for a demo unit without a blocked item, nor the return after
the count of today was corrected. Each has a row in `DemoBlockedHistoryBackfillHandlerTests` now, and taking the return out by hand fails it. The run was
not repeated, so the score above does not count them.

**Accepted:** a spell that starts exactly at the start of its item, `<` or `<=`: both set the same moment.

**Compile errors, never tested by the run:** four of them are the check that a unit is a demo unit. Two rows cover it now (the demo option beside others,
and another option switched on), shown by hand with `All` instead of `Any` and without the check on the option's name; without the check on its value an
older row fails. The other two are a count turned into a sum and that check without its body, which cannot compile.

## B5: the refinement view

One run on 2026-12-28 at `d7e391b97` with `stryker.6380-b5.backend.json` (7 test classes without a web host, 4 min 25 s).

| File | Caught | Ignored |
|---|---|---|
| `RefinementViewQuery.cs` | 8 of 8 | 2 |
| `SizingLogQuery.cs` | 10 of 10 | 1 |
| **All** | **18 of 18 (100 %)** | **3** |

One gap was found by reading the code before the run and closed with a row: a unit that refines and gets no connection has no view.
