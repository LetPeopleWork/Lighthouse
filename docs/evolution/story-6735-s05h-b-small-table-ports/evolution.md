# Story 6735 (S05h) feature B — refresh log and Access tables behind named ports

## What was delivered

Three more small tables no longer reach their callers through the generic `IRepository<X>`. Each is read and written
through a port named for its role, in the module that owns it:

| Slice | Table | Ports |
| --- | --- | --- |
| S1 | Refresh log | `IRefreshLogStore` (Work Items), with `HistoryOf` (newest first, ties by Id) and `AllOf` |
| S2 | User profiles and API-key permissions | `IUserProfileReader`, `IApiKeyPermissionStore` (Access), with their adapters in `Adapters/Persistence` |

Each table has an architecture rule that refuses a new caller of its generic repository, and a parity test on
SQLite and Postgres. The parity test shows the named reads give the same rows as before and send their condition
to the database. `RefreshLogRepository`, `UserProfileRepository` and `ApiKeyPermissionRepository` are deleted.
Behaviour is unchanged.

The start-up seeder `ApiKeyOwnerReconciliationSeeder` now reads user profiles through Access, so it joins the
listed outside types that reach Access's `Application`. It leaves that list when the seeder moves into Access.

Commits: from `6b9932407` to this record on `main`, interleaved with Epic 6474 feature B work. S1 was pushed on
2026-11-30 (`30db98f51`) and S2 the same day (`cbe21982d`); CI was green on both (the S1 Docker job failed on an
Ubuntu mirror outage and passed on the S2 run).

## Gates

- Whole-candidate review: rejected once, because the design did not record that the seeder joins the Access
  boundary list. The design now does (K6), and the review accepted. One low finding stays open (see below).
- EXAMINE: the access answers are identical (10 of 10), and the refresh answers over S1's own commits are identical
  (343 of 343). The other expectations cannot be observed through the admitted commands. The maintainer waived them
  on 2026-11-30, and the examination closed accepted.
- Full backend suite after rebasing onto Epic 6474 feature B: green (16,425 passed, 0 failed).
- Mutation: S1 87.10 %, S2 91.51 % (see `docs/feature/story-6735-s05h-b-small-table-ports/mutation/results.md`).

## Finalize checklist

| Item | Answer |
| --- | --- |
| Docs prose | N/A, because nothing a user sees, sets or reads changed. |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because the demo data is written through the same tables, and `DemoDataFactoryTest` stays green in the full suite. |
| Website assets | N/A, because no `docs/assets/` file changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | Done in this commit. ADR-270's Access row names the two new ports and `Adapters/Persistence`, and its R-A4 list grows from 5 to 6 entries with the seeder. `ARCHITECTURE.md` §4 names the Access persistence ports. No context or glossary term was added. |
| Usage-data event | N/A, because a behaviour-free persistence move gives users nothing new to use. |
| Mutation | Done, per slice: S1 87.10 %, S2 91.51 %. The frontend is N/A because no frontend file changed. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The oracle test summaries of this feature start with internal ids (for example `L7/F175:`), 23 of them, against
  the rule that comments never cite an internal reference. Removing them changes the oracle files, so it waits for
  the next change to those files.
- The parity classes run over the per-class CI time budget, as in feature A.
- The seeder tests do not pin that nothing is read or saved when there is nothing to reconcile.
- Feature B2 (the terminology table) waits for Epic 6474 feature C. Story 6735 stays Active until it ships.
