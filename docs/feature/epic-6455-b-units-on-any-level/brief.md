# Product brief: epic\-6455\-b\-units\-on\-any\-level

## Request

```text
Epic 6455, feature B (as many levels as needed), Stories 6851, 6841, 6852, 6842 and 6844: a System Admin adds a level anywhere above the Teams; a unit is created on any level from the Overview and lists its items from Jira or Azure DevOps; a Delivery's date comes from one completion outlook that names why there is none; items on levels above the Teams show a date blended from the level below, or why there is none, and their progress; each connection sets how items find their parent per level, and each unit counts its items without a parent on the next level.
```

## Work

L

```text
An organization has as many levels above the Teams as it needs, and each level's units list their items with dates, progress and parents
```

### Rework

None.

## Promises

### P1

Outcome

```text
A Premium System Admin adds a level on top of the levels above the Teams; it gets the next level id, starts with no types ticked, and the units below it keep their settings and history; the set-up sentence names every level
```

#### Amendment

```text
maintainer decision R2, 2026-12-14 (feature-delta.md DL16)
```

```text
levels are added only on top
```

### P2

Outcome

```text
Adding a level above the second without Premium is refused, naming Premium, and the structure stays as it was
```

#### Amendment

None.

### P3

Outcome

```text
Adding and removing a level is counted in usage data as LevelAdded and LevelRemoved, carrying only the level's place counted from the Teams, never its name or id
```

#### Amendment

None.

### P4

Outcome

```text
The Overview shows one table per level, highest first, each with its own Add button; a unit created on any level, also level 3, refreshes from Jira or Azure DevOps, lists its items on its page, and is opened with the rights of an upper unit
```

#### Amendment

None.

### P5

Outcome

```text
A Delivery's date comes from one completion outlook: a part without a forecast means no date and the reason is named; a Feature with no Work Items and no default size now stops the date; a finished item without children counts as done; other dates stay as they are
```

#### Amendment

None.

### P6

Outcome

```text
An item on a level above the Teams shows a likely-by date blended level by level from the Teams' forecasts beneath it, or the named reason there is none; an open item on level 3 or higher without children has no forecast, and there is no default size above level 2
```

#### Amendment

None.

### P7

Outcome

```text
An item on a level above the Teams shows its progress as the done and total items of the level directly below (Work Items on level 2), shown as - when it has none
```

#### Amendment

None.

### P9

Outcome

```text
Each unit page counts its items that have no parent on the next level up, and never hides them; while the count loads it shows nothing, and when it cannot be loaded it shows one line with a Retry
```

#### Amendment

```text
maintainer decision DL18, 2026-12-15 (feature-delta.md)
```

```text
the per-level parent-source default on the connection moved to Epic 6349
```

## Scope

None.

```text
Metrics, roles, reports and Deliveries on upper units, removing any empty level, and the free tier on many levels: feature C
```

```text
Linear initiatives, CSV items of any level, and CLI and MCP on any level: feature D
```

```text
Write-back above level 2: Epic 6349
```

```text
Help for restructuring, and safeguards while a structure is being reconfigured
```

```text
the per-level parent-source default on the connection: Epic 6349
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A System Admin adds a level anywhere above the Teams, and the set-up sentence names every level
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
A unit is created on any level from the Overview, and its page lists its items from the tracker
```

#### Promises

P4

#### Depends on

S1

#### Slice work

None.

### S3

```text
A Delivery's date comes from one completion outlook, and a Feature without Work Items now stops it
```

#### Promises

P5

#### Depends on

S1

#### Slice work

None.

### S4

```text
Items on levels above the Teams show a date, or why there is none, and their progress
```

#### Promises

P6

P7

#### Depends on

S2

S3

#### Slice work

None.

### S5

```text
See which items have no parent: each unit page counts its items that have no parent on the next level up
```

#### Promises

P9

#### Depends on

S2

#### Slice work

None.
