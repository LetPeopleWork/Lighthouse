# Mutation testing: Story 6380, part A

Backend only; no frontend file changes in part A. One run per slice, on its frozen code, in a copy of the committed state. Gate: 80 % kill rate.

## A1: the tracker sign-in factory and the forecast run plan

Run 2026-12-27 at `85adada0d`, config `stryker.6380-a1.backend.json`, 5 fast test classes, 4 min 27 s.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `ForecastRunPlan.cs` | 17 | 2 | 2 |
| `WorkTrackingAuthStrategyFactory.cs` | 1 | 1 | 0 |
| **All** | **18 (85.7 %)** | **3** | **2** |

**Accepted:**

- `ForecastRunPlan`, the early answer when no Feature waits for another: without it the longer way gives the same rows. It only saves time.
- `ForecastRunPlan`, the empty text for a Team without a name: a stored Team always has a name.
- `WorkTrackingAuthStrategyFactory`, the check for a blank key: this slice does not touch the line, and without it the next line refuses a blank key too, with
  another exception.

## A2: managing API keys and checking a key

Run 2026-12-27 at `9b3115bb3`, config `stryker.6380-a2.backend.json`, 14 fast test classes, 3 min 35 s.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `ApiKeyManagement.cs` | 33 | 2 | 5 |
| `ApiKeyCheck.cs` | 20 | 1 | 8 |
| `ApiKeyOwner.cs` | 27 | 0 | 0 |
| **All** | **80 (96.4 %)** | **3** | **13** |

**Accepted, all in lines that moved unchanged:**

- `ApiKeyManagement`, the check for a missing entry: without it the next line fails on the same missing entry, with another exception.
- `ApiKeyManagement`, forgetting the permission rows after a failed create: the test for a refused save runs this code and passes without it, so forgetting the
  key is enough there. Setting the ids back matters only when the commit itself fails and the database layer tries again. No test covers that case.
- `ApiKeyCheck`, `IsValid = false` in the refusal: it is the default value.

**Compile errors, never tested by the run:** the largest group is the question to the limit on slow checks. Leaving it out by hand made three rows of
`SlowKeyChecksAreLimitedTest` fail before the split. The others are the choice between "too many attempts" and "refused", two method bodies, the unit a number
names, and the scopes of a listed key.
