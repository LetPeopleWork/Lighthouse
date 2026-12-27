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

## A3: showing the health of connections, checking one, keeping them fresh

Run 2026-12-27 at `452675dd3`, config `stryker.6380-a3.backend.json`, 5 fast test classes, 2 min 37 s.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `ConnectionHealthCheck.cs` | 22 | 2 | 1 |
| `ConnectionHealthQuery.cs` | 9 | 1 | 1 |
| `StaleConnectionHealthPass.cs` | 5 | 2 | 1 |
| **All** | **36 (87.8 %)** | **5** | **3** |

**Closed after the run, by hand:** a stop in the middle of a check must log no warning. No test ran that line, before the split either.
`StaleConnectionHealthPassTest` now has a row for it, and it fails when the line is taken out.

**Accepted:**

- `ConnectionHealthCheck`, two checks for a missing connection: the next line fails on it too, with another exception.
- `ConnectionHealthQuery`, the sentence that asks for a new sign-in: `ChangedAddressSignsOutTest` checks it word for word; the class was not part of this run.
- `StaleConnectionHealthPass`, the check for a stop at the head of the loop: without it the next claim ends on the same stop, and nothing is asked or logged.

## A4: signing in with OAuth, the stored sign-in and the fresh token

Run 2026-12-27 at `03d0b6429`, config `stryker.6380-a4.backend.json`, 4 fast test classes, 2 min 50 s. The tests were split by class
after the run (`OAuthServiceTest` into three files, same rows); the production code did not change.

| File | Killed | Not caught | Compile error |
|---|---|---|---|
| `OAuthSignIn.cs` | 4 | 0 | 0 |
| `OAuthCallbackAddress.cs` | 12 | 2 | 0 |
| `StoredOAuthGrant.cs` | 11 | 1 | 0 |
| `FreshOAuthToken.cs` | 22 (1 by timeout) | 3 | 4 |
| `SignInConnections.cs` | 3 | 0 | 0 |
| **All** | **52 (89.7 %)** | **6** | **4** |

**Accepted:**

- Five times the wording of an exception. The tests check which exception comes, not its sentence.
- `StoredOAuthGrant`, the early return when nothing is stored: `RenewingAndEndingASignInTest` proves it and fails without it. It is an
  acceptance test on in-process SQLite and not part of this run.
