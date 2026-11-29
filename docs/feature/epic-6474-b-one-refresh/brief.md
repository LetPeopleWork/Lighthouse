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
A Portfolio's default-size guess settings and its forecast input fingerprint each move to their owner's record keyed by the Portfolio id (the default-size guess to Work Items, the fingerprint to Forecasting); the Size Estimate, Feature Owner and Dependency fields with their follows-the-default sources, IgnoreDependencies and the owning Team stay on the Portfolio; every Portfolio settings payload and every forecast answer stays as today.
```

#### Amendment

```text
Benjamin Huser-Berta (maintainer), 2026-11-29, in chat
```

```text
Amend P1 to the design: two records with their own owners per the DESIGN correction in feature-delta.md, mapping fields stay on the Portfolio.
```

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
Settings, Organization, Refresh and ordering holds one value per level, the oldest the data of any unit on that level may be in minutes (default 300 on a new install), named in the configured words, instead of two refresh types with three numbers each; after the upgrade each level takes its own Interval plus Refresh After, so no Team or Portfolio refreshes less often than before; a refresh is requested no later than when a unit's data reaches its level's value (a failed or slow tracker fetch can still leave it older), and the first check runs after Start Delay, which is no longer an organisation setting.
```

#### Amendment

```text
Benjamin Huser-Berta (maintainer), 2026-11-29, in chat (P3 wording approved)
```

```text
Precision only: minutes are whole numbers, so the request comes no later than the value, not strictly before it (model counterexample at a value of 1).
```

### P4

Outcome

```text
Permissions, free-tier limits, report owners and snapshot owners resolve through the unit and its level; every stored value, wire value, status and API answer stays as today and System Admin is unchanged, except that the free-tier limit messages name the level's configured unit word (plural, or singular for a limit of 1).
```

#### Amendment

```text
Benjamin Huser-Berta (maintainer), 2026-11-29, in chat
```

```text
Amend P4 to maintainer decision MA5: free-tier messages use the level's configured unit word.
```

## Scope

None.

```text
Level 3 and beyond (Epic 6455); a freshness value per level; the Organisation shell and the visible level slices (features C and D).
```

## Decisions

```text
The per-level freshness values live on Settings, Organization, Refresh and ordering for now and move to each level's own page once Organisation shows the levels (feature C of Epic 6474, slices 05 and 06), step by step per ADR-271.
```

#### Status

Confirmed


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
