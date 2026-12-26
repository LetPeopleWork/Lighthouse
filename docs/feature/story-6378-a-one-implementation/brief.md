# Product brief: story\-6378\-a\-one\-implementation

## Request

```text
ADO #6378 S07b, part A: replace the inheritance of the metrics services from BaseMetricsService by composition and answer every metric for any unit from one implementation, behind the two contracts that exist today. Behaviour-free.
```

## Work

L

```text
A metric is written once and answers alike on every level, so a change is made in one place and the GraphQL move finds one implementation
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every Flow metrics answer of the API is the same before and after this change, for units on every level, except for three changes the maintainer decided: no Cycle Time percentiles on any level when nothing was closed in the dates; no trend when one of the two compared periods is empty; days are counted in the instance's time zone, for which items also carry the day they started, closed and entered their state.
```

#### Amendment

```text
Maintainer, 2026-12-26, on the host's question how Part A should close: Amend, examine again
```

```text
The three changes were decided on 2026-12-24 and 2026-12-25, after the promise was written; the first examination found the promise outdated
```

### P2

Outcome

```text
A unit is never shown the numbers of another unit, also when a leaf unit and an upper unit have the same number.
```

#### Amendment

None.

### P3

Outcome

```text
A maintainer finds each metric rule once, in a class named after what it does, and can test it without a metrics service; no base class for metrics services exists.
```

#### Amendment

None.

### P4

Outcome

```text
Each metric is computed by one implementation for units on every level; the only differences between levels are those the design lists with a reason.
```

#### Amendment

None.

### P5

Outcome

```text
After a refresh of a leaf unit its metrics are recomputed, its update time is stored, and a failing metrics step leaves the refresh successful, as before.
```

#### Amendment

None.

## Scope

None.

```text
Moving the callers to the new contract and deleting ITeamMetricsService and IUpperUnitMetricsService: that is part B.
```

```text
SLE risk on upper units and the size process behaviour chart on leaf units: missing features, not part of this Story.
```

```text
The late lookup of the forecast service inside Forecasting stays.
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
Maintainer 2026-12-24: rigor thorough for S1, S4 and S5, standard for S2 and S3.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A leaf unit and an upper unit with the same number each get their own cached metrics, for the lifetime of their own level, and both metrics services receive the cache and the forecaster through their constructor.
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
The walk over state changes and the rules for age in state, time per state, flow efficiency and named Cycle Time stand in classes of their own that a test calls directly, and every state-time answer is unchanged.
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
The counts per day, the comparisons with the previous period, the process behaviour charts, the Cycle Time samples and the estimation charts stand in classes of their own that a test calls directly, and every answer is unchanged.
```

#### Promises

P1

P3

#### Depends on

S2

#### Slice work

None.

### S4

```text
The items of a unit are read with their state history through one reader that picks by level, the refresh reaction stores the update time, and the base class for metrics services no longer exists.
```

#### Promises

P1

P3

P5

#### Depends on

S3

#### Slice work

None.

### S5

```text
One implementation computes each metric for a unit on any level, and the two existing contracts only forward to it.
```

#### Promises

P1

P4

#### Depends on

S4

#### Slice work

None.
