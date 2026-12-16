# Acceptance brief: epic\-6455\-s\-level3\-page\-fixes

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a unit of any level above the Teams, opening the items tab shows the unit's items instead of a load failure, together with both notes: the note for items another unit holds and the note for items without a parent.
```

```text
A passing oracle may check one level or one note only; it does not show every upper level, nor that both notes appear together with real items, nor that no error banner flashes.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
In the settings of a unit on any level above the Teams, running the size check completes and shows its result; it never shows a size-check failure for a unit that exists.
```

```text
An oracle on one level cannot show that every upper level works, nor that a transient failure message is absent from what the user sees.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
For a unit more than one level above the Teams, the Teams it contains are found and listed, and each of its items shows its size and its children, though they are reached through the units in between.
```

```text
Data-level checks do not show the user sees the correct Teams, sizes and children on the page; two-level depth only may hide deeper levels.
```

yes

None.

None.

#### E4

##### Promises

P4

```text
Opening the settings of a unit on the level right above the Teams shows Default size, Ownership, Estimation field and Dependencies; on every other upper level these four sections are absent and all other sections look and work as before.
```

```text
A presence check does not show absence on each other level, nor that the remaining page is unchanged, nor that the level right above the Teams did not lose its sections.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
