# Mutation testing — 6852 (a Delivery's date from one completion outlook, slice S3)

Run 2026-12-14 against `main` @ `cf5be9945` (first run) and the same commit with this pass's tests in the working
tree (kill round). Gate is 80 % kill rate on each touched stack.

| stack | before | after kill round | tested | killed | survived | no coverage | wall clock (after) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | 74.24 % | **96.97 %** | 66 | 64 | 2 | 0 | 2 m 54 s |
| Frontend | N/A | N/A | | | | | |

"Tested" counts killed, survived and no coverage; compile errors and ignored mutants are left out, as Stryker does.
The first run: 49 killed, 11 survived, 6 no coverage.

Frontend N/A: S3 changed no frontend source. The one frontend change in the S3 commit range was a Sonar fix that only
replaced type aliases of `number` with `number`; it changes no emitted JavaScript, so no mutant could differ.

Config: `stryker.6852.backend.json`, one run over the six files. It passed `check-stryker-config.py` before both runs;
coverage analysis `perTest`. The kill round re-ran the whole scope rather than a narrowed one, because the full run
takes under three minutes. The filter lists test classes only. It includes `DeliveryDateFromCompletionOutlookTest`,
the S3 acceptance oracle: it runs on the in-process harness and starts no host, and the config check accepted it.

## Backend

| file | killed before | survived before | no coverage before | killed after | survived after |
| --- | --- | --- | --- | --- | --- |
| Modules/Forecasting/Contracts/CompletionOutlook.cs | 9 | 3 | 6 | 18 | 0 |
| Modules/Forecasting/Contracts/ForecastRow.cs | 4 | 3 | 0 | 7 | 0 |
| Modules/Forecasting/Contracts/NoForecastReason.cs | 0 | 0 | 0 | 0 | 0 |
| Modules/Promises/Application/DeliveryContents.cs | 1 | 0 | 0 | 1 | 0 |
| Modules/Promises/Domain/DeliveryCompletionForecast.cs | 14 | 2 | 0 | 15 | 1 |
| Modules/Promises/Domain/DeliveryMetrics.cs | 21 | 3 | 0 | 23 | 1 |

`NoForecastReason.cs` holds only records with positional properties and a private constructor; Stryker makes no
mutant there.

### Closed by this pass

- `CompletionOutlookTest` (new): a forecast without rows is refused, names the `rows` parameter and points to
  `NothingLeft` and `NoForecast` (lines 24 to 26, no coverage before); an outlook without a forecast and without a
  reason is refused and says why (lines 39 to 41, no coverage before); forecasts of different rows, and outlooks
  without a forecast for different reasons, are different outlooks (lines 97 and 114, `&&` to `||` in `Equals`: the
  laws test compares outlooks only for equality, which the mutant answers yes for every pair).
- `ForecastRowTest` (new): rows of the same Team and runs for different items are different rows (line 22, the
  three `&&` to `||` mutants of `Equals`).
- `DeliveryCompletionForecastTest` (new row): one Team's rows from two forecast runs that name different exclusions
  join their summaries with `; ` in Feature order, whatever order the Delivery hands the Features in. It kills the
  separator mutant (`DeliveryCompletionForecast.cs` line 77) and `OrderBy` to `OrderByDescending` in
  `ForecastOutlook.Combine` (`CompletionOutlook.cs` line 91): the rows are a hash set, so the order by item is what
  makes the join stable.
- `DeliveryMetricsTest` (new): a percentile that more runs must reach than finished is beyond the horizon and carries
  the horizon's years (line 130, the object initializer removed); a Feature without any Work Items is left out of the
  breakdown (line 107, `> 0` to `>= 0`).

Each new test was seen failing on its mutant: the kill-round report lists it under `killedBy` for each mutant above.

### Accepted survivors

- `DeliveryCompletionForecast.cs` line 77, `summaries.Count == 0 ? null : …` to always `string.Join`: with no
  summaries the carrier then holds `""` instead of `null`. Equivalent: the only reader is `AggregatedWhenForecast`,
  which drops blank summaries (`IsNullOrWhiteSpace`) before it joins its own, and itself answers `null` when none is
  left. `Build_BucketWhoseRowsExcludeNothing_LeavesTheExcludedSummaryUnset` passes either way for that reason.
- `DeliveryMetrics.cs` line 67, `DayZeroMarker`'s `{ 0, 0 }` to an empty histogram: both hold no run, so the marker
  reads `NoAnswer` instead of day 0. Equivalent: `ExpectedDateFrom` reads `Day ?? 0`, so both give today, and neither
  is beyond the horizon; `FilterApplied` and `ExcludedSummary` are the defaults in both.

### Not mutated

None: all six S3 files were mutated whole.
