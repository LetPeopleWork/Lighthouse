# Story 6995: container tests copy one migrated database

ADO Story #6995, tagged Continuous Improvement, no parent Epic. Size: M. Test code only, with one small product fix (M4).

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | A database a test copies is built by running the migrations, not from the model. Enforcing the migrations matters. | 2026-12-27 |
| M2 | There is one SQLite template, not two. `TestDatabaseTemplate` is built by the migrations, and every test that copies a template uses it, the fast tests included. The `EnsureCreated` build of the template goes away. | 2026-12-27 |
| M3 | A last, separate slice looks at the tests with a web host that delete their copy of the template and rebuild the database from the model. They keep the copy, unless a test rebuilds on purpose. | 2026-12-27 |
| M4 | The default data freshness is 240 minutes everywhere, on SQLite and on Postgres. It is fixed in this Story, without a Bug of its own. This is the answer to D1. | 2026-12-27 |
| M5 | The nine classes that are named after a migration but only check the finished schema may copy. This is the answer to D2 and makes P3 exact. | 2026-12-27 |
| M6 | No test is dropped in this Story, also where `CLAUDE.md` would allow it. This is the answer to D3. | 2026-12-27 |
| M7 | The design and its slices are approved. | 2026-12-27 |
| M8 | This Story gets one general upgrade test: a filled database of an older release is upgraded to the newest version, on SQLite and on Postgres, and the data is still there. The project keeps it up to date and extends it with each migration that changes or moves stored data. | 2026-12-28 |
| M9 | It replaces the upgrade tests of migrations that have shipped; they are deleted. This changes M6 for these tests only. Tests in the same files that check today's behaviour stay. | 2026-12-28 |
| M10 | The design in `upgrade-test-design.md` is approved: start at release 26.7.11.4, stop at 26.11.28.7, then the newest. What is lost is accepted. | 2026-12-28 |
| M11 | `DefaultSizeGuessMigrationTest` is deleted, too. | 2026-12-28 |
| M12 | A check fails when a new migration changes stored data, as a reminder to extend the upgrade test. | 2026-12-28 |
| M13 | One more loss is accepted: no check covers that a dependency field set between release 26.8.31.7 and mid-October keeps its own setting. No third stop. | 2026-12-28 |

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
| P7 | No production code changes, except the default data freshness (M4). | Confirmed (Story, M4) |
| P8 | A new installation starts at 240 minutes of data freshness on each level, on both databases. A level added later starts at 240 too. Values that are already stored do not change. | Confirmed (M4) |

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

## DESIGN (2026-12-27)

How sure each claim is: **ran** = I ran it on this machine today, under load, so times are rough. **read** = from the code.
**assumed** = not checked.

### The answer in short

- There is one migrated template per database kind: a SQLite file, and a closed database on the Postgres server.
- The whole run uses one Postgres server. It starts when the first test asks for it.
- 35 of the 47 container classes copy the template. 8 migrate by themselves. 4 need no schema.
- No class needs a server of its own. So the list of exceptions in the guard becomes empty.
- Nine tests that use the template fail on a migrated one, and one test of the template itself. One of the nine shows a difference in
  the product (decision D1).

```
BEFORE                                         AFTER
47 classes                                     47 classes
  each starts a server                           all ask one server (starts at the first request)
  each test: new database + 146 migrations       35 classes: CREATE DATABASE t_x TEMPLATE template_lighthouse
                                                 12 classes: a new empty database
SQLite template: built from the model          SQLite template: built by the 174 migrations
  key = hash of the model                        key = hash of the migrations assembly file
Web host tests: empty file + build from model  Web host tests: a copy of the template
```

### Decisions for the maintainer

All three are answered: see M4, M5 and M6 at the top. D1 is fixed in this Story and not in a Bug.

| # | Question | Recommendation |
|---|---|---|
| D1 | A new SQLite installation starts at 240 minutes of data freshness on each level. A new Postgres installation starts at 300. The cause: a SQLite migration from 2024 writes nine old refresh settings, and `LevelFreshnessSeeder` takes them for an upgrade. `docs/settings/refresh.md` says 240, the test and the code say 300. Which one is right? (SQLite: **ran**. Postgres: no such rows, **ran**; the 300 is **read**.) | Record a Bug, decide the value there, and fix it before slice 1 ends. It is product code, so it is not part of this Story (P7). If it must wait: the test removes the nine rows itself, and its message names the Bug. |
| D2 | Nine classes have "migration" in their name, but only look at the finished schema. May they copy? P3 says tests about migrations migrate by themselves. | Yes. The copy comes from the same migrations on the same empty start, and "nothing is pending" still holds on it. "About migrations" then means: the test stops at an older schema, goes down, or tests the start-up itself. |
| D3 | `CLAUDE.md` says: a change that touches a container test drops the rows that cannot differ between the databases. P1 says: the same tests before and after. | P1 wins in this Story. Dropping rows is a later item, and is worth less once a row is cheap. |

### 1. The SQLite template

**How it is built.** `TestDatabaseTemplate` keeps its shape: build under a temporary name, checkpoint, move into place, and the
loser of a race throws its own file away. Five attempts for the build and for the copy stay. Only `EnsureCreated` becomes
`Migrate`, with the interceptor that does not wait for the disk.

**What the name covers.** The name carries a hash of the bytes of `Lighthouse.Migrations.Sqlite.dll`.

| Case | New template? | Why |
|---|---|---|
| A migration is added or changed, also with the same id and the same model | Yes | The SQL is compiled into the file (**read**: no migration calls code of another Lighthouse assembly) |
| EF Core is upgraded | Yes | The file names the EF version it was built against (**assumed**) |
| The model changes without a migration | No | The template is what the migrations make. `NoPendingModelChangesTest` catches the missing migration |
| A new commit | Yes, once | The build writes the commit id into the assembly (**read**) |

**What it costs** (**ran**):

| Step | Time |
|---|---|
| Today's key, the script of the model (includes the first load of the model, which a test needs anyway) | 2.9 s |
| New key, the hash of the file | 7 ms |
| Build by the model / by 174 migrations | 0.05 s / 1.8 to 3.3 s |
| Copy: 610 KB today, 721 KB migrated | under 1 ms |

So the first run after a commit that rebuilds this assembly pays about 3 s. Later runs do not. Two processes that start together may both build; one result stays.

**Old templates.** They are never removed today: 121 files, 62 MB, in the local output folder. With a name per commit they grow
faster. After a build, the template class therefore deletes template files older than a day and ignores a file it cannot delete.

**Write-ahead log.** The template file is in write-ahead mode today, and so is a migrated one (**ran**). The comment in
`TestDatabaseTemplate` says the opposite; correct it. Copying only the main file is safe because of the checkpoint before the
move. Keep the checkpoint and its test.

**What a migrated template has more** (**ran**): four tables (`Teams`, `Portfolios`, the history table and EF's lock table), 23 column
defaults, nine rows in `AppSettings`, 174 history rows. `UnitCounter` is the same. `EnsureCreated` on a copy does nothing (**ran**).

**Which tests change.** I gave the already built tests a migrated file in place of the template. I ran the tests of nearly all
files that use the template: 214 files, 2,593 tests, without the container classes (**ran**).

| Result | Tests | Repair in slice 1 |
|---|---|---|
| Same result | 2,580 | – |
| Failed because the test output was in a copied folder, not because of the template | 3 in `FeaturesListReadsTest` | Check again in the normal folder |
| `OneFreshnessValueTest`: writes settings that the migration has already written | 8 | `PreviousReleaseRefreshSettings` replaces the rows, as `LevelFreshnessSeederTest` does |
| `OneFreshnessValueTest`, "300 minutes when the installation is new" | 1 | D1 |
| `TestWebApplicationFactoryTest` compares the template with a schema built from the model | 1 | Compare with a schema built by the migrations. Two more tests repeat the old key; they ask the class for its key instead |

`NoPendingModelChangesTest` compares the model with the snapshot and uses no template (**read**).

### 2. One Postgres server for the run

- `SharedPostgresContainer` becomes the only owner. The server starts at the first request (`Lazy<Task<…>>`), so a run without
  container tests starts no Docker. A `[SetUpFixture]` in the namespace `Integration.Containers` disposes it, if it was started.
  All 47 classes are in that namespace (**read**). If the process is killed, the clean-up container of Testcontainers removes it.
- The 47 classes lose their own start and dispose lines.
- Tests of a server restart: none exist (**read**, all 47). Advisory locks belong to one database: two databases held the same
  lock at the same time (**ran**). So the lock tests need a database of their own, not a server.

**Connections.** The server allows 100. With normal pools and two connections for each database, the 51st database failed with
"too many clients already" (**ran**). Two settings solve it, in the one place that makes connection strings: `max_connections=500`, and
`Connection Idle Lifetime=2;Connection Pruning Interval=1`. With both, 100 databases with four connections each never had more
than 61 open (**ran**). No test has to clear a pool.

**Clean-up.** Databases are not dropped. They go away with the server. A database is 11 MB, so about 290 need about 3 GB
(size **ran**, room on the CI machine **assumed**). If room is a problem, the classes drop their databases at their end (0.4 s each, **ran**).

**The guard.** `PostgresContainerSharingGuardTest` keeps its two tests. Its list has no test file left; only the owner may start a server.

### 3. Postgres copies

1. The first request for a copy creates `template_lighthouse` and migrates it over a connection without a pool.
2. Then `ALTER DATABASE … ALLOW_CONNECTIONS false`. From then on the server itself refuses every connection to it (**ran**). Nobody
   has to remember to stay away, and a copy can never meet an open connection.
3. Each test gets `CREATE DATABASE "t_…" TEMPLATE template_lighthouse`.

| Step (**ran**) | Time |
|---|---|
| Migrate a new database: first / later | 6.5 s / 1.5 to 1.7 s |
| One copy | 0.05 s |
| 12 copies at once / 60 at once | 1.1 s / 6.1 s in total |
| Copy while an idle pooled connection is open on the source | Refused after 5 s |

The default copy strategy stays; the other one was not clearly faster. One batch of ten copies beside ten plain creates took 17.7 s. I could
not repeat it, and I do not know the cause.

**What callers use** (all on `SharedPostgresContainer`):

| Call | For |
|---|---|
| A new migrated database | The 35 classes that copy |
| A new empty database (exists today) | The 12 others |
| Copy the migrated database under a given name | `CatalogueBodiesOnPostgresTests`, whose host keeps one connection string. The first call uses this one too |

The SQLite half of the "both databases" classes uses `TestDatabaseTemplate.CopyTo`.

The template is built in one process and is not shared between processes, so it needs no key.

### 4. All 47 container classes

I read each class. For four of the metrics and list classes and the eight store classes I read the set-up in full and the checks quickly.
Tests and seconds come from the CI run in "What is true today".

| Class | Tests | s | What it does | Database |
|---|---|---|---|---|
| AccessTableStoresParity | 14 | 23.2 | Stores | Copy |
| AppSettingStoreParity | 10 | 45.8 | Store | Copy |
| BlackoutStoresParity | 40 | 135.7 | Stores | Copy |
| LicenseStoreParity | 14 | 53.2 | Store | Copy |
| OAuthCredentialReadsParity | 14 | 49.2 | Store | Copy |
| OptionalFeatureReadsParity | 10 | 37.4 | Store | Copy |
| RefreshLogStoreParity | 20 | 10.2 | Store, one database per kind already | Copy |
| TerminologyStoreParity | 6 | 21.8 | Store | Copy |
| RepositoryConditionLookup | 20 | 63.6 | Queries | Copy |
| PortfolioMetricsReadsParity | 2 | 11.4 | Queries | Copy |
| TeamMetricsReadsParity | 2 | 14.0 | Queries | Copy |
| FeatureListParityOnPostgres | 3 | 16.1 | Queries | Copy |
| ForecastInputFingerprintAcrossProviders | 2 | 11.1 | Same fingerprint on both | Copy |
| ForecastInputsCompareAndSet | 2 | 8.4 | Two writers | Copy |
| ForecastOnTheLaneIdentity | 1 | 9.8 | Two writers | Copy |
| LighterRoundsOnPostgres | 3 | 22.5 | Compares all tables before and after a round, in one database | Copy |
| BulkReportOwnerDeletedMidRun | 1 | 7.5 | Delete during a run | Copy |
| CatalogueBodiesOnPostgres | 5 | 22.1 | One host; a new database per test | Copy under the same name |
| CategoryListNormalisationSeederOnBothProviders | 18 | 63.4 | A seeder on the newest schema, no migration | Copy |
| ReportNotesTextBound | 1 | 5.7 | Column limit | Copy |
| LongSecretRoundTrip | 2 | 8.3 | Long text | Copy |
| ReEncryptionCompareAndSwapProbe | 2 | 7.6 | Two writers; sets its own SQLite mode | Copy |
| EmbedSessionSingleUseConcurrency | 2 | 12.7 | Eight callers, one host | Copy |
| TwoLevelsFromTerminologyTest | 14 | 74.6 | Its "upgrade" is seeders on the newest schema | Copy |
| UnitsOnLevelsDeletedTogetherTest | 2 | 0.9 | Delete rules; one database for the class | Copy |
| EveryoneSignedInStaleWriteTest | 4 | 15.0 | Two writers | Copy |
| BlockedCountSnapshotMigration | 3 | 13.0 | Finished schema only | Copy (D2) |
| BlockedDurationMigration | 2 | 10.5 | Finished schema only | Copy (D2) |
| BlockedStalenessThresholdMigration | 2 | 11.3 | Finished schema only | Copy (D2) |
| FeatureDependencyReferenceMigration | 2 | 9.7 | Finished schema only | Copy (D2) |
| PercentilesOverTimeSnapshotMigration | 4 | 15.5 | Finished schema only | Copy (D2) |
| PredefinedAdditionalFieldMigration | 2 | 7.4 | Finished schema only | Copy (D2) |
| ProcessBehaviorSnapshotMigration | 6 | 21.4 | Finished schema only | Copy (D2) |
| RefreshLogSkippedColumnMigration | 2 | 7.6 | A default that only migrations make | Copy (D2) |
| ViewerEmbedStorageGuarantee | 4 | 16.4 | Constraint and cascade after migrating | Copy (D2) |
| BlockedRuleSetMigration | 4 | 27.0 | Two tests go through an older schema; two do not | Migrates itself |
| ConnectionDefaultsUpgradeMigration | 14 | 53.9 | Upgrade from an older schema | Migrates itself |
| DeliveryMetricSnapshotDayKeyMigration | 9 | 29.4 | Four cases start at the previous migration | Migrates itself |
| ParentSourcesUpgradeMigration | 2 | 11.1 | Up and back down | Migrates itself |
| FeatureWipUpgradeMigration | 2 | 10.9 | Upgrade from an older schema | Migrates itself |
| UnitsTableUpgradeOnPostgres | 2 | 11.0 | Upgrade from an older schema | Migrates itself |
| ItemHolderUpgradeOnPostgres | 1 | 3.5 | Upgrade from an older schema | Migrates itself |
| ConcurrentStartupMigration | 5 | 18.9 | Several start-ups migrate one empty database | Migrates itself |
| ClusterSubstrateHealthCheck | 2 | 4.7 | Connects only | Empty |
| PostgresUpdateExecutionLock | 2 | 6.1 | Advisory locks | Empty |
| ScalabilityTests | 4 | 11.5 | Advisory locks, and its own Redis | Empty |
| SubstrateProbe | 3 | 9.4 | Advisory locks; ends its own connection only | Empty |

| Group | Classes | Tests | Seconds |
|---|---|---|---|
| Copy | 26 | 214 | 751 |
| Copy, if D2 is yes | 9 | 27 | 113 |
| Migrates itself | 8 | 39 | 166 |
| Empty | 4 | 11 | 32 |
| Own server | 0 | 0 | 0 |

### 5. Tests with a web host (M3)

These tests do not delete a copy. The template is **off** by default in `TestWebApplicationFactory`; `EnsureDeleted` finds no file, and
`EnsureCreated` builds from the model. So "keep the copy" means: start from one.

- The template becomes the default. The switch stays for `TestWebApplicationFactoryTest`, which tests the switch.
- The classes lose the `EnsureCreated` line and the `EnsureDeleted` line before it. Both must go: a delete in the set-up would leave the same
  context without a file. The delete in the tear-down stays, because the next test then gets a new copy.

| Group | Files |
|---|---|
| Start from the copy: set-up deletes and builds (49) | `ArchivedDeliveryReadStabilityIntegrationTest`, `ArchivedDeliveryWriteRefusalIntegrationTest`, `BehaviourSettingsAcceptanceTest`, `BlockedItemsAcceptanceTest`, `BlockedStalenessThresholdValidationTests`, `CategoryListsHoldRawStatesSettingsIntegrationTest`, `CycleTimeDefinitionSettingsIntegrationTest`, `DeliveryFeatureSelectionScopeIntegrationTest`, `DeliveryMetricsHistoryReadApiIntegrationTest`, `DeliverySourcesAcceptanceTest`, `DependenciesAcceptanceTest`, `FastWithManyFeaturesAcceptanceTest`, `FasterUpdatesAcceptanceTest`, `FeatureMoveAuthOffIntegrationTest`, `ForecastControllerCalendarDayAnchorTest`, `ForecastFilterTeamSettingsIntegrationTest`, `ForecastRealityCheckAcceptanceTest`, `InstanceDayForecastWindowIntegrationTest`, `JwtBearerTestHost`, `LighthouseAppContextConcurrencyTest`, `ManualSortingAcceptanceTest`, `OAuthCallbackCsrfIntegrationTest`, `OAuthControllerIntegrationTest`, `OAuthProviderAbstractionIntegrationTest`, `OptionalFeatureApplierSeamArchUnitTest`, `ParentSourcesSettingsApiIntegrationTest`, `PercentilesOverTimeAcceptanceTest`, `PortfolioBlockedHistoryAcceptanceTest`, `PortfolioConcurrencyTokenIntegrationTest`, `PortfolioDeleteSerialisationTests`, `PortfolioStalenessThresholdSettingsIntegrationTest`, `PortfolioTimeInStateReadApiIntegrationTest`, `QuietWriteBackAcceptanceTest`, `ReconstructOverTimeHistoryAcceptanceTest`, `Slice00OneForecastPerBatchScenarios`, `SnapshotRecordedDayInstanceZoneTest`, `StaleWorkItemsAcceptanceTest`, `TaskManagerHarness`, `TeamConcurrencyTokenIntegrationTest`, `TeamDeleteSerialisationTests`, `TeamStalenessThresholdSettingsIntegrationTest`, `TeamThroughputHistoryValidationIntegrationTest`, `TimeInStateReadApiIntegrationTest`, `UsageDataCollectorAddressTests`, `UsageDataCollectorObservationTest`, `UsageDataConsentRateLimitTests`, `UsageDataEventCeilingTests`, `ViewerEmbedTestHost`, `WorkItemEstimateApiIntegrationTest` |
| Start from the copy: set-up only builds (12) | `BlackoutForecastShiftTestBase`, `ConnectionDefaultsAcceptanceTest`, `ConnectionFieldChangeAcceptanceTest`, `DeleteUnitRightsTests`, `NamedDependencyLinkAcceptanceTest`, `ParentPlacementAcceptanceTest`, `RecurringBlackoutRulesTestBase`, `RecurringBlackoutRulesWriteBackIntegrationTest`, `RefinementAcceptanceTest`, `ReportsAcceptanceTest`, `ServiceNowConnectionAcceptanceTest`, `Slice03AmbiguityRefusalSpecifications` |
| Has the copy already | `IntegrationTestBase`, `WireContractTest`, `S16_ValidateEndpointAccessTests`, `S17_LicenseDetailsTests`: `EnsureCreated` does nothing there; remove the line |
| On purpose, stay | `HealthCheckTestHost` and `MigrationsAppliedHealthCheckTest` (need a database with pending migrations), `DatabaseConnectivityHealthCheckTest` and `RealityCheckQueryCountTest` (no web host, a file of their own), `TestWebApplicationFactoryTest` |
| Migrate today, can start from the copy | `EncryptionControllerTests`; `TelemetryTestHost` registers its own database and can copy the file |
| In memory | Stay, as decided in DISCUSS |

I found no test in the first two groups that rebuilds on purpose. For five of them I read the code around the calls; for
the others only which call sits in which set-up or tear-down. The gain is mostly the true schema, not time: building from the model takes about 50 ms, so about 12 s over 250 tests.

### 6. Slices

| Slice | What it delivers | Fails first | Risk |
|---|---|---|---|
| S1 | First, in a commit of its own: the default data freshness is 240 (M4). Then one SQLite template, built by the migrations | `OneFreshnessValueTest` with 240 for a new installation. A new test: nothing is pending in the template. A new test: another migrations file with the same model gives another name | The nine tests above |
| S2 | One Postgres server for the run | The guard with an empty list names every file that starts a server | A server that does not start fails all 291 tests, not one class. Connections |
| S3 | Postgres copies, and SQLite copies in the container classes and in the nine tests without a container (below) | A new guard names every file that migrates without a reason | A test that needed an empty table. Low, because these tests ran on migrated databases before |
| S4 | Tests with a web host start from the copy (M3) | The same guard: a file that uses the web host factory may not call `EnsureCreated` | Nine more rows in `AppSettings` and new defaults. Not tried yet |

- The fix of M4 (read, not tried): `DataFreshness.NewInstallDefaultMinutes` goes from 300 to 240. The same value is the default of a level that
  is added later. `OneFreshnessValueTest` names 300 in its comment, its check and its message. ADR-008 is checked for the old number.
  `docs/settings/refresh.md` says 240 already. Values that are stored stay, so an existing Postgres installation keeps 300 until someone changes it.
- Order: S2 now comes before the copies. Then there is one Postgres template, and not one for each class. S2 does not need S1. S3 needs S1 and S2. S4 needs S1.
- Each slice is at most a day. Moves and edits are separate commits. In S2 and S3, one commit holds the helper and its tests, the next ones the classes.
- S3 also covers these tests, which migrate a SQLite file but only need the newest schema: `PublishedKeySecretCountTests`,
  `ReadableSecretsNotOnTheActiveKeyTests`, `ReferencedKeyIdsTests`, `SecretCustodyServiceTests`, `RefreshLogFindingsPersistenceTest`,
  `ReportNotesTableConstraintsTest`, `ReportsTableConstraintsTest`, `CategoryListNormalisationSeederIsolationTests`,
  `RestoreAndClearLeaveNoHistoryFillSettingTest`.

**The new guard** (`MigratingInATestGuardTest`) works like the container guard: it reads the test files, allows a file only with a reason, and
fails on an entry that is not needed any more. It looks for `Migrate`, `MigrateAsync`, `ApplyMigrations` and `IMigrator`. Reasons allowed: goes through an older schema;
tests the start-up; builds the template. The list then holds the eight classes, the SQLite upgrade tests (`UnitsTableUpgradeTest`,
`RowsSayTheLevelOfTheirUnitTest`, `RolesAndReportsOnAnyLevelTest`, `OneHolderPerItemTest`), the two health files and the two template builders. Its message says how to
get a copy.

Slice S1 changes the text about the template in the test-writing skill (`references/backend.md`); S2 and S3 add how to get a Postgres database.

### 7. Proof

| What | How |
|---|---|
| Same tests | The `fully_qualified_name` column of the CI artifact `test-timings-backend`, before and after, sorted and compared. Only the new guard and template tests may differ |
| Nothing checked less | Each review looks for a changed or missing assertion. A deliberate break per slice: a migration with a wrong default must fail a store or schema test |
| No Docker without container tests | Run `Test-Fast.ps1` with `DOCKER_HOST` set to an address that does not exist |
| Time | The sum of the 47 classes, and the step "Test Backend". Three CI runs before and three after, the middle value of each. The per-test times leave out most `OneTimeSetUp` time, so the step time decides |
| Switch from Story 6993 | The time tracking stays on until these numbers are taken |

**What we may win** (estimate): on this machine a copy costs about 0.05 s and migrating at least 1.5 s. The step runs classes in parallel, so it gets
shorter by less than the sum. Only the runs after S3 will tell.

### Patterns weighed

| Pattern | Chosen? | Why |
|---|---|---|
| Copy a prepared database (Prototype) | Yes | One place decides what a test database is; a copy cannot drift from it |
| One shared server, started at the first request | Yes | No start for runs that do not need it |
| Make the wrong state impossible (closed template) | Yes | The server refuses connections, so no lock or waiting code is needed |
| Name from the content | Yes | An old template cannot be met; nobody has to clear anything |
| Allowlist with reasons that may only shrink | Yes | Exists twice already in the test project |
| Roll back a transaction after each test | No | Tests with two writers and tests of commits need real commits |
| An interface with a class per database kind | No | Two small helpers with different calls; nothing would use the common type |

### Alternatives

| Alternative | Why not |
|---|---|
| Name from the full migration script | Most exact, but takes 2 to 7 s in every process (**ran**), as much as the build |
| Name from the list of migration ids | Misses a changed migration that keeps its id |
| Build the template on every run | About 3 s for every run of the fast loop |
| Keep one server per class and only copy | 47 server starts and up to 35 templates stay |
| Clear the pool after each test | Works (**ran**), but 47 classes must remember it |
| No pooling | Works, about 7 ms per open connection (**ran**); the pool settings cost nothing |

### Other DESIGN answers

| Item | Answer |
|---|---|
| Loading and failure look, UI sketch | N/A, because no screen changes. |
| Slow tests in the area | They are the subject of this Story. The five most expensive: Blackout stores 135.7 s, TwoLevelsFromTerminology 74.6 s, RepositoryConditionLookup 63.6 s, CategoryListNormalisationSeeder 63.4 s, ConnectionDefaultsUpgrade 53.9 s. The first four copy in S3. The last one migrates on purpose. Frontend: N/A, because no frontend code changes. |
| Tests that could move to a faster kind | N/A here, because P1 keeps every test (D3). |
| ADR | Not needed. It is test code, easy to undo, and no product decision hangs on it. The rule lives in the guard message and in the test-writing skill. ADR-237 (test time) stays true. |
| Formal model | None. The race between processes keeps its present protocol and its test with eight callers. On Postgres the server enforces the one rule that matters. |
| Usage data | N/A, because users see nothing. |

### Facts in DISCUSS that DESIGN corrects

| DISCUSS says | What I found |
|---|---|
| 5 classes need a server of their own | None does |
| `WorkItemEstimateApiIntegrationTest` deletes the copied template | It has no copy; the template is off there |
| 22 columns differ, and two tables are missing | 23 columns and four tables. The nine rows in `AppSettings` were missed; they cause nearly all failures |
| Postgres copies need S1 | They do not; only the SQLite half of those classes does |

### Not verified

- The web host group on a migrated template (S4), and the container classes on copies (S3).
- Times on the CI machine, and its free disk space.
- Windows: copying, deleting old templates.
- Why one mixed batch of new databases took 17.7 s.

## DEVOPS (2026-12-27)

| Question | Answer |
|---|---|
| Usage-data event | N/A, because the test change is not visible to users, and the fix corrects a default and adds nothing to use. |
| Production, deployment, migration of data | No migration and no new setting. The fix changes a default for new installations and for levels added later. |
| Undo | Revert the commits. Installations created in between keep the value they stored. |
| CI workflow files | No change planned. |
| CI risk 1: one Postgres server for all container tests | A failed start fails all 291 tests. The message must name the start of the server as the cause. |
| CI risk 2: connections | `max_connections=500` and a short idle time for pooled connections, as in DESIGN. |
| CI risk 3: disk | About 3 GB of databases. The first CI run after S3 checks the free space; if it is short, each class drops its databases. |
| What to watch | The CI step "Test Backend", three runs before and three after. The test-time tracking stays on until then. |
| Order with Story 6993 | Independent. Only the switch of Story 6993 is set to `off` after this proof. |

## DELIVER (from 2026-12-28)

### Maintainer decisions

| # | Decision | Date |
|---|---|---|
| V1 | The Story runs in AFK mode in a worktree. Stories 6963 and 6380 run beside it and go first in the queue for heavy runs. | 2026-12-28 |
| V2 | Each slice ends with a refactoring and a review. Mutation testing runs once at the end, on the freshness code only: the rest is test code. | 2026-12-28 |
| V3 | Rigor: `standard` for the freshness fix, `thorough` for the template and container work. The answer was given for a plan of two slices; S4 is read as `thorough` too. | 2026-12-28 |
| V4 | One push, after S4. | 2026-12-28 |

### Files left to other Stories

Story 6963 moves `API/Integration/PercentilesOverTime/Slice03bDateRange*` (two files) off the web host; their base class is edited here.

Story 6380 moves or deletes these test files at the same time. This Story does not edit them. While they still build their
database from the model, the guard of S4 names them with that reason; whoever pushes second merges and removes the entries that are no longer needed.

- `API/Integration/DependencyAwareForecasting/Slice00OneForecastPerBatchScenarios.cs`
- `API/Integration/SkipUnchangedForecasts/` (seven files)
- `API/Integration/QuietWriteBack/` (five files, deleted there)
- `API/Integration/BlockedItems/Slice01DemoBackfillTeamHistory*` and `Slice05DemoPortfolioBlockedHistory*` (four files; their base class is edited here)
- `API/Integration/Refinement/Slice02RefinementList*` (two files)
- `Modules/WorkItems/Application/DemoDataStateEnteredSeamIntegrationTest.cs`

Both Stories change `TestHostUseGuardTest.HostUsersStillToMove.cs` and `TestHostPerFixtureGuardTest.cs`.

### What recording the design showed

- The container classes are the same 47. Three web host files are gone (moved off the host by Story 6380), so 56 are left to change in S4.
- 240 minutes also changes what is computed from it: the check period 75 becomes 60, and refresh-after 225 becomes 180 in
  `LevelFreshnessServiceTest` and `AppSettingServiceTest`. `Every_level_holds_300_minutes_when_the_installation_is_new` is renamed to say 240;
  the comparison of test names expects exactly this rename.
- The migrated SQLite template carries the old refresh settings 60 and 180. A new installation then shows 240 whatever the default is. So
  `OneFreshnessValueTest` gets one more row without earlier settings, as on Postgres.
- S4 has a guard of its own, because the oracle of S3 is frozen by then. `EncryptionControllerTests` and `TelemetryTestHost` move from S4 to S3.
- Two public commands are added for EXAMINE: `new-installation-freshness-show` (S1) and `test-suite-compare` (S2).
- ADR-008 still says 300 for a new installation. It is corrected with S1.

### S1 as built (2026-12-28)

- The first build of the SQLite template costs about 5 s, not the 1.8 to 3.3 s of the design: 5.1 to 5.6 s in four measurements, on a busy
  machine. It is paid once for each changed migrations file, so also once after a commit that rebuilds that assembly.
- On the migrated template: `Test-Fast.ps1` 18,080 of 18,080, architecture tests 3,094 of 3,094. No test had to change for a reason the design did not name.
- A template built from the model with a filled-in history passes `TestDatabaseTemplateTest`; the schema comparison in
  `TestWebApplicationFactoryTest` is what catches it.

### S2 as built (2026-12-28)

- The container classes: 306 of 306 on one server, 185 s wall clock on this machine, at most 163 connections and 156 databases (1.6 GB) seen.
- **An unreachable `DOCKER_HOST` proves nothing here.** Testcontainers falls back to the local Docker socket, so the third declared command
  is green either way. The proof is a count of the containers Docker creates (`docker events`), taken at 2579b6503:
  `ParentSourcesColumnConversionTests`, which asks for no database, creates none; `SharedPostgresContainerTests` creates one Postgres server.
- The failed start was shown with an unreachable endpoint in the owner itself, restored after the run: each test that asks for a database fails and
  names the start of the shared server.
- The fixture that stops the server is marked as parallel. Without the mark, all other classes waited for the container classes.

### S3: the list of files that may migrate (2026-12-28)

- `TestWebApplicationFactoryTest` is on the list, beyond the 14 entries of the design. Since S1 it compares the template with a schema the
  migrations build without it; a copy would compare the template with itself.
- `HealthCheckTestHost` and `MigrationsAppliedHealthCheckTest` stay on the list, as designed. Only their migrated case calls `Migrate()`, and a
  copy could serve it too. That is a possible later saving, not part of this Story.

### S3 as built (2026-12-28)

- The container classes: 310 of 310 on copies, 99 s and 54 s wall clock in two runs (S2: 185 s). The databases take 1.77 GB at the peak. The two
  runs differ that much because other sessions used the machine; CI gives the number that counts.
- A migration with a wrong default (`RefreshLogs.Skipped`) turns tests on a copy red, on SQLite and on Postgres.
- `CatalogueBodiesOnPostgresTests` deletes its database and copies again under the same name before each test, because its host keeps one address.

### S5: one general upgrade test (added 2026-12-28)

`upgrade-test-design.md` is the approved design (M8 to M12). S5 comes after S4. It edits the list in `MigratingInATestGuardTest`, so the
approval of that file is renewed then. The proof that no test name is missing lists the tests S5 removes, each with what replaces it.

### S4 as built (2026-12-28)

- The web host tests start from the migrated copy; the files that built the schema from the model no longer do. A rule names the two files that still may.
- The full backend run found what the focused runs did not: `LighterRoundsOnPostgresTests` relied on its set-up recreating a deleted
  database without saying so. It and `BulkReportOwnerDeletedMidRunOnPostgresTests` now put their SQLite host back after each test.
- Four classes shared one database between tests that write to it. Each test has a copy of its own now.
- Some classes still build one web host with one database for all their tests, on purpose, for example `ForecastControllerCalendarDayAnchorTest`.

### S5 as built (2026-12-28)

- 23 old test methods are gone, each listed in `upgrade-test-design.md` with what replaces it. Three new tests joined.
- One of them, in `OrganisationStructureQueryTest`, proves that moved items reach the upgrade notes. Only an old upgrade test did.
- The review found that the general test did not see rows a migration adds. It does now.
- The time is about 8.5 s on SQLite and 14 s on Postgres with the server start, more than the estimate of 3 to 6 and 3 to 8 s.

### The full backend run (2026-12-28)

One run on the merged state replaces the separate runs of S4 and S5 (maintainer's decision): 20,685 passed, 3 failed, 10 min 52 s on this
machine. The three were fixed; then all container classes, the guards and the failed tests ran again: 575 of 575 in 46 s. The full run was
not repeated.
