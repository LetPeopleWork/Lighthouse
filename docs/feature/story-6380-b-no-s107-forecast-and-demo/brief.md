# Product brief: story\-6380\-b\-no\-s107\-forecast\-and\-demo

## Request

```text
S07d Remove the remaining S107 suppressions on services. No non-API production type suppresses S107 (too many constructor parameters). Each one is removed by splitting, never by bundling. (Part B of two: write-back, the forecast service, the two demo data types and the refinement view. Part A: the factory for tracker sign-in, the forecast run plan, API keys, connection health and OAuth.)
```

## Work

M

```text
Write-back, the forecast, the demo data and the refinement view are classes with one job each, and nothing a user sees changes
```

### Rework

None.

## Promises

### P1

Outcome

```text
Writing values back to the tracker works exactly as before: the same fields get the same values, nothing is written that was not written before, and one mapping that fails does not stop the others
```

#### Amendment

None.

### P2

Outcome

```text
A forecast for the same data gives the same dates, numbers and probabilities as before, and it is worked out again in the same cases as before
```

#### Amendment

None.

### P3

Outcome

```text
Loading demo data gives the same demo units, deliveries, votes and blocked history as before, and removes the same things first
```

#### Amendment

None.

### P4

Outcome

```text
The refinement view of a unit and the log of one item show the same as before, and the log still answers nothing for an item that is not on the unit's list
```

#### Amendment

None.

### P5

Outcome

```text
None of the five types of this part silences the rule about too many constructor parameters any more, no class that takes over their work needs to, and no parameters were bundled into an object to get there
```

#### Amendment

None.

## Scope

None.

```text
Part A: WorkTrackingAuthStrategyFactory, ForecastRunPlan, ApiKeyService, ConnectionHealthService, OAuthService
```

```text
API controllers, endpoints and DTOs that silence the rule: they go away with the move to GraphQL
```

```text
Any change of a route, an answer, stored data or a log text
```

## Decisions

```text
Maintainer 2026-12-26: every type is split, no suppression is kept
```

#### Status

Confirmed


```text
Maintainer 2026-12-26: RefinementViewQuery is split here, not in the GraphQL Story of its module
```

#### Status

Confirmed


```text
Maintainer 2026-12-26: the slow tests of SkipUnchangedForecasts move in a test lane beside S2, not inside it
```

#### Status

Confirmed


```text
Maintainer 2026-12-26: rigor thorough for S2, standard for the other slices
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
B1: deciding which mappings write back and working out the value of a field are two classes
```

#### Promises

P1

P5

#### Depends on

None.

#### Slice work

S

```text
The value of a field can be read and tested without the code that writes
```

##### Rework

None.

### S2

```text
B2: how many, the inputs of a forecast, its runs and the forecast of a unit are four classes
```

#### Promises

P2

P5

#### Depends on

S1

#### Slice work

M

```text
The code that asks how many stands apart from the forecast of a unit
```

##### Rework

None.

### S3

```text
B3: deciding which demo items were blocked and writing their history are two classes
```

#### Promises

P3

P5

#### Depends on

S1

#### Slice work

S

```text
The history can be tested without an event
```

##### Rework

None.

### S4

```text
B4: loading demo data is a short list of steps, each step a class of its own
```

#### Promises

P3

P5

#### Depends on

S1

#### Slice work

M

```text
A step of the demo data can be changed alone
```

##### Rework

None.

### S5

```text
B5: the refinement view of a unit and the log of one item are two classes, each used only by the caller that needs it
```

#### Promises

P4

P5

#### Depends on

S1

#### Slice work

S

```text
The move to GraphQL finds one question per class
```

##### Rework

None.
