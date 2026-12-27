# Story 6995: container tests copy one migrated database

ADO Story #6995, tagged Continuous Improvement, no parent Epic. Size: M. Behaviour-free; test code only.

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | A database a test copies is built by running the migrations, not from the model. Enforcing the migrations matters. | 2026-12-27 |
| M2 | There is one SQLite template, not two. `TestDatabaseTemplate` is built by the migrations, and every test that copies a template uses it, the fast tests included. The `EnsureCreated` build of the template goes away. | 2026-12-27 |
| M3 | A last, separate slice looks at the tests with a web host that delete their copy of the template and rebuild the database from the model. They keep the copy, unless a test rebuilds on purpose. | 2026-12-27 |

## DISCUSS (2026-12-27)

### Who and why

A developer waits less for the slowest group of backend tests, and no check is lost.

### What is true today

Measured in CI run 52131958339 (2026-12-27).

| Fact | Story (2026-12-26) | Today |
|---|---|---|
| Tests in classes that start a Postgres container | 317 | 291, in 47 classes |
| Their summed time | 779 s | 1,061 s |
| Classes that share one container inside the class | – | 35 (263 tests, 949 s) |
| Classes that start a container of their own | – | 12 (28 tests, 112 s) |
| CI step "Test Backend" | – | 17 min 54 s |

The counts differ from the Story because this one takes every test of such a class, by class name.

- `SharedPostgresContainer` gives each test a new, empty database. The migrations then run in it for each test.
- `PostgresContainerSharingGuardTest` names the 12 classes with a container of their own: 7 hold a single Postgres
  test, 5 need a server of their own.
- `TestDatabaseTemplate` is built with `EnsureCreated`. `TestWebApplicationFactory` and `ServicePortHarness` copy it.
- That template differs from a migrated SQLite database: 22 columns have no default value, and the old tables `Teams`
  and `Portfolios` are missing. Other columns, indexes and foreign keys are the same. Compared with a local migrated
  development database at the newest migration.

- About 65 files (250 tests, 84 s) with a web host call `EnsureCreated`. `WorkItemEstimateApiIntegrationTest` deletes the
  copied template and rebuilds from the model; the other files are not read yet.
- About 360 tests without a web host build an in-memory database from the model in 14 to 35 ms each. They stay as they are.

### Promises

| # | Promise | Status |
|---|---|---|
| P1 | The same tests, by name, run before and after, and all are green. | Confirmed (Story) |
| P2 | Each test has a database nobody else writes to. | Confirmed (Story) |
| P3 | Tests about migrations or start-up still migrate by themselves. | Confirmed (Story) |
| P4 | Tests that stop, restart or change the settings of the server keep a container of their own. | Confirmed (Story) |
| P5 | Every copied database comes from the migrations (M1, M2). | Confirmed |
| P6 | A changed migration never meets a template from an earlier build, also when the model stays the same. Today's file name carries a hash of the model only. | Proposed |
| P7 | No production code changes. | Confirmed (Story) |

### Slices (proposed; DESIGN settles them)

| Slice | What it delivers | Depends on |
|---|---|---|
| S1 | One SQLite template, built by the migrations, for every test that copies one | – |
| S2 | Store tests on Postgres copy one migrated database instead of migrating | S1 |
| S3 | One Postgres container for the whole run; the guard names only the classes that need their own | S2 |
| S4 | Tests with a web host keep their copy of the template (M3) | S1 |

### Questions for DESIGN

- Which fast tests change their result on a migrated template (column defaults, the two old tables, the migration history table)?
- What does the first build of the template cost the fast loop, and how often is it built?
- Postgres copies a database only while nobody is connected to it. How is that kept true under parallel tests?
- Many databases on one server mean many open connection pools. What keeps them under the connection limit?
- Which classes truly test migrations or start-up? File names are not enough; read each one.

### Proof

The same tests by name before and after; summed time and the time of the CI step before and after. The Story's estimate
(157 store tests from 345 s to about 60 s) is kept as an estimate, not a promise.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | N/A, because no action, page or data is added. |
| Lighthouse-Clients CLI / MCP | N/A, because no API route or DTO changes. |
| Website marketing surface | N/A, because users see nothing. |
| Context map | N/A, because only test code changes: no context, term, event or UI surface. |
