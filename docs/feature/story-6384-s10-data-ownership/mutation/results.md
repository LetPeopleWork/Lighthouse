# Mutation testing — Story 6384 S10 feature A

Gate: 80 % on the backend lines each slice changed. The frontend is N/A for the whole feature: no slice changes a
frontend file.

## S1 (S10-1) — join tables pinned, ForecastFingerprint's Portfolio navigation removed

N/A. The slice changes only EF mapping configuration (`UsingEntity` pins and one `HasOne<Portfolio>().WithOne()`
mapping) and removes a property. Stryker.NET has no mutant for a fluent mapping call that a test would observe
other than through the model itself; the model is checked by `NoPendingModelChangesTest` on both providers and by the
slice's oracle, whose deliberate break (dropping a pin) was shown to fail it.

## S2 (S10-2) — every table has one owning context

N/A. Tests and documents only: the ownership catalogue lives in the test project. No production line changed.

## S3 (S10-3) — only the owner writes its tables

N/A. Tests only: the rule, its fixtures and the three lists live in the test project. No production line changed.

## S4 (S10-4) — no navigation into another context's entity

N/A. Tests only: the rule, its fixtures and the baseline live in the test project. No production line changed.

## S5 (S10-5) — a Team no longer reaches its Work Items; the logged count comes from ITrackedWorkItemCount

Run 2026-12-06 against `a2b4710e9` (S5 craft `47a7c05a3` + `f4b04a6d7`, slice review accepted). Per-slice run.

| run | config | score (whole files) | killed | survived | no coverage | compile error | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A5 | `stryker.6384-a5.backend.json` | 93.33 % | 28 | 2 | 0 | 3 | about 3 min |

The filter selects `TrackedWorkItemCountTest`, the S5 oracle `TeamUpdaterLogsTheTrackedItemCountTest`, and the
unit classes `Update.TeamUpdaterTest`, `Slice01SkippedEntityLogTest` and `RefreshLogKeepsTheSyncModeTest`; it leaves
out `Tests.Acceptance`. Stryker.NET mutates whole files.

| file | killed | survived | no coverage | compile error |
| --- | --- | --- | --- | --- |
| `Modules/WorkItems/Adapters/Persistence/TrackedWorkItemCount.cs` (new) | 1 | 0 | 0 | 1 |
| `Services/Implementation/BackgroundServices/Update/TeamUpdater.cs` | 27 | 2 | 0 | 2 |

**Changed lines.** Every mutant on a line the slice wrote is killed: the adapter's team filter, and the two calls in
`TeamUpdater` that now read the count through `ITrackedWorkItemCount`. The adapter's other mutant does not compile
(compile errors count as untested, not as killed).

**Survivors**, both on lines the slice did not change:

- line 109, `throw;` removed in the unreadable-secret catch (blame `276c99f7a`, 2026-08-15);
- line 125, `stopwatch.Stop();` removed in the `finally` (blame `f41455f8e`, 2026-03-27).

No kill round: no survivor sits on a changed line.
