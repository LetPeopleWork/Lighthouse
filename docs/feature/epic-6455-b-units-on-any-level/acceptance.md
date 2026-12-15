# Acceptance brief: epic\-6455\-b\-units\-on\-any\-level

## Slices

### S1

##### Covers

P1

```text
A Premium System Admin adds a level named Program on top of the Initiatives, with Jira ticking Epic and Initiative for the Initiatives
```

```text
The add is done; the levels read Squads on place 1, Initiatives on place 2, Program on place 3 with level id 3; LevelIntroduced for level 3, with the Initiatives right above the Teams, is published once; Jira ticks no type for the new level and keeps the Initiatives' types
```

```text
The admin sees the new level on top, with the words typed and no types ticked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_Premium\_admin\_adds\_a\_level\_on\_top\_and\_it\_gets\_id\_three\_with\_no\_types\_ticked

```text
a mapping row for the new level holding an empty list, which still means no type ticked
```

###### Obligations


##### Covers

P1

```text
After Program was added on top, the admin adds a level named Value Stream on top again
```

```text
The add is done; the levels read Squads 1, Initiatives (id 2) 2, Program (id 3) 3, Value Stream (id 4) 4; LevelIntroduced for level 4 is published after the one for level 3, both naming the Initiatives as right above the Teams; Checkout keeps its key, query, types, states and connection
```

```text
A further level goes on top, and every level below keeps its id, place and settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_second\_level\_added\_on\_top\_gets\_the\_next\_id\_and\_every\_level\_below\_keeps\_its\_id\_place\_and\_settings

```text
a unit setting outside key, query, types, states and connection (such as its default size) changed by the add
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
Program and then Value Stream added on top, the empty top level (Value Stream, id 4) removed, then Solution added on top
```

```text
The levels read Squads 1, Initiatives (id 2) 2, Program (id 3) 3, Solution (id 4) 4: the id is the highest held plus one, so the removed id 4 is given again and no held id is reused
```

```text
Every level keeps a distinct id, so addresses and settings of existing levels never collide
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_level\_added\_after\_the\_top\_level\_was\_removed\_takes\_the\_highest\_id\_still\_held\_plus\_one

```text
an id taken from the number of levels plus one, which agrees with highest held plus one whenever only the top level can be removed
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
Two admins add a level on top against one version; the other admin's add (Value Stream) is saved first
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
The admin presses the one Add button above the Levels table and looks at the four names; then adds while the server refuses with level-needs-premium; then adds while the server has not answered
```

```text
The four fields are empty without placeholders and Add is disabled; a refusal shows the refusal's text in the dialog, reads the levels again and reports nothing; Add is busy while the add is on its way; a viewer sees no + button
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
The browser's level client adds a level named Program on top
```

```text
It posts to /levels a body of exactly unitSingular, unitPlural, itemSingular and itemPlural, with no level below
```

```text
The words typed reach the server
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

adds a named level on top by posting the four names and no level below it

```text
a below field carried as undefined, which the equality ignores and the JSON body drops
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
In the Levels box of the Teams alone, of two levels and of four levels, a System Admin presses the Add button above the top level, types four names and presses Add
```

```text
LevelAdded is reported exactly once, with name and levelPlace only: Second on top of the Teams alone, Third on top of two levels, FifthOrHigher on top of four levels
```

```text
The admin adds a level on top, and usage data counts only its place from the Teams
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

reports the new level on its place from the Teams after an add on top of \%s

```text
the place taken from the top level's id instead of the number of levels, which agrees in all three cases because no fixture has a removed id
```

###### Obligations

None.

##### Covers

P1

P2

```text
POST api/latest/levels with a body of the four words: a second level on the free tier, a third level on the free tier, a body that still names level 7 as below, a blank item plural
```

```text
201 with the level in its words; 403 level-needs-premium naming Premium with levels unchanged; 201 with the level added on top, the below field ignored; 400 level-name-missing; the bodiless add-back and removal rows stay as they are
```

```text
A separately released client and the browser get the add's outcome by status and code, and an older client naming a level below still adds on top
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_System\_Admin\_on\_the\_free\_tier\_adds\_a\_named\_second\_level\_above\_the\_Teams\_and\_gets\_it\_with\_its\_words\; Adding\_a\_named\_third\_level\_on\_the\_free\_tier\_is\_refused\_with\_level\_needs\_premium\_naming\_Premium\; Adding\_a\_named\_level\_that\_names\_a\_level\_below\_nobody\_created\_is\_added\_on\_top\_and\_not\_refused\; Adding\_a\_named\_level\_with\_a\_blank\_name\_is\_refused\_with\_level\_name\_missing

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

##### Covers

P1

P2

```text
A System Admin opens the Levels box of two and of three levels, with and without Premium, presses the Add button named for the top level's units, types four names and presses Add; an organization with the Teams alone does the same without Premium
```

```text
The table lists the top level first and the Teams last, with one + Add a level above <top units> button above it and none on a row, Edit on every row and Remove on the top row only; Add saves the typed names once as a new top level, reads the levels again and closes; without Premium Add is disabled with the premium tooltip on two or more levels and saves nothing, but stays enabled with the Teams alone
```

```text
The admin adds a level only on top, and learns that Premium is needed before typing anything when the add would make a third level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

lists the top level first and the Teams last\, with one Add button above the table and no plus on a row\, given \%s\; keeps Edit on every row and Remove on the top row only\; saves the typed names as a new top level and reads the levels again\; disables Add with the Premium tooltip when \%s exist without Premium and saves nothing\; lets an organization with the Teams alone add its second level without Premium

```text
the disabled Add button still reachable by keyboard to open the dialog, which a click on a disabled button cannot show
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


### S4

##### Covers

P6

P7

```text
Read the Digital Program's items: Portal holds four Epics, three Done and the fourth open with all Work Items finished
```

```text
Portal shows 3 of 4 Epics and the date today, with no reason
```

```text
Portal reads 3 of 4 and is likely done today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Change\_whose\_Epics\_have\_nothing\_left\_shows\_three\_of\_four\_done\_and\_the\_date\_today

```text
Progress still counts Work Items (0 of 0) or the Change is shown with no date
```

###### Obligations

None.

##### Covers

P6

P7

```text
Read Archive, an open Change without Epics whose unit has a default size on
```

```text
Progress 0 of 0 shown as a dash, no date, one reason that it has no children, no guessed size
```

```text
Archive shows a dash and says it has no Epics
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Change\_without\_Epics\_shows\_no\_progress\_and\_says\_it\_has\_no\_Epics\_whatever\_default\_size\_is\_on

```text
A Change without children is shown finished today or sized by the default
```

###### Obligations

None.

##### Covers

P6

P7

```text
Read Search whose three Epics wait on Comet, a Team with no forecast
```

```text
0 of 3, no date, one TeamHasNoForecast reason counting 1 and naming Comet, teamsWithoutForecast still lists Comet
```

```text
Search shows 0 of 3 and names Comet once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Change\_whose\_Epics\_wait\_on\_a\_Team\_without\_forecast\_shows\_no\_date\_and\_names\_that\_Team\_once

```text
The Team is counted once per Epic or the old list is dropped
```

###### Obligations

None.

##### Covers

P6

```text
Read Billing: two Epics without Work Items and one Epic waiting on Comet
```

```text
Two entries, one per kind: ItemHasNoWorkItems count 2 with no names, TeamHasNoForecast count 1 naming Comet
```

```text
The Cannot forecast reasons are grouped by kind with counts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Change\_groups\_its\_reasons\_by\_kind\_and\_counts\_each\_item\_and\_Team\_once

```text
Reasons are listed one per subject instead of grouped
```

###### Obligations

None.

##### Covers

P6

```text
Read Roadmap (three Epics forecast by Atlas and Borealis) and a Delivery holding the same three Epics
```

```text
Roadmap's dates at 70, 85 and 95 percent equal the Delivery's
```

```text
A Change is dated as all Epics beneath it blended directly
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Change\_is\_dated\_as\_all\_the\_Epics\_beneath\_it\_blended\_directly

```text
Per-level blending of distributions that differs only when Teams ran different numbers of runs
```

###### Obligations


##### Covers

P7

```text
Read the Checkout Initiative's Epic rows
```

```text
Epics show Work Items done and total: 3 of 8, 3 of 6, 3 of 3
```

```text
Epic progress still counts Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

An\_Epic\_shows\_the\_Work\_Items\_done\_and\_in\_total\_as\_its\_progress

```text
none known; already satisfied and kept green
```

###### Obligations

None.

##### Covers

P6

```text
Read the rows of an Epic without Work Items and an Epic waiting on Comet, and a Delivery holding both
```

```text
Each row has its own reason; the Delivery has both, and teamsWithoutForecast still lists Comet
```

```text
Row and Delivery chip give the same reasons
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

The\_Delivery\_gives\_the\_same\_reasons\_as\_the\_rows\_of\_the\_Epics\_it\_holds

```text
Delivery builds its reasons from a second copy of the rule
```

###### Obligations

None.

##### Covers

P6

```text
Read an Epic row when the reader may not read Comet
```

```text
TeamHasNoForecast counts 1 and names nobody; teamsWithoutForecast empty
```

```text
An unreadable Team is counted, never named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Team\_the\_reader\_may\_not\_read\_counts\_on\_an\_Epic\_row\_but\_is\_not\_named

```text
The Team is dropped from the count too
```

###### Obligations

None.

##### Covers

P6

```text
Read a Delivery holding an Epic that waits on Comet when the reader may not read Comet
```

```text
TeamHasNoForecast counts 1 and names nobody
```

```text
The Delivery chip never names an unreadable Team
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Team\_the\_reader\_may\_not\_read\_counts\_on\_the\_Delivery\_but\_is\_not\_named

```text
Names are filtered on the row but not on the Delivery
```

###### Obligations

None.

##### Covers

P6

```text
Generated trees of 1 to 5 levels over Features with Team work, forecasts, zero-run rows or none, open or done, childless items included (seed 6842)
```

```text
An item's outlook equals the blend of every Feature beneath it, childless items counted as nothing left or no children
```

```text
A date never depends on how many levels sit between
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

The\_date\_of\_an\_item\_equals\_blending\_every\_Feature\_beneath\_it\_whatever\_the\_depth\_order\_and\_grouping

```text
Already satisfied by the prefactoring stub; a break of the blend in the builder fails it
```

###### Obligations





##### Covers

P6

```text
Generated Features with 0 to 4 Teams, 0 to 5 left, forecast, a row without runs or no row, for any Team
```

```text
Teams named without forecast by the outlook equal those the item forecast names
```

```text
The chip and teamsWithoutForecast never name different Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

The\_Teams\_an\_item\_names\_without\_forecast\_are\_exactly\_those\_the\_forecast\_names

```text
A row without runs on a Team with nothing left beside a sibling with work is still named by the forecast
```

###### Obligations



##### Covers

P7

```text
List rows above the Teams with 3 of 4 and 0 of 0 items done
```

```text
3 of 4 shown; a dash for none, never Could not determine work
```

```text
Progress reads in items one level below, dash when none
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

shows the done and the total of the items one level below\, and a dash when it has none

```text
The count is shown but a dash is shown as 0 of 0
```

###### Obligations

None.

##### Covers

P6

```text
A row with grouped reasons (3 without Work Items, Atlas without forecast) under the tenant's words Bet and Task
```

```text
Cannot forecast; the tooltip says 3 Bets have no Tasks and No throughput history for Atlas
```

```text
Every reason is listed in the tenant's words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

shows Cannot forecast with every reason grouped in the tooltip

```text
A fixed English word instead of the tenant's
```

###### Obligations

None.

##### Covers

P6

```text
A row whose only reason is that two items below it do not exist: ItemHasNoChildren with count 2
```

```text
The Cannot forecast chip whose tooltip gives the grouped line with the count 2 and the tenant's word Bets
```

```text
A Change without Epics says there is no forecast and how many
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

shows Cannot forecast for an item whose only reason is that it has no items below it

```text
A tooltip that holds any other text with a 2; the child word is not pinned because the level words are not declared for the list
```

###### Obligations

None.

##### Covers

P6

```text
A Delivery chip without likelihood and with grouped reasons
```

```text
Cannot forecast with the grouped reasons in the tooltip in the tenant's words
```

```text
The Delivery chip says why it has no date
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

shows Cannot forecast with the grouped reasons in the tooltip

```text
Reasons shown for Team names only
```

###### Obligations

None.

##### Covers

P6

```text
Scan the compiled backend for readers of the Teams work of an item outside Work Items, Forecasting and the Teams metrics
```

```text
Every such reader is on the shrinking list; one that is not, or one that stopped reading, fails the rule and is named
```

```text
Progress and dates for items above the Teams come from one owner
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyOwnersReadFeatureWorkArchUnitTest\.cs

OnlyWorkItemsForecastingAndTheTeamsMetricsReadTheWorkOfAnItem\_SoEveryoneElseAsksItsProgressOrOutlook

```text
A reader inside a listed type, since entries name a type and its method
```

###### Obligations


##### Covers

P6

```text
Scan the item DTOs, the list rows and the Promises domain for outlook cases, reasons and asking the item forecast which Teams lack a forecast; check the Promises domain reaches no item reader or forecast service
```

```text
None of them decides an outlook; the Promises domain depends on neither the item reader nor the forecast service
```

```text
Row, chip and Delivery give one answer because one rule decides it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyItemOutlookDecidesAnItemsDateArchUnitTest\.cs

TheItemDtosTheListRowsAndThePromisesDomain\_AskTheItemOutlookInsteadOfDecidingAnOutlookThemselves

```text
A new decider type outside the named DTOs, list rows and Promises domain
```

###### Obligations


##### Covers

P6

```text
Generated trees (seed 6842) read again with the items beneath every item listed in another order
```

```text
The date of every item is unchanged by the order; the blend laws of the outlook itself are held by the completion outlook laws test
```

```text
A date never depends on the order the items are listed in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

The\_date\_of\_an\_item\_does\_not\_depend\_on\_the\_order\_of\_the\_items\_beneath\_it

```text
Only a rule that reads the first item alone survives, which the permutation catches
```

###### Obligations


##### Covers

P6

```text
Generated one-level trees whose items are counted twice, or alongside an item with nothing left
```

```text
The date is unchanged in both cases
```

```text
Counting an item twice or adding a finished one moves no date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

An\_item\_beneath\_counted\_twice\_or\_alongside\_an\_item\_with\_nothing\_left\_changes\_no\_date

```text
A rule that drops a repeated item and a rule that ignores nothing left are both correct, so neither is caught
```

###### Obligations

None.

##### Covers

P6

```text
Generated trees of 1 to 5 levels
```

```text
An item is never done while a Work Item beneath remains, and it keeps exactly the reasons of the items beneath
```

```text
No item above the Teams reads as finished while work remains, and no reason is lost or invented
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

An\_item\_is\_never\_done\_while\_work\_remains\_beneath\_and\_keeps\_every\_reason\_beneath

```text
More items never give an earlier date is held by the completion outlook laws test on Deliveries, not repeated here
```

###### Obligations

None.

##### Covers

P6

```text
An Epic with Team 1 at 0 left and a row without runs beside Team 2 with 3 left and no row
```

```text
Only Team 2 is named without a forecast
```

```text
A Team with nothing left never blocks a date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Team\_with\_nothing\_left\_and\_a\_row\_without\_runs\_beside\_a\_Team\_with\_work\_and\_no\_row\_names\_only\_the\_second

```text
Satisfied by the prefactoring stub today; it stays green once the outlook delegates to the forecast primitive only if that primitive names Team 2 alone
```

###### Obligations


##### Covers

P6

P7

```text
Serialize the row of a Change that waits on Comet and the Delivery holding an Epic that waits on Comet
```

```text
The JSON carries progressDone, progressTotal and outlookReasons with kind, count and names, and the Delivery the same reasons
```

```text
The page reads the same names the backend sends
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

The\_wire\_carries\_the\_reasons\_and\_the\_progress\_under\_the\_names\_the\_page\_reads

```text
Names that differ in case only are not caught, since the page reads camel case
```

###### Obligations

None.

##### Covers

P6

```text
Rows of an item with a forecast and of an item without one
```

```text
The dated item shows its likely-by dates and no Cannot forecast; the undated item shows the chip
```

```text
The unit page shows a date or the reason
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

shows the likely\-by dates of an item with a forecast and no Cannot forecast\, and the reason for one without

```text
The date text itself is not pinned: any non-empty forecast cell counts
```

###### Obligations

None.

##### Covers

P6

P7

```text
Parse the wire names of a row with the page's model
```

```text
progressTotal and outlookReasons with kind, count and names are read as sent
```

```text
The page and the backend agree on the names
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

parses the wire names of a row

```text
A model that renames both sides consistently; the backend wire test pins the sending side
```

###### Obligations

None.

### S5

##### Covers

P9

```text
Read the Checkout Initiative's list: five Epics, two under the Change Portal, one under a reference nobody holds, one under a Value Stream held two levels up only, one with no parent
```

```text
All five Epics are listed and three are counted without a parent on the next level
```

```text
The Initiative's page counts 3 items without a parent and hides none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

The\_Initiative\_lists\_all\_five\_Epics\_and\_counts\_the\_three\_without\_a\_parent\_on\_the\_next\_level

```text
A count of 5 or 0 is refused; a rule that counts a parent held on any level as a parent still counts 2
```

###### Obligations

None.

##### Covers

P9

```text
Read the Digital Program's list: Portal under a Value Stream held on the next level up, Archive with no parent
```

```text
Both Changes are listed and 1 is counted
```

```text
A Program counts the Changes that have no Value Stream
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

The\_Program\_counts\_the\_Changes\_without\_a\_parent\_on\_the\_Value\_Stream\_level

```text
A rule that always asks the level of the Initiatives instead of the level above the unit
```

###### Obligations

None.

##### Covers

P9

```text
Read the list of the unit on the top level
```

```text
Its item is listed and no count is carried
```

```text
The top unit's page shows no note
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

The\_unit\_on\_the\_top\_level\_carries\_no\_count

```text
none known; satisfied by the stub and kept green (a count of 0 on the top unit fails it)
```

###### Obligations

None.

##### Covers

P9

```text
An item with an empty parent reference, one whose parent is held two levels up only, and one whose parent is held on the next level
```

```text
Only the last has a parent
```

```text
Only a parent on the next level up counts as a parent
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

An\_item\_with\_no\_parent\_or\_a\_parent\_held\_only\_two\_levels\_up\_has\_no\_parent\_on\_the\_next\_level

```text
A rule that treats a non-empty reference as a parent and ignores the held set only if the held example is also wrong
```

###### Obligations



##### Covers

P9

```text
Generated lists of up to 40 items with empty, held, held-on-another-level or unheld parent references, and up to 10 held references (seed 6844), then items taken away one at a time
```

```text
The number without a parent equals a plain filter on the full and on every reduced list, never exceeds the item count and falls by 0 or 1 per removed item
```

```text
The count never loses or invents an item, and a parent on another level is no parent
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

The\_count\_of\_items\_without\_a\_parent\_equals\_the\_items\_whose\_reference\_is\_empty\_or\_not\_held

```text
A rule that is wrong only for a reference held on another level is caught; one wrong only by list position is not
```

###### Obligations


##### Covers

P9

```text
The note with a count of 3 under the tenant's words Change and Program
```

```text
It says 3 Changes have no parent on the next level
```

```text
The page words the count in the organization's terms
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

says how many items have no parent\, in the tenant\'s words

```text
A fixed English word for the items
```

###### Obligations

None.

##### Covers

P9

```text
The note while the list loads, with a count from before at hand
```

```text
Nothing is shown, never zero and never the old count
```

```text
The page shows nothing while the count loads
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

shows nothing while the list loads\, even when a count from before is at hand\, and never zero

```text
none known; satisfied by the stub and kept green (a note that renders the count while loading fails it)
```

###### Obligations

None.

##### Covers

P9

```text
The note for a unit with no level above
```

```text
Nothing is shown
```

```text
A top unit's page shows no note
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

shows nothing for a unit that has no level above\, which carries no count

```text
A note that shows 0 for an absent count would fail; satisfied by the stub today
```

###### Obligations

None.

##### Covers

P9

```text
The note when the list cannot be loaded
```

```text
One line with a Retry that loads the list again, and no count
```

```text
A failed count offers a Retry
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

shows one line with a Retry that loads the list again when it cannot be loaded

```text
A Retry that does not call the reload
```

###### Obligations

None.

##### Covers

P5

```text
Blend outlooks that hold reasons with others
```

```text
Every reason is kept and any reason wins
```

```text
A date is never shown while a reason against it stands
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

A\_blend\_keeps\_every\_reason\_and\_has\_no\_forecast\_when\_either\_part\_has\_none

```text
Already held and kept green by the completion outlook laws; this slice does not change it
```

###### Obligations


##### Covers

P5

```text
Deliveries generated from Features with work, without Work Items, and finished without Work Items
```

```text
Never nothing left while a Work Item remains; an open item without Work Items has no forecast
```

```text
A Delivery is never done early
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

A\_Delivery\_is\_stopped\_named\_forecast\_or\_done\_as\_its\_Features\_say

```text
Already held and kept green; this slice does not change it
```

###### Obligations


##### Covers

P5

```text
A generated Delivery that takes on one more Feature
```

```text
It is never done sooner
```

```text
More work never moves a date earlier
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

A\_Delivery\_that\_takes\_on\_one\_more\_Feature\_is\_never\_done\_sooner

```text
Already held and kept green; this slice does not change it
```

###### Obligations


##### Covers

P1

```text
Two admins add a level at once
```

```text
One is saved and the other is told the levels changed
```

```text
No two admins create the same level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Of\_two\_admins\_adding\_a\_level\_at\_once\_one\_is\_saved\_and\_the\_other\_is\_told\_the\_levels\_changed\_meanwhile

```text
Already held and kept green; this slice does not change it
```

###### Obligations


##### Covers

P1

```text
Add a level on top, then another on top
```

```text
Each takes the next id and every level below keeps its id and place
```

```text
A level can be added on top of the Teams' structure without moving any level below
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_second\_level\_added\_on\_top\_gets\_the\_next\_id\_and\_every\_level\_below\_keeps\_its\_id\_place\_and\_settings

```text
Already held and kept green; this slice does not change it
```

###### Obligations


##### Covers

P1

```text
Add a third level without Premium
```

```text
It is refused naming Premium and nothing changes
```

```text
The free tier keeps two levels
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Without\_Premium\_a\_third\_level\_is\_refused\_naming\_Premium\_and\_nothing\_changes

```text
Already held and kept green; this slice does not change it
```

###### Obligations


## Expectations

### Rows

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

#### E10

##### Promises

P9

```text
While the count of a unit's items with no parent on the next level up is loading, the page shows nothing in its place; when the count cannot be loaded, the page shows one line with a Retry.
```

```text
A check of one slow or failing load may not see a stale earlier count still showing, a count that appears before its load ends, or the Retry line bringing the count back.
```

None.

None.

None.

#### E11

##### Promises

P1

```text
A Premium System Admin can add a level on top of the levels above the Teams; it appears with the next level id and no types ticked, the units below it keep their settings and history, and the set-up sentence names every level.
```

```text
Oracle may check the new level only, not that existing units' settings and history survive an add on top, nor the sentence wording for every level.
```

yes

None.

None.

### Waivers

#### E3

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's standing word of 2026-12-15
```

```text
2026-12-15T18:47:20Z
```

```text
No admitted public probe shows the sent payload; the property is a number only by construction
```

```text
Backend UsageDataEventShapes, UsageDataController and payload-purity tests (accept 2 and 7, refuse 1, 0, -3, 101, words, fractions, 3e4456e58) and the frontend usage-data tests; backend gate 19147 passed
```

#### E4

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's word of 2026-12-15
```

```text
2026-12-15T16:12:44Z
```

```text
No admitted public examine probe observes this behavior (it shows test totals only): an observation gap, not a defect
```

```text
S2, S3 and S4 acceptance oracles, approved and GREEN, plus the filtered backend gate (19131 passed, 0 failed) and the frontend gate (11019 passed)
```

#### E5

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's word of 2026-12-15
```

```text
2026-12-15T16:12:44Z
```

```text
No admitted public examine probe observes this behavior (it shows test totals only): an observation gap, not a defect
```

```text
S2, S3 and S4 acceptance oracles, approved and GREEN, plus the filtered backend gate (19131 passed, 0 failed) and the frontend gate (11019 passed)
```

#### E6

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's word of 2026-12-15
```

```text
2026-12-15T16:12:45Z
```

```text
No admitted public examine probe observes this behavior (it shows test totals only): an observation gap, not a defect
```

```text
S2, S3 and S4 acceptance oracles, approved and GREEN, plus the filtered backend gate (19131 passed, 0 failed) and the frontend gate (11019 passed)
```

#### E10

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's standing word of 2026-12-15
```

```text
2026-12-15T18:47:20Z
```

```text
No admitted public probe drives a slow or failing count load
```

```text
Frontend tests of the items-without-parent note (nothing while loading, one line with Retry on failure, S5 oracle approved and GREEN) and the frontend gate
```

## Charter

None.

## Examination

### E2

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

```text
Frontend probe (LevelsBox,UnitPage,Overview,ItemsWithoutParent,withoutParent,NoParent): 26 files, 301/301 passed. Includes: Add on top disabled with Premium tooltip at two/three levels without Premium and saves nothing; refusal text shown, levels reread, nothing reported; LevelAdded reported on place from Teams after add on top of Teams alone and of four levels; removal of empty top of three reported on third place; Overview one table per level highest first each own Add button; spinner never empty table while loading, failure message with other levels kept; ItemsWithoutParentNote shows count in tenant words, nothing while loading even with earlier count, nothing for top-level unit, one line with Retry that reloads list. Not observed: usage-data wire payload (absence of name/id) beyond frontend place reporting.

```

### E3

unmet

#### Observations

```text
Frontend probe (LevelsBox,UnitPage,Overview,ItemsWithoutParent,withoutParent,NoParent): 26 files, 301/301 passed. Includes: Add on top disabled with Premium tooltip at two/three levels without Premium and saves nothing; refusal text shown, levels reread, nothing reported; LevelAdded reported on place from Teams after add on top of Teams alone and of four levels; removal of empty top of three reported on third place; Overview one table per level highest first each own Add button; spinner never empty table while loading, failure message with other levels kept; ItemsWithoutParentNote shows count in tenant words, nothing while loading even with earlier count, nothing for top-level unit, one line with Retry that reloads list. Not observed: usage-data wire payload (absence of name/id) beyond frontend place reporting.

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer), recorded by the host on the maintainer's standing word of 2026-12-15
```

```text
2026-12-15T18:47:20Z
```

```text
No admitted public probe shows the sent payload; the property is a number only by construction
```

```text
Backend UsageDataEventShapes, UsageDataController and payload-purity tests (accept 2 and 7, refuse 1, 0, -3, 101, words, fractions, 3e4456e58) and the frontend usage-data tests; backend gate 19147 passed
```

### E4

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

```text
Frontend probe (LevelsBox,UnitPage,Overview,ItemsWithoutParent,withoutParent,NoParent): 26 files, 301/301 passed. Includes: Add on top disabled with Premium tooltip at two/three levels without Premium and saves nothing; refusal text shown, levels reread, nothing reported; LevelAdded reported on place from Teams after add on top of Teams alone and of four levels; removal of empty top of three reported on third place; Overview one table per level highest first each own Add button; spinner never empty table while loading, failure message with other levels kept; ItemsWithoutParentNote shows count in tenant words, nothing while loading even with earlier count, nothing for top-level unit, one line with Retry that reloads list. Not observed: usage-data wire payload (absence of name/id) beyond frontend place reporting.

```

### E5

met

#### Observations

```text
Backend probe 'backend-tests DeliveryDateFromCompletionOutlook': 5/5 passed: Delivery with all Features having Work Items and forecasts keeps date and likelihood; open Feature without Work Items -> no date and names that Feature; only such Feature not read as done today; Team without forecast -> no date and names Team; finished Feature without Work Items counts as nothing left, date kept.

```

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

### E6

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

### E7

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

### E9

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```

```text
Frontend probe (LevelsBox,UnitPage,Overview,ItemsWithoutParent,withoutParent,NoParent): 26 files, 301/301 passed. Includes: Add on top disabled with Premium tooltip at two/three levels without Premium and saves nothing; refusal text shown, levels reread, nothing reported; LevelAdded reported on place from Teams after add on top of Teams alone and of four levels; removal of empty top of three reported on third place; Overview one table per level highest first each own Add button; spinner never empty table while loading, failure message with other levels kept; ItemsWithoutParentNote shows count in tenant words, nothing while loading even with earlier count, nothing for top-level unit, one line with Retry that reloads list. Not observed: usage-data wire payload (absence of name/id) beyond frontend place reporting.

```

### E10

met

#### Observations

```text
Frontend probe (LevelsBox,UnitPage,Overview,ItemsWithoutParent,withoutParent,NoParent): 26 files, 301/301 passed. Includes: Add on top disabled with Premium tooltip at two/three levels without Premium and saves nothing; refusal text shown, levels reread, nothing reported; LevelAdded reported on place from Teams after add on top of Teams alone and of four levels; removal of empty top of three reported on third place; Overview one table per level highest first each own Add button; spinner never empty table while loading, failure message with other levels kept; ItemsWithoutParentNote shows count in tenant words, nothing while loading even with earlier count, nothing for top-level unit, one line with Retry that reloads list. Not observed: usage-data wire payload (absence of name/id) beyond frontend place reporting.

```

### E11

met

#### Observations

```text
Backend probe 'backend-tests UnitsOnAnyLevel': 46/46 passed. Includes: Premium admin adds level on top gets id three with no types ticked; second level on top keeps ids/places/settings of levels below; adding on top keeps per-Team work and forecast rows; without Premium a third level is refused naming Premium and nothing changes; two admins at once -> one saved, other told changed meanwhile; unit on third and fourth level created (next number), refreshed from Jira and Azure DevOps, lists its items; user with upper-unit right opens unit on levels 2-4, user without finds none; Epic progress counts Work Items; Change progress 3 of 4 with date today; Change without Epics shows no progress and reason; Change whose Epics wait on Team w/o forecast shows no date and names Team once; Change date equals blending Epics directly; Delivery gives same reasons as Epic rows; unreadable Team not named; Initiative lists five Epics with 3 without parent; Program counts 1; top-level unit carries no count.

```
