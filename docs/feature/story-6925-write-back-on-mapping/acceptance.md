# Acceptance brief: story\-6925\-write\-back\-on\-mapping

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin edits write-back mappings in the block on the Connection mapping tab under the Team level and the level right above it, and the block does not appear under levels 3 and higher.
```

```text
Does not show the block's on-screen placement, or the saved mappings after a page reload.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Saving the connection page changes no write-back mapping.
```

```text
Does not cover saves made on an outdated copy, which are a separate outcome (P4).
```

None.

None.

None.

#### E3

##### Promises

P2

```text
For the units of the Team level and the level right above it, the write-back the user sees after the move is the same as before the move.
```

```text
Does not show the payload a live tracker receives; only the public API and the harness output are captured.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Without Premium the write-back block is read only and shows the existing Premium notice.
```

```text
Does not show the notice's wording beyond the quoted text in a passing component test, or its appearance.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
An OAuth connection without write consent shows the existing consent alert under the level in the write-back block.
```

```text
Does not show that the alert disappears after consent is granted, or the consent flow itself.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
While a refresh reads the settings the write-back block cannot be edited and says so.
```

```text
Does not show how long the refresh lasts or whether editing resumes on its own after the refresh ends.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A save made on an outdated copy of the connection page is refused, and the text the user typed stays in the fields.
```

```text
Does not show the refusal message wording or whether the stale copy can be recovered after a reload.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
While the write-back mappings are loading the block shows a lone spinner, and when they cannot be loaded it shows a could-not-load message with a Try again action, never an empty list.
```

```text
Does not show spinner timing on a slow connection or that Try again refetches from a failing tracker; no browser is available.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
A unit on level 3 or higher writes nothing back to the tracker.
```

```text
Does not show tracker-side state; the public API and harness capture stored values and saves, not what a live tracker received.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
While a background refresh runs, the write-back block can still be edited and saved.
```

```text
The oracle does not show when the next write-back uses the saved mapping.
```

None.

None.

None.

#### E11

##### Promises

P3

```text
Without Premium a write-back mapping left over from a Premium time can be deleted in the block, while adding or changing a mapping is not offered.
```

```text
Does not show whether the deleted mapping stays gone after a page reload or what a live tracker receives; the page tests only quote the text a user reads.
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
