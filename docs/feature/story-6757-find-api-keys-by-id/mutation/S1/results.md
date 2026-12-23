# Mutation testing: Story 6757, slice S1 (keys are found by their ID)

Run 2026-12-23 at `452c48d0d`. The gate is an 80 % kill rate on each stack.

| Stack | Score | Tested | Killed | Survived | Wall clock |
| --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **91.13 %** | 124 | 113 | 11 | 4 min 23 s |
| Frontend (StrykerJS) | **100 %** | 5 | 5 | 0 | 16 s |

Configs: `stryker.6757-S1.backend.json`, `stryker.6757-S1.frontend.json`, `vitest.stryker.mutation.ts`.

## Backend

| File | Tested | Survived |
| --- | --- | --- |
| `ApiKeyService.cs` | 84 | 4 |
| `ApiKeyText.cs` | 26 | 2 |
| `ApiKey.cs` | 13 | 5 |
| `ApiKeyRepository.cs` | 1 | 0 |

Another 12 mutants did not compile and were never tested: 6 in these files (5 in `ApiKeyService.cs`, 1 in `ApiKeyText.cs`)
and 6 in `Program.cs`, which is outside the scope.

### Accepted survivors

| Where | Change | Why it stays |
| --- | --- | --- |
| `ApiKey.cs` 18, 20, 22, 24, 32 | Another default text for a property | Every stored key sets these values; the default is never read |
| `ApiKeyText.cs` 58 | The early answer for a missing text is removed | Same result: a missing text has neither form, so it is no key either way |
| `ApiKeyText.cs` 73 | `ToString` answers an empty text | Neither text shows the secret, which is the point |
| `ApiKeyService.cs` 206 | `IsValid = false` is left out | Same result: `false` is the default |
| `ApiKeyService.cs` 23 | The guard for a missing entry is removed | Older code, not changed by this slice |
| `ApiKeyService.cs` 125 | After a failed creation the permissions stay tracked | Older code, not changed by this slice |
| `ApiKeyService.cs` 296 | `Single` instead of `SingleOrDefault` when looking up the owner by subject | Older code, not changed by this slice. A real gap: no test here has a key whose owner subject no longer has a profile |

## Frontend

Only the lines this slice adds to `ApiKeysSettings.tsx` (the Key heading and its cell). Nothing survived.
