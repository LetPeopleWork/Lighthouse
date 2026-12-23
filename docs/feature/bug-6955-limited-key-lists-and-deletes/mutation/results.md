# Mutation testing: Bug 6955 (a limited key lists and deletes keys)

Run 2026-12-23 against `5784d931b`. The gate is an 80 % kill rate per stack the bug changed.

| Stack | Score | Counted | Killed | Survived | No coverage | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.2.0) | **89.53 %** | 86 | 77 | 8 | 1 | 3 m 52 s |
| Frontend | N/A, the fix changes no frontend file | | | | | |

Config: `stryker.6955.backend.json`. On the lines this fix adds: 33 counted, 31 killed, 2 survived.

| File | Killed | Survived | No coverage |
| --- | --- | --- | --- |
| `API/ApiKeyController.cs` | 42 | 3 | 1 |
| `Modules/Access/Application/CallerApiKeyRights.cs` | 13 | 2 | 0 |
| `Modules/Access/Domain/RoleInScope.cs` | 22 | 3 | 0 |

`Models/Auth/ApiKeyScopeInfo.cs` was in the scope; Stryker counted no mutant in it.

## Closed before this run

- A stored limit that is no longer valid: `CallerApiKeyRightsTest` keeps such a key hidden from a limited key.

## Accepted survivors

- **`CallerApiKeyRights` 46 and 76, lines of this fix.** Both mutants stop the class from remembering an answer within one
  request. The answers stay the same, only the same question is asked again, so no result can show it.
- **`RoleInScope` 45 and 52, older lines.** The order in which the three kinds of scope are tried. A rule is meant to fit
  only one of them, so the order should not matter.
- **`ApiKeyController` 71, 142 and 143, older lines.** The name used when a sign-in has none, and the `oid` claim as the
  fallback for a missing `sub`. This fix does not change how a caller is identified.

## Never tested

Four mutants in `RoleInScope` (lines 68 and 74, older lines) did not compile, so they are neither killed nor counted.
