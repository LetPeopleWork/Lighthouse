# Product brief: story\-6371\-s05c\-unit\-ports

## Request

```text
Story #6371 S05c: move the remaining IRepository<Team> and IRepository<Portfolio> consumers onto new IUnitReader / IUnitStore ports (Organisation set-up contracts) and remove ITeamUpdater and IPortfolioUpdater, per the DESIGN record docs/feature/story-6371-s05c-unit-ports/feature-delta.md.
```

## Work

L

```text
Every module reads and writes Teams and Portfolios through two intention-revealing unit ports with named members, so no caller can read a unit table by an ad-hoc condition and the unit model can change behind one adapter.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Outside the composition root and the persistence adapters, no production type reads or writes a Team or a Portfolio through IRepository<Team>, IRepository<Portfolio>, their repositories or an inherited member of IPortfolioRepository; it uses IUnitReader or IUnitStore, whose public members take and return no IQueryable, Expression, Func or Action.
```

#### Amendment

None.

### P2

Outcome

```text
ITeamUpdater and IPortfolioUpdater no longer exist; their callers trigger a unit refresh through IUnitRefresh, and an architecture guard fails if any type reaches the unit tables except through the ports.
```

#### Amendment

None.

### P3

Outcome

```text
Every caller gets the same answers as before: same rows, order, loaded data, tracking, concurrency-token checks and save scope; the one exception is that deleting a connection used by two or more Teams or Portfolios now answers the documented 409 instead of a server error.
```

#### Amendment

None.

## Scope

```text
The 47 production consumers of IRepository<Team>/IRepository<Portfolio> (inherited members of IPortfolioRepository included), ITeamUpdater and IPortfolioUpdater, their tests and the ratchets, as listed in the DESIGN record
```

```text
The four Forecasting files that use only IPortfolioRepository's own named reads (looked at in S05g #6375)
```

```text
Delivery repositories, RecordableDeliveries, connection ports (S05e) and making GetAllByPredicate protected (S05g)
```

```text
Any schema change, route or response change other than the connection-delete 409
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The unit reader and store exist; Organisation set-up and the connection delete check use them, and deleting a connection two Teams use answers 409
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
Flow metrics reads Teams and Portfolios through the unit reader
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
Reports, Refinement, Promises, demo data, the seeder and the Delivery controllers read units through the reader
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

None.

### S4

```text
The Team, Portfolio and metrics controllers read and write units through the reader and the store
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

None.

### S5

```text
The refresh pipeline reads units through the reader, the two updater interfaces are gone, and a global guard keeps every type off the unit tables except the ports
```

#### Promises

P1

P2

P3

#### Depends on

S2

S3

S4

#### Slice work

None.
