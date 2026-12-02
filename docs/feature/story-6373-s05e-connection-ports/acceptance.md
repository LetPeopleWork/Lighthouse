# Acceptance brief: story\-6373\-s05e\-connection\-ports

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Connection data reaches production code only through the connection reader and store ports, whose public members expose no query-building types (IQueryable, Expression, Func, Action).
```

```text
Public runtime observations cannot show type-level access paths; this absence is architectural and needs candidate review, not user probing.
```

yes

no

None.

#### E2

##### Promises

P2

```text
An architecture guard exists and fails when any production type outside the composition root and connection persistence adapters depends on the connection repository.
```

```text
The guard's failure behaviour and its coverage of future types are not visible to a product user; a passing run shows only the current tree.
```

yes

yes

None.

#### E3

##### Promises

P3

```text
Connection reads, saves, health checks, demo data and write-backs return the same rows, order, loaded options, additional fields, write-back mappings, concurrency-token outcomes and encrypted-on-save secrets as before the change.
```

```text
Only the captured public surfaces are observable; callers and concurrency or save-scope edge cases that no observation exercises remain unseen.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
