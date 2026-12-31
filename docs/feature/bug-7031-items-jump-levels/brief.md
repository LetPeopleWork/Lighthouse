# Product brief: bug\-7031\-items\-jump\-levels

## Request

```text
Bug 7031, Items jump levels: items appear under an item although they sit on another level. A Milestone (level 5) shows overall progress 12/12 while the only unit row below it, the Business Epic Portfolio, says 3/3; another Milestone lists a unit of a much lower level as a row. It should not show up there: a Milestone (level 5) should only show Business Epics (level 4). In that system people link items as they like, so many items skip a level or more, and parents come from various sources.
```

## Work

M

```text
A reader can trust that an item above the Teams counts, lists and forecasts only from the level directly below it
```

### Rework

None.

## Promises

### P1

Outcome

```text
Progress of an item above the Teams counts only the items on the level directly below that name it as parent, so Overall equals the sum of its unit rows when every child sits in one unit the reader may open
```

#### Amendment

None.

### P2

Outcome

```text
A unit on any other level, and an item that no unit holds, never shows up under an item above the Teams, nor in its size, its dates or its Teams
```

#### Amendment

None.

### P3

Outcome

```text
The details of an item above the Teams list the same children its progress counts, and no Work Items of Teams that skip the levels in between
```

#### Amendment

None.

### P4

Outcome

```text
An item right above the Teams shows its progress and lists its Work Items as before, and a child in a unit the reader may not open still counts without being named
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
An item above the Teams counts, sizes, forecasts and lists only the items that name it as parent and are held by a unit on the level directly below
```

#### Promises

P1

P2

P3

P4

#### Depends on

None.

#### Slice work

None.
