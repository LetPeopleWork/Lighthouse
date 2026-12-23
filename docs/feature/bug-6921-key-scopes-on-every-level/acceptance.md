# Acceptance brief: bug\-6921\-key\-scopes\-on\-every\-level

## Slices

### S1

##### Covers

P1

```text
In the Create New API Key dialog, pick System on a new scope row; then complete a scope on a unit, switch its scope type to System, choose the access System administrator and click Create
```

```text
On the new row and after the switch, Access is not preselected. After the switch Target is empty and disabled and Create is disabled. After the access, Target is still empty and disabled, Create is enabled, and the key is created with the System scope, no unit and no level
```

```text
A key limited to System Admin can be created in the dialog, Access is the user's own choice, and nothing of a unit chosen before stays in it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

does not preselect Access when System is picked on a new row or instead of a unit\, empties and disables Target\, enables Create once Access is System administrator\, and creates a System administrator key with no Target

```text
A row set to System from the start could not be completed: the test completes a System scope only after switching from a unit
```

###### Obligations

None.

##### Covers

P1

```text
In the dialog, choose a unit level and an access; then change the scope type, which clears the access, choose the unit first and then the access
```

```text
Create is disabled with an access and no unit, disabled with a unit and no access, and enabled with both
```

```text
A scope on a unit needs both its unit and its access
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

keeps Create disabled for a scope on a unit while Target or Access is missing\, and enables it once both are chosen

```text
The key sent for a completed unit scope were wrong: this test reads only the Create button
```

###### Obligations

None.

##### Covers

P2

```text
Open the key list with a key limited to a unit on the Team level, on the Portfolio level and on the level above it, the Team and the higher unit sharing the same number
```

```text
The Scopes column shows Admin · unit name for each of the three units
```

```text
The key list names the unit of each of these scopes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

shows Admin · unit name for a Team and for units on the two levels above it\, also when units on different levels share a number

```text
Units above the Teams were looked up by number alone across those levels: the server numbers them uniquely, and the test data does the same
```

###### Obligations

None.

##### Covers

P2

```text
Open the key list while the Teams and the units of one higher level cannot be loaded, with a key that also names a unit that no longer is in its level's list
```

```text
Those scopes keep their number (Team #11, Portfolio #31, Portfolio #99), the units of the other levels, including a higher one, are still named, and the key's row offers no control but Delete
```

```text
A unit that cannot be loaded or is missing keeps its number, the other names stay, and no new control appears
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

keeps the number of a unit that cannot be loaded or is missing from its list\, offers no control but Delete in the key\'s row\, and still names the other units

```text
A failed level right above the Teams emptied the other names: that level is loaded here
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
In Create New API Key, with a System scope and an Access chosen (key named), Create is enabled; Target is empty and disabled; Access is not preselected; the created key is limited to System Admin.
```

```text
Does not observe the key list after creation (its Scopes text), nor keyboard focus or screen-reader state of the disabled Target, nor a name-less form.
```

yes

no

```text
Page capture of the dialog before and after choosing Access; key list capture after Create; report of the declared test command (command not supplied to this examiner).
```

#### E2

##### Promises

P2

```text
The Scopes column of the API key list shows each unit scope as Role · Unit name (for example 'Admin · Growth Strategy') for units on Teams, Portfolios and every higher level.
```

```text
Does not observe a unit on a level not captured, nor the column after a rename of the unit, nor the row layout at narrow widths.
```

yes

no

```text
Page capture of the key list with keys scoped to units on each level; report of the declared test command.
```

#### E3

##### Promises

P2

```text
When a unit's name cannot be loaded, its Scopes entry keeps the unit's number and the list still renders; no new control is shown.
```

```text
Does not observe the wait or loading look before the name arrives, nor a slow (not failed) load, nor an unloadable unit on a page with more rows.
```

yes

no

```text
Page capture of the key list with one unit made unloadable; report of the declared test command.
```

#### E4

##### Promises

P1

```text
A unit scope in Create New API Key keeps Create disabled until its unit is chosen; once the unit is chosen and Access is chosen (key named), Create is enabled.
```

```text
Does not observe units on levels other than those captured, nor a unit that fails to load in the picker, nor the created key's Scopes text.
```

yes

no

```text
Page capture of the dialog with a unit scope before and after choosing the unit; report of the declared test command.
```

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
O1: probe frontend-tests Settings/ApiKeys, 8 files, 54 passed, 0 failed (exit 0). Passed test ApiKeyScopeTargets.test.tsx 'Creating an API key limited to a scope > does not preselect Access when System is picked on a new row or instead of a unit, empties and disables Target, enables Create once Access is System administrator, and creates a System administrator key with no Target'. Simulated-browser render of real page; no page capture exists.
```

### E2

met

#### Observations

```text
O3: passed test ApiKeyScopeTargets.test.tsx 'The Scopes column of the API key list > shows Admin · unit name for every scope on every level, also when units on different levels share a number'. Scopes column text is Role · unit name on every level.
```

### E3

unmet

#### Observations

```text
O4: passed test ApiKeyScopeTargets.test.tsx 'The Scopes column > keeps the number of a Team or higher unit that cannot be loaded and still names the units on the other levels'. Unloadable unit keeps number; list renders.
```

```text
O6: no test name or report line shows absence of any new control beside an unloadable unit in the key list; no page capture, screenshot, or keyboard/screen-reader state is available from the probe output.
```

observation_gap

#### Waiver

None.

### E4

met

#### Observations

```text
O2: passed test ApiKeyScopeTargets.test.tsx 'keeps Create disabled for a scope on a unit while Target or Access is missing, and enables it once both are chosen'. Unit scope gating observed.
```
