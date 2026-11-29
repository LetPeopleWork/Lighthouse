# Product brief: epic\-6474\-b\-one\-refresh

## Request

```text
Epic 6474 feature B: slices 10, 12, 16 and 13 of docs/feature/epic-6474-one-structure. Feature-level settings move to an extension keyed by unit id; one refresh per unit with steps chosen by level; one organisation setting says how fresh the data must be; permissions, free-tier limits, reports and history resolve through the unit and its level.
```

## Work

L

```text
Every remaining 'is it a Team or a Portfolio' branch in settings, refresh and ownership resolves through the unit and its level, so Epic 6455 can add a third level without a third copy; users see one freshness setting instead of six numbers.
```

### Rework

None.

## Promises

### P1

Outcome

```text
A Portfolio's Feature-level settings (default-size guess settings, the Size Estimate, Feature Owner and Dependency fields with their follows-the-default sources, IgnoreDependencies, the owning Team and the forecast input fingerprint) are held in one record per level-2 unit keyed by unit id; every Portfolio settings payload and every forecast answer stays as today.
```

#### Amendment

None.

### P2

Outcome

```text
Every Team and Portfolio refreshes through one refresh per unit whose steps are chosen by its level; the pinned numbers of every unit, the published refresh events and their order, and the update queue keys stay as today.
```

#### Amendment

None.

### P3

Outcome

```text
Settings, Organization, Refresh and ordering holds one value, the oldest any unit's data may be in minutes, instead of two refresh types with three numbers each; after the upgrade no Team or Portfolio refreshes less often than before, no unit's data gets older than the value while the server runs, and Start Delay is no longer an organisation setting while the server still waits before its first refresh.
```

#### Amendment

None.

### P4

Outcome

```text
Permissions, free-tier limits, report owners and snapshot owners resolve through the unit and its level; every stored value, wire value, message in the configured words and API answer stays as today, and System Admin is unchanged.
```

#### Amendment

None.

## Scope

None.

```text
Level 3 and beyond (Epic 6455); a freshness value per level; the Organisation shell and the visible level slices (features C and D).
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A Portfolio's Feature-level settings are read from and written to the level-2 unit's record; its settings payload and forecasts are unchanged (slice 10, ADO Story 6492).
```

#### Promises

P1

#### Depends on

None.

#### Slice work

M

```text
Upper levels stop carrying Portfolio-only settings.
```

##### Rework

None.

### S2

```text
Refreshing a Team or a Portfolio runs one refresh with level-chosen steps and gives the same numbers and events in the same order (slice 12, ADO Story 6494).
```

#### Promises

P2

#### Depends on

S1

#### Slice work

L

```text
One refresh pipeline instead of two.
```

##### Rework

None.

### S3

```text
Organization settings show one freshness value; units refresh before their data gets older than it (slice 16, ADO Story 6627).
```

#### Promises

P3

#### Depends on

S2

#### Slice work

M

```text
One understandable freshness setting.
```

##### Rework

None.

### S4

```text
Access, free-tier limits, report and snapshot owners resolve through the unit and its level with every stored and wire value unchanged (slice 13, ADO Story 6495).
```

#### Promises

P4

#### Depends on

S2

#### Slice work

M

```text
Ownership switches stop branching on Team or Portfolio.
```

##### Rework

None.
