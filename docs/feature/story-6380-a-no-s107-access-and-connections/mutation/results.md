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
