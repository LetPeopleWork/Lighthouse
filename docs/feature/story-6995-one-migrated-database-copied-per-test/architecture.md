# Architecture brief: story\-6995\-one\-migrated\-database\-copied\-per\-test

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
SQLite template: TestDatabaseTemplate stays the only owner. It runs Migrate instead of EnsureCreated, with NoWaitingForTheDisk, under a temporary name, then checkpoints and moves the file into place. A test copies the main file. Five attempts for build and copy stay.
```

#### D2

```text
SQLite template name: template_ plus the first 16 lower-case hex characters of the SHA-256 of the bytes of Lighthouse.Migrations.Sqlite.dll next to the running tests, plus .db. After a build, template files older than one day are deleted; a file that cannot be deleted is ignored.
```

#### D3

```text
One Postgres server per test run: SharedPostgresContainer is the only owner. It starts at the first request (Lazy of Task) with max_connections=500. A SetUpFixture in the namespace Lighthouse.Backend.Tests.Integration.Containers disposes it only if it was started. A failed start names the start of the shared server as the cause.
```

#### D4

```text
Postgres connection strings come from SharedPostgresContainer only and carry Connection Idle Lifetime=2 and Connection Pruning Interval=1. No test clears a pool. Databases are not dropped; they go with the server.
```

#### D5

```text
Postgres template: the first request for a copy creates template_lighthouse and migrates it over an unpooled connection inside SharedPostgresContainer.cs, then sets ALLOW_CONNECTIONS false. A copy is CREATE DATABASE ... TEMPLATE template_lighthouse. The server refuses every connection to the template, so a copy cannot meet an open one.
```

#### D6

```text
SharedPostgresContainer offers three things: a new migrated database, a new empty database, and the migrated database copied under a given name. The last one is for CatalogueBodiesOnPostgresTests only.
```

#### D7

```text
Guards are source scans with an allowlist that gives a reason per file and fails on an entry that is no longer needed, as PostgresContainerSharingGuardTest does today. Each guard is written with its final allowlist, so its RED names every file still to change, and no later slice edits it. The web host rule therefore gets a guard file of its own.
```

#### D8

```text
No formal model: the race between processes that build the SQLite template keeps its protocol and its test with eight callers; on Postgres the server enforces the closed template.
```

### Constraints

#### K1

```text
No test is dropped or weakened and no assertion is removed or loosened. Expected values that change: 300 to 240 in OneFreshnessValueTest, 75 to 60 in LevelFreshnessServiceTest, 75 and 225 to 60 and 180 in AppSettingServiceTest. Any other changed assertion is reported before it is made.
```

#### K2

```text
The comparison of test names before and after expects exactly one rename, Every_level_holds_300_minutes_when_the_installation_is_new to the same name with 240, beside the added tests of helpers and guards.
```

#### K3

```text
The only production change is DataFreshness.NewInstallDefaultMinutes. No migration, no setting; stored values stay.
```

#### K4

```text
The files under Files left to Story 6380 in feature-delta.md are not edited. If Story 6380 is merged first, the entries for Slice00OneForecastPerBatchScenarios.cs and QuietWriteBackAcceptanceTest.cs leave the web host guard and its approval is renewed.
```

#### K5

```text
Commands that start a container, and the wide web host command of S4, run through .claude/scripts/heavy-run.sh. Test-Fast.ps1 runs once at the end of each slice.
```

#### K6

```text
New tests start no web host. A new container test exists only for a claim about Postgres itself. No nWave scenario tags. No new name after Team or Portfolio. Comments are rare, plain and cite no internal reference. LF line ends.
```

#### K7

```text
Tests that go through an older schema, go down a migration or test the start-up keep migrating by themselves.
```

#### K8

```text
One deliberate break per slice, restored afterwards, proves the new tests can fail; for S3 a migration with a wrong default fails a store or schema test.
```

### Reuse

TestDatabaseTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplate\.cs\:14

Extend

```text
It already owns build, race and copy; only how the schema is made, the name and the removal of old files change.
```

SharedPostgresContainer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainer\.cs\:11

Extend

```text
It already hands out databases per test; it becomes one server for the run and also copies.
```

PostgresContainerFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs\:5

Replace

```text
Its one method moves into SharedPostgresContainer, so there is one place that can start a server.
```

TestWebApplicationFactory

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactory\.cs\:121

Extend

```text
It can already start from the template; the switch becomes on by default.
```

PostgresContainerSharingGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PostgresContainerSharingGuardTest\.cs\:4

Extend

```text
The same rule with an empty exception list and every way to start a server.
```

MigratingInATestGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

CreateNew

```text
No guard looks at migrating; the pattern of PostgresContainerSharingGuardTest is followed.
```

WebHostStartsFromTheTemplateGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

CreateNew

```text
A row in MigratingInATestGuardTest would change an approved oracle of an earlier slice.
```

### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/DataFreshness\.cs

Changed

```text
The default of a new installation and of a level added later is 240.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelFreshnessSeeder\.cs

UnchangedCompatible

```text
Reads the default; still prefers the values of the previous release.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessService\.cs

UnchangedCompatible

```text
Reads the default when a level has no value; the check period follows as 60 minutes.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

UnchangedCompatible

```text
Gives a level added later the same default.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

UnchangedCompatible

```text
Copies the template through the same call.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/PortDoubles\.cs

UnchangedCompatible

```text
Its 75 and 225 minutes are arranged values of a stand-in, not an expectation.
```

documentation

docs\/settings\/refresh\.md

UnchangedCompatible

```text
Already says 240.
```

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
The backend test run (dotnet test) and, for the default data freshness, the start of a new Lighthouse installation
```

#### Driven ports

```text
SQLite template file next to the test binaries
```

```text
Postgres server in a container
```

```text
Test classes ask TestDatabaseTemplate, ServicePortHarness, TestWebApplicationFactory or SharedPostgresContainer for a database; only these owners know how it is built. Production code knows none of them.
```

#### Failures

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

#### Y1

SinglePointOfFailure

```text
The one Postgres server does not start
```

```text
Tests without a container
```

```text
All container tests fail, and the message names the start of the server
```

```text
A skipped or green container test
```

```text
A failed start costs the whole group, not one class
```

SharedPostgresContainer

#### Y2

Stressor

```text
Disk on the CI machine: about 290 databases of 11 MB
```

```text
Every test has its own database
```

```text
Classes drop their databases at their end if room is short
```

```text
Two tests on one database
```

```text
Free space on CI is not measured; the first CI run after S3 shows it
```

Host of the Story

#### Y3

Bypass

```text
A template file edited or planted by hand under the current name
```

```text
Names follow the migrations file
```

```text
None
```

```text
None by construction
```

```text
Not detected; the file is in the build output and only the tests write it
```

TestDatabaseTemplate

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/DataFreshness\.cs

Extend

```text
300 becomes 240. First commit.
```

Scripts\/examine\/new\-installation\-freshness\-show\.cs

Create

```text
First commit. Starts a new installation in-process on SQLite and on a throwaway Postgres server and prints what GET DataFreshness answers.
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Builds new-installation-freshness-show. First commit.
```

\.nwave\/examine\.json

Extend

```text
Declares new-installation-freshness-show. First commit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplate\.cs

Extend

```text
Built by the migrations, named after the migrations file, old files removed, the wrong comment about write-ahead mode corrected. Second commit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

Extend

```text
Compares the template with a schema built by the migrations and asks the owner for the file name. S4 edits it again, so it is no support.
```

\.claude\/skills\/test\-writing\/references\/backend\.md

Extend

```text
Says that the template comes from the migrations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~OneFreshnessValueTest|FullyQualifiedName~LevelFreshnessSeederTest|FullyQualifiedName~LevelFreshnessServiceTest|FullyQualifiedName~AppSettingServiceTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~TestDatabaseTemplateTest|FullyQualifiedName~TestWebApplicationFactoryTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/PreviousReleaseRefreshSettings\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplateTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/AppSettingServiceTest\.cs

None.

None.

#### Public oracle

```text
Start a new installation, with and without the refresh rows of the previous release, and ask for the data freshness of each level; then copy the template and ask which migrations are pending
```

```text
240 minutes on each level in both cases, and no pending migration in the copy
```

```text
The default stays 300, or the template is built from the model or named after it
```

##### Promises

P1

P2

P5

P6

P7

P8

#### Prefactoring

None.

#### Records

##### Decisions

```text
Two commits in this order: the default with its tests and the examine command, then the template. The first verification command proves the first, the second the second.
```

```text
The migrated template holds the old refresh rows 60 and 180, whose sum is 240 whatever the default is. So OneFreshnessValueTest gets one more row: a new installation without any earlier refresh settings, as Postgres makes it, starts at 240 on each level. That row alone keeps guarding the default after the template changes.
```

```text
PreviousReleaseRefreshSettings replaces the six rows instead of adding them, so it works on the present template and on the migrated one and can be approved before the craft.
```

```text
TestDatabaseTemplateTest uses only calls that exist today (CopyTo, EnsureBuilt with a directory, Path): a copy has no pending migration; the file name is the one computed from the bytes of the migrations file; a build removes a template older than a day and keeps a younger one. All three fail on an assertion today.
```

```text
new-installation-freshness-show prints, per database: the values of a new installation, the value of a level added on top, and after saving 90 on one level and starting again the values that are stored. Pattern: level-defaults-upgrade-show.cs, with Testcontainers.PostgreSql for the server and the licence file of the backend tests.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainer\.cs

Extend

```text
One server for the run.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs

Extend

```text
Deleted; its start moves into SharedPostgresContainer.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainerLifetime\.cs

Create

```text
The SetUpFixture that disposes a started server.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainerTests\.cs

Create

```text
Two requests get two databases on one server, and more databases are open than the default limit allows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsDeletedTogetherTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInStaleWriteTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedCountSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BulkReportOwnerDeletedMidRunOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CatalogueBodiesOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ClusterSubstrateHealthCheckTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConcurrentStartupMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/EmbedSessionSingleUseConcurrencyTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureDependencyReferenceMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureWipUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputsCompareAndSetOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ItemHolderUpgradeOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LicenseStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LongSecretRoundTripTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OptionalFeatureReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PercentilesOverTimeSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresUpdateExecutionLockTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PredefinedAdditionalFieldMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ProcessBehaviorSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ReEncryptionCompareAndSwapProbeTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogSkippedColumnMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ReportNotesTextBoundOnPostgresTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ScalabilityTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SubstrateProbeTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ViewerEmbedStorageGuaranteeTests\.cs

Extend

None.

Scripts\/examine\/test\-suite\-compare\.sh

Create

```text
Compares the test names and the changed production files of two revisions.
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Builds test-suite-compare.
```

\.nwave\/examine\.json

Extend

```text
Declares test-suite-compare.
```

\.claude\/skills\/test\-writing\/references\/backend\.md

Extend

```text
Says how to get a Postgres database.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PostgresContainerSharingGuardTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~PostgresContainerSharingGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~Lighthouse.Backend.Tests.Integration.Containers)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
env DOCKER_HOST=tcp://127.0.0.1:1 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~ParentSourcesColumnConversionTests)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the container guard, the container tests, and a test without a server need while Docker is unreachable
```

```text
The guard names no file, all container tests are green on one server, and the last run needs no Docker
```

```text
A class starts a server itself, two tests share a database, or the server starts without a request
```

##### Promises

P1

P2

P4

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
The guard names a file that contains one of: new PostgreSqlBuilder(, PostgresContainerFixture.StartFreshAsync(, SharedPostgresContainer.StartAsync(. Only SharedPostgresContainer.cs is allowed. Today it names all 47 classes and PostgresContainerFixture.cs. The new members of SharedPostgresContainer do not use the name StartAsync.
```

```text
No class needs a server of its own: none stops, restarts or reconfigures it, and advisory locks belong to one database. ScalabilityTests keeps its own Redis.
```

```text
The third command shows that no server starts for a test in the container namespace that does not ask for one: with an unreachable Docker address it stays green.
```

```text
test-suite-compare <base-revision> lists the test names of both revisions, prints the ones removed and added with the totals, then the production files that differ. It judges nothing.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
Only SharedPostgresContainer.cs starts a Postgres server
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PostgresContainerSharingGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~PostgresContainerSharingGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainer\.cs

Extend

```text
Builds and closes the Postgres template and copies it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainerTests\.cs

Extend

```text
A copy has no pending migration, two copies do not see each other's rows, and the server refuses a connection to the template.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsDeletedTogetherTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInStaleWriteTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedCountSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BulkReportOwnerDeletedMidRunOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CatalogueBodiesOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/EmbedSessionSingleUseConcurrencyTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureDependencyReferenceMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputsCompareAndSetOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LicenseStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LongSecretRoundTripTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OptionalFeatureReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PercentilesOverTimeSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PredefinedAdditionalFieldMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ProcessBehaviorSnapshotMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ReEncryptionCompareAndSwapProbeTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogSkippedColumnMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ReportNotesTextBoundOnPostgresTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ViewerEmbedStorageGuaranteeTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Encryption\/PublishedKeySecretCountTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Encryption\/ReadableSecretsNotOnTheActiveKeyTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Encryption\/ReferencedKeyIdsTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Encryption\/SecretCustodyServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/RefreshLogFindingsPersistenceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/ReportNotesTableConstraintsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/ReportsTableConstraintsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearLeaveNoHistoryFillSettingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/EncryptionControllerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/Telemetry\/TelemetryTestHost\.cs

Extend

None.

\.claude\/skills\/test\-writing\/references\/backend\.md

Extend

```text
Says how to get a migrated copy, and when a test may migrate.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~MigratingInATestGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~Lighthouse.Backend.Tests.Integration.Containers)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~PublishedKeySecretCountTests|FullyQualifiedName~ReadableSecretsNotOnTheActiveKeyTests|FullyQualifiedName~ReferencedKeyIdsTests|FullyQualifiedName~SecretCustodyServiceTests|FullyQualifiedName~RefreshLogFindingsPersistenceTest|FullyQualifiedName~ReportNotesTableConstraintsTest|FullyQualifiedName~ReportsTableConstraintsTest|FullyQualifiedName~CategoryListNormalisationSeederIsolationTests|FullyQualifiedName~RestoreAndClearLeaveNoHistoryFillSettingTest|FullyQualifiedName~EncryptionControllerTests|FullyQualifiedName~Telemetry)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the migration guard, the container tests and the SQLite classes that used to migrate
```

```text
The guard names no file and no stale entry, and every test is green on its own copy
```

```text
A class migrates without a reason, a copy misses a migration, or a test sees rows of another
```

##### Promises

P1

P2

P3

P5

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
The guard looks for Database.Migrate, Database.MigrateAsync, ApplyMigrations( and IMigrator. Allowed: goes through an older schema: BlockedRuleSetMigrationTests, ConnectionDefaultsUpgradeMigrationTests, DeliveryMetricSnapshotDayKeyMigrationTests, ParentSourcesUpgradeMigrationTests, FeatureWipUpgradeMigrationTests, UnitsTableUpgradeTest, RowsSayTheLevelOfTheirUnitTest, RolesAndReportsOnAnyLevelTest, OneHolderPerItemTest; tests the start-up: ConcurrentStartupMigrationTests; needs pending migrations: HealthCheckTestHost, MigrationsAppliedHealthCheckTest; builds the template: TestDatabaseTemplate, SharedPostgresContainer. The guard file itself does not match its own scan.
```

```text
UnitsTableUpgradeOnPostgresTests and ItemHolderUpgradeOnPostgresTests migrate through scenario classes in UnitsTableUpgradeTest.cs and OneHolderPerItemTest.cs. They hold no such call, so an entry for them would be stale; they keep an empty database.
```

```text
EncryptionControllerTests and TelemetryTestHost only need the newest schema and move to the copy here, not in S4: with the final allowlist the guard names them. EncryptionControllerTests turns the template switch on until S4 makes it the default.
```

```text
35 classes copy, 8 migrate by themselves, 4 take an empty database. The SQLite half of a class for both databases takes TestDatabaseTemplate.CopyTo.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
A test migrates a database only for a stated reason
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~MigratingInATestGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactory\.cs

Extend

```text
The template is on by default; the switch stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

Extend

```text
The test without a template turns the switch off by itself; no assertion changes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/WireContractTest\.cs

Extend

```text
Drops the switch that is now the default.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/EncryptionControllerTests\.cs

Extend

```text
Drops the switch that is now the default.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedStalenessThresholdValidationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CategoryListsHoldRawStatesSettingsIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionSettingsIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/DeleteUnitRightsTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricsHistoryReadApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourcesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FeatureMoveAuthOffIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamSettingsIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/ForecastRealityCheckAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/IntegrationTestBase\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JwtBearerAuth\/JwtBearerTestHost\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/LighthouseAppContextConcurrencyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/NamedDependencyLinkAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OptionalFeatureApplierSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/PercentilesOverTimeAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioConcurrencyTokenIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioStalenessThresholdSettingsIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioTimeInStateReadApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/ReconstructOverTimeHistoryAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S17\_LicenseDetailsTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice03AmbiguityRefusalSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/StaleWorkItemsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamConcurrencyTokenIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamStalenessThresholdSettingsIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamThroughputHistoryValidationIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TimeInStateReadApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/UsageDataCollectorAddressTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/UsageDataCollectorObservationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/UsageDataConsentRateLimitTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/UsageDataEventCeilingTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ViewerEmbedTestHost\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~WebHostStartsFromTheTemplateGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~TestWebApplicationFactoryTest|FullyQualifiedName~WorkItemEstimateApiIntegrationTest|FullyQualifiedName~SnapshotRecordedDayInstanceZoneTest|FullyQualifiedName~LighthouseAppContextConcurrencyTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~Lighthouse.Backend.Tests.API|FullyQualifiedName~Lighthouse.Backend.Tests.Integration.UsageData|FullyQualifiedName~Lighthouse.Backend.Tests.Contracts|FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance|FullyQualifiedName~OptionalFeatureApplierSeamArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the web host guard and the tests with a web host
```

```text
The guard names no file and no stale entry, and every test is green on a copy of the migrated template
```

```text
A test with a web host builds its database from the model, or a test depended on the schema of the model
```

##### Promises

P1

P2

P5

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
The guard names a file that uses WebApplicationFactory and contains .EnsureCreated( or .EnsureCreatedAsync( in code; a comment that only names the method does not count. Allowed: HealthCheckTestHost (needs pending migrations), TestWebApplicationFactoryTest (tests the factory itself), Slice00OneForecastPerBatchScenarios and QuietWriteBackAcceptanceTest (moved or deleted by Story 6380).
```

```text
In each set-up both EnsureDeleted and EnsureCreated go, because a delete would leave the same context without a file. The delete in the tear-down stays; the next scope gets a new copy.
```

```text
SnapshotRecordedDayInstanceZoneTest makes the contexts of its set-up outside the factory, so it copies the template to its own path before the first one. Its other database belongs to a factory made for that one call and starts from the default copy. Its assertions stay.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T3

```text
A test with a web host starts from the migrated template
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~WebHostStartsFromTheTemplateGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

## ADRs

None.
