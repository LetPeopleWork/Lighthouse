# Product brief: epic\-6455\-p\-preparation

## Request

```text
Epic 6455, feature P (preparation), Stories 6846 to 6849: addresses of a level use its number, not a word people can rename, before the next release; the throughput of a unit becomes a type of its own; settings kept twice on Team and Portfolio are read from the module that owns them; history, roles and logs know the level of their unit. Nothing else visible changes.
```

## Work

L

```text
Units on any level can be built without changing what anyone sees today
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every address and answer of the API that names a level uses the level's number: 1 for the Teams, 2 for the level above. The words Team and Portfolio are no longer accepted or returned there
```

#### Amendment

None.

### P2

Outcome

```text
The Organization pages, Connection mapping, upgrade notes and data freshness settings of the app work as before with the numbers
```

#### Amendment

None.

### P3

Outcome

```text
Forecasts, throughput charts, predictability and process behavior charts show the same numbers as before for the same data, and no forecast is computed again because of the upgrade
```

#### Amendment

None.

### P4

Outcome

```text
Every setting of a Team or a Portfolio shows and applies the value it did before, including in demo data
```

#### Amendment

None.

### P5

Outcome

```text
Snapshots, permissions, group rules, API key permissions, refresh logs and type loss notices carry the level number of their unit, for rows from before the upgrade and for new rows
```

#### Amendment

None.

### P6

Scenario

```text
Unknown level number
```

```text
an organization with levels 1 and 2
```

```text
a client asks for level 99
```

```text
the answer is 404, as for an unknown level today
```

#### Amendment

None.

## Scope

None.

```text
No Units table, no unit number counter, no third level: those start with slice A2 and B1
```

```text
No change of the text level keys stored in the database
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A client that asks for level 1 or 2 by number gets that level; asking by the word Team gets no level; the app works as before
```

#### Promises

P1

P2

P6

#### Depends on

None.

#### Slice work

None.

### S2

```text
A unit's throughput is a value of its own and Forecasting decides which days and items a forecast draws from, with every number unchanged
```

#### Promises

P3

#### Depends on

S1

#### Slice work

None.

### S3

```text
Every setting of a Team or Portfolio is read from the module that owns it, with every answer unchanged
```

#### Promises

P4

#### Depends on

S2

#### Slice work

None.

### S4

```text
Every stored unit kind outside the foreign keys also says its level number, for old and new rows
```

#### Promises

P5

#### Depends on

S1

#### Slice work

None.
