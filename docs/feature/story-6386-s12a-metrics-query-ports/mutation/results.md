# Mutation testing — 6386 (metrics query ports)

Gate is 80 % kill rate. Backend only; no frontend file changed (N/A, because the item is backend-only).

## S6 (chart blackout-day marking port)

Run 2026-12-15, `perTest` coverage, config `stryker.6386-s6.backend.json`.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **100.00 %** | 2 | 2 | 0 | 0 | about 1 m |

### Closed by this pass
Nothing to close: no survivors.

### Accepted survivors
None.

### Not mutated
`TeamMetricsController.cs` and `PortfolioMetricsController.cs` changed only by deleting the private helpers and calling the port; mutating those two large files would bury the change under untouched code. The calls are pinned by the two wiring rows per controller that stub the exact window.
`ChartBlackoutDays.cs` is two thin methods that forward to the existing extension methods, which are unchanged and covered by their own tests; hence only 2 mutants.

## S7 (throughput view port)

Run 2026-12-15, `perTest` coverage, config `stryker.6386-s7.backend.json`, files `ThroughputViewQuery.cs` and `ThroughputView.cs`.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **90.91 %** | 11 | 10 | 1 | 0 | about 1 m |

### Closed by this pass
Nothing to close beyond the one survivor below.

### Accepted survivors
`ThroughputView.cs` private constructor body removal (the `IsFiltered` assignment). The port and the tests pick the overload by comparing against the two named instances, so the flag is read nowhere; the mutant is equivalent for every observable answer. The flag is kept as the readable form of the view for later ports.

### Not mutated
`TeamMetricsController.cs`: the change only deletes three private methods and calls the port; see the S6 note.

## S8 (over-time history port)

Run 2026-12-15, `perTest` coverage, config `stryker.6386-s8.backend.json`, files `OverTimeHistory.cs`, `OverTimeAnswer.cs` and `OverTimeRefusalResponse.cs`.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **96.30 %** | 26 | 26 | 0 | 0 | about 1 m 30 s |

One mutant has no coverage (counted in the score).

### Accepted survivors
`OverTimeRefusalResponse.cs` line 16: the message of the `ArgumentOutOfRangeException` in the unreachable default arm of the refusal switch. The three refusals are the whole enum, and a test pins the enum to exactly those three, so the arm is reachable only when someone adds a fourth refusal without a sentence; the message text itself is not behaviour.

### Not mutated
`TeamMetricsController.cs` and `PortfolioMetricsController.cs`: the three over-time actions now only map the answer; see the S6 note.

## S9 (blocked history port)

Run 2026-12-15, `perTest` coverage, config `stryker.6386-s9.backend.json`, files `BlockedHistoryQuery.cs`, `LeafUnitBlockedHistory.cs`, `UpperUnitBlockedHistory.cs`, `BlockedReadingRule.cs`, `BlockedItemReading.cs`, `BlockedCountPoint.cs`.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, first run | 77.42 % | 30 | 24 | 6 | 0 | about 1 m |
| Backend, after the kill round | **93.55 %** | 31 | 29 | 2 | 0 | about 1 m |

### Closed by this pass
`BlockedHistoryReadingEdgesTest` pins: today's and later in-progress reads never consult the spells (four `isPast ? ... : []` guards), a past day with two spell rows takes the first, and an unknown unit kind is refused by name (the uncovered string mutant).

### Accepted survivors
`group.First()` to `FirstOrDefault()` in `LeafUnitBlockedHistory.cs` and `UpperUnitBlockedHistory.cs`: `GroupBy` never yields an empty group, so both calls return the same row. Equivalent mutants.

### Not mutated
`TeamMetricsController.cs` and `PortfolioMetricsController.cs`: the reads became calls to the port; the six wiring rows pin the day, window and unit they pass.
