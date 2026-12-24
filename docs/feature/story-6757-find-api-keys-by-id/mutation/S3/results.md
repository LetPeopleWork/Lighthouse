# Mutation testing: Story 6757, slice S3 (slow checks of old keys are limited)

Run 2026-12-24 on the code of `d36123d3b`. The gate is an 80 % kill rate on each stack.

| Stack | Score | Tested | Killed | Survived | Wall clock |
| --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **83.73 %** | 166 | 139 | 27 | 5 min 22 s |

Config: `stryker.6757-S3.backend.json`. Frontend: N/A, because S3 changes no frontend file.

| File | Tested | Survived |
| --- | --- | --- |
| `SlowKeyCheckLimit.cs` | 24 | 0 |
| `ApiKeyValidationResult.cs` | 1 | 0 |
| `ApiKeyService.cs` | 89 | 3 |
| `ApiKey.cs` | 18 | 5 |
| `ApiKeyAuthenticationHandler.cs` | 34 | 19 |

Another 18 mutants did not compile and were never tested.

## Accepted survivors

- `ApiKeyAuthenticationHandler.cs`, lines S3 added: 42 (text of the warning) and 68 (text of the failure, which nobody is shown,
  because the request already ended with 429). That a warning is written, and that the key is not in it, is tested.
- `ApiKeyAuthenticationHandler.cs`, older lines: 60, 61, 73 and 74 are log lines and failure texts; 77 to 88 only choose which log
  line a successful sign-in writes. No answer to a caller depends on them.
- `ApiKeyService.cs` 26, 128 and 211, and `ApiKey.cs` 18, 20, 22, 24 and 32: known since S1, reasons in `../S1/results.md`.
