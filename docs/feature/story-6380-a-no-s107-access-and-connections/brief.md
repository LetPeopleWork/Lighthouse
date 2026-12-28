# Product brief: story\-6380\-a\-no\-s107\-access\-and\-connections

## Request

```text
S07d Remove the remaining S107 suppressions on services. No non-API production type suppresses S107 (too many constructor parameters). Each one is removed by splitting, never by bundling. (Part A of two: the factory for tracker sign-in, the forecast run plan, API keys, connection health and OAuth. Part B: write-back, the forecast service, the two demo data types and the refinement view.)
```

## Work

M

```text
Access keys, connection health, sign-in with OAuth and the forecast plan are classes with one job each, and nothing a user sees changes
```

### Rework

None.

## Promises

### P1

Outcome

```text
Creating, listing, deleting and using an API key works exactly as before: the same answers and the same refusals, and a key limited to some units never gets more than its limit
```

#### Amendment

None.

### P2

Outcome

```text
The health of a connection is shown, checked on request and kept fresh exactly as before, and one connection that fails does not stop the others from being checked
```

#### Amendment

None.

### P3

Outcome

```text
Signing a connection in with OAuth, disconnecting it and using its token works exactly as before, and several callers that need a new token at the same time cause one renewal
```

#### Amendment

None.

### P4

Outcome

```text
Every way a connection can sign in to its tracker still works as before, and a forecast for the same data gives the same dates and probabilities as before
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
Part B: WriteBackTriggerService, ForecastService, DemoBlockedHistoryBackfillHandler, DemoDataService, RefinementViewQuery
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
Maintainer 2026-12-26: ConnectionHealthService is split here, not in the GraphQL Story of its module
```

#### Status

Confirmed


```text
Maintainer 2026-12-26: rigor standard for S1 and S3, thorough for S2 and S4
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A1: the factory for tracker sign-in and the forecast run plan are built without silencing the rule about too many constructor parameters
```

#### Promises

P4

P5

#### Depends on

None.

#### Slice work

S

```text
Two of the five suppressions go without a new type
```

##### Rework

None.

### S2

```text
A2: managing API keys and checking a key that was sent are two classes, and the sign-in with a key uses only the second
```

#### Promises

P1

P5

#### Depends on

S1

#### Slice work

M

```text
The check of a key can be read and tested without the code that manages keys
```

##### Rework

None.

### S3

```text
A3: showing the health of connections, checking one, and keeping them fresh are three classes, each used only by the callers that need it
```

#### Promises

P2

P5

#### Depends on

S1

#### Slice work

M

```text
The part that answers a screen stands apart from the checks
```

##### Rework

None.

### S4

```text
A4: signing in with OAuth and handing out a fresh token are separate classes, and a renewal still happens once for callers at the same time
```

#### Promises

P3

P5

#### Depends on

S1

#### Slice work

M

```text
The lock for renewals sits with the only code that needs it
```

##### Rework

None.
