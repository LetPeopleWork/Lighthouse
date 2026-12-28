# Product brief: story\-6995\-one\-migrated\-database\-copied\-per\-test

## Request

```text
As a developer, I want the container tests to stop building every database from scratch, so that the slowest group of backend tests takes a fraction of its time without losing a check. Also in this Story: one default for data freshness, 240 minutes on SQLite and on Postgres. (ADO Story 6995)
```

## Work

M

```text
A developer waits less for the slowest group of backend tests, no check is lost, and a new installation starts at the documented data freshness on both databases
```

### Rework

None.

## Promises

### P1

Outcome

```text
The same tests, by name, run before and after, and all are green, except the upgrade tests that the general test replaces, each listed; only tests of the new helpers and guards and the general upgrade test are added
```

#### Amendment

```text
Maintainer decision M9 of 2026-12-28
```

```text
The general upgrade test replaces the upgrade tests of migrations that have shipped
```

### P2

Outcome

```text
Each test has a database nobody else writes to
```

#### Amendment

None.

### P3

Outcome

```text
Tests that go through an older schema, go down a migration or test the start-up still migrate by themselves
```

#### Amendment

None.

### P4

Outcome

```text
A test that needs a database server of its own keeps one; every other test shares one Postgres server per run, which starts only when a test asks for it
```

#### Amendment

None.

### P5

Outcome

```text
Every copied database comes from the migrations, never from the model
```

#### Amendment

None.

### P6

Outcome

```text
A changed migration never meets a template from an earlier build, also when the model stays the same
```

#### Amendment

None.

### P7

Outcome

```text
No production code changes, except the default data freshness
```

#### Amendment

None.

### P8

Outcome

```text
A new installation starts at 240 minutes of data freshness on each level, on SQLite and on Postgres; a level added later starts at 240 too; values already stored do not change
```

#### Amendment

None.

### P9

Outcome

```text
A filled database of an older release is upgraded to the newest version, on SQLite and on Postgres, and the data is still there
```

#### Amendment

None.

### P10

Outcome

```text
The general upgrade test replaces the upgrade tests of migrations that have shipped, and they are deleted; tests in the same files that check today's behaviour stay
```

#### Amendment

None.

### P11

Outcome

```text
A check fails when a new migration changes stored data, as a reminder to extend the upgrade test
```

#### Amendment

None.

## Scope

```text
Backend test code, the test-writing skill, and the default data freshness of a new installation
```

```text
Dropping tests or rows, except the upgrade tests that the general test replaces, each listed; tests on an in-memory database; values already stored; the test files Story 6380 is moving or deleting at the same time
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A new installation starts at 240 minutes of data freshness on both databases, and there is one SQLite template, built by the migrations, for every test that copies one
```

#### Promises

P1

P2

P5

P6

P7

P8

#### Depends on

None.

#### Slice work

None.

### S2

```text
One Postgres server serves the whole test run, and a guard names every other file that starts a server
```

#### Promises

P1

P2

P4

P7

#### Depends on

None.

#### Slice work

None.

### S3

```text
Container tests that only need the finished schema copy one migrated database, and a guard names every file that migrates without a reason
```

#### Promises

P1

P2

P3

P5

P7

#### Depends on

S1

S2

#### Slice work

None.

### S4

```text
Tests with a web host start from a copy of the migrated template instead of a database built from the model
```

#### Promises

P1

P2

P5

P7

#### Depends on

S1

#### Slice work

None.

### S5

```text
One general test upgrades a filled database of an older release to the newest version, on SQLite and on Postgres, and replaces the upgrade tests of migrations that have shipped
```

#### Promises

P1

P2

P3

P7

P9

P10

P11

#### Depends on

S3

S4

#### Slice work

None.
