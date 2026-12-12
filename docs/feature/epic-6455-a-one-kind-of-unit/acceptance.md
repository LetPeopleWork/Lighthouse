# Acceptance brief: epic\-6455\-a\-one\-kind\-of\-unit

## Slices

### S1

##### Covers

P1

P3

```text
An installation the previous release left (Teams 1 to 3 and Portfolios 1 to 3 sharing numbers, a deleted Team 9 still named by a role and a snapshot, the connection item types per level, Work Items, Features, Deliveries, reports, forecasts, roles, snapshots, refresh history and refresh state) is started by this release, on SQLite
```

```text
Every Team n is unit (1, n) and every Portfolio n unit (2, n) with the same name, query, connection, done cut-off and staleness; every row the previous release stored that named a unit names the same one through the units table and nothing dangles; roles, snapshots and history keep their level and number; the old Teams and Portfolios tables stay as they were; each unit refresh state sits in a record of its own; the connection still maps the Team item types to level 1 and the Portfolio item types to level 2
```

```text
After the upgrade every Team and Portfolio is there with the same id, name, settings, links, roles, reports, history and forecasts, and new units can be created on the same connections, with no manual step
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

After\_the\_upgrade\_every\_Team\_and\_Portfolio\_and\_everything\_that\_named\_one\_still\_names\_the\_same\_unit

```text
Setting values inside per-module records changed while their unit references stay; extra rows in a table the upgrade creates (checked only for the refresh state); upgrade-note dismissals are not read back; a mapping key left as the old text Team or Portfolio is read as its level
```

###### Obligations







##### Covers

P2

```text
After the upgrade of that installation, two people create a Team and a Portfolio at the same time, on SQLite
```

```text
Both are saved, with two different numbers, both above 9, the highest number any row ever named
```

```text
A new Team or Portfolio gets an id that no unit on any level has, not even a deleted one that roles or history still name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

A\_Team\_and\_a\_Portfolio\_created\_at\_once\_after\_the\_upgrade\_take\_two\_numbers\_no\_row\_ever\_named

```text
A refused save that leaves no gap; only one interleaving of the two writers is observed (the Quint model covers the rest)
```

###### Obligations




##### Covers

P1

P3

```text
The same installation, started by this release on Postgres, where one table still carries a legacy key into Portfolios beside its current one
```

```text
The same units, references, kept old tables, refresh state and item-type mapping as on SQLite; a row that names its unit through two keys counts as one reference
```

```text
The upgrade keeps everything on Postgres too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

After\_the\_upgrade\_on\_Postgres\_every\_Team\_and\_Portfolio\_and\_everything\_that\_named\_one\_still\_names\_the\_same\_unit

```text
A migration correct on the seed but too slow on a large database; a row whose duplicate key is dropped while its other key stays correct
```

###### Obligations



##### Covers

P2

```text
After the upgrade on Postgres, two people create a Team and a Portfolio at the same time
```

```text
Two different numbers, both above 9
```

```text
A new unit id is unique on Postgres too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

A\_Team\_and\_a\_Portfolio\_created\_at\_once\_after\_the\_upgrade\_on\_Postgres\_take\_two\_numbers\_no\_row\_ever\_named

```text
A counter started from the old sequences only, since Postgres sequences remember the deleted number; the SQLite row catches that
```

###### Obligations



##### Covers

P3

```text
Someone reads the installation docs before upgrading
```

```text
The docs say the upgrade has a short outage, to back up first, and that going back a release means restoring the backup
```

```text
People know the outage and the way back before they upgrade
```

##### Disposition

NotTested

```text
Documentation prose: the test rules pin no prose and no declared locator reads the docs; the chart Recreate strategy and start limit are pinned by the declared helm unittest
```

nw\-user\-examiner

##### Covers

P1

```text
A unit identity is built from a level id and a number and read back
```

```text
(1, n) and (2, n) round-trip to the same unit; an unknown level id answers not found
```

```text
A Team and a Portfolio with the same number are never confused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

LevelIdTest

```text
Extended by the crafter in this slice as declared by the design; the oracle does not author it
```

###### Obligations



##### Covers

P1

```text
The test assembly scans production code for names of the old Teams and Portfolios tables
```

```text
Only migrations name them
```

```text
Nothing reads the kept old tables, so nothing a user saves goes to them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs

NothingNamesTheOldUnitTablesArchUnitTest

```text
Created by the crafter at the design-declared locator; the oracle does not author it
```

###### Obligations


##### Covers

P1

```text
The table ownership rules run over every table
```

```text
Units owned by Organisation set-up, the refinement record by Refinement, and only the owner writes each table
```

```text
Each unit table has one writer, so no other part of Lighthouse can change a unit behind its owner
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

OnlyTheOwnerWritesItsTablesArchUnitTest

```text
The ownership list is extended by the crafter at the design-declared locator; the oracle does not author it
```

###### Obligations


##### Covers

P2

```text
An installation the previous release left with a connection and its item types but no Team or Portfolio ever created is started by this release, then two people create a Team and a Portfolio at the same time, on SQLite
```

```text
Both are saved with two different numbers
```

```text
The first Team and the first Portfolio of a new installation never share an id
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

On\_an\_installation\_that\_never\_had\_a\_unit\_the\_first\_Team\_and\_Portfolio\_created\_at\_once\_take\_two\_different\_numbers

```text
A counter that starts at a number other than 1 on an empty installation (any start above 0 is accepted)
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every Team and Portfolio that existed before is still listed with the same id, name, settings, links, roles, reports, history and forecasts, on SQLite and on Postgres, and no page or answer looks different.
```

```text
An oracle on one database or on seeded data does not see a real upgraded database, the other provider, or an answer nobody thought to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare, access-answers-compare, platform-answers-compare (base vs candidate revision, SQLite only); ef-model-unchanged. Postgres: none can observe it (backend-tests only if its container tests run).
```

#### E2

##### Promises

P2

```text
After the upgrade, creating a new Team and a new Portfolio gives each an id that no existing unit on any level has, and the two new ids differ from each other.
```

```text
A fresh empty database hides id clashes; only one that already holds Teams and Portfolios with overlapping ids shows them.
```

None.

None.

```text
none declared can create units on an upgraded database; backend-tests with a name fragment shows only the test's own scenario.
```

#### E3

##### Promises

P3

```text
Starting the new release on an old database upgrades it with no manual step, and the published docs say the upgrade has a short outage and that going back a release means restoring a backup.
```

```text
A passing migration test does not show start-up with no command by the user, nor that the docs page a user reads carries both statements.
```

None.

None.

```text
none declared reads docs or starts an upgrade of an old database; examiner Bash can read the docs files. backend-tests with a fragment shows start-up migration tests.
```

#### E4

##### Promises

P4

```text
When two Portfolios read the same Feature, only one owns it: after the upgrade the one with the lowest id, later the one that still gets it from its query; the other Portfolio shows who the owner is.
```

```text
Pairs of Portfolios chosen by the test author miss ties by id order, a later query change, and what the non-owner shows.
```

None.

None.

```text
none declared; backend-tests with a fragment (Feature ownership) shows only its own scenarios.
```

#### E5

##### Promises

P5

```text
After the upgrade a System Admin can see which Features moved to another owner; a moved Feature is no longer in any active Delivery and still is in archived Deliveries.
```

```text
Delivery lists on demo data hide a moved Feature in a mixed active and archived case, and the System Admin view needs real roles.
```

None.

None.

```text
deliveries-answers-compare shows Delivery lists base vs candidate on demo data only; the System Admin view: none can observe it.
```

#### E6

##### Promises

P6

```text
A Work Item that two Teams read is counted for both Teams, and each Team refresh writes one warning in the log, not one per Work Item or none.
```

```text
Counts of one Team do not show the second Team's count, and a test of the warning may not count lines per refresh.
```

None.

None.

```text
refresh-answers-compare and workitems-edge-show show Team Work Item answers; log warning count: none declared can read the log.
```

#### E7

##### Promises

P7

```text
An API client can read and change any unit at /levels/{level id}/units/{unit id}, and /teams and /portfolios answer as before and are marked deprecated.
```

```text
Reading is easier to test than changing; a deprecation mark in the OpenAPI document or in a header is easy to miss, and answers 'as before' need a base revision to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare (old routes base vs candidate); new route and deprecation mark: none declared; examiner Bash may call a backend run by itself.
```

#### E8

##### Promises

P8

```text
A unit page opens at /levels/{level}/units/{unit}/..., and an old /teams/... or /portfolios/... link or bookmark, including deep sub-pages, redirects to it.
```

```text
Component tests do not follow a real browser redirect of a deep or bookmarked link, and sub-pages may be missed.
```

None.

None.

```text
frontend-tests (routing tests by name); real browser redirect: none declared.
```

### Waivers

None.

## Charter

None.

## Examination

None.
