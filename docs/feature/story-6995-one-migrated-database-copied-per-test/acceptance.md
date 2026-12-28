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

### Waivers

None.

## Charter

None.

## Examination

None.
