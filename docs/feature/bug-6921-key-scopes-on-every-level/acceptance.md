# Acceptance brief: bug\-6921\-key\-scopes\-on\-every\-level

## Slices

### S1

##### Covers

P1

```text
In the Create New API Key dialog, choose scope type System, then the access System administrator, and click Create
```

```text
Before the access is chosen: Access is not preselected, Target is empty and disabled, Create is disabled. After it: Target is still empty and disabled, Create is enabled, and the key is created with the System scope and no unit
```

```text
A key limited to System Admin can be created in the dialog
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

enables Create for a System scope as soon as its access is chosen\, without any target\, and creates a System Admin key

```text
A row first set to a unit and then switched to System still carried the old unit: the test starts at System
```

###### Obligations

None.

##### Covers

P1

```text
In the dialog, choose a unit level as scope type and an access, then choose the unit
```

```text
Create is disabled while no unit is chosen and enabled once it is chosen
```

```text
A scope on a unit still needs its unit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

keeps Create disabled for a scope on a unit until its target is chosen

```text
Create were enabled for a unit row that has a unit but no access: the test chooses the access first
```

###### Obligations

None.

##### Covers

P2

```text
Open the key list with a key limited to a unit on the Team level, on the Portfolio level and on a level above it, the Team and the higher unit sharing the same number
```

```text
The Scopes column shows each of the three unit names
```

```text
The key list names the unit of every scope on every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

names the unit of every scope on every level\, also when units on different levels share a number

```text
Units above the Teams were looked up by number alone across those levels: the server numbers them uniquely, and the test data does the same
```

###### Obligations

None.

##### Covers

P2

```text
Open the key list while the units of one level cannot be loaded, with a key that also names a unit that no longer is in its level's list
```

```text
Both of those scopes keep their number (Portfolio #31, Portfolio #99) and the units of the other levels, including a higher one, are still named
```

```text
A unit that cannot be loaded keeps its number and the other names stay
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

keeps the number of a unit that cannot be loaded and still names the units on the other levels

```text
A Team that cannot be loaded printed something else than Team and its number: only higher levels fail here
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

None.
