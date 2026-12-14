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


##### Covers

P3

```text
A browser hands in a batch with LevelAdded carrying place Third, or LevelRemoved carrying place Second; or either one without a place; the wire carries the place as its name Third
```

```text
The batch is taken in and the event waits in the queue with that place; without a place the whole batch answers BadRequest and nothing waits; the name Third reads as the place Third
```

```text
The server counts a level change by its place and never counts one on no place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UsageDataControllerTests\.cs

ALevelAddedOrRemoved\_WaitsWithItsPlace\; ALevelAddedOrRemovedWithoutAPlace\_IsRefusedAndNothingWaits\; APlaceWrittenByItsName\_IsReadAsThatPlace

```text
a place sent as a bare number on the wire, which still names one of four places and no level or count
```

###### Obligations

None.

##### Covers

P3

```text
The server sends a batch holding LevelAdded on place Third to the usage-data collector
```

```text
The message's properties carry level_place with the place's name Third
```

```text
The collector counts where levels are added, by place only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataPublishedMessageTests\.cs

ALevelAddedWithItsPlace\_TravelsWithThePlacesName

```text
level_place also written on events that carry no place (the shapes row refuses such events before they are sent)
```

###### Obligations

None.

### S2

##### Covers

P4

```text
With Teams, Initiatives and a level of Programs on top, a unit called Digital is created on the Programs level
```

```text
The unit is saved on level 3 with a number above every number held by the Squads and Initiatives, the Programs level lists exactly Digital, and the Initiatives list is unchanged
```

```text
A Program is created and shows among the Programs only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_unit\_created\_on\_the\_third\_level\_takes\_the\_next\_number\_of\_all\_levels\_and\_is\_listed\_on\_that\_level\_only

```text
the number comes from a counter of its own that happens to start above the lower levels
```

###### Obligations

None.

##### Covers

P4

```text
A Program on Jira, whose level ticks Change, is refreshed after the Payments Squad refreshed
```

```text
The Program holds only PAY-101, the Change its query returns, and no Squad holds work on it
```

```text
A Program on Jira lists its Changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_Program\_on\_Jira\_lists\_the\_Changes\_its\_query\_returns\_after\_its\_refresh\_and\_holds\_no\_work\_of\_a\_Squad

```text
the refresh reads the Program's types from the level below when they happen to match
```

###### Obligations


##### Covers

P4

```text
A Program on Azure DevOps, whose level ticks Feature, is refreshed
```

```text
The Program holds only 4202, the one item of its level its query returns
```

```text
A Program on Azure DevOps lists its items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_Program\_on\_Azure\_DevOps\_lists\_the\_items\_of\_its\_level\_that\_its\_query\_returns\_after\_its\_refresh

```text
only Jira and Azure DevOps refresh units above level 2 while other trackers still refuse
```

###### Obligations

None.

##### Covers

P4

```text
A fourth level of Value Streams is added, Jira ticks Story for it, and a unit Growth is created on it and refreshed
```

```text
The fourth level lists exactly Growth and Growth holds only PAY-103
```

```text
A unit on a fourth level works as one on the third
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_unit\_on\_a\_fourth\_level\_is\_listed\_on\_that\_level\_and\_lists\_the\_items\_of\_its\_level\_after\_its\_refresh

```text
the number of upper levels is capped above four
```

###### Obligations

None.

##### Covers

P4

```text
A person asks to open unit 12 on level 2, 3 or 4, once with the right to read upper units and once without
```

```text
With the right the request goes through on every level; without it the unit is not found, as on level 2
```

```text
A unit on any upper level opens with the rights of an upper unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_person\_with\_the\_right\_to\_read\_upper\_units\_opens\_a\_unit\_on\_any\_level\_above\_the\_Squads\; A\_person\_without\_the\_right\_to\_read\_upper\_units\_finds\_no\_unit\_on\_any\_level\_above\_the\_Squads

```text
the refused rows pass today because every level above 2 answers not found; only the granted rows tell the mapping apart
```

###### Obligations

None.

##### Covers

P4

```text
A person adds a unit on level 3 or 4, once with the right to create upper units and once without
```

```text
With the right the request goes through; without it it is forbidden, never not found
```

```text
The Add button of a higher level obeys the right to create upper units
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

Adding\_a\_unit\_on\_a\_level\_above\_the\_Initiatives\_takes\_the\_right\_to\_create\_upper\_units

```text
the create right is mapped while the read right is not
```

###### Obligations

None.

##### Covers

P4

```text
The Overview is opened with Teams, Portfolios and Programs, each level holding one unit
```

```text
Three tables titled Programs, Portfolios, Teams in that order, each title row holding its own Add Program, Add Portfolio, Add Team button, and each unit shown
```

```text
The Overview shows one table per level, highest first, each with its own Add
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

shows one table per level\, highest first\, each with its own Add button and its units

```text
the level titles come from the terminology rather than the level words while they agree
```

###### Obligations

None.

##### Covers

P4

```text
On that Overview the Add Program button is pressed
```

```text
The page that creates a unit on level 3 opens
```

```text
A Program is created from the Overview
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

opens the page that creates a Program from the Add button of the Programs

```text
the create page itself still refuses level 3
```

###### Obligations

None.

##### Covers

P4

```text
The Overview is opened while the Programs list never answers, then while it fails
```

```text
While loading a spinner and no empty Programs table; on failure the could-not-load message, no empty Programs table, and the Portfolios and Teams still shown
```

```text
A slow or failed level list never looks like an empty level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

shows a spinner\, never an empty table\, while the Programs are on their way\; says the Programs could not be loaded\, never an empty table\, and still shows the other levels

```text
the whole page shows the spinner while one level loads
```

###### Obligations

None.

##### Covers

P4

```text
The page of unit 12 on level 3 is opened, with the unit answered on level 3 only; then while it never answers; then when it fails
```

```text
The upper unit page shows Digital and its items Portal and Archive; a spinner while loading; the could-not-load message and no item list on failure
```

```text
A Program's page shows its items, or that it is loading or could not be loaded
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.anyLevel\.test\.tsx

shows a Program and its items on the page of every upper unit\; shows a spinner while the Program is on its way\; says the Program could not be loaded\, never an empty list

```text
the page shows items from a level-2 read when both levels answer
```

###### Obligations

None.

##### Covers

P4

```text
The unit pages are opened at /levels/3/units/5 and /levels/3/units/new
```

```text
The upper unit page and the upper unit create page
```

```text
Level-3 addresses lead to the upper unit pages
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/UnitPages\.test\.tsx

shows the page for the level in \%s

```text
level 4 addresses still send to the Overview
```

###### Obligations

None.

##### Covers

P4

```text
On demo data with a Premium licence a Programs level is added above level 2 and a Program copying a demo Portfolio is created, then the Overview is opened and the Program's link followed
```

```text
The Overview shows Programs, Portfolios, Teams in that order with Add on the Programs, and the Program's page opens at its level-3 address showing its name
```

```text
A Program created on a third level is reachable from the Overview
```

##### Disposition

Tested

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

a unit created on a third level shows in its own table on the Overview and opens its page

```text
the Program's page shows no items, since the new level ticks no types on the demo connection
```

###### Obligations

None.

### S3

##### Covers

P5

```text
Read a Delivery due in 25 days whose two Features both have Work Items and Team forecasts
```

```text
70 percent likely by its date, done on day 25 in half of the runs and day 30 in 85 percent, no reason named
```

```text
The Delivery shows the same date and likelihood as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

A\_Delivery\_whose\_Features\_all\_have\_Work\_Items\_and\_forecasts\_keeps\_its\_date\_and\_likelihood

```text
a different join of the Teams that happens to give the same two percentiles and likelihood for these two histograms
```

###### Obligations

None.

##### Covers

P5

```text
Read a Delivery holding the two forecast Features and an open Feature with no Work Items and no default size
```

```text
No likelihood, no date, and exactly one reason: that Feature has no Work Items
```

```text
The Delivery has no date and says which Feature has no Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

A\_Delivery\_holding\_an\_open\_Feature\_without\_Work\_Items\_has\_no\_date\_and\_names\_that\_Feature

```text
a Feature with a default size is also stopped; default size on is not exercised here
```

###### Obligations

None.

##### Covers

P5

```text
Read a Delivery holding only an open Feature with no Work Items and no default size
```

```text
No likelihood, no date, and the Feature named as having no Work Items, instead of done today
```

```text
A Delivery of only empty Features is not shown as finished
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

A\_Delivery\_holding\_only\_an\_open\_Feature\_without\_Work\_Items\_is\_not\_read\_as\_done\_today

```text
the reason is named twice when the Feature is reached twice
```

###### Obligations

None.

##### Covers

P5

```text
Read a Delivery holding the two forecast Features and a finished Feature with no Work Items
```

```text
Same 70 percent and days 25 and 30 as the first Delivery, no reason named
```

```text
A finished Feature without Work Items counts as done and does not move the date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

A\_finished\_Feature\_without\_Work\_Items\_counts\_as\_nothing\_left\_and\_the\_Delivery\_keeps\_its\_date

```text
a finished Feature with Work Items still left is also read as nothing left
```

###### Obligations

None.

##### Covers

P5

```text
Read a Delivery holding a forecast Feature and a Feature whose Team still has 4 Work Items but no forecast
```

```text
No likelihood, no date, and exactly one reason: that Team has no forecast
```

```text
The Delivery has no date and names the Team without a forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

A\_Delivery\_where\_a\_Team\_beneath\_has\_no\_forecast\_has\_no\_date\_and\_names\_that\_Team

```text
a Team with a forecast of zero runs is treated as forecast
```

###### Obligations

None.

##### Covers

P5

```text
Blend every pair and triple of outlooks drawn from all three states over three rows and three reasons
```

```text
Order and grouping do not matter, blending twice and blending with nothing left change nothing, every reason is kept, any reason means no forecast, and each Team gets all its rows once only when shown
```

```text
Blended dates never depend on how parts are grouped and never lose why there is no date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

The\_order\_in\_which\_two\_outlooks\_are\_blended\_does\_not\_matter

```text
the caller's per-Team and across-Team maths given to the display step is wrong
```

###### Obligations


##### Covers

P5

```text
300 generated Deliveries of 1 to 3 Features, each finished without Work Items, open without Work Items, or with work of 1 to 3 Teams with or without a forecast
```

```text
Reasons exactly as the Features say; any reason means no date; remaining forecast work means a date after today; otherwise certain and done today
```

```text
A Delivery is never done today while work remains and always says why it has no date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

A\_Delivery\_is\_stopped\_named\_forecast\_or\_done\_as\_its\_Features\_say

```text
an item above the Features without children is mishandled; only Features are generated in this slice
```

###### Obligations


##### Covers

P5

```text
300 generated forecastable Deliveries, each read before and after taking on one more generated Feature
```

```text
No percentile date of the larger Delivery is earlier than before
```

```text
Adding work never makes a Delivery look done sooner
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

A\_Delivery\_that\_takes\_on\_one\_more\_Feature\_is\_never\_done\_sooner

```text
the date moves later by a wrong amount
```

###### Obligations


##### Covers

P5

```text
Check the dependencies of the completion outlook and every type its signature names across the built backend
```

```text
They reach only Forecasting's Contracts and Domain, the plain Models values they name and the base library, transitively
```

```text
The date rule can be checked on plain values and stays the same for items on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs

TheCompletionOutlook\_IsDecidedFromForecastingsContractsDomainAndPlainValuesAlone

```text
a reader of the outlook outside Forecasting reaches Application code itself
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A Premium System Admin can add a level on top or between two levels above the Teams; it appears with the next level id and no types ticked, units above it keep their settings and history, and the set-up sentence names every level.
```

```text
Oracle may check the new level only, not that existing units' settings and history survive an insertion, nor the sentence wording for every level.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Without Premium, adding a level above the second is refused with a message naming Premium, and the level structure is unchanged afterwards.
```

```text
A refusal message can be seen without confirming the structure is truly unchanged on reload.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
Adding or removing a level is counted in usage data as LevelAdded or LevelRemoved, carrying only the level's place counted from the Teams, never its name or id.
```

```text
A user cannot see sent payloads; absence of name or id in the event is hard to observe publicly.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
The Overview shows one table per level, highest first, each with its own Add button; a unit created on level 3 or any level refreshes from Jira or Azure DevOps, lists its items on its page, and opens with the rights of an upper unit.
```

```text
Oracle may cover creation but not a real refresh, item listing or rights inheritance for a level above 2.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
A Delivery's date comes from one completion outlook: a part without a forecast gives no date and names the reason; a Feature with no Work Items and no default size stops the date; a finished childless item counts as done; other dates are unchanged.
```

```text
Unchanged dates for other cases are a negative claim that needs comparison with prior values, easily missed.
```

None.

None.

None.

#### E6

##### Promises

P6

```text
An item above the Teams shows a likely-by date blended level by level from the Teams' forecasts beneath it, or the named reason there is none; an open childless item on level 3 or higher has no forecast, and no default size applies above level 2.
```

```text
The blended date's correctness across several levels is hard to judge without independent arithmetic.
```

None.

None.

None.

#### E7

##### Promises

P7

```text
An item above the Teams shows progress as done and total items of the level directly below (Work Items on level 2), and shows - when it has none.
```

```text
Counting only the directly lower level versus all descendants may be confused in an oracle with shallow data.
```

None.

None.

None.

#### E8

##### Promises

P8

```text
Each connection lets the user set how items find their parent per level, with today's Team and Portfolio values filling levels 1 and 2, and units can still override it.
```

```text
Existing connections' migrated values and override precedence may go unobserved.
```

None.

None.

None.

#### E9

##### Promises

P9

```text
Each unit page shows a count of its items with no parent on the next level up, and never hides them.
```

```text
Items hidden by other filters or lists could still go uncounted unnoticed.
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
