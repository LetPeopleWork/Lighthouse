# Product brief: story\-6922\-active\-work\-on\-any\-level

## Request

```text
Active Work on any level: an item is active when any item below it is (Story #6922, Epic 6455). Maintainer rule 2026-12-18: an item on any level is active when any of its children is active, walking down to the Teams that work on it, on any number of levels; the level-2 item keeps today's check; the tooltip names the Teams at work in the configured terms.
```

## Work

M

```text
On a unit page of any level, the Active Work column tells which items are being worked on and by which Teams, instead of showing every row of level 3 and up as idle.
```

### Rework

None.

## Promises

### P1

Outcome

```text
On a unit page of any level, an item shows as active when some Team has a work item in progress anywhere below it, at any depth; an item with nothing in progress below it shows the idle hourglass. The item right above the Teams keeps today's check (a Team has one of its work items in progress).
```

#### Amendment

None.

### P2

Outcome

```text
Hovering an active item names the Teams at work below it that the reader may see, as links, in today's sentence with the configured words: "This {item word of the level} is actively being worked on by: {Teams}"; an idle item says "No {Team-level plural} are currently working on this {item word}".
```

#### Amendment

None.

### P3

Outcome

```text
An item that is active only through Teams the reader may not see still shows as active, and its tooltip reads "This {item word} is actively being worked on." with no list; no hidden Team is named.
```

#### Amendment

None.

### P4

Scenario

```text
Odd parent links neither loop nor double-count
```

```text
parent links with a cycle, a reference id stored twice, a child held by another unit and an item without a reference id
```

```text
the unit page reads its items' active work
```

```text
the walk ends, each Team is named once, the other unit's child counts, and the item without a reference id is not walked
```

#### Amendment

None.

## Scope

```text
The Active Work column and its tooltip on the item list of a unit page on any level above the Teams.
```

```text
Reuse of the existing walk below an item (any depth, cycle-safe); the readability filter of Teams stays.
```

```text
Changing what counts as in progress for a Team (the work item states stay as they are).
```

```text
Docs prose and screenshots: deferred to the joint Epic 6455 + 6349 finalize (maintainer 2026-12-20).
```

```text
A usage-data event (maintainer 2026-12-20: N/A, the indicator is passive).
```

## Decisions

```text
D1 (maintainer 2026-12-20): keep today's tooltip sentences; only the words become configurable (item word of the level, Team-level word).
```

#### Status

Confirmed


```text
D2/D4 (maintainer 2026-12-20): an item active only through Teams the reader may not see shows active; the tooltip lists only readable Teams and, when none, reads 'This {item word} is actively being worked on.'
```

#### Status

Confirmed


```text
D3 (maintainer 2026-12-20): the Team always decides; an item on any level is active when some Team has a work item in progress anywhere below it; no unit in between decides on its own.
```

#### Status

Confirmed


```text
D5 (maintainer 2026-12-20): no usage-data event; no platform risk.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A level-3 unit page shows each item active or idle by the in-progress work of the Teams anywhere below it, with the readable Teams named in the configured words, and active-without-names when none is readable.
```

#### Promises

P1

P2

P3

P4

#### Depends on

None.

#### Slice work

M

```text
The Active Work column is right on every level
```

##### Rework

None.
