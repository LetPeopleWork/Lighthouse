# Product brief: epic\-6455\-s\-level3\-page\-fixes

## Request

```text
Bugfix before feature C of Epic 6455, from the maintainer's walkthrough of feature B on a level-3 unit (My Initiatives, ADO type Initiatives): W2 the items tab and both notes fail to load; W8 settings show 'Couldn't check this Portfolio's size.'; W3 the unit finds no Teams ('Epic WIP: 0 Teams'); W4 the level-3 item knows no children (Size 0, hasNoChildWorkItemsYet true); W9 settings show Default Epic Size, and by DL33 Ownership, Estimation field and Dependencies too, which belong to the level right above the Teams only
```

## Work

M

```text
A unit on any level above the Teams shows its items, its Teams, its items' children and only the settings that apply to its level
```

### Rework

None.

## Promises

### P1

Outcome

```text
A unit on any level above the Teams lists its items on its items tab, with both notes (items another unit holds, items without a parent), instead of failing to load
```

#### Amendment

None.

### P2

Outcome

```text
The size check in a unit's settings works on every level above the Teams; a unit that exists never shows a size-check failure
```

#### Amendment

None.

### P3

Outcome

```text
A unit above the level right above the Teams finds its Teams, and its items find their size and children, through the items below them
```

#### Amendment

None.

### P4

Outcome

```text
The settings of a unit show Default size, Ownership, Estimation field and Dependencies only on the level right above the Teams; on every other upper level these sections are absent and the rest of the page is unchanged
```

#### Amendment

None.

### P5

Outcome

```text
The create wizard of a unit on any level, the Teams level included, names the unit with its own level's word: the name field, the default name, and the sentences that refer to the unit
```

#### Amendment

```text
maintainer decision DL39, 2026-12-18 (feature-delta.md)
```

```text
the create wizard still named every upper unit a Portfolio (W13), found after S2
```

## Scope

```text
The unit page and settings of upper units: items tab and its notes, the size check, the Teams and children of upper items, which settings sections show per level
```

```text
Deliveries and Reports on level 3 (W5, W6: feature C3 and C2), access role words (W11, W12: C2), metric and page words and the top-bar Ranking name (W1, W7: C1), the parent link written by the ADO refresh unless shown broken, a backend gate on level-2-only settings (Epic 6349)
```

## Decisions

```text
DL33: Default size, Ownership, Estimation field and Dependencies belong to the level right above the Teams only; units on other upper levels do not show them; stored values stay untouched
```

#### Status

Confirmed


```text
DL37: approved sketch, the settings page of a unit on level 3 or higher is today's page without those four sections and without the size-check failure line
```

#### Status

Confirmed


```text
DL39: the create wizard takes every word naming the unit from its level, on every level; the wizards are named after leaf and upper units, not Teams and Portfolios
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A level-3 unit's items tab lists its items and shows both notes
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.

### S2

```text
A level-3 unit's settings show no size-check failure
```

#### Promises

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
A level-3 unit names the Teams working beneath it, and its item shows the size and children it has through the level below
```

#### Promises

P3

#### Depends on

None.

#### Slice work

None.

### S4

```text
A level-3 unit's settings show none of Default size, Ownership, Estimation field, Dependencies; a level-2 unit's settings still show all four
```

#### Promises

P4

#### Depends on

None.

#### Slice work

None.

### S5

```text
Creating a unit on level 3 names it with the level's word (Strategy Name, New Strategy); the Teams level uses its own word
```

#### Promises

P5

#### Depends on

None.

#### Slice work

S

```text
A person creating a unit on any level sees that level's own word instead of Portfolio
```

##### Rework

None.
