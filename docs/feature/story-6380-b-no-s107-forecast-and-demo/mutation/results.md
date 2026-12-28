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
