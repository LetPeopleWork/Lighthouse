# Mutation testing — Story 6395 S13 feature A

## A1 (S1) — the forecast logic of an item moves to ItemForecast; Feature delegates

Run 2026-12-05 against `54864fa0b` (A1 craft, refactor and slice review; slice base `43de20191`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A1 changes no frontend file.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A1 | `stryker.6395-a1.backend.json` | 87.10 % | 86 | 81 | 5 | 7 | about 3 min |

The filter selects `ItemForecastTest` and the Feature test classes under `Tests/Models`; it leaves out
`Tests.Acceptance`, `API.Integration` and the live-connector categories. Stryker.NET mutates whole files.

| file | killed | survived | no coverage | compile error |
| --- | --- | --- | --- | --- |
| `Modules/Forecasting/Domain/ItemForecast.cs` (new) | 37 | 1 | 0 | 0 |
| `Models/Feature.cs` | 44 | 4 | 7 | 9 |

**Changed lines.** `ItemForecast.cs` is new: 37 of 38 killed (97.4 %). The one survivor, line 59
`work.Sum(unit => unit.RemainingWorkItems) <= 0` mutated to `Max`, is equivalent: remaining work counts are never
negative, so the sum is at most 0 exactly when the largest count is. In `Feature.cs` the delegates the slice wrote
carry no survivor; every survivor and uncovered mutant is on a line the slice did not change (blame: the constructor
at 38, `CreatedDate ?? StartedDate` at 159, `ClearFeatureWork` and `ReplaceDependsOnReferences` at 275-287, the
size-guess conditions at 86 and 92).

No kill round: no survivor sits on a changed line apart from the equivalent one.

## A2 (S2) — the forecast reader and store ports and the store adapter, beside the navigation

Run 2026-12-05 against `7ff535fbf` (A2 craft, refactor, oracle fix and slice review; slice base `5216dd71d`'s parent
`a1ac55f6d` line). Per-slice run, config `stryker.6395-a2.backend.json`: 44 mutants tested, 64.15 % whole files.
The filter selects `ItemForecastReaderRelationalTest`, `ItemForecastTest` and `ForecastConfirmationRepositoryRelationalTest`.

| file | killed | survived | no coverage | compile error |
| --- | --- | --- | --- | --- |
| `Modules/Forecasting/Adapters/Persistence/ItemForecastStore.cs` (new) | 5 | 1 | 9 | 7 |
| `Models/Forecast/ItemForecast.cs` (moved, namespace only) | 29 | 9 | 0 | 0 |

**Changed lines.**
- `ItemForecastStore.ForecastsOf` (the reader): 5 killed, 1 survivor, line 15, the early return for an empty id list.
  It is equivalent: without it the query runs over no ids and the answer is the same empty map. The string mutant at
  line 59 is the message of a branch no enum value reaches.
- `ItemForecastStore.ConfirmForecastsAsOf` (lines 29-34, 9 no coverage): the interim copy of
  `FeatureRepository.ConfirmForecastsAsOf`, which nothing calls until A4 moves the callers and its relational test to
  the store. **Obligation for A4:** the A4 run mutates it with its moved test in the filter.
- `ItemForecast.cs` changed only its namespace in this slice; A1's run (37 of 38 killed) holds for its logic. The 9
  survivors here appear because this filter leaves out the Feature forecast tests, which still kill them through the
  delegates. **Obligation for A5:** when A5 deletes Feature's forecast members and their tests, `ItemForecastTest` must
  first kill these mutants itself: line 56 (`Sum` to `Max`, equivalent), line 63 (the team look-up of a completion row:
  null-coalescing and `FirstOrDefault` to `First`), line 68 (`> 0` to `>= 0` on remaining work), the statements at 83
  and 95, and line 106 (`TeamId ?? Team?.Id`).

## A3 (S3) — the API reads an item's forecast through the port

Run 2026-12-05 against `f3c150984` (A3 craft `9635161e9`, refactor `2371be07f`), config `stryker.6395-a3.backend.json`:
17 changed production files, the touched test classes in the filter; 880 mutants tested, 59.91 % whole files (the
controllers carry many lines S3 did not touch). **On the lines S3 changed:** 24 killed, 11 survived, 2 no coverage,
12 compile errors.

- 9 survivors and the 2 no-coverage mutants sit on lines S3 changed only by adding the forecast argument: the object
  initialisers of `new FeatureDto(...)` in the Features, Portfolio-metrics, Team-metrics and Team-feature-size
  controllers, and `f.Portfolios.Any` to `All` beside them. They are older gaps in those controllers' tests, not
  behaviour S3 wrote; left for the slices that touch those test classes (the move-tests-down rule).
- 2 survivors on lines S3 wrote: `Feature.WhenWorkBeginsAccordingTo` (`StartedDate ?? CreatedDate` swapped) and the
  temporary `FeatureForecastWindow.EndFor` overload for a Delivery's completion forecasts (`Max` to `Min`). A
  follow-up run (`stryker.6395-a3b.backend.json`, the two files with their own test classes: 49 mutants, 78.95 %)
  showed the first still surviving and the second not covered by its own tests. Both are killed by `54a988984` (a
  Feature in flight with both dates reports the started date; several forecasts read as far as the one that finishes
  last). Line 163's block removal is killed by `FeatureWhenWorkBeginsTest`.
