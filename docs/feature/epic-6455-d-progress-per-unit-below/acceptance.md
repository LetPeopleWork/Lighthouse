# Acceptance brief: epic\-6455\-d\-progress\-per\-unit\-below

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On an item of a unit at level 3 or higher, Progress per unit lists the units one level below that hold the item children; each name opens that unit page and the details icon opens the dialog of the children held there, in the same look as the level-2 Teams list.
```

```text
Does not show whether the rendered look matches level 2 pixel-for-pixel, or whether the dialog lists exactly the children of that holder rather than the whole item.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
With exactly one holder one level below, Progress per unit shows only the Overall line; with several holders it shows Overall plus one row per holder.
```

```text
Does not show the zero-holder case or the row order when several holders exist.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
The items tab of a level-3 unit shows that unit own items word for the tab label, the search placeholder and the name column heading.
```

```text
Does not show the word on other surfaces of that unit such as empty-state text or the page heading, and does not compare the level-3 tab with a level-4 tab beyond the three named places.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
For an Initiative of a Strategy whose children are held by a readable and an unreadable Portfolio, Progress shows Overall plus one row for the readable Portfolio, linked to its page with a working details icon; the unreadable Portfolio shows no row and no name, and its children still count in Overall.
```

```text
Does not show whether the unreadable Portfolio name or its children leak through the dialog, tooltips or the Overall figure beyond the stated count, nor the case where every holder is unreadable.
```

None.

yes

None.

#### E5

##### Promises

P4

```text
On a level-3 unit whose items word is a custom term, the items tab, its search placeholder and its name column show that custom term, as the same tab does on every other level.
```

```text
Does not show the custom term on other surfaces of the unit, nor the default-term case, which P2 covers only for the stock word.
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
