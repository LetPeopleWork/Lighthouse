# Mutation testing: Story 6870 C (embed tokens and the start-up setting)

Run 2026-12-24 on frozen code. The gate is 80 %.

| Stack | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|
| Backend (Stryker.NET), the two moved classes | **81.25 %** | 32 | 26 | 2 | 4 | 2 m 42 s |
| Frontend | N/A, because no frontend file changed | | | | | |

Config: `stryker.6870-c.backend.json`. The score counts the uncovered mutants as not killed.

| File | Killed | Survived | No coverage |
|---|---|---|---|
| `EmbedSessionTokenRepository.cs` (moved) | 22 | 0 | 4 |
| `EveryoneSignedInSeeder.cs` (moved) | 4 | 2 | 0 |
| `EmbedSessionTokenService.cs` (comments and one `using` changed) | 37 | 10 | 24 |

## Accepted

- **`EmbedSessionTokenRepository`, 4 uncovered**: storing a new token and finding one by its id or by its nonce. No selected class
  calls them. The journey test through the web API does, and it is left out because it starts a host.
- **`EveryoneSignedInSeeder`, 2 survived**: the log line.

## Outside the score

`EmbedSessionTokenService` was in the run, but this feature changed no statement in it, only comments. With it the score is
61.17 % (63 of 103). Its unit tests leave much of the redeeming and collecting to the journey and race tests, which the filter
leaves out. That was so before this feature and is worth a small improvement item: test those paths at the service.

## Not mutated

- `AccessModule` and `Program.cs`: registration only. The start-up order test pins the seeder's turn.
