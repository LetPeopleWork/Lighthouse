# Product brief: epic\-6455\-d\-progress\-per\-unit\-below

## Request

```text
Story 6920: on level 3 and up, an item's Progress shows each unit below that holds its children, the same component and look as level 2's Teams (DL52); and a level-3 unit's items tab uses its own items word (W15).
```

## Work

M

```text
A reader of a Strategy sees which Portfolios carry each Initiative and how far each is, and can open them, as they already can for Epics and Teams; the items tab speaks the unit's own word.
```

### Rework

None.

## Promises

### P1

Outcome

```text
A reader on a unit's item at level 3 or up sees its Progress per unit one level below that holds the item's children, in the same component and look as level 2's Teams: each name links to that unit's page, and the details icon opens the dialog of the item's children in that unit. One holder shows Overall only; several holders show Overall plus one row each.
```

#### Amendment

None.

### P2

Outcome

```text
A reader of a level-3 unit's items tab sees the unit's own items word (tab, search placeholder, name column), the same way on every level.
```

#### Amendment

None.

### P3

Scenario

```text
Strategy reader sees which Portfolios carry an Initiative and how far each is
```

```text
an Initiative of a Strategy has children held by two Portfolios, one of which the reader may open and one not
```

```text
the reader views the Initiative's Progress
```

```text
Overall plus one row for the readable Portfolio appear, its name links to that Portfolio's page, the details icon opens the dialog of the Initiative's children in it, and the unreadable Portfolio has no row and no name while its children still count in Overall
```

#### Amendment

None.

### P4

Scenario

```text
Level-3 unit's items tab speaks the unit's own word
```

```text
a level-3 unit whose items word is set to a custom term
```

```text
the reader opens that unit's items tab
```

```text
the tab, the search placeholder and the name column use that term, exactly as the same tab does on any other level
```

#### Amendment

None.

### P5

Outcome

```text
An upper item's Progress and details read the real units below and the item's own children on every level
```

#### Amendment

None.

## Scope

None.

```text
Nothing else excluded: no change to level 2 behaviour beyond sharing the same component, no new level-number branches, no change to other tabs or the item-list columns beyond the items word.
```

## Decisions

```text
Maintainer decisions DL50, DL52 and W15 bind this feature; sketch approved; no level-number branch (DL13); touched Portfolio/Team names renamed (DL14).
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
On a level-3 or higher unit's item, Progress shows each readable unit below as a named link with a details icon, Overall alone for one holder or Overall plus rows for several, and unreadable holders only in Overall
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

M

```text
A reader sees which units below carry each item and how far each is, and opens them
```

##### Rework

None.

### S2

```text
A level-3 unit's items tab shows the unit's own items word in tab, search placeholder and name column
```

#### Promises

P2

P4

#### Depends on

None.

#### Slice work

S

```text
The items tab speaks the unit's own word
```

##### Rework

None.

### S3

```text
An upper item's Progress names the units below that hold its items through the real list service, its details icon lists the item's own children through one read common to every level, and an ADO item whose parent link was added from the parent's side gets its parent on the next update
```

#### Promises

P5

#### Depends on

None.

#### Slice work

None.
