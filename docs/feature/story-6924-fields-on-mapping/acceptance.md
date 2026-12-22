# Acceptance brief: story\-6924\-fields\-on\-mapping

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin adds, edits and removes a connection's additional fields in the block at the top of its Connection mapping tab, and a removed field no longer appears in that block.
```

```text
Does not show the block's position above the levels, the saved state after a page reload, or any browser rendering.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Every additional field on a connection is fetched for every unit on that connection, after the fields are moved off the connection page.
```

```text
Does not show what a live tracker returns for each unit; it shows only what the public API and test harness can capture, not a real tracker fetch.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Saving the connection page changes no additional field value.
```

```text
Does not cover a save made with no edits on a connection whose fields were changed by another user in the meantime.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Removing an additional field used by a level default, a unit or a write-back mapping is refused, the refusal names where the field is used, and nothing is saved.
```

```text
Does not show that every usage kind is named in the refusal text, or that a field used by nothing is removed when the refusal path is not taken.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
A change that alters what units fetch offers the choice update now, save only, or cancel before anything is saved.
```

```text
Does not show what the update-now path does to unit data after the choice, only that the choice is offered.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
A save made on an outdated copy of the connection page is refused, and the text the user typed stays in the fields.
```

```text
Does not show what the refusal message says or whether the stale copy can be recovered after a reload.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
While the additional fields are loading the block shows a lone spinner, and when they cannot be loaded it shows a could-not-load message with a Try again action, never an empty list.
```

```text
Does not show the spinner timing on a slow connection or that Try again refetches from a failing tracker; no browser is available.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
