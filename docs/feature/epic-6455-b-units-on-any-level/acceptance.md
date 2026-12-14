# Acceptance brief: epic\-6455\-b\-units\-on\-any\-level

## Slices

### S1

##### Covers

P1

```text
A Premium System Admin adds a level named Program above the Initiatives, with Jira ticking Epic and Initiative for the Initiatives
```

```text
The add is done; the levels read Squads on place 1, Initiatives on place 2, Program on place 3 with level id 3; LevelIntroduced(3, 2) is published once; Jira ticks no type for the new level and keeps the Initiatives' types
```

```text
The admin sees the new level on top, with the words typed and no types ticked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_Premium\_admin\_adds\_a\_level\_on\_top\_of\_the\_Initiatives\_and\_it\_gets\_id\_three\_with\_no\_types\_ticked

```text
a mapping row for the new level holding an empty list, which still means no type ticked
```

###### Obligations


##### Covers

P1

```text
After Program was added on top, the admin inserts a level named Value Stream above the Teams
```

```text
The add is done; the levels read Squads 1, Value Stream (id 4) 2, Initiatives (id 2) 3, Program (id 3) 4; LevelIntroduced(4, 4) is published after LevelIntroduced(3, 2); Checkout keeps its key, query, types, states and connection
```

```text
The new level sits between the Teams and the Initiatives, and the Initiatives keep their settings one place higher
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_level\_inserted\_above\_the\_Teams\_gets\_the\_next\_id\_and\_the\_Initiatives\_keep\_their\_id\_and\_settings\_one\_place\_higher

```text
a unit setting outside key, query, types, states and connection (such as its default size) changed by the insert
```

###### Obligations


##### Covers

P1

```text
Checkout's items hold Payments' work and forecast rows; the admin adds a level on top of the Initiatives
```

```text
The add is done and every Checkout item keeps the same Teams working on it and the same Teams with a forecast row
```

```text
Adding a level on top changes no date or progress of the Initiatives' items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Adding\_a\_level\_on\_top\_keeps\_the\_per\_Team\_work\_and\_forecast\_of\_the\_Initiatives\_items

```text
the clean-up deleting and immediately rewriting identical rows
```

###### Obligations


##### Covers

P1

```text
Checkout's items hold Payments' work and forecast rows; the admin inserts a level above the Teams
```

```text
The add is done; every Checkout item has no per-Team work (FeaturesWithTheirWork) and no forecast row (ForecastsOf); Checkout holds the same items
```

```text
Items that left the level right above the Teams no longer count as per-Team work, and their unit keeps them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

The\_items\_of\_Initiatives\_that\_are\_no\_longer\_right\_above\_the\_Teams\_lose\_their\_per\_Team\_work\_and\_forecast

```text
start rows of the items left behind while completion rows are gone (only completion rows are read per Team)
```

###### Obligations


##### Covers

P1

```text
After the insert above the Teams, Checkout is refreshed again
```

```text
After its refresh, Checkout's items have no per-Team work and no forecast row, and Checkout holds the same items
```

```text
A refresh that ran during the change cannot leave per-Team work behind on a unit off the second place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_refresh\_of\_an\_Initiative\_that\_left\_the\_second\_place\_writes\_no\_per\_Team\_work\_for\_its\_items

```text
a refresh that is skipped altogether for units off the second place, leaving the handler's clean result untouched
```

###### Obligations


##### Covers

P1

```text
Program added on top, Value Stream inserted above the Teams, the empty top level removed, then Solution added above the Initiatives
```

```text
The levels read Squads 1, Value Stream (id 4) 2, Initiatives (id 2) 3, Solution (id 5) 4: the id is the highest held plus one, never a held one
```

```text
Every level keeps a distinct id, so addresses and settings of existing levels never collide
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_level\_added\_after\_the\_top\_level\_was\_removed\_gets\_a\_new\_id\_never\_one\_still\_held

```text
an id counter that never gives back a removed id (5 either way here)
```

###### Obligations


##### Covers

P2

```text
Without Premium, the admin adds a level above the Initiatives of a two-level organization
```

```text
The add answers NeedsPremium; the levels read back unchanged; nothing is announced
```

```text
A third level without Premium is refused, naming Premium, and the structure stays as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Without\_Premium\_a\_third\_level\_is\_refused\_naming\_Premium\_and\_nothing\_changes

```text
a refusal that reads the licence after loading and saving nothing (allowed)
```

###### Obligations


##### Covers

P1

```text
The admin adds a level above level 7, which the organization does not have
```

```text
The add answers NotFound; levels unchanged; nothing announced
```

```text
A level is only ever added above a level that exists
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Adding\_above\_a\_level\_the\_organization\_does\_not\_have\_is\_refused\_as\_not\_found\_and\_nothing\_changes

```text
NotFound answered for the right reason after a write that was rolled back
```

###### Obligations


##### Covers

P1

```text
The admin adds a level whose item plural is blank
```

```text
The add answers NameMissing naming ItemPlural; levels unchanged; nothing announced
```

```text
A level is named while it is added and never shows a placeholder
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_level\_with\_a\_blank\_name\_is\_refused\_naming\_the\_blank\_field\_and\_nothing\_changes

```text
trimmed words stored with surrounding spaces kept on accepted names
```

###### Obligations


##### Covers

P1

```text
Two admins add a level above the Initiatives against one version; the other admin's add (Value Stream) is saved first
```

```text
The later add answers ChangedMeanwhile; the levels read Squads, Initiatives, Value Stream (id 3); LevelIntroduced is published once
```

```text
Of two admins adding at once, one is saved and the other must look at the new levels first
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Of\_two\_admins\_adding\_a\_level\_at\_once\_one\_is\_saved\_and\_the\_other\_is\_told\_the\_levels\_changed\_meanwhile

```text
a retry of the lost add that is then refused for another reason
```

###### Obligations


##### Covers

P1

```text
The admin presses + on a row and looks at the four names; then adds while the server refuses with level-needs-premium; then adds while the server has not answered
```

```text
The four fields are empty without placeholders and Add is disabled; a refusal shows the refusal's text in the dialog, reads the levels again and reports nothing; Add is busy while the add is on its way; a viewer sees no +
```

```text
The admin types the new level's words, sees why an add was refused, and cannot add twice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

opens the four names empty with no placeholder and keeps Add disabled until all four are typed\; shows the refusal\'s text\, reads the levels again and reports nothing when the add is refused\; keeps Add busy while the add is on its way\; offers a viewer no way to add a level

```text
a refusal text shown outside the dialog as well
```

###### Obligations

None.

##### Covers

P1

```text
The first-run set-up of an organization with four levels (Squads, Value Streams, Portfolios, Programs) arriving out of order
```

```text
The set-up sentence names the unit and item plurals of every level, the levels in order from the Squads up
```

```text
The set-up sentence names every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

names every level\, from the Squads up\, in the sentence of an organization with four levels

```text
any grammar around the plurals, which no authority fixes
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin removes the empty top level from the Levels box (two levels, then three) or chooses Teams only in the set-up
```

```text
LevelRemoved is reported with levelPlace Second for the second level and Third for the top of three
```

```text
Removing a level is counted by its place only
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

removes the empty level once confirmed\, reports it\, and then shows one level\; reports the removal of the empty top level of three on the third place \(and OnboardingStepper\.levels\.test\.tsx\: removes the level above\, reports it \.\.\.\)

```text
the place computed from the level id instead of the ordinal where both agree (only the three-level case separates them, ordinal 3 id 3)
```

###### Obligations

None.

##### Covers

P3

```text
Every usage event name, in its own shape, with and without a level place
```

```text
Only LevelAdded and LevelRemoved fit with a place, and neither fits without one
```

```text
Usage data carries a level's place only on adding and removing a level, never on any other event
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataEventShapesTests\.cs

A\_level\_place\_is\_carried\_exactly\_by\_a\_level\_being\_added\_or\_removed

```text
a place value outside the closed enum, which the enum type already prevents
```

###### Obligations

None.

##### Covers

P1

```text
The browser's level client adds a level named Program above level 2
```

```text
It posts to /levels the body below 2 plus unitSingular, unitPlural, itemSingular, itemPlural
```

```text
The words typed reach the server
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

adds a named level directly above the given level by posting the level and the four names

```text
extra body fields beside the five
```

###### Obligations

None.

##### Covers

P1

```text
The architecture rule over the event contracts
```

```text
LevelIntroduced lives with its publisher in OrganisationSetup Contracts (already green)
```

```text
Modules react to a new level only through the published event
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

DomainEventsLiveWithTheirPublisherArchUnitTest

```text
an event published from the right module but consumed through a direct call elsewhere
```

###### Obligations


##### Covers

P3

```text
A browser posts a usage batch with LevelAdded carrying levelPlace Third
```

```text
The server keeps the place from the batch DTO into the reported event and sends it on to the usage-data collector
```

```text
The place is actually counted, as docs/settings/usagedata.md promises
```

##### Disposition

NotTested

```text
No declared support observes the server's batch intake or the collector publisher (UsageDataController.AsTakenIn, UsageDataPublishedMessageTests); the design states the backend oracle does not check carriage. A support locator such as UsageDataPublishedMessageTests.cs must be declared to pin it
```

design

##### Covers

P1

P2

```text
Without Premium, with only the Teams left, the admin adds a level named Program above the Teams
```

```text
The add is done; the levels read Squads 1 and Program with id 2 on place 2; LevelIntroduced(2, 2) is published
```

```text
A second level stays free and is named as typed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Without\_Premium\_a\_second\_level\_is\_still\_added\_with\_its\_words\_and\_takes\_id\_two\_again

```text
an allowance that counts only levels above the Teams with a different limit that still allows one
```

###### Obligations


##### Covers

P1

P3

```text
In the Levels box of four levels, a Premium System Admin presses + on a row, types four names and presses Add
```

```text
addLevelAbove is called with the row's level id and the names; LevelAdded is reported once with levelPlace Second, Third, Fourth or FifthOrHigher for + on place 1 to 4; the levels are read again and the dialog closes
```

```text
The admin adds a level above any row, and usage data counts only its place
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

adds a level named as typed above \%s and reports it on its place\, \%s below it\, \%s

```text
extra properties beside name and levelPlace on the report (toHaveBeenCalledWith matches the whole object, so none pass)
```

###### Obligations

None.

##### Covers

P1

P2

```text
POST api/latest/levels with a body naming below and the four words: a second level on the free tier, a third level on the free tier, below 7, a blank item plural
```

```text
201 with the level in its words; 403 level-needs-premium naming Premium with levels unchanged; 404 level-not-found; 400 level-name-missing; the bodiless add-back and removal rows stay as they are
```

```text
A separately released client and the browser get the add's outcome by status and code
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_System\_Admin\_on\_the\_free\_tier\_adds\_a\_named\_second\_level\_above\_the\_Teams\_and\_gets\_it\_with\_its\_words\; Adding\_a\_named\_third\_level\_on\_the\_free\_tier\_is\_refused\_with\_level\_needs\_premium\_naming\_Premium\; Adding\_a\_named\_level\_above\_a\_level\_nobody\_created\_is\_refused\_with\_level\_not\_found\; Adding\_a\_named\_level\_with\_a\_blank\_name\_is\_refused\_with\_level\_name\_missing

```text
409 level-changed-meanwhile on the body path, which the port scenario covers
```

###### Obligations


##### Covers

P1

```text
The architecture rule over every type of the product assembly, including types added later
```

```text
The rule fails on any comparison of level positions outside LevelPosition, shown failing on a deliberate violation
```

```text
Every rule that depends on where a level sits asks one owner, so a new level cannot be misplaced by a stray comparison
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

OnlyLevelPositionComparesPositionsArchUnitTest

```text
a position comparison written through a helper the rule does not recognize; the locator is a Create target of the crafter, who authors it and must show it red on a deliberate violation
```

###### Obligations


## Expectations

None.

## Charter

None.

## Examination

None.
