# Product brief: story\-7042\-graphql\-schema\-built\-once

## Request

```text
GraphQL tests: build the schema once instead of for every test (ADO Story 7042). Measure first. Build the schema once per test class, or once per run, and share it between the cases; each case keeps a database and services of its own. A test that puts a stand-in in place of a service, or adds to the schema, still gets what it asks for, with a schema of its own where it needs one. Done when: the time per case is written down before and after; nothing carries over from one case to the next, in any order; no test was removed or weakened to save time; the GraphQL classes that were over the budget are compared from a CI run.
```

## Work

S

```text
The GraphQL tests take clearly less time, and every case still stands on its own
```

### Rework

None.

## Promises

### P1

Outcome

```text
GraphQL test cases that add nothing to the schema share one built schema for the whole test run instead of each building it
```

#### Amendment

None.

### P2

Outcome

```text
Each case has a database, services and a log of its own; nothing carries over from one case to another, in any order and with classes running in parallel
```

#### Amendment

None.

### P3

Outcome

```text
A case that puts a stand-in in place of a service gets that stand-in, and no other case does
```

#### Amendment

None.

### P4

Outcome

```text
A case that adds to the schema gets its addition, and no other case sees it
```

#### Amendment

None.

### P5

Outcome

```text
The same tests, by name, run before and after, none is removed or weakened, and no product code changes
```

#### Amendment

None.

### P6

Outcome

```text
The schema is handed no service of a case except the log, and a check fails when that changes
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The in-process GraphQL tests share one built schema, and each case still has its own database, services, stand-ins, added fields and log
```

#### Promises

P1

P2

P3

P4

P5

P6

#### Depends on

None.

#### Slice work

None.
