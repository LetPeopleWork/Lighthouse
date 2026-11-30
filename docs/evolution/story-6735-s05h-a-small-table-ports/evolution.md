# Story 6735 (S05h) feature A — small-table persistence ports

## What was delivered

Five small tables no longer reach their callers through the generic `IRepository<X>`. Each is read and written
through a port named for its role, in the module that owns it:

| Slice | Table | Ports |
| --- | --- | --- |
| S1 | Optional features | `IOptionalFeatureReader` (Organisation set-up Contracts), `IOptionalFeatureStore` |
| S2 | App settings | `IAppSettingStore` |
| S3 | Blackout periods and recurring rules | `IBlackoutPeriodStore`, `IRecurringBlackoutRuleStore` |
| S4 | OAuth credentials, plus the three Feature callers | `IOAuthCredentialReader` (Tracker integration Contracts), `IOAuthCredentialStore`; the Feature callers use `IFeatureRepository` |
| S5 | The licence | `ILicenseStore` (the overwrite on import now lives in `LicenseService`) |

Each table has an architecture rule that refuses a new caller of its generic repository, and a parity test on
SQLite and Postgres. The parity test shows the named reads give the same rows as before and send their condition
to the database. The old repository classes are deleted. Behaviour is unchanged.

Commits: the feature's own commits from `b01cfd1d6` to this record on `main` (their list:
`git log --grep "S05h\|persistence\|licensing\|organisation-setup\|tracker-integration" b01cfd1d6^..`). S1–S4 were
pushed on 2026-11-29 and S5 on 2026-11-30 (`7bfbc150d`, CI green). The final refactor, record fixes, kill-round
tests and this finalize go out in one push after it.

## Gates

- Whole-candidate review: rejected once (the licence overwrite was not driven through the service on a real
  database), fixed by an oracle case, then accepted.
- EXAMINE: every expectation was an observation gap, because the declared commands show test names and pass counts
  only. The maintainer waived E1–E6 on 2026-11-30, and the examination closed accepted.
- Full backend suite: green (16,293 passed, 0 failed).
- Mutation: 89.5 % over the feature's backend mutants (see `docs/feature/story-6735-s05h-a-small-table-ports/mutation/results.md`).

## Finalize checklist

| Item | Answer |
| --- | --- |
| Docs prose | N/A, because nothing a user sees, sets or reads changed. The ADR-045 description of the settings mechanism now names the app-setting store (`a886287f3`). |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because the demo data is written through the same tables, and `DemoDataFactoryTest` stays green in the full suite. |
| Website assets | N/A, because no `docs/assets/` file changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | Done. ADR-270 and `ARCHITECTURE.md` record that Organisation set-up opens only its Contracts (`1af928727`). ADR-270's Tracker integration edge list no longer shows `OAuthService` reaching `IRepository<T>` (this commit). No context, edge or glossary term was added. |
| Usage-data event | N/A, because a behaviour-free persistence move gives users nothing new to use. |
| Mutation | Done, at 89.5 % over the backend. The frontend is N/A because no frontend file changed. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Deferred by the maintainer (2026-11-30): the local Feature walk in `OAuthCredentialAndFeaturePortsArchUnitTest`
  does not read `typeof` or local-variable forms (production has none), and the connection-condition parity test
  has no law of its own.
- The parity test classes run over the 34 s per-class time budget in CI. `BlackoutStoresParityOnBothProvidersTests`
  took 122 s, and the OAuth, app-setting and licence classes took 38–43 s. A shared container and one reset per
  class would bring them down. The budget only warns today.
- Feature B of the Story (refresh log, user profile and API-key permission; terminology after Epic 6474 feature C)
  is held at the maintainer's word (2026-11-30).
