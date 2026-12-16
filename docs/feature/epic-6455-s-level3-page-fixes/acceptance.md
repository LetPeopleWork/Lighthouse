# Acceptance brief: epic\-6455\-s\-level3\-page\-fixes

## Slices

### S1

##### Covers

P1

```text
Open the items tab of a unit on level 3 whose list can be read only for that level and number
```

```text
The grid lists the unit's items, the held-elsewhere note names the items another unit holds, the without-parent note shows its count, and no failure look appears
```

```text
A level-3 unit's items tab lists its items and shows both notes instead of failing to load
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

lists the unit\'s items and shows both notes on level 3

```text
The tab asks for the unit with no level, or the level 2 route, and still draws rows from a lenient fake
```

###### Obligations


##### Covers

P1

```text
Open a level-2 unit with items and both notes, then move the tab to a level-3 unit with the same number
```

```text
The level-2 unit shows its items and both notes; right after the move none of its items stay shown, and the level-3 unit then shows its own items
```

```text
A unit on another level with the same number never shows another unit's items, and a level-2 unit keeps its notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

never shows the list of a level\-2 unit for a level\-3 unit with the same number

```text
The list is kept under the unit number alone, so the first answer stays shown as the second's, or the level-2 notes are dropped
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a level-3 unit
```

```text
The request goes to the level-3 unit items route and rows, parents and active work are read
```

```text
A unit's items come from the route of its own level and number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a unit on level 3\'s list at its own address and read rows\, parents and active work from the answer

```text
Every unit goes to the legacy portfolio route or the level segment is fixed to 2
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a level-2 unit
```

```text
The request goes to the level-2 unit items route
```

```text
A level-2 unit keeps listing its items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a unit on level 2\'s list at its own address and read rows\, parents and active work from the answer

```text
The level segment is fixed to 3
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a team
```

```text
The request goes to the team feature-list route
```

```text
A team's list is unchanged
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a team\'s list at its own address and read rows\, parents and active work from the answer

```text
Teams are sent to a levels route
```

###### Obligations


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
