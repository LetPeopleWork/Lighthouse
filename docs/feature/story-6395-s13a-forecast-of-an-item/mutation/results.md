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

## A-final — the feature's lasting logic, one narrow run

Run 2026-12-06 against `b89b034c3` (code frozen), config `stryker.6395-a-final.backend.json`: the files with lasting
logic the feature added or changed, whole-file entries (Stryker.NET ignores line spans), perTest coverage, the unit
and relational classes of the area in the filter, `Tests.Acceptance`, `API.Integration`, `Integration.Containers`
and the live-connector categories left out. Scores below are on the lines changed since `7ff535fbf`, read off
`mutation-report.json`; compile-error and ignored mutants are not counted.

| run | files | whole-file score | wall clock |
| --- | --- | --- | --- |
| 1 | all nine | 52.03 % (old code in `ForecastService`, `Delivery`; filter missed the Feature* tests) | 13 min 57 s |
| 2 | `ItemForecast`, `DeliveryCompletionForecast`, `Delivery`, broader filter (`Tests.Models`, `Tests.Modules.Promises`) | 93.20 % | 5 min 32 s |
| 3 | `Delivery` after the kill round | 93.66 % | 8 min 51 s |

| file (changed lines) | killed | survived / no coverage | score |
| --- | --- | --- | --- |
| `ItemForecast.cs` | 17 | 0 | 100 % (whole file 45 of 46) |
| `ForecastService.cs` | 6 | 0 | 100 % |
| `ForecastUpdater.cs` | 3 | 0 | 100 % |
| `ItemForecastStore.cs` | 9 | 1 survivor, 1 no coverage | 81.8 % |
| `Delivery.cs` (after the kill round) | 3 | 0 | 100 % |
| `FeatureDependencyRendering.cs` | 0 | 1 survivor | 0 % (equivalent) |
| `DependencyFacts.cs`, `DependencyDecision.cs`, `DeliveryCompletionForecast.cs` | no mutant on a changed line that compiled and ran | | n/a |
| total | 38 | 3 | 92.7 % (100 % without the equivalent mutants) |

**Kill round** (`41a018e10`): two real survivors on changed lines in `Delivery.cs`, each killed by a new test in
`DeliveryJointForecastTest` that was watched failing against its mutant by hand: line 69 `Order()` to
`OrderDescending()` (names of unforecast teams come out in order), line 617 `All()` to `Any()` (one Feature on too
little history makes the Delivery report insufficient data). Run 3 shows both killed.

**Equivalent survivors, on changed lines.**
- `ItemForecastStore.cs` line 71, `beingReplaced.Clear()`: a test that saves twice after a replacement passes with
  and without the line (watched), so the call is not observable.
- `ItemForecastStore.cs` line 45, the empty-id early return of `ForecastsToReplace`: the query over no ids returns
  the same empty map.
- `FeatureDependencyRendering.cs` line 65, `ConfigureAwait(false)` to `true`: no synchronisation context exists.

**Survivors on lines this feature did not change** (not counted): the early return in `ForecastsOf` (line 17, empty
list gives the same map), `<` to `<=` in `ConfirmForecastsAsOf` (lines 32 and 36: a row stamped exactly at the
confirmation time is set to the same value), the unreachable message at line 123; log statements and `Count < 1` in
`ForecastService` (72, 78, 105, 114, 412) and the `LogError` text in `ForecastUpdater` (316); `Delivery.cs` 605, 650
and 657-661; `DeliveryCompletionForecast.cs` line 66; `FeatureDependencyRendering.cs` 45, 59, 61, 77, 82.

**Obligation from A2 (store): met.** `ConfirmForecastsAsOf` (lines 29-38) was mutated with
`ForecastConfirmationRepositoryRelationalTest` in the filter. Nothing is uncovered; the only survivors are the two
equivalent `<` to `<=` mutants.

**Obligation from A2 (ItemForecastTest): met.** Mapped from `7ff535fbf` to today with git, every mutant is killed:
- old line 63 is line 97: `FirstOrDefault` to `First` and the equality are killed. The `forecast.Team ??` half
  no longer exists, because the Team navigation is gone.
- old line 68 is line 102: both `> 0` mutants killed.
- old line 83 is line 117 (`completionRows.Clear()`) and old line 95 is line 129 (`startRows.Clear()`): killed.
- old line 106 (`Team?.Id ?? TeamId`) no longer exists; `IsRowOfTeam` is now `forecast.TeamId == teamId`
  (line 155), its equality mutant is killed.
- old line 56 (`Sum` to `Max`), now line 90, is killed too; A1 judged it equivalent. The one `ItemForecast.cs`
  survivor left is the same mutation at line 34 (`LikelihoodOn`), where remaining work counts are never negative.
