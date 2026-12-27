# Story 6380 (S07d), part A: four services in Access, Tracker connections and Forecasting no longer silence the rule on constructor parameters

Delivered 2026-12-27 in one nwdes feature with four slices. Decisions, splits and the plan of part B:
`docs/feature/story-6380-s07d-no-s107-on-services/feature-delta.md`. **The Story is not finished: part B (five services) is open.**

## What changed

Behaviour-free: no route, answer, stored row or log text changed. Log sources follow the new class names.

| Slice | Before | Now |
|---|---|---|
| A1 | `WorkTrackingAuthStrategyFactory` and `ForecastRunPlan` silenced the rule | Neither does. The plan works its arrays out itself |
| A2 | `ApiKeyService` | `ApiKeyManagement`, `ApiKeyCheck`, and `ApiKeyOwner` for the rule both share |
| A3 | `ConnectionHealthService` | `ConnectionHealthQuery`, `ConnectionHealthCheck`, `StaleConnectionHealthPass` |
| A4 | `OAuthService` | `OAuthSignIn`, `OAuthCallbackAddress`, `StoredOAuthGrant`, `FreshOAuthToken` |

The list of files that silence the rule went from 18 to 13: five services for part B and eight API files, which are not part of this Story.

## What the tests now prove that they did not before

- A key finds its owner by profile when the owner cannot be found otherwise.
- A stop of the application in the middle of a connection check logs no warning about that connection.
- Two requests that need a new token at the same moment share one renewal; a stopped renewal leaves the sign-in valid; a renewal asks the
  directory the connection belongs to; disconnecting a connection that was never signed in ends quietly.
- A changed sign-in state is refused because of its signature. The old rows sent unreadable text and passed without that check.

## Evidence

- Full gates per slice on the pushed commit, CI green for each push.
- Mutation per slice: `docs/feature/story-6380-a-no-s107-access-and-connections/mutation/results.md`.
- One whole-candidate review and one source-blind examination: the `runs/` folder and `handoff.json`. Both accepted.
- Answers before and after are identical where a command compares them: 147 forecasts, 403 of the refresh, 12 of the platform, 10 of access.
  Connection health, OAuth and the use of API keys were examined on the new build only. That no parameters are bundled cannot be seen from
  outside (E10, advisory); the review confirmed it.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1: part A is one feature with four slices; part B is open. M2: `ConnectionHealthService` is split here. No type of part A keeps a suppression of S107; the factory and the run plan needed no split for that. M3 and M4 belong to part B. M5: the suppression of S6960 on `ConnectionHealthController` stays; `OAuthController` got one too, because it now asks two ports; the maintainer has not seen that one yet. D1 to D5 followed. |
| Docs prose | N/A, because nothing a user reads or does changed. |
| Screenshots | N/A, because no page changed. |
| Demo data | N/A, because nothing new is shown. |
| Website assets | N/A, because no asset changed. |
| Clients (CLI, MCP) | N/A, because no route and no answer changed. |
| Context map, `ARCHITECTURE.md` | ADR-270, ADR-007, ADR-010, ADR-011, ADR-184, `brief.md` and `c4-diagrams.md` name the new classes. No context, term, event or edge between contexts is new. |
| Usage-data event | N/A, decided at DEVOPS: nothing a user can do changes. |
| Expensive tests in the area | See the table below. |
| Mutation | Per slice, at least 87 % on the new classes; what was not caught is listed with its reason. |
| Release notes | N/A; written at /release. |

**Slow tests of part A**

| Class | Outcome |
|---|---|
| `Slice17ClientVotesWithAnApiKeyTest`, `Slice09ClientNeedWithAnApiKeyTest` | Stay for now: their subject is Refinement and no slice touched them |
| `AccessTableStoresParityOnBothProvidersTests` | 14 to 8 container runs; the transaction and what the databases can answer differently stay |
| `Slice08HealthThatChecksItselfTest` (23 rows, one host) | Gone: 18 rows at the port, 5 proven elsewhere |
| `OAuthControllerIntegrationTest`, `OAuthCallbackCsrfIntegrationTest`, `OAuthProviderAbstractionIntegrationTest` | Gone: one wire contract on one host, the rest on the controller and at the port |
| `OAuthCredentialReadsParityOnBothProvidersTests` | 14 to 6 container runs: how tokens are stored stays |

## Knowingly left open

- No test notices when `FreshOAuthToken` is registered for the whole application instead of per scope. The reason stands at the registration.
- Two scopes that renew the same token at the same moment each ask the provider, as before.
- The logs name the new classes as their source. A log filter somebody set on an old class name no longer matches.
- Nothing tests a retry after a failed commit while a key is created, as before.
