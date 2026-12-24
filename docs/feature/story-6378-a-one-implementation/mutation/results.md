# Mutation testing: Story 6378, part A

Backend only; no frontend file changes in part A. One run per slice, on its frozen code. Gate: 80 % kill rate on new code, and no
surviving or uncovered mutant added in moved code.

## A1: cache by level and id

Run 2026-12-24 at `26c9ed926`, config `stryker.6378-a1.backend.json`, 2 min 27 s.

| File | Tested | Killed | Survived | Compile error |
|---|---|---|---|---|
| `MetricsCache.cs` | 8 | 2 | 6 | 3 |
| `MetricsCacheKey.cs` | 2 | 2 | 0 | 0 |
| `UnitMetricsCaches.cs` | 2 | 2 | 0 | 0 |
| **All** | **12** | **6 (50 %)** | **6** | **3** |

**Accepted survivors, all six:** the statement and the text of the three debug log lines in `MetricsCache` (lines 15, 19 and 30). No user
or caller sees them, and a test on log wording would only repeat the code. Without them the score is 6 of 6.

**Never tested, three compile errors:** the bodies of `GetOrCalculate` and of its cache hit, and the negated hit check. `UnitMetricsCachesTest`
covers what they stand for: it fails when nothing is remembered and when a remembered answer is not returned.

**Not mutated:** `BaseMetricsService`, `TeamMetricsService` and `UpperUnitMetricsService` only got other constructor parameters and other
names at the call to the cache. Their rules move in A2 to A5 and are mutated there.
