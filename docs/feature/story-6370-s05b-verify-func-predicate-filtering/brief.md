# Product brief: story\-6370\-s05b\-verify\-func\-predicate\-filtering

## Request

```text
Story #6370 S05b: the shared repository members GetByPredicate and Exists take a Func condition, so every lookup reads and tracks the whole table (the Feature lookup reads every Feature with its graph). Change them to take an Expression so the database filters (fix F1 of the DESIGN record), prove it on SQLite and Postgres, and stop a Func condition from coming back.
```

## Work

M

```text
Looking up one row by a condition reads one row from the database, so lookups on tables that grow with use (Features, snapshots, blocked transitions) stop getting slower and stop filling the change tracker.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Looking up one row by a condition through the shared repository members (GetByPredicate, Exists) sends the condition to the database and reads and tracks only the matching row, on SQLite and on Postgres; the Feature lookup reads the matching Feature's graph only.
```

#### Amendment

None.

### P2

Outcome

```text
Every caller gets the same answer as before: the same row (or none), the same exists answer, and the same error when two rows match.
```

#### Amendment

None.

### P3

Outcome

```text
A shared repository member that takes a Func condition cannot come back unnoticed: an architecture test fails if one is added.
```

#### Amendment

None.

## Scope

```text
IRepository<T>.GetByPredicate and Exists(condition), RepositoryBase, the FeatureRepository override, their 20 production callers and the test set-ups that name them
```

```text
Moving the remaining callers onto role-specific ports (S05c #6371, S05e #6373) and making GetAllByPredicate protected (S05g #6375)
```

```text
Extracting the private statement-recording interceptor copies in the tests into one shared helper (a separate improvement item)
```

```text
Any change to routes, response shapes or what a user sees
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A lookup by condition reads one row on both providers, gives the same answers as before, and a guard stops Func conditions coming back
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
