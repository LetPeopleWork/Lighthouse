# Acceptance brief: story\-6995\-one\-migrated\-database\-copied\-per\-test

## Slices

### S1

##### Covers

P8

```text
Start a new installation as its database comes
```

```text
Each level holds 240 minutes
```

```text
A new installation shows 240 minutes of data freshness on each level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Every\_level\_holds\_240\_minutes\_when\_the\_installation\_is\_new

```text
Once the copied database carries the old refresh settings 60 and 180, the default itself could be any number. The row without earlier settings closes that.
```

###### Obligations

None.

##### Covers

P8

```text
Start a new installation whose database has no earlier refresh settings, as Postgres makes it
```

```text
Each level holds 240 minutes
```

```text
A new installation on Postgres shows the same 240 minutes as one on SQLite
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Every\_level\_holds\_240\_minutes\_when\_a\_new\_installation\_has\_no\_earlier\_refresh\_settings

```text
The Postgres migrations started to write refresh settings of their own. The examine command starts a real Postgres and would show it.
```

###### Obligations

None.

##### Covers

P8

```text
Ask when the next check comes while no level has a stored value
```

```text
The next check comes after 60 minutes
```

```text
A new installation checks its data every 60 minutes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessServiceTest\.cs

Without\_a\_stored\_structure\_the\_new\_install\_default\_holds

None.

###### Obligations

None.

##### Covers

P8

```text
Ask for the refresh schedule of a level without a stored value
```

```text
A check every 60 minutes that asks for data older than 180 minutes
```

```text
Data is refreshed once it is 180 minutes old, so it stays younger than 240 minutes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/AppSettingServiceTest\.cs

GetTeamDataRefreshSettings\_ALevelWithoutAValue\_FollowsTheNewInstallDefault

None.

###### Obligations

None.

##### Covers

P8

```text
Start an installation again whose levels already hold 30 and 90 minutes
```

```text
Nothing is saved and the values stay
```

```text
Values that are already stored do not change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelFreshnessSeederTest\.cs

Levels\_that\_all\_have\_a\_value\_are\_left\_as\_they\_are

None.

###### Obligations

None.

##### Covers

P8

```text
Add a level on top of a new installation
```

```text
The added level holds 240 minutes
```

```text
A level added later starts at 240 minutes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_level\_added\_later\_starts\_at\_240\_minutes

None.

###### Obligations

None.

##### Covers

P5

```text
Copy the prepared database as a test does and ask which migrations are pending
```

```text
No migration is pending
```

```text
A developer tests on the database the migrations make
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplateTest\.cs

A\_copied\_database\_has\_no\_pending\_migration

```text
The database is built from the model and the history is filled in by hand. The schema comparison in TestWebApplicationFactoryTest, which the crafter moves to the migrations, closes that.
```

###### Obligations

None.

##### Covers

P5

```text
Build the prepared database in an empty folder and ask which migrations are pending
```

```text
No migration is pending
```

```text
The prepared database comes from the migrations, whatever an earlier run left behind
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplateTest\.cs

A\_newly\_built\_template\_has\_no\_pending\_migration

None.

###### Obligations

None.

##### Covers

P6

```text
Build the prepared database and read its file name
```

```text
The name carries the first 16 characters of the hash of the migrations file
```

```text
After a change to a migration, a developer never tests on a database from an earlier build
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplateTest\.cs

The\_template\_is\_named\_after\_the\_content\_of\_the\_migrations\_file

None.

###### Obligations

None.

##### Covers

P6

```text
Build the prepared database in a folder that holds one from 25 hours ago, one from 23 hours ago and another old file
```

```text
Only the prepared database from 25 hours ago is gone
```

```text
Old prepared databases do not fill the disk, and one another run may still use stays
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestDatabaseTemplateTest\.cs

A\_build\_removes\_only\_the\_templates\_that\_are\_older\_than\_a\_day

```text
An old file that cannot be deleted fails the build. No call that exists today can make a file undeletable on every system, so the review reads that part.
```

###### Obligations

None.

##### Covers

P2

```text
Ask for a new database three times
```

```text
Three different database files, each a complete copy of the prepared one
```

```text
A test never sees what another test wrote
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

WithTheSwitchOnEachNewDatabaseStartsAsACompleteCopyAndAnEarlierScopeKeepsItsOwn

None.

###### Obligations

None.

##### Covers

P1

```text
Compare the names of the tests that run before and after
```

```text
The same names, with one rename from 300 to 240 and the added tests
```

```text
No check is lost
```

##### Disposition

NotTested

```text
A test cannot see which tests ran in another build. The host compares the test names of two whole runs after the last slice.
```

The host\, with the comparison of test names

##### Covers

P7

```text
Read what changed in the product code
```

```text
Only the default data freshness
```

```text
Users see no change except the default of a new installation
```

##### Disposition

NotTested

```text
This is a statement about the change itself, not about behaviour a test can start. The diff shows it.
```

The reviewer\, from the diff

##### Covers

P8

```text
Save 90 minutes for the top level, remove the level and add it back
```

```text
The level holds 240 minutes, not 90
```

```text
A level that comes back starts at 240 minutes like a new one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_level\_that\_is\_removed\_and\_added\_back\_starts\_at\_240\_minutes\_again

None.

###### Obligations

None.

### S2

##### Covers

P4

```text
Read every test file of the backend and look for the three ways to start a Postgres server: a builder of its own, the start of the old fixture, and the start of a container per class
```

```text
No file is named except the owner of the shared server; a file that starts only Redis is not named
```

```text
A developer who starts a Postgres server in a test is told which file does it and to ask for a new database instead
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PostgresContainerSharingGuardTest\.cs

NoTestFileStartsItsOwnPostgresContainerWithoutBeingOnTheAllowlist

```text
A file starts a Postgres server through a spelling the design does not list, such as a builder written with its full namespace, a target-typed new, or a generic container with a Postgres image
```

###### Obligations


##### Covers

P4

```text
Look for the owner of the shared server among the files that start a server
```

```text
The owner is found, so the search still finds a real start, and no entry of the list is out of date
```

```text
The list of exceptions holds the owner only and cannot keep a file that starts nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PostgresContainerSharingGuardTest\.cs

EveryAllowlistedFileStillStartsItsOwnPostgresContainer

```text
The owner starts more than one server in a run
```

###### Obligations


##### Covers

P4

```text
Run a test class that sits beside the container tests but asks for no database, and count the containers Docker creates meanwhile; then do the same for a class that asks for databases
```

```text
The class that asks for no database creates no container. The class that asks for databases creates exactly one Postgres server
```

```text
A run without a Postgres test starts no Postgres server
```

##### Disposition

NotTested

```text
A test cannot see from inside the run that no container was created. The evidence is a count of the create events of docker events, measured by the host at 2579b6503 and written under S2 as built in feature-delta.md: ParentSourcesColumnConversionTests creates none, and the positive control SharedPostgresContainerTests creates exactly one Postgres server. The slice review repeats the count. An unreachable DOCKER_HOST is no evidence, because Testcontainers falls back to the local Docker socket.
```

The host\, with the count of created containers

##### Covers

P2

```text
Two tests ask the shared server for a database, and one creates a table and a row in its own
```

```text
The two databases have different names on the same server, and the second is empty: it has neither the table nor the row
```

```text
What one test writes never reaches another test
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new calls of the shared server, which do not exist yet, so it could not compile now; the design creates it as SharedPostgresContainerTests with those calls. It has to fail when both requests get the same database.
```

nw\-software\-crafter

##### Covers

P4

```text
Several tests ask for a database for the first time at the same moment, and later ones ask again
```

```text
The server starts once, at the first request, and every database is on the same address and port
```

```text
One Postgres server serves the whole run
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new calls of the shared server, which do not exist yet, so it could not compile now; the design creates it as SharedPostgresContainerTests with those calls. It has to fail when a request starts a server of its own. That nothing starts before a request is shown by the count of created containers.
```

nw\-software\-crafter

##### Covers

P4

```text
Keep more connections open at the same time, over many databases of the shared server, than the default limit of 100 allows
```

```text
Every connection opens and answers; none is refused with too many clients
```

```text
All container tests can run side by side on one server
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new calls of the shared server, which do not exist yet, so it could not compile now; the design creates it as SharedPostgresContainerTests with those calls. It has to hold the connections open together and fail when the higher limit is removed.
```

nw\-software\-crafter

##### Covers

P1

```text
Run all container tests, and compare the test names of the revision before the change with those after it
```

```text
All are green, no name is gone, and only tests of the new helpers and guards are added
```

```text
No check is lost
```

##### Disposition

NotTested

```text
No single test can compare two revisions. The comparison command that the design creates in this slice and the run of all container tests show it; a reviewer checks that no assertion was removed or loosened.
```

nw\-software\-crafter

##### Covers

P7

```text
List the production files that differ between the revision before the change and the one after it
```

```text
This slice changes no production file; over the whole Story only the default data freshness differs
```

```text
Users see no change from the test work
```

##### Disposition

NotTested

```text
No single test can compare two revisions. The comparison command that the design creates in this slice prints the production files that differ.
```

nw\-software\-crafter

##### Covers

P4

```text
Run container tests that ask the shared server for a database while the owner of that server is given a Docker endpoint that cannot be reached
```

```text
Each test that asks for a database fails; none is skipped or green. The message names the start of the shared server as the cause
```

```text
A developer sees at once that the shared Postgres server did not start, and does not search in the test that failed
```

##### Disposition

NotTested

```text
The start happens once per run, so a test inside the run cannot make it fail without breaking the server for every other container test. The crafter showed it with an unreachable endpoint in the owner itself, restored after the run. craft.S2.json records the result: all 4 tests that asked failed with the message, and the 11 that did not ask stayed green. It does not quote the message, so the slice review checks the wording in the owner. It does not hold when only a bare Docker error is shown. An unreachable DOCKER_HOST does not show it, because Testcontainers falls back to the local Docker socket.
```

nw\-software\-crafter

### S3

##### Covers

P5

P3

```text
Read every test file of the backend and look for code that runs the migrations: on the database, through the start-up helper, or through the migrator for one migration
```

```text
No file is named that has no reason on the list. Before the change 46 files are named, and they are exactly the files this slice moves to a copy
```

```text
A developer who migrates a database in a test is told which file does it and how to get a migrated copy on SQLite and on Postgres
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

NoTestFileMigratesADatabaseWithoutAReason

```text
A class swaps the migrations for a schema built from the model (EnsureCreated), or migrates through a helper in another file or through the restore of a backup. This guard does not look for that; the slice review checks that each of the 46 files takes a copy and that none gained EnsureCreated
```

###### Obligations


##### Covers

P3

```text
Look for each file on the list of reasons among the files that migrate
```

```text
Every file on the list still migrates by itself. Before the change the owner of the shared server is named, because it does not build a template yet
```

```text
Tests that go through an older schema or test the start-up still run the migrations, and the list keeps no entry that is not needed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

EveryFileWithAReasonToMigrateStillMigrates

```text
A listed file still migrates somewhere, but one of its older-schema tests was given a migrated copy. The slice review checks that no listed test file changed
```

###### Obligations

None.

##### Covers

P3

```text
Give the search one line of code for each way to migrate, one call split over two lines, and one call after a text with a web address
```

```text
Each is found
```

```text
No way to migrate that the design names slips past the search
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

ACallThatMigratesIsFound

```text
The database is first put into a variable whose name does not contain the word database
```

###### Obligations

None.

##### Covers

P3

```text
Give the search a comment and a text that mention migrating, and calls of the same name on something else
```

```text
None is taken for a migration
```

```text
A developer is not stopped by a word in a comment, a message or an unrelated name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

AMentionOrAnUnrelatedNameIsNotTakenForACall

```text
A text over several lines mentions a migration call: it is still named, which is a false alarm and not a miss
```

###### Obligations

None.

##### Covers

P5

```text
Ask the shared server for a migrated copy and read its pending migrations, its migration history, a row the migrations insert and a column default only the migrations make
```

```text
Nothing is pending, the history holds every Postgres migration, and the row and the default are there
```

```text
A copied Postgres database is what the migrations make
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new call of the shared server, which does not exist yet, so it could not compile now. The crafter writes it in SharedPostgresContainerTests. It has to fail when the template is built from the model, when it stops at an earlier migration, and when the copy comes from an empty database.
```

nw\-software\-crafter

##### Covers

P2

```text
Ask for two migrated copies and write a row in the first
```

```text
The two have different names, and the second does not hold the row
```

```text
What one test writes never reaches another test
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new call of the shared server, which does not exist yet, so it could not compile now. The crafter writes it in SharedPostgresContainerTests. It has to fail when both requests get the same database, and when a request hands out the template itself.
```

nw\-software\-crafter

##### Covers

P2

P5

```text
Open a connection to the template after a copy was made
```

```text
The server refuses the connection because the database does not accept connections, and another copy still succeeds
```

```text
No test can change the database that all others are copied from
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new call of the shared server, which does not exist yet, so it could not compile now. The crafter writes it in SharedPostgresContainerTests. It has to fail when the step that closes the template to connections is removed. It must check the reason of the refusal: a wrong template name is refused too.
```

nw\-software\-crafter

##### Covers

P2

```text
Ask for several migrated copies at the same moment, and for one more later
```

```text
All succeed, each with a name of its own and nothing pending
```

```text
Container tests can run side by side
```

##### Disposition

NotTested

```text
Only a running server can prove this, and the test needs the new call of the shared server, which does not exist yet, so it could not compile now. The crafter writes it in SharedPostgresContainerTests. It has to fail when each request builds the template itself, and when a copy can start before the template is ready and closed. If the class is not the first to ask, the template exists already, so the crafter shows the first moment once by running this test alone.
```

nw\-software\-crafter

##### Covers

P5

```text
Change a default or an inserted row in one migration for each database, build, and run a store or schema test that takes a copy
```

```text
At least one test on a copy fails and names the wrong value; after the change is undone all are green
```

```text
A wrong migration is still caught by the tests that no longer migrate
```

##### Disposition

NotTested

```text
A test cannot change a compiled migration. The crafter shows it once as the deliberate break of the slice, on SQLite and on Postgres, restores the migration, rebuilds, and records the command, the red test and its message. RefreshLogSkippedColumnMigrationTests asserts a default that only the migrations make.
```

nw\-software\-crafter

##### Covers

P1

```text
Run all container tests and the SQLite classes that used to migrate, and compare the test names of the revision before the change with those after it
```

```text
All are green, no name is gone, and only tests of the shared server and of the new guard are added
```

```text
No check is lost
```

##### Disposition

NotTested

```text
No single test can compare two revisions. The declared second and third commands and the comparison command of the second slice show it; the slice review checks that no assertion was removed or loosened.
```

nw\-software\-crafter

##### Covers

P7

```text
List the production files that differ between the revision before the change and the one after it
```

```text
This slice changes no production file
```

```text
Users see no change from the test work
```

##### Disposition

NotTested

```text
No single test can compare two revisions. The comparison command of the second slice prints the production files that differ.
```

nw\-software\-crafter

### S4

##### Covers

P5

```text
Read every test file and look for one that uses the web host factory and also builds its database from the model
```

```text
No file is named, apart from the four with a written reason
```

```text
A developer sees at once which test with a web host still builds its database from the model, and how to change it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

NoTestWithAWebHostBuildsItsDatabaseFromTheModelWithoutAReason

```text
A file that gets its web host only from a base class or helper, without naming the factory, builds from the model. EnsureCreated alone changes nothing on the default copy, but EnsureDeleted followed by EnsureCreated does build from the model. No such file exists today
```

###### Obligations


##### Covers

P5

```text
Compare the list of files with a reason with the files that really build from the model
```

```text
No entry is left that is no longer needed
```

```text
The list of exceptions can only get shorter
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

EveryFileWithAReasonToBuildFromTheModelStillDoes

None.

###### Obligations


##### Covers

P5

```text
Show the guard two short sources with a web host that build from the model, one of them over two lines and one after a quoted web address
```

```text
Both are found
```

```text
The guard does not miss a call because of how it is written
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

AWebHostWithADatabaseFromTheModelIsFound

None.

###### Obligations


##### Covers

P5

```text
Show the guard a source that names the call in a comment, one that names it in a quoted text, and one that has no web host
```

```text
None is found
```

```text
The guard does not accuse a file that does nothing wrong
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WebHostStartsFromTheTemplateGuardTest\.cs

AMentionOrADatabaseWithoutAWebHostIsNotFound

None.

###### Obligations


##### Covers

P5

```text
Start a web host that says nothing about its database
```

```text
Its database has every table, index and default of the migrated template
```

```text
A new test with a web host gets the true database without a line for it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

ADatabaseStartsAsACompleteCopyWhenTheTestAsksForNothing

None.

###### Obligations


##### Covers

P2

```text
Store something, delete the database, leave its log file behind, and ask for the database again
```

```text
The new copy does not show what was stored in the deleted one
```

```text
A test never sees what the test before it stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

ADeletedDatabaseComesBackAsACleanCopyAlsoWhenItsLogWasLeftBehind

None.

###### Obligations


##### Covers

P2

```text
Store something through one host, then read it again through the same host and through a second host on the same database
```

```text
Both still see it
```

```text
Within one test the database is copied once and stays
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

WhatOneHostStoresIsStillThereForTheNextScopeAndForASecondHostOnTheSameDatabase

None.

###### Obligations


##### Covers

P1

```text
Run the tests with a web host, all with their names and assertions unchanged, among them a host that switches the copy off
```

```text
Every test is green on a copy of the migrated database, and the host that switches the copy off starts with an empty one
```

```text
No check is lost when the tests start from the copy
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactoryTest\.cs

WithTheSwitchOffADatabaseStartsWithoutTheSchema

```text
A test was removed or an assertion loosened. The comparison of the test names and the review of the difference show that
```

###### Obligations

None.

##### Covers

P7

```text
Look at the files this slice changes
```

```text
Only test files change
```

```text
The product behaves as before
```

##### Disposition

NotTested

```text
No test can observe which files a change touches; the review reads the difference
```

whole\-candidate reviewer

### S5

##### Covers

P9

```text
A filled installation of release 26.7.11.4 on SQLite is upgraded to release 26.11.28.7, gets the data only that release could store, and starts with the newest version
```

```text
Every stored row and value is the same and no row is new, except the listed changes on purpose; every reference names the same row; the Lighthouse of today reads every table; and what single migrations fill in is right. Not covered, and accepted: a working dependency field that a unit set between release 26.8.31.7 and the migration of October
```

```text
Somebody who upgrades an older Lighthouse on SQLite finds all data again, each row once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UpgradeFromAnOlderReleaseTest\.cs

After\_the\_upgrade\_on\_SQLite

None.

###### Obligations

None.

##### Covers

P9

```text
The same filled installation of release 26.7.11.4 is upgraded through the same two steps on Postgres
```

```text
The same checks hold, although the Postgres migrations move data with SQL of their own
```

```text
Somebody who upgrades an older Lighthouse on Postgres finds all data again, each row once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UpgradeFromAnOlderReleaseOnPostgresTests\.cs

After\_the\_upgrade\_on\_Postgres

None.

###### Obligations

None.

##### Covers

P10

```text
The test sources are searched for files that migrate a database themselves
```

```text
Of the files that go through an older schema only the general upgrade test is left; today the check names the nine files whose upgrade tests are still there
```

```text
A developer finds one upgrade test to extend, and the upgrade tests of shipped migrations are gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigratingInATestGuardTest\.cs

NoTestFileMigratesADatabaseWithoutAReason

None.

###### Obligations

None.

##### Covers

P11

```text
A migration newer than the noted time stamp changes, moves or drops stored data
```

```text
The check fails, names the migration and says which file to extend, when to add a stop at a later release, and which time stamp to raise afterwards; a migration that only adds a column is left alone
```

```text
Somebody who adds such a migration is told to extend the upgrade test
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigrationsThatChangeDataExtendTheUpgradeTest\.cs

EveryNewMigrationThatChangesStoredDataIsCoveredByTheUpgradeTest

None.

###### Obligations

None.

##### Covers

P11

```text
Sources of made-up migrations, each with one way to change stored data, and one that only adds a column
```

```text
Each way to change, move or drop stored data is found, and the migration that only adds a column is not
```

```text
The reminder comes for each kind of change to stored data, and only then
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MigrationsThatChangeDataExtendTheUpgradeTest\.cs

AMigrationThatChangesStoredDataIsFound

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every test name that ran before the change also runs after it, none is missing or newly skipped, all are green, and each added test name tests a new helper or guard.
```

```text
Equal names do not show that a test still checks the same thing; a weakened or emptied test keeps its name and stays green.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Each test gets its own database: what one test writes is never seen by another, whether tests run alone, in any order or in parallel, on SQLite and on Postgres.
```

```text
A green run shows only the orders and overlaps that happened; a shared database that no two tests collided on stays hidden.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A test that goes through an older schema, goes down a migration or tests the start-up still runs the migrations itself, and does not receive an already migrated database.
```

```text
A green test on an already migrated copy looks the same; a skipped migration step may not be seen.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
A test that needs its own database server still gets one; all other Postgres tests in one run use one shared server, and a run whose tests ask for no Postgres starts none.
```

```text
Test results do not show how many servers ran or when they started, or whether one is left running after the run.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
Every copied database has the schema, migration history and migration-inserted data that running the migrations gives, not a schema built from the model.
```

```text
A model-built schema passes most tests when it matches the model; only migration-only objects, history rows or inserted data tell them apart.
```

None.

None.

None.

#### E6

##### Promises

P6

```text
After a migration changes and the project is rebuilt, the next test run sees the changed result, also when the model did not change, with no manual clean-up.
```

```text
A run from a clean checkout never meets an old template, so it cannot show that a stale one is rejected.
```

None.

None.

None.

#### E7

##### Promises

P7

```text
Apart from the default data freshness, a user of the product sees no change in behaviour, and no other production code changes.
```

```text
Public observation cannot prove that no production code changed; that absence claim belongs to candidate review.
```

None.

None.

None.

#### E8

##### Promises

P8

```text
A new installation on SQLite shows a data freshness of 240 minutes on each level.
```

```text
A fresh SQLite start does not show Postgres, later-added levels or upgraded installations.
```

None.

None.

None.

#### E9

##### Promises

P8

```text
A new installation on Postgres shows a data freshness of 240 minutes on each level.
```

```text
A SQLite result says nothing about Postgres; a fresh start does not show upgraded installations.
```

None.

None.

None.

#### E10

##### Promises

P8

```text
A level added later also starts at a data freshness of 240 minutes.
```

```text
The check may cover only the levels known today and miss how a later level gets its value.
```

None.

None.

None.

#### E11

##### Promises

P8

```text
An existing installation keeps every stored data freshness value after the upgrade, including a value equal to the old default.
```

```text
An upgrade tested with one custom value does not show that a stored old-default value, every level and both databases are kept.
```

None.

None.

None.

#### E12

##### Promises

P1

P10

```text
Replaces E1, which predates the maintainer decisions of 2026-12-28. Every test name from before the change still runs and is green, none newly skipped, except the one test renamed because the default is 240 and no longer 300 minutes and the upgrade tests of shipped migrations that the general upgrade test replaces, each listed by name as gone; two groups of tests have a new group name and keep their tests. Tests of today's behaviour that sat beside the replaced ones stay. Added test names test only new helpers, guards or the general upgrade test. Tests other Stories removed or added in the same period do not count.
```

```text
Names do not show that a kept test still checks the same thing, or that a listed test checked nothing beyond what the general upgrade test now checks.
```

None.

None.

None.

#### E13

##### Promises

P9

```text
A developer can see on SQLite that a filled database of an older release is upgraded to the newest version and the data is still there.
```

```text
Only the data the test fills in, from the one older release it starts at, is checked; other data and other releases are not seen.
```

None.

None.

None.

#### E14

##### Promises

P9

```text
A developer can see on Postgres that a filled database of an older release is upgraded to the newest version and the data is still there.
```

```text
A SQLite run says nothing about Postgres; data the test does not fill in is not seen.
```

None.

None.

None.

#### E15

##### Promises

P11

```text
A developer who adds a migration that changes stored data gets a failing check that reminds them to extend the upgrade test.
```

```text
A green run with no new migration cannot show that the check ever fails, or that it recognises every way a migration can change stored data.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
test-suite-compare 6b48f9edb HEAD (b5bc9d1e3): 20913 names before, 20957 after; 43 gone, 87 new. Gone: upgrade tests of shipped migrations, the 300-minute freshness test, and the names of two groups that are renamed (BlockedRuleSetColumnTests, DeliveryMetricSnapshotDayKeyTests). New names include guards, helper tests, the general upgrade test, and also OneFreshnessValueTest A_level_added_later_starts_at_240_minutes, A_level_that_is_removed_and_added_back_starts_at_240_minutes_again, Every_level_holds_240_minutes_when_a_new_installation_has_no_earlier_refresh_settings, NewUnitNumbersTest and NewUnitNumbersOnPostgresTests (one each), and one OrganisationStructureQueryTest. Production files that differ: DataFreshness.cs, renovate.json, tests/platform/renovate-postgres/one-pr-per-major.sh; no migration.
```

expectation_defect

#### Waiver

None.

### E2

met

#### Observations

```text
test-databases-show on b5bc9d1e3: tests without Postgres need created 0 containers; six Postgres classes at once (92 passed) created 1 Postgres server, 0 containers left 12s after; a comparison test with its own server made a second one. Databases: 10 web-host tests 10 databases; 46 SQLite tests 46; 46 Postgres tests 46; 0 opened by two tests; 8 concurrent askers on each provider each read only their own write; a deliberate shared database was shown as shared.
```

### E3

met

#### Observations

```text
test-databases-show: the SQLite copy (61 tables, 174 history rows, 10 rows) and Postgres copy (61 tables, 146 history rows) have 0 differences to a database migrated just now; a model-built database differs in 330/333 places. Tests of start-up, health and upgrade classes ran all migrations themselves (174 SQLite, 146 Postgres); 5 tests ran none (BlockedRuleSetColumn 2, pending-migrations health 1, the two after-upgrade classes). After changing only the data a migration inserts and rebuilding without cleaning, copies on both providers held 42 instead of 1 and the old SQLite template file was not used.
```

### E4

met

#### Observations

```text
test-databases-show on b5bc9d1e3: tests without Postgres need created 0 containers; six Postgres classes at once (92 passed) created 1 Postgres server, 0 containers left 12s after; a comparison test with its own server made a second one. Databases: 10 web-host tests 10 databases; 46 SQLite tests 46; 46 Postgres tests 46; 0 opened by two tests; 8 concurrent askers on each provider each read only their own write; a deliberate shared database was shown as shared.
```

### E5

met

#### Observations

```text
test-databases-show: the SQLite copy (61 tables, 174 history rows, 10 rows) and Postgres copy (61 tables, 146 history rows) have 0 differences to a database migrated just now; a model-built database differs in 330/333 places. Tests of start-up, health and upgrade classes ran all migrations themselves (174 SQLite, 146 Postgres); 5 tests ran none (BlockedRuleSetColumn 2, pending-migrations health 1, the two after-upgrade classes). After changing only the data a migration inserts and rebuilding without cleaning, copies on both providers held 42 instead of 1 and the old SQLite template file was not used.
```

### E6

met

#### Observations

```text
test-databases-show: the SQLite copy (61 tables, 174 history rows, 10 rows) and Postgres copy (61 tables, 146 history rows) have 0 differences to a database migrated just now; a model-built database differs in 330/333 places. Tests of start-up, health and upgrade classes ran all migrations themselves (174 SQLite, 146 Postgres); 5 tests ran none (BlockedRuleSetColumn 2, pending-migrations health 1, the two after-upgrade classes). After changing only the data a migration inserts and rebuilding without cleaning, copies on both providers held 42 instead of 1 and the old SQLite template file was not used.
```

### E7

met

#### Observations

```text
test-suite-compare 6b48f9edb HEAD (b5bc9d1e3): 20913 names before, 20957 after; 43 gone, 87 new. Gone: upgrade tests of shipped migrations, the 300-minute freshness test, and the names of two groups that are renamed (BlockedRuleSetColumnTests, DeliveryMetricSnapshotDayKeyTests). New names include guards, helper tests, the general upgrade test, and also OneFreshnessValueTest A_level_added_later_starts_at_240_minutes, A_level_that_is_removed_and_added_back_starts_at_240_minutes_again, Every_level_holds_240_minutes_when_a_new_installation_has_no_earlier_refresh_settings, NewUnitNumbersTest and NewUnitNumbersOnPostgresTests (one each), and one OrganisationStructureQueryTest. Production files that differ: DataFreshness.cs, renovate.json, tests/platform/renovate-postgres/one-pr-per-major.sh; no migration.
```

```text
refresh-answers-compare 6b48f9edb against b5bc9d1e3: all 403 refresh answers over 10 demo scenarios identical.
```

```text
level-defaults-upgrade-show: UNCHANGED, every unit reads after the upgrade what it read before. level-defaults-edit-show: OBSERVED, save shows, stale and invalid saves are refused with title, detail and code and change nothing, missing level 404. Neither command reads data freshness.
```

### E8

met

#### Observations

```text
new-installation-freshness-show: on SQLite and on Postgres a new installation shows 240 minutes on levels 1 and 2; a level added on top shows 240; after saving 90 and 300 and starting the candidate again the values stay 90 and 300. No step starts from an installation of an older release.
```

### E9

met

#### Observations

```text
new-installation-freshness-show: on SQLite and on Postgres a new installation shows 240 minutes on levels 1 and 2; a level added on top shows 240; after saving 90 and 300 and starting the candidate again the values stay 90 and 300. No step starts from an installation of an older release.
```

### E10

met

#### Observations

```text
new-installation-freshness-show: on SQLite and on Postgres a new installation shows 240 minutes on levels 1 and 2; a level added on top shows 240; after saving 90 and 300 and starting the candidate again the values stay 90 and 300. No step starts from an installation of an older release.
```

### E11

unmet

#### Observations

```text
new-installation-freshness-show: on SQLite and on Postgres a new installation shows 240 minutes on levels 1 and 2; a level added on top shows 240; after saving 90 and 300 and starting the candidate again the values stay 90 and 300. No step starts from an installation of an older release.
```

```text
upgrade-test-show: starts from release v26.7.11.4, fills it, upgrades to the newest migration on SQLite (174) and Postgres (146); row counts and sample values before and after shown; differences on no list: 0; broken references: 0; upgrade test 32 passed on both databases. An added migration that overwrites two names and deletes a note made the upgrade test fail on both databases, naming the rows.
```

```text
test-suite-compare 6b48f9edb HEAD (b5bc9d1e3): 20913 names before, 20957 after; 43 gone, 87 new. Gone: upgrade tests of shipped migrations, the 300-minute freshness test, and the names of two groups that are renamed (BlockedRuleSetColumnTests, DeliveryMetricSnapshotDayKeyTests). New names include guards, helper tests, the general upgrade test, and also OneFreshnessValueTest A_level_added_later_starts_at_240_minutes, A_level_that_is_removed_and_added_back_starts_at_240_minutes_again, Every_level_holds_240_minutes_when_a_new_installation_has_no_earlier_refresh_settings, NewUnitNumbersTest and NewUnitNumbersOnPostgresTests (one each), and one OrganisationStructureQueryTest. Production files that differ: DataFreshness.cs, renovate.json, tests/platform/renovate-postgres/one-pr-per-major.sh; no migration.
```

observation_gap

#### Waiver

None.

### E12

unmet

#### Observations

```text
test-suite-compare 6b48f9edb HEAD (b5bc9d1e3): 20913 names before, 20957 after; 43 gone, 87 new. Gone: upgrade tests of shipped migrations, the 300-minute freshness test, and the names of two groups that are renamed (BlockedRuleSetColumnTests, DeliveryMetricSnapshotDayKeyTests). New names include guards, helper tests, the general upgrade test, and also OneFreshnessValueTest A_level_added_later_starts_at_240_minutes, A_level_that_is_removed_and_added_back_starts_at_240_minutes_again, Every_level_holds_240_minutes_when_a_new_installation_has_no_earlier_refresh_settings, NewUnitNumbersTest and NewUnitNumbersOnPostgresTests (one each), and one OrganisationStructureQueryTest. Production files that differ: DataFreshness.cs, renovate.json, tests/platform/renovate-postgres/one-pr-per-major.sh; no migration.
```

```text
The list 'What is gone, by name' in upgrade-test-design.md of the Story accounts for all 42 gone cases other than the renamed 300-minute test: every removed method with its replacement or 'dropped', and both renamed groups. It names NewUnitNumbers and the OrganisationStructureQueryTest row as replacements; it does not list the three added freshness tests.
```

```text
backend-tests on b5bc9d1e3: Test Run Successful, 20688 total, 20686 passed, 2 skipped, 0 failed; live tracker tests excluded by the command. The command does not name the 2 skipped tests and no run of the base gave skip results.
```

expectation_defect

#### Waiver

None.

### E13

met

#### Observations

```text
upgrade-test-show: starts from release v26.7.11.4, fills it, upgrades to the newest migration on SQLite (174) and Postgres (146); row counts and sample values before and after shown; differences on no list: 0; broken references: 0; upgrade test 32 passed on both databases. An added migration that overwrites two names and deletes a note made the upgrade test fail on both databases, naming the rows.
```

### E14

met

#### Observations

```text
upgrade-test-show: starts from release v26.7.11.4, fills it, upgrades to the newest migration on SQLite (174) and Postgres (146); row counts and sample values before and after shown; differences on no list: 0; broken references: 0; upgrade test 32 passed on both databases. An added migration that overwrites two names and deletes a note made the upgrade test fail on both databases, naming the rows.
```

### E15

unmet

#### Observations

```text
Own fixture in a clone of b5bc9d1e3: migrations added to both migration projects. The reminder check named DropColumn, DropTable, UpdateData, DeleteData, InsertData and RenameColumn migrations. It did not name ExaminerNarrowsColumn (AlterColumn<int> on Features.Name, was string nullable, now required with default 0), nor a new required column with defaultValue 5, nor an index.
```

```text
Own fixture, AlterColumn alone: with only a migration that turns Features.Name from optional text into a required number (AlterColumn<int>, nullable false, defaultValue 0, oldClrType string) added to both migration projects, the reminder check EveryNewMigrationThatChangesStoredDataIsCoveredByTheUpgradeTest passed: 1 passed, 0 failed.
```

```text
upgrade-test-show: the reminder check passes without a new migration and with an added nullable column, and fails with a migration that runs UPDATE and DELETE SQL, saying what, why and how.
```

product_violation

#### Waiver

None.
