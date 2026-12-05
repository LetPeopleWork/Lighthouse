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
