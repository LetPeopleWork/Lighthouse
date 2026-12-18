# Acceptance brief: epic\-6455\-d\-progress\-per\-unit\-below

## Slices

### S2

##### Covers

P2

P4

```text
Open the items tab of a level 3 unit whose level names its items Initiatives
```

```text
The tab, the refresh button, the search box and the name column all use Initiative words
```

```text
The reader sees Initiatives in the tab, Search Initiatives, and Initiative Name
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

speaks the items word of a level 3 unit in its tab\, search box\, name column and refresh button

```text
Only one of the four places uses the unit word while the others keep the Feature term
```

###### Obligations


##### Covers

P2

P4

```text
Open the items tab of a unit on another upper level whose items word is Themes
```

```text
Tab, refresh button, search box and name column use Theme words
```

```text
The reader sees Themes and Theme Name, the same way as on level 3
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

speaks the items word of a unit on a higher level the same way

```text
The word is applied only when the level number is 3
```

###### Obligations


##### Covers

P2

P4

```text
Open the items tab while the levels have not been read
```

```text
Feature words stand in for all four places
```

```text
The reader sees Features, Search Features and Feature Name, no invented word
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

keeps the Feature words while the levels are not yet read

```text
A blank or invented word is shown before the levels arrive
```

###### Obligations


##### Covers

P2

```text
Open the items tab when the levels cannot be read
```

```text
Feature words stand in for tab, refresh button, search box and name column
```

```text
The reader sees Features, Search Features and Feature Name, no blank or invented word
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

keeps the Feature words when the levels could not be read

```text
A blank or invented word is shown after a failed levels read (a break to an invented word fails it)
```

###### Obligations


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
