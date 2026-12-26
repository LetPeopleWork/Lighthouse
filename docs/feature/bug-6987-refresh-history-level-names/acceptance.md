# Acceptance brief: bug\-6987\-refresh\-history\-level\-names

## Slices

### S1

##### Covers

P1

```text
A System Admin opens Refresh History of an organisation with renamed levels, one above the second, whose units on every level were refreshed, also before this change
```

```text
Every unit reads its own level's word and its name, and the figures and sentences of one unit use its level's word for an item
```

```text
Each unit is named the way the organisation names its level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

words the figures and sentences of a unit with its level\'s word for an item

```text
The page words units rightly but the history answers a wrong level for a stored refresh; the port-level test Every_row_says_the_level_of_its_unit_on_any_level guards that
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin opens the Entity list and the overview of a history with units on three levels and a forecast
```

```text
Entries and bars run from the lowest level up, by name within a level, with the forecasts last
```

```text
The list and the bars read in the order of the organisation's levels
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

lists the units from the lowest level up\, by name within a level\, with the forecasts last\, and labels the bars alike

```text
Two or more forecasts come in any order among themselves
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin opens Refresh History while the level names are still on their way, and when they cannot be read
```

```text
The spinner stays until history and level names are answered; when only the level names fail, the Terminology words stand in
```

```text
No fixed or guessed names are shown while loading, and the history stays readable when level names fail
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

keeps the spinner while the level names are on their way\, although the history is there

```text
With the level names unreadable, the upper units come in any order among themselves; the Terminology fallback itself is pinned by the test that uses the Terminology words when only the level names cannot be read
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On Refresh History every unit shows the word of its own level, on levels above the second and on refreshes recorded before this change too; no unit shows a generic or another level's word.
```

```text
Sees only the names shown; cannot tell whether a name was recomputed or came from a stale record, and does not show the level structure behind the word.
```

yes

no

None.

#### E2

##### Promises

P2

```text
On Refresh History entries appear from the lowest level upward, sorted by name within each level, with the forecast entries after all history entries.
```

```text
Sees one page's order only; does not establish order when several levels, duplicate names or no forecasts are present at once.
```

yes

no

None.

#### E3

##### Promises

P3

```text
On Refresh History the loading spinner stays while history or level names are still pending; when only the level names fail, the page shows the Terminology words instead of level names and the spinner clears.
```

```text
Sees the final state only under the conditions the capture makes; a slow or partly failed connection that is not reproduced cannot show whether the spinner clears too early or too late.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
