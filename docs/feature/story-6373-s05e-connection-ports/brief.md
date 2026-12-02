# Product brief: story\-6373\-s05e\-connection\-ports

## Request

```text
Story #6373 S05e: move the 15 production consumers of IRepository<WorkTrackingSystemConnection> onto new IConnectionReader / IConnectionStore ports (Tracker integration contracts), per the DESIGN record docs/feature/story-6373-s05e-connection-ports/feature-delta.md.
```

## Work

M

```text
Every module reads and writes work tracking connections through two intention-revealing connection ports with named members, so no caller can read the connection table by an ad-hoc condition and the connection model can change behind one adapter.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Outside the composition root and the connection persistence adapters, no production type reads or writes a work tracking connection through IRepository<WorkTrackingSystemConnection> or its repository; it uses IConnectionReader or IConnectionStore, whose public members take and return no IQueryable, Expression, Func or Action.
```

#### Amendment

None.

### P2

Outcome

```text
An architecture guard fails if any production type other than the composition root and the connection persistence adapters depends on the connection repository.
```

#### Amendment

None.

### P3

Outcome

```text
Every caller gets the same answers as before: same rows, order, loaded options, additional fields and write-back mappings, tracking, concurrency-token checks, save scope, and secrets stored encrypted on save.
```

#### Amendment

None.

## Scope

```text
The 15 production consumers of IRepository<WorkTrackingSystemConnection>, the 19 test files that mock it, the repository-leak ratchet lists and the module registration, as listed in the DESIGN record
```

```text
Narrowing the role interfaces that inherit IRepository<T> and making GetAllByPredicate protected (S05g #6375); removing the connection repository or its Program.cs registration
```

```text
The connector capability split (S06) and any schema, route, response or UI change
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The connection reader and store exist; Organisation set-up (connection save, mapping administration, unit item types) and the single-connection controller use them, and a saved secret is still stored encrypted with the concurrency token checked
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
Tracker integration (connection health, OAuth), Forecasting (forecast updater) and the two Flow metrics demo backfill handlers read connections through the reader
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

None.

### S3

```text
The connections and wizards controllers, the owner-setting refusals, the Team and Portfolio controllers and the demo reset use the ports, and a global guard keeps every type off the connection repository except the composition root and the adapters
```

#### Promises

P1

P2

P3

#### Depends on

S1

S2

#### Slice work

None.
