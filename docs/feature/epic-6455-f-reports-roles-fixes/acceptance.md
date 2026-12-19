# Acceptance brief: epic\-6455\-f\-reports\-roles\-fixes

## Slices

### S1

##### Covers

P1

P8

```text
A Team, a unit on the level right above the Teams and a unit two levels above the Teams are stored; the report owner is asked for by level and number for each of them, for the higher unit on the level below, and for a number no unit has.
```

```text
Each unit is found on its own level; the higher unit asked for on the level below is not found; a number no unit has is not found.
```

```text
A report link that names a level and a number always opens the unit on that level, never a unit on another level with the same number.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

UnitOnItsLevelReportsAtThePortTest\.A\_report\_owner\_asked\_for\_by\_level\_and\_number\_is\_the\_unit\_with\_that\_number\_on\_that\_level\_or\_none

```text
The lookup answers every level for an upper unit found by number alone; the row asking for the higher unit on the level below kills it.
```

###### Obligations






##### Covers

P1

P8

```text
A unit two levels above the Teams owns a report; the owner is resolved on its own level and the report is read.
```

```text
The owner is found and the report is read, naming its owner's level.
```

```text
The user opens a report from the higher unit's reports and sees it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

UnitOnItsLevelReportsAtThePortTest\.A\_report\_of\_a\_unit\_two\_levels\_above\_the\_Teams\_opens\_on\_its\_own\_level

```text
The report reads with a level that is wrong for other owners; the listing row checks every owner's level.
```

###### Obligations

None.

##### Covers

P2

P9

```text
A Team, a unit right above the Teams and a unit two levels above each own a report, and the caller may read all three; the reports are listed across owners.
```

```text
All three reports are listed, each with its owner's own level, number and name.
```

```text
The all-reports page lists the higher unit's report beside the others.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

UnitOnItsLevelReportsAtThePortTest\.The\_all\_reports\_page\_lists\_the\_report\_of\_a\_unit\_two\_levels\_above\_the\_Teams\_under\_its\_own\_level\_beside\_the\_others

```text
The listing drops the owner name of one level; the name is part of the compared rows.
```

###### Obligations

None.

##### Covers

P1

```text
The page of a unit two levels above the Teams refreshes its forecasts by the unit's number; a number no upper unit has is also asked.
```

```text
The higher unit's refresh is accepted, marks that unit stale on its own level and starts its forecast; the unknown number is not found and queues nothing.
```

```text
Refreshing forecasts works on a unit of any level and does nothing for a unit that is not there.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

UnitOnItsLevelReportsAtThePortTest\.Refreshing\_the\_forecasts\_of\_a\_unit\_two\_levels\_above\_the\_Teams\_is\_accepted\_and\_queues\_that\_unit\; UnitOnItsLevelReportsAtThePortTest\.Refreshing\_the\_forecasts\_of\_a\_number\_no\_upper\_unit\_has\_is\_not\_found\_and\_queues\_nothing

```text
The unit is marked stale under the level right above the Teams; the stale-unit assertion names the unit's own level.
```

###### Obligations

None.

##### Covers

P1

P8

```text
On api v1 and latest, a unit two levels above the Teams with a report and a note is asked for that report, its reports list and its notes on its level route, and on the level below.
```

```text
Its own level answers 200 with the report, the list holding it and the note; the level below answers 404.
```

```text
The app and other callers read a unit's reports and notes by the unit's level and number.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportsWireContractTest\.cs

ReportsWireContractTest\.A\_report\_of\_a\_unit\_two\_levels\_above\_the\_Teams\_is\_read\_on\_its\_own\_level\_and\_not\_found\_on\_the\_level\_below\; ReportNotesWireContractTest\.The\_notes\_of\_a\_report\_of\_a\_unit\_two\_levels\_above\_the\_Teams\_are\_read\_on\_its\_own\_level\_and\_not\_found\_on\_the\_level\_below

```text
Create, edit and delete on the level route are not wired; only reads are pinned on the wire.
```

###### Obligations

None.

##### Covers

P1

P8

```text
A report owner on each of three levels, and a unit two levels above the Teams with the same number as one on the level below.
```

```text
Owner pages, report paths and every report, template and notes call use the level route of the owner; cache keys differ by level; the role is leaf on the Teams level and upper above; a level-3 report opens on level 3.
```

```text
A link from a higher unit's reports opens that unit's report, never 'This portfolio is unavailable'.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/reportOwner\.test\.ts

reportOwner\.test\.ts a report\'s owner\; ReportService\.test\.ts level paths and owner level rows\; PortfolioDetail\.reportsTab\.test\.tsx opens a report of a unit two levels above the Teams on that unit\'s own level\, never on the level below

```text
Another owner path outside these helpers (print, bulk wizard) still builds from the kind; the crafter's sweep and review cover those sites.
```

###### Obligations

None.

##### Covers

P1

```text
The Reports module's types and their dependencies on unit storage.
```

```text
The Reports module reads units only through the unit reader contract.
```

```text
None directly; the level-aware owner lookup stays behind the organisation's unit reader.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

ReportsModuleBoundariesArchUnitTest

```text
A new owner lookup reads unit storage through a type the rule does not name; the rule governs the whole module.
```

###### Obligations


##### Covers

P1

P2

P8

P9

```text
A user adds a third level of units, creates a report on a unit of that level from the unit's Reports tab, then opens the Reports page and opens the report from there.
```

```text
The new report opens at the address of the unit's own level and number with its name shown; the Reports page lists it with that unit as its owner, named in the level's own word; opening it from there lands on the same unit and report.
```

```text
A third-level unit's report opens on that unit and is listed on the Reports page, as a Team's or a Portfolio's report is.
```

##### Disposition

Tested

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

a report created on a unit of a third level opens on that unit and is listed on the Reports page

```text
The report opens on the right unit but the Reports page names its owner with the word of the level below; the owner word is pinned through the owner link's accessible name.
```

###### Obligations


##### Covers

P1

```text
The app reads what creating a report needs and creates one report for a Team and for a unit two levels above the Teams in one request.
```

```text
Each offered owner and each outcome is read with its own level and number, a unit two levels above the Teams on level 3; the request sends each owner by level and number, never by kind.
```

```text
Creating reports for several units at once reaches the units picked, never a level-2 unit with the same number.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

ReportService reads what creating a report needs\, each owner on its own level\, a unit two levels above the Teams included\; ReportService creates one report for several owners in one request and answers each owner\'s outcome in order

```text
The service reads ownerLevel but still sends the owner kind beside it; the request body is compared whole, so an extra kind fails.
```

###### Obligations




## Expectations

None.

## Charter

None.

## Examination

None.
