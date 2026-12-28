# Acceptance brief: story\-6995\-one\-migrated\-database\-copied\-per\-test

## Slices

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
