# Product brief: story\-7034\-words\-of\-the\-level

## Request

```text
Each text uses the word of the level it speaks about. Where a text is about several levels, it is worded so that it holds for all of them. One entry point gives the words of a unit, and a check fails when code goes around it; the files that do so today are on a list that may only shrink.
```

## Work

M

```text
Every text names units and items with the words of the level it speaks about, on every level
```

### Rework

None.

## Promises

### P1

Outcome

```text
A text about one unit names it, and its items, with the words of that unit's level, on every level.
```

#### Amendment

None.

### P2

Outcome

```text
A text about several levels lists every level the organisation has, in its own words. It never leaves one out and never names one it does not have; with one level it names just that level.
```

#### Amendment

None.

### P3

Outcome

```text
While the levels load or cannot be read, texts about the two lowest levels show their words at once, a text about a higher level leaves the unit word out, and a list of levels says no unit word. No page waits for a word.
```

#### Amendment

None.

### P4

Outcome

```text
Code that reads the terms for units and items directly, or types a unit word into a text, fails the check unless its file is on the list, and the list can only shrink.
```

#### Amendment

None.

### P5

Outcome

```text
Messages from the backend that a user reads name no unit, so they are right on every level.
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
The dialog that creates a Delivery and the Delivery timeline of a unit on any level speak that level's words, and new code cannot go around the one entry point.
```

#### Promises

P4

P1

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
The activity list, the messages about members, the limit for free users, the page of a unit that is not available, the reason why an item cannot be moved and the upgrade notes use the word of the unit's own level.
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

None.

### S3

```text
Update all, the overview without access, the access pages, the reports pages, the onboarding steps and the warnings before data is deleted list every level of the organisation.
```

#### Promises

P2

P3

#### Depends on

S1

#### Slice work

None.

### S4

```text
Refusals and results from the backend read right on every level, because they name no unit.
```

#### Promises

P5

#### Depends on

None.

#### Slice work

None.

### S5

```text
The question before an update counts the units of every level apart and leaves out levels with none.
```

#### Promises

P2

P3

#### Depends on

S1

#### Slice work

None.
