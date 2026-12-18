# Acceptance brief: epic\-6455\-d\-progress\-per\-unit\-below

## Slices

### S1

##### Covers

P1

```text
Open the items tab of a unit on level 2, 3 or 10 whose Initiative has items held by one unit the reader may open, among four items in all
```

```text
Overall with its details icon and the item total, plus one row for the unit with a name link to its page and no icon, shown as bars
```

```text
The reader sees Overall and the unit that carries part of the Initiative with how far it is, the same on every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

shows Overall and a named link per unit below that the reader may open

```text
The old bare count of items done out of items below, or an icon on the unit row, or a branch on the level number
```

###### Obligations



##### Covers

P1

```text
Open the items tab of a unit whose Initiative has one unit below holding every one of its items
```

```text
Only that unit is shown as a name link, carrying the details icon, and Overall is not shown
```

```text
The reader sees the single unit that carries the Initiative and can open its page and its items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

shows only the unit\, with the details icon\, when it holds every item of the Initiative

```text
Overall is still drawn above the unit, the unit has no details icon, or its name is not a link
```

###### Obligations


##### Covers

P1

```text
Open the items tab of a unit whose Initiative has items held by two units below
```

```text
Overall plus a named link for each unit in the order given, the details icon on Overall only
```

```text
The reader sees each unit carrying the Initiative and opens its page, with one details icon
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

shows Overall and one row per unit below\, with the icon on Overall only\, when several hold items

```text
An icon on each unit row, or only the first unit shown
```

###### Obligations


##### Covers

P3

```text
Open the items tab of a unit whose Initiative has items held only by units the reader may not open
```

```text
Overall with its icon and the full item total, and no unit name or link
```

```text
The reader sees how far the Initiative is without any unit they may not open being named
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

shows Overall alone with its icon when the reader may open none of the units below

```text
The old bare count of items, or a placeholder unit row
```

###### Obligations


##### Covers

P1

```text
Click the details icon on Overall of an Initiative held by two units
```

```text
A dialog lists all the Initiative items from both units and asks for the Initiative itself
```

```text
The reader sees every child item of the Initiative, not only one unit's
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

opens all the items of the Initiative from Overall\, not only those one unit holds

```text
The dialog lists only the items of one unit
```

###### Obligations


##### Covers

P3

```text
Read the item list rows of an Initiative whose items are held by two units, one the reader may open
```

```text
One unit row with its id, name, level, done and total; the other unit is named nowhere in the row; the whole item progress is unchanged
```

```text
The reader never receives the name of a unit they may not open, and the Initiative still counts all its items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

A\_unit\_the\_reader\_may\_not\_open\_gets\_no\_row\_and\_no\_name\_while\_its\_items\_still\_count\_for\_the\_whole\_item

```text
The closed unit is listed under another field, or its items stop counting in the whole item
```

###### Obligations


##### Covers

P3

```text
Read the rows of an Initiative whose holders are all closed to the reader
```

```text
No unit is listed and the whole item progress is unchanged
```

```text
The reader sees only the whole item progress
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

An\_item\_whose\_holders\_are\_all\_closed\_to\_the\_reader\_lists\_none\_and\_keeps\_its\_progress

```text
A row listing a blank unit, or a progress that drops the closed units items
```

###### Obligations


##### Covers

P1

```text
Read the rows of an Initiative whose holders are all open to the reader
```

```text
Every holder is listed, ordered by name, with its own done and total
```

```text
The reader sees every unit carrying the Initiative and how far each is
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

An\_item\_whose\_holders\_are\_all\_open\_to\_the\_reader\_lists\_every\_one\_by\_name

```text
Only the first holder is listed, or the order is by id
```

###### Obligations


##### Covers

P1

```text
Read the outlook of upper items from many generated forests of directly-below items held by up to four units, with items held by two units, by none, done ones and deeper items
```

```text
Each holder counts exactly the directly-below items listing it and how many are done, never grandchildren, and the item total is the number of directly-below items
```

```text
The reader sees true per-unit counts for every Initiative
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksUnitsBelowTest\.cs

Each\_unit\_holding\_items\_directly\_below\_an\_item\_counts\_its\_items\_and\_how\_many\_are\_done\_whatever\_lies\_deeper

```text
Grandchildren counted, Done ignored, or a holder with no items built
```

###### Obligations





##### Covers

P1

```text
Read the outlook of an upper item with no item below it
```

```text
No holders
```

```text
The reader sees no unit rows for an Initiative that has no items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksUnitsBelowTest\.cs

An\_item\_with\_no\_item\_below\_it\_has\_no\_holders

```text
A holder with zero items is built
```

###### Obligations


##### Covers

P3

```text
Read an Initiative in full, outside the item list, whose items are held by two units, one the reader may open
```

```text
Only the open unit is listed in unitsBelow, the closed unit is named in no field, and the whole item progress still counts all its items
```

```text
The reader never receives the name of a unit they may not open from any read of an item
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

The\_other\_reads\_of\_an\_item\_also\_leave\_out\_a\_unit\_the\_reader\_may\_not\_open\_and\_keep\_its\_items\_in\_the\_progress

```text
The full item read lists every holder without the readable filter
```

###### Obligations


##### Covers

P1

```text
Open the items tab of a unit whose Initiative has one unit below that holds no work
```

```text
Overall alone with its details icon and the item total, and no row for that unit
```

```text
The reader sees how far the Initiative is without an empty unit row
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.unitsBelow\.test\.tsx

shows Overall alone when the only unit below holds no work

```text
A row or a replacing bar for the unit with no work
```

###### Obligations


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


##### Covers

P2

```text
Open the items tab of a level-3 unit, and of a level-10 unit, whose levels name their items Initiatives and Themes, with one row counted by the default size and one row with no child items yet
```

```text
The warning of each of those rows names the unit's own items word, singular, in every sentence, exactly as on every other level
```

```text
A reader of a Strategy unit reads Initiative, not Feature, in the warnings beside each row, the same on every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

says the items word of a level \%i unit in the warnings of its rows

```text
Only the plural term is overridden, so the row warning sentences still print the tenant's Feature term (or a rule keyed on the level number 3 only)
```

###### Obligations




### S3

##### Covers

P5

```text
List a level-3 unit's items as a reader who may open the level-2 unit that holds an item's children
```

```text
The item's Progress names that level-2 unit with its done and total
```

```text
The Progress of a Change shows the Initiative unit below it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_Change\_names\_the\_Initiative\_unit\_that\_holds\_its\_Epics\_with\_how\_many\_are\_done

```text
The readable units are taken from the units of the listed items only
```

###### Obligations

None.

##### Covers

P5

```text
List a level-4 unit's items
```

```text
The item names the level-3 unit that holds its children
```

```text
The Progress of a Capability shows the Program unit below it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_Capability\_names\_the\_Program\_unit\_that\_holds\_its\_Changes

```text
A fix special-cased to level 3
```

###### Obligations

None.

##### Covers

P5

```text
List a level-3 unit's items as a reader who may not open the level-2 unit
```

```text
No row and no name for that unit; its items still count in the whole
```

```text
A closed unit is never named and the whole progress stays
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_unit\_the\_reader\_may\_not\_open\_is\_not\_named\_on\_the\_Change\_while\_its\_Epics\_still\_count\_in\_the\_whole

```text
Every unit below is granted to the reader
```

###### Obligations

None.

##### Covers

P5

```text
Read the children of a level-3 item
```

```text
Its level-2 items are listed
```

```text
The details of a Change list its Epics
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

The\_details\_of\_a\_Change\_list\_the\_Epics\_below\_it

```text
The Team work items endpoint answers empty for an upper item
```

###### Obligations

None.

##### Covers

P5

```text
Read the children of a level-2 item
```

```text
Its work items are listed as before
```

```text
The details of an Epic list its Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

The\_details\_of\_an\_Epic\_list\_the\_Work\_Items\_below\_it\_as\_before

```text
A common read that returns only upper children
```

###### Obligations

None.

##### Covers

P5

```text
Read the children of a level-3 item with nothing below
```

```text
No children
```

```text
An empty Change lists nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

The\_details\_of\_a\_Change\_with\_nothing\_below\_it\_list\_no\_children

```text
A common read that returns every item
```

###### Obligations

None.

##### Covers

P5

```text
Run an Azure DevOps update where only a Feature's parent link changed from the parent's side
```

```text
The Feature is read again and has its parent
```

```text
The parent is loaded on the next update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_Feature\_whose\_parent\_link\_was\_added\_from\_its\_parents\_side\_is\_read\_again\_and\_gets\_its\_parent

```text
The stamp stays the changed date only
```

###### Obligations

None.

##### Covers

P5

```text
Run an update where nothing changed
```

```text
Nothing is read again
```

```text
A quiet cycle costs nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_Feature\_that\_did\_not\_change\_at\_all\_is\_not\_read\_again

```text
Every Feature is re-read each cycle
```

###### Obligations

None.

##### Covers

P5

```text
Run an Azure DevOps update after a parent link was added from the parent's side, then run the update after it with what the first one stored
```

```text
The second update reads no item again
```

```text
An item whose parent was added from the parent's side is read once, not on every update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_Feature\_whose\_parent\_was\_added\_from\_its\_parents\_side\_is\_not\_read\_again\_on\_the\_update\_after

```text
The stored parent and the parent the sweep reports differ in text but the first update still reads the item
```

###### Obligations

None.

##### Covers

P5

```text
Sweep an Azure DevOps item whose parent was added from the parent's side, then download it
```

```text
The parent the sweep names and the parent stored are the same text
```

```text
The tracker's parent is compared in the same text it is stored, so the item is not read on every update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

The\_parent\_the\_sweep\_names\_for\_a\_Feature\_is\_the\_parent\_the\_update\_stores\_for\_it

```text
The stored parent is right but the sweep stamps it in another text only when asked twice
```

###### Obligations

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
