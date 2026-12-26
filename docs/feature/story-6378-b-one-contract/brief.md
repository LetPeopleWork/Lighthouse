# Product brief: story\-6378\-b\-one\-contract

## Request

```text
ADO #6378 S07b, part B: move every caller of the metrics services to the contracts that take a unit of any level, give sizes and the answers only a leaf unit has classes of their own, and delete ITeamMetricsService and IUpperUnitMetricsService. Behaviour-free.
```

## Work

L

```text
One contract for the metrics of any unit is left, so a caller asks the same question on every level and the GraphQL move finds one contract to publish
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every Flow metrics answer of the API, and every answer of another module that is built from a Flow metric, is the same as on commit d5b62805f, for units on every level.
```

#### Amendment

None.

### P2

Outcome

```text
A maintainer finds one contract for the metrics of a unit on any level; ITeamMetricsService and IUpperUnitMetricsService no longer exist, and nothing in the product asks for them.
```

#### Amendment

None.

### P3

Outcome

```text
The sizes of a unit's items, and each answer only a leaf unit has, stand in a class of their own that a test calls directly; no metric rule stands in a forwarder, and no method refuses a level.
```

#### Amendment

None.

### P4

Outcome

```text
After a refresh the remembered metrics of a unit are dropped and its history over time is recorded, and after a change of the blackout days its remembered metrics are dropped, for units on every level, as before.
```

#### Amendment

```text
Maintainer, 2026-12-26, asked "May I narrow promise P4 of story-6378-b-one-contract so that a blackout-day change only drops the remembered metrics, and history is recorded by a refresh?": "yes you may."
```

```text
The promise was written too wide: a change of the blackout days never recorded the history over time, only a refresh does. The product does not change.
```

## Scope

None.

```text
SLE risk on upper units and the size process behaviour chart on leaf units: missing features, not part of this Story.
```

```text
One list type for the items of both levels: Work Items and Features stay typed per level until the GraphQL move.
```

```text
The late lookup of the forecast service inside Forecasting stays.
```

```text
Moving routes to GraphQL, and renaming published routes, DTO fields or database names.
```

## Decisions

```text
Maintainer 2026-12-24: there is no metrics service per kind of unit; one serves any unit.
```

#### Status

Confirmed


```text
Maintainer 2026-12-24: all levels answer alike; a difference counts as an error until a reason for it is shown.
```

#### Status

Confirmed


```text
Maintainer 2026-12-24: Team and Portfolio are not the names any more; code and tests a slice touches are renamed to unit, leaf unit, upper unit and level, what it does not touch stays.
```

#### Status

Confirmed


```text
Maintainer 2026-12-24: a cached metric is keyed by level and id.
```

#### Status

Confirmed


```text
Maintainer 2026-12-26: the old contracts and their forwarders are deleted in this Story, whatever happens to Story 6970; if Reports still works on them when S3 gets there, the Story holds and waits.
```

#### Status

Confirmed


```text
Maintainer 2026-12-24 and 2026-12-25: no Cycle Time percentiles when nothing was closed, no trend when one of the two periods is empty, days in the instance's time zone. Part A delivered these; part B keeps them.
```

#### Status

Confirmed


```text
Maintainer 2026-12-24: rigor standard for all four slices.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
The sizes of a unit's items, the SLE risk, the Features a leaf unit works on and the other answers only a leaf unit has are given by classes of their own, and the two old services only forward.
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
The reactions, the snapshot writers, the fill-in of missing days, the blocked history and the queries of Flow metrics ask the new contracts, and what was listed once per kind of unit is listed once.
```

#### Promises

P1

P4

#### Depends on

S1

#### Slice work

None.

### S3

```text
Forecasting, Refinement, Work Items, the Feature list, the controllers and, last and on its own, Reports ask the new contracts; every route and answer is unchanged.
```

#### Promises

P1

P2

#### Depends on

S2

#### Slice work

None.

### S4

```text
ITeamMetricsService, IUpperUnitMetricsService and their forwarders no longer exist, and their tests stand with the classes that hold the rules.
```

#### Promises

P1

P2

#### Depends on

S3

#### Slice work

None.
