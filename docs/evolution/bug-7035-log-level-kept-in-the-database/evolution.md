# Bug 7035: changing the log level writes an error, and the level is lost at the next start

Workspace: `docs/feature/bug-7035-log-level-kept-in-the-database/`. Delivered 2026-12-31 in one slice through the nwdes route, rigor
`standard` (Sonnet builds, Haiku reviews and examines).

## What shipped

- **The log level is kept in the database.** It was written into `appsettings.json` in the program folder, which is read-only in Docker and
  in the Linux standalone app. Every change logged an error there, and the level was gone after a restart.
- **A change still applies at once**, without a restart, and is still in force after one.
- **The settings no longer name a level.** A level set in `appsettings.json` or `Serilog__MinimumLevel__Default` applies as long as none is
  saved. It is saved at the first start and ignored from then on. With no level anywhere, Lighthouse runs at Warning.
- **Start-up is always logged at Information.** The desktop shell and the macOS CI job read the address from those entries.
- **A database that cannot be read or written** is reported and stops neither the start nor the change.

## Gates

| Gate | Result |
|---|---|
| Regression test | `LogLevelIsKeptInTheDatabaseTest`: 6 of 7 cases red before the correction, 7 of 7 green after it |
| Backend tests | 21,065 passed, 0 failed, on the reviewed candidate, before one test was added and before the rebase onto main |
| Frontend tests | Not run, because no frontend file changed |
| E2E | N/A, because no spec reads or sets the log level. Biome and `tsc` are clean on the changed performance helper |
| Review | Accepted in the third round. It closed: what to do was missing in an error text, unused test settings, an inexact sentence in the docs, and two classes that each decided what a valid level is |
| EXAMINE | Accepted, E1 to E6 met, on a real Lighthouse with a read-only program folder (`log-level-show`) |
| Mutation | 88.5 % after one added test, every file above 80 %, see `mutation/results.md` |
| CI | Watched on the push; the Bug is closed only when it is green |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 to D5 all followed. D1: kept in the database. D2: at once, no restart. D3: a configured level is taken over, then the database decides. D4: Warning with no level anywhere. D5: rigor `standard` |
| Docs prose | Done: `settings/logs.md`, `Installation/configuration.md` |
| Screenshots | N/A, because no page changes |
| Demo data | N/A, because the log level is not part of it |
| Website assets | N/A, because no picture changes |
| Clients (CLI, MCP) | N/A, because the clients are being retired and no route or field changes |
| Context map, `ARCHITECTURE.md` | No context, term, event or edge changed. The platform lane writes one more row of a table Organisation set-up owns; it is on the list of allowed platform writes with its reason |
| Usage-data event | N/A, because a repaired setting has nothing to count |
| Expensive tests in the area | None: the logging tests start no host |
| Mutation | Done, see Gates |
| Release notes | N/A; written at /release |

## For the release

- A Docker or AppImage installation that sets no level itself moves from Information to Warning with the update. The summary line of each
  update is then no longer in the log until the level is set to Information under Settings, System, Logs.
- The environment variable for the level only counts until a level is saved. Changing it later has no effect.

## Knowingly open

- `IFileSystemService.ReadAllText` and `WriteAllText` have no caller in the program any more. They stay because the regression test uses
  them to make the program folder refuse a write.
- No test proves that the log page shows the newest log file. That was so before.
