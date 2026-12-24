# Mutation testing: Story 6757, slice S2 (old keys are switched on first use)

Run 2026-12-24 at `11793e6e4`. The gate is an 80 % kill rate on each stack.

| Stack | Score | Tested | Killed | Survived | Wall clock |
| --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **92.79 %** | 111 | 103 | 8 | 4 min 17 s |

Config: `stryker.6757-S2.backend.json`. Frontend: N/A, because S2 changes no frontend file.

| File | Tested | Survived |
| --- | --- | --- |
| `ApiKeyService.cs` | 89 | 3 |
| `ApiKey.cs` | 18 | 5 |
| `ApiKeyRepository.cs` | 4 | 0 |

Another 5 mutants in `ApiKeyService.cs` did not compile and were never tested, and 6 in `Program.cs`, which is outside the scope.

## Accepted survivors

All eight were there after S1 and none is in code that S2 added; `../S1/results.md` gives the reason for each: `ApiKey.cs` 18, 20,
22, 24 and 32, and `ApiKeyService.cs` 23, 125 and 206. The one real gap named there (a key whose owner has no profile any more) is
closed by `ApiKeyOfAPersonWithoutAProfileTest`.
