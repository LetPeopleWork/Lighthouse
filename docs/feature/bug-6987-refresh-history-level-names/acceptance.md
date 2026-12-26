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

#### E4

##### Promises

P1

```text
On Refresh History every unit is named by its own level's word, including units on levels above the second and units from refreshes recorded before this change, whenever the level names can be read.
```

```text
Sees only the names displayed on the page; cannot tell whether a name was recomputed or came from a stale record, does not show the level structure behind the word, and does not show whether the level names were actually readable at capture time.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

### E2

met

#### Observations

```text
Probe names (refresh-history-show names), demo instance renamed to 3 levels: level1 Squad (items Tickets), level2 Product (items Epics), level3 Initiative (items Goals); every unit refreshed. Units: Team Voyager, Team Zenith (level1); Project Apollo, Project Orion (level2); Program Artemis, Program Odyssey (level3). Real browser, Settings System Refresh History, Entity list top to bottom: All (Aggregate); Squad: Team Voyager; Squad: Team Zenith; Product: Project Apollo; Product: Project Orion; Initiative: Program Artemis; Initiative: Program Odyssey; Forecast: Program Artemis; Forecast: Program Odyssey; Forecast: Project Apollo; Forecast: Project Orion. Bars left to right show the same 10 labels in the same order. Exit 0.
```

```text
Probe slow-and-failing, case level names slow: names arrive about 6 s. At about 2.5 s spinners 1, text Refresh History. After arrival the Entity list is the same as O1: All (Aggregate); Squad: Team Voyager; Squad: Team Zenith; Product: Project Apollo; Product: Project Orion; Initiative: Program Artemis; Initiative: Program Odyssey; Forecast: Program Artemis; Forecast: Program Odyssey; Forecast: Project Apollo; Forecast: Project Orion. Spinner state between 2.5 s and arrival not sampled; spinner clearing at the moment of arrival not sampled.
```

### E3

met

#### Observations

```text
Probe slow-and-failing, case level names slow: names arrive about 6 s. At about 2.5 s spinners 1, text Refresh History. After arrival the Entity list is the same as O1: All (Aggregate); Squad: Team Voyager; Squad: Team Zenith; Product: Project Apollo; Product: Project Orion; Initiative: Program Artemis; Initiative: Program Odyssey; Forecast: Program Artemis; Forecast: Program Odyssey; Forecast: Project Apollo; Forecast: Project Orion. Spinner state between 2.5 s and arrival not sampled; spinner clearing at the moment of arrival not sampled.
```

```text
Probe slow-and-failing, case level names cannot be read: general terms from the public terminology endpoint as printed: Work Item = Ticket, Feature = Epic, Team = Squad, Portfolio = Product. At 4 s spinners 0, text Refresh History Entity All (Aggregate) Entity Total Items Fetched 953 Avg Duration 0.33 s Max Duration 1.39 s Avg Items Avg Duration (s) Squad: Team Voyager Squad: Team Zenith Product: Project Apollo Product: Project Orion Product: Program Artemis Forecast: Program Artemis Forecast: Project Apollo Forecast: Project Orion 0 100 200 300 400 Avg Items 0.0 0.5 1.0 1.5 Avg Duration (s). Full Entity list: All (Aggregate); Squad: Team Voyager; Squad: Team Zenith; Product: Project Apollo; Product: Project Orion; Product: Program Artemis; Product: Program Odyssey; Forecast: Program Artemis; Forecast: Program Odyssey; Forecast: Project Apollo; Forecast: Project Orion. The two level-3 units (Program Artemis, Program Odyssey) read Product, the level-2 general word, not Initiative. Order is by true level then name, forecasts after history.
```

```text
Probe slow-and-failing, case history slow: history arrives about 6 s. At about 2.5 s spinners 1, text Refresh History. After arrival the Entity list shows the level words (Squad, Product, Initiative, Forecast) in the same order as O1. Spinner clearing at arrival not sampled.
```

```text
Probe slow-and-failing, case history cannot be read: at 4 s spinners 0, text Refresh History Could not load refresh history.
```

### E4

met

#### Observations

```text
Probe refresh-history-show names (exit 0). Demo instance, 3 levels renamed, all units refreshed. Level 1 Squad (Tickets), level 2 Product (Epics), level 3 Initiative (Goals). Refresh log units: Team Voyager/Zenith (level 1), Project Apollo/Orion (level 2), Program Artemis/Odyssey (level 3, Forecast and Portfolio types). Stored rows of earlier kinds 0,1,2 are present with kinds 1,2 stored at level 2 for Program Artemis/Odyssey. Settings, System, Refresh History in browser: Entity list in order: All (Aggregate); Squad: Team Voyager; Squad: Team Zenith; Product: Project Apollo; Product: Project Orion; Initiative: Program Artemis; Initiative: Program Odyssey; Forecast: Program Artemis; Forecast: Program Odyssey; Forecast: Project Apollo; Forecast: Project Orion. Bars left to right use the same labels. Overview captions: Total Items Fetched, Avg Duration, Max Duration, Avg Items, Avg Duration (s), Avg Items, Avg Duration (s). Team Zenith chosen captions: Total Runs, Max Tickets Placed From Links Naming More Than One Parent, Avg Tickets, Avg Duration, Min Duration, Max Duration; chart axes Tickets, Duration (s). Project Apollo chosen captions use Epics (Max Epics Placed..., Avg Epics); chart axis Epics. Program Artemis chosen captions use Goals (Max Goals Placed..., Avg Goals); chart axis Goals.
```

```text
Probe refresh-history-show slow-and-failing (exit 0). Same demo instance as names probe; general terms from terminology endpoint: workItem Ticket, feature Epic, team Squad, portfolio Product. Level names slow (about 6 s): at about 2.5 s spinner count 1, text Refresh History, no unit names in text; then Entity list final: Squad: Team Voyager, Squad: Team Zenith, Product: Project Apollo, Product: Project Orion, Initiative: Program Artemis, Initiative: Program Odyssey, Forecast rows last. Level names unreadable (history readable): at 4 s spinner count 0; Entity list: Squad: Team Voyager, Squad: Team Zenith, Product: Project Apollo, Product: Project Orion, Product: Program Artemis, Product: Program Odyssey, Forecast: Program Artemis, Forecast: Program Odyssey, Forecast: Project Apollo, Forecast: Project Orion; overview axis Avg Items. Level-3 units read Product (general term for second level) in this fallback. History slow (about 6 s): at 2.5 s spinner 1; final Entity list with Initiative labels. History unreadable: at 4 s spinner 0, text Could not load refresh history.
```
