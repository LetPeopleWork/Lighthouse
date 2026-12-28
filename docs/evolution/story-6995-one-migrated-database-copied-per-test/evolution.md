# Story 6995: one migrated database, copied per test

ADO Story 6995. Delivered 2026-12-28 in five slices on the nwdes route.

## What was delivered

- **One Postgres server for the whole test run.** It starts when the first test asks for it and stops after the last one.
- **One database built by the migrations, on SQLite and on Postgres, and a copy of it for each test.** Before, every test built its own.
  The web host tests start from the same copy; they no longer build the schema from the model.
- **One general upgrade test** takes a filled installation of release 26.7.11.4 over release 26.11.28.7 to the newest version, on both databases. It
  replaces 23 test methods of shipped migrations; `upgrade-test-design.md` in the feature folder names each one with what replaces it.
- **240 minutes of data freshness on every new installation.** A new Postgres installation started at 300. Stored values stay as they are.
- **Four rules** keep it that way: who may start a Postgres server, who may migrate, which web host test may build from the model, and a reminder
  to extend the upgrade test when a migration changes stored data.

## Numbers

| What | Before | After |
|---|---|---|
| Container tests on this machine | 185 s (one server, S2) | 54 to 99 s (S3) |
| Container tests in CI, summed | 1,086 s, 317 tests (run 52131958339) | 125 s, 298 tests (run 52362056883) |
| CI step "Test Backend" | 17 min 54 s (same run) | 10 min 56 s (same run) |
| Full backend run on this machine | not measured | 10 min 9 s, 20,688 passed |
| Mutation score | | 100 % (12 of 12) |

The two CI runs are one day apart and neither contains live tracker tests. Other Stories changed tests in between, so not every second of the CI step
is due to this Story.

## Found on the way

- The full run found two tests that S4 had broken: their set-up relied on a deleted database being created again without a word.
- Four classes shared one database between tests that write to it. Each test has its own now.
- Three examine commands ended with exit 0 although tests had failed. They now return the result of the test run.
- An old upgrade test was the only proof that moved items reach the upgrade notes. A unit test proves it now.
- The examination found that the reminder check missed a migration that changes a column (`AlterColumn`). It is on the list now.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M13 hold; the whole-candidate review checked each one. The maintainer waived one gap of the examination: no command names the two skipped tests, which need the password of an old backup. M9 narrowed M6: only the listed upgrade tests were deleted. |
| Docs prose | N/A for users: `docs/settings/refresh.md` said 240 already. For developers: the test-writing skill, `atdd-infrastructure-policy.md`, `ci-learnings.md`, ADR-074, ADR-279 and the architecture brief are updated. |
| Screenshots | N/A, because no screen changes. |
| Demo data | N/A, because no feature is added. |
| Website assets | N/A, because no asset changes. |
| Clients (CLI, MCP) | N/A, because no route and no DTO changes. |
| Context map, `ARCHITECTURE.md` | N/A, because no context, term or edge changes. |
| Usage-data event | N/A, because there is nothing new to use. |
| Expensive tests in the area | They are the subject. The four most expensive classes copy; the fifth, `ConnectionDefaultsUpgradeMigrationTests`, is replaced by the general upgrade test. |
| Mutation | Backend 100 %, frontend N/A because no frontend file changes. See `mutation/results.md` in the feature folder. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The reminder does not see SQL in a helper outside `Up`, or a new required column with a default.
- Three examine commands ignore an unknown argument and run in full.
- `HealthCheckTestHost` and `MigrationsAppliedHealthCheckTest` still migrate; a copy could serve one of their cases.
- The container classes repeat small helpers, most of them older than this Story.
- Splitting the CI step by what a test needs is part of Story 6993.
- Nothing was run on Windows.
