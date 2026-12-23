# Acceptance brief: bug\-6921\-key\-scopes\-on\-every\-level

## Slices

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
