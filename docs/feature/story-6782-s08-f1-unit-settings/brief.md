# Product brief: story\-6782\-s08\-f1\-unit\-settings

## Request

```text
Story 6782 (S08-F1): the staleness thresholds, the state mappings and the cycle-time definitions of a Team or Portfolio refuse a bad value themselves, when they are built, instead of in helper classes of the API. Behaviour-free.
```

## Work

M

```text
A bad unit setting cannot be built anywhere in the code, and nothing changes for the user
```

### Rework

None.

## Promises

### P1

Outcome

```text
Saving or creating a Team or Portfolio with a staleness threshold outside 0 to 365 days is refused with the same status and text as before, and the code offers no way to build such a threshold except when reading a stored row.
```

#### Amendment

None.

### P2

Outcome

```text
Saving or creating a Team or Portfolio with state mappings the rules refuse is refused with the same status and the same list of texts in the same order as before.
```

#### Amendment

None.

### P3

Outcome

```text
Saving or creating a Team with cycle times the rules refuse is refused with the same status and list as before on a Premium license, and is not checked without one.
```

#### Amendment

None.

### P4

Outcome

```text
When several settings are wrong at once, the first refusal is the same as before; a stored Team or Portfolio that breaks a rule still loads, and saving it keeps being forgiven exactly where it was.
```

#### Amendment

None.

## Scope

```text
The staleness thresholds, state mappings and cycle-time definitions of a Team or Portfolio
```

```text
Any change of a route, status, text, order of refusals, schema, DTO or screen
```

```text
Refinement settings and the baseline window (Story 6783)
```

```text
Rule sets and the throughput window: left as they are here; whether they leave the Story for good is an open question to the maintainer
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A staleness threshold outside 0 to 365 days is refused by the value itself, with today's answer and in today's order
```

#### Promises

P1

P4

#### Depends on

None.

#### Slice work

None.

### S2

```text
State mappings the rules refuse are refused by the value itself, with today's whole list of texts
```

#### Promises

P2

P4

#### Depends on

S1

#### Slice work

None.

### S3

```text
Cycle times the rules refuse are refused by the value itself, on a Premium license, with today's list
```

#### Promises

P3

P4

#### Depends on

S2

#### Slice work

None.
