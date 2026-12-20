# Acceptance brief: story\-6922\-active\-work\-on\-any\-level

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a unit page of any level, an item that has a work item in progress anywhere below it, at any depth, through some Team shows as active; an item with nothing in progress below it shows the idle hourglass.
```

```text
Cannot see whether depth beyond two levels or mixed in-progress and done below an item is judged correctly; the app cannot be run by the examiner, so this is not directly observable.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
The item right above the Teams still shows active exactly when a Team has one of its work items in progress, as before.
```

```text
Cannot see a regression in the lowest level when only deeper levels were exercised.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Hovering an active item lists the Teams at work below it that the reader may see, as links, in the sentence 'This <item word of the level> is actively being worked on by: <Teams>' using the configured terminology.
```

```text
Cannot see renamed terminology, link targets or the order and wording for a level whose word was customised.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Hovering an idle item reads 'No <Team plural word> are currently working on this <item word>' with the configured words.
```

```text
Cannot see whether a plural or singular word is wrongly reused when the terminology is renamed.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
An item that is active only through Teams the reader may not see still shows as active, and its tooltip reads 'This <item word> is actively being worked on.' with no list; no hidden Team name appears anywhere on the page.
```

```text
Cannot see leaks through other surfaces (page data, links) or mixed cases where only some Teams are hidden; needs a restricted reader to observe.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
With odd parent links (a cycle, a repeated reference id, a child held by another unit, an item without a reference id) the unit page still loads, each Team is named once, a child held by another unit counts, and an item without a reference id is not walked.
```

```text
Cannot see a slow or hanging page for large or cyclic data, or whether a Team is double-named only on some of the odd shapes; each shape needs its own data.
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
