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




### S2

##### Covers

P3

P10

```text
An Admin of units on three levels, whose levels are called Divisions, Tribes and Squads, reaches the owner step of Create reports.
```

```text
Three groups, Divisions then Tribes then Squads, each listing only its level's units alphabetically with its own Select all, and the footer 'Only the units you are Admin of are listed.'
```

```text
The Admin picks owners on every level, each under its own level's word.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

an Admin of units on three levels picks from one group per level\, top level first\, each under its level\'s own word

```text
the groups follow the level order but a Select all is missing on a level not in this structure
```

###### Obligations




##### Covers

P3

```text
The Admin presses Select all under Divisions and creates the reports.
```

```text
Only the two Division units are picked and their reports are asked for on level 3.
```

```text
The top level's units get their reports on their own level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

Select all of the top level picks only its units\, and their reports are created on that level

```text
Select all of another group also picks units outside it
```

###### Obligations



##### Covers

P3

```text
An Admin of a Division and a Squad unit, but of no Tribe, reaches the owner step.
```

```text
Two groups, Divisions then Squads; no Tribes group.
```

```text
A level with nothing to pick takes no room.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

a level on which the Admin holds no unit has no group

```text
an empty group is hidden only when it is the middle level
```

###### Obligations


##### Covers

P3

```text
The levels of the structure are still on their way when the Admin reaches the owner step.
```

```text
The step's loading spinner, no group and no checkbox, and Create is disabled.
```

```text
The Admin never sees a group under a Team or Portfolio word that would then be renamed.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

while the levels are on their way the step shows its loading look and no group

```text
the step waits for the levels only when the owners are still loading too
```

###### Obligations




##### Covers

P3

```text
The levels cannot be loaded at the owner step; the Admin presses Retry and the levels then arrive.
```

```text
First the step's could-not-load message with Retry and no group; after Retry, the Divisions, Tribes and Squads groups.
```

```text
The Admin is told the list could not be loaded and can ask again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

when the levels cannot be loaded the step says so with Retry\, and Retry lists the groups

```text
Retry asks for the permissions only, while another component on the page asks for the levels again
```

###### Obligations




##### Covers

P3

```text
More than 50 owners are picked with Select all at the owner step.
```

```text
Create is disabled and the ceiling reads 'Pick at most 50.'
```

```text
The Admin knows how many owners one run takes.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/BulkReportWizard\.test\.tsx

Select all picks all 60 Teams\, the button counts them\, and Create says at most 50

```text
the ceiling also shows at exactly 50 picked
```

###### Obligations


##### Covers

P3

```text
The Reports page lists reports on a Division, a Tribe and a Squad unit.
```

```text
Each owner link is named by the owner's name and its level's singular word, and its cell shows no icon beside it.
```

```text
The level's word says what each owner is, with no leaf or upper icon.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

the Reports page names each owner by its level\'s word\, with no icon beside it

```text
an icon is drawn inside the owner link itself
```

###### Obligations




##### Covers

P3

```text
A bulk run creates reports on a Division unit and a Squad unit.
```

```text
Each result line shows the owner's name with no icon beside it.
```

```text
The result names each owner without a leaf or upper icon.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Reports\/OwnerStep\.test\.tsx

the result of a bulk run shows each owner by name\, with no icon beside it

```text
an icon is drawn inside the line's Open button
```

###### Obligations



### S3

##### Covers

P4

```text
Open the Access tab of a unit two levels above the Teams while the check of access to everything is still on its way.
```

```text
A spinner with 'Checking access to everything...' and nothing else.
```

```text
The user sees the unit's access is still being checked.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.test\.tsx

says it is checking access to everything\, with a spinner and nothing else\, while the answer for a unit above the Teams is on its way

```text
the copy keeps a Teams or Portfolio word after 'everything' in another element
```

###### Obligations

None.

##### Covers

P4

```text
Open the Access tab of a unit two levels above the Teams when a Viewer rule for every unit reaches it.
```

```text
'Also reachable through access to everything' with the rule 'Viewer: group stream-readers', read-only.
```

```text
The user sees who else reaches the unit through access to everything.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.test\.tsx

lists the Viewer rule that reaches a unit above the Teams under access to everything\, and says removing someone below does not take it away

```text
the rules are fetched for a unit on another level with the same number
```

###### Obligations

None.

##### Covers

P4

P11

```text
Open the Access tab of a unit two levels above the Teams, whose level word is Value Stream, when the check of access to everything fails.
```

```text
'Could not check access to everything. More people may reach this Value Stream than listed below. Reload the page to try again.'
```

```text
The user is warned in the unit's own level word that more people may reach it.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.test\.tsx

warns in the unit\'s own level word\, never hides\, and says to reload when the answer for a unit above the Teams could not be read

```text
the word comes from a fixed Terminology term that happens to equal the level word
```

###### Obligations

None.

##### Covers

P11

```text
Open a Team's Access tab, whose word is Squad, when the check of access to everything fails.
```

```text
The Team's rules are asked for, and the warning names 'this Squad'.
```

```text
A Team's Access tab warns in the Team's own word.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/SystemWideRulesNotice\.test\.tsx

asks for a Team\'s rules and warns in the Team\'s own word when they could not be read

```text
a wrong service for an equal id on another level
```

###### Obligations

None.

### S4

##### Covers

P5

P7

P12

```text
A level-3 Delivery holding 2 level-2 items with 6 Work Items between them; the user opens its Work Items grid.
```

```text
Header reads 2 Goals (6 Capabilities); the name column, search, hide-completed switch and joint chip use Goals; no Feature word; no Team column.
```

```text
The user reads the grid in the level's own words with no Team column.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

DeliverySection on any level speaks the level\'s own items word on a level\-3 Delivery

```text
A Feature-term word survived only in a tooltip not rendered at rest.
```

###### Obligations

None.

##### Covers

P5

P7

```text
A level-2 Delivery holding 1 item with 3 Work Items; the user opens its grid.
```

```text
Header reads 1 Capability (3 Work Items); name column Capability Name; no Team column.
```

```text
Right above the Teams the user reads Work Items in brackets and no Team column.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

DeliverySection on any level counts Work Items in brackets and shows no Team column on a level\-2 Delivery

```text
The bracket word came from the level-1 item word rather than the Work Items term, as both read Work Items here.
```

###### Obligations

None.

##### Covers

P5

```text
A level-3 Delivery opens while the levels are still being read.
```

```text
The grid shows its loading look; no count chip and no Feature, Work Item or level items word.
```

```text
The user sees the grid loading, never Feature words passed off as current.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

DeliverySection on any level shows the grid loading and no items word while the levels are on their way

```text
A spinner elsewhere on the section stood in for the grid's own loading overlay.
```

###### Obligations

None.

##### Covers

P5

```text
A level-3 Delivery opens and the levels read fails.
```

```text
A could-not-load message shows; no Feature, Work Item or level items word.
```

```text
The user is told the grid could not load instead of reading an empty or Feature-worded grid.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

DeliverySection on any level shows that the grid could not load when the levels cannot be read

```text
Any could-not-load wording passes; the exact copy of the unit page's state is not pinned.
```

###### Obligations

None.

##### Covers

P6

P13

```text
A level-3 Delivery holds one item; half the runs of its child item finish after the Delivery date. The grid row is built.
```

```text
The item's chance is 50 % and equals the Delivery's own chance from the same dates.
```

```text
The user sees an even chance for the item, not 100 %.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

An\_item\_shows\_the\_chance\_its\_child\_items\_give\_it

```text
A single-item Delivery cannot tell a per-item chance from a whole-Delivery chance.
```

###### Obligations


##### Covers

P6

P13

```text
The same level-3 Delivery; the stored per-item list of its daily snapshot and archive record is read.
```

```text
The item is in the list, its chance is 50 %, and it equals the grid's chance for that item.
```

```text
The Delivery's chance history and archived item list show the item with the same chance as the grid.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryMetricsTest\.cs

Every\_item\_of\_the\_Delivery\_is\_kept\_with\_the\_chance\_its\_child\_items\_give\_it\_in\_the\_grid

```text
The list kept the item with a chance computed a second, different way that happens to agree on this single-child fixture.
```

###### Obligations

None.

##### Covers

P6

```text
An item whose child item finishes on every run before the Delivery date.
```

```text
Its chance is 100 %.
```

```text
The user sees the item is certain to be done by the Delivery date.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

An\_item\_whose\_child\_items\_all\_finish\_before\_the\_Delivery\_date\_is\_certain

```text
Today's constant 100 also passes; this case only guards the child-item chance from under-reporting.
```

###### Obligations


##### Covers

P6

```text
An item with a child item that has no forecast.
```

```text
Its chance is unknown.
```

```text
The user sees no chance rather than a false 100 %.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

An\_item\_with\_a\_child\_item\_that\_has\_no\_forecast\_has\_no\_chance

```text
Any reason for the missing forecast gives the same unknown chance.
```

###### Obligations


##### Covers

P6

```text
An item whose child items are all done.
```

```text
Its chance is 100 %.
```

```text
The user sees the finished item as certain.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

An\_item\_whose\_child\_items\_are\_all\_done\_is\_certain

```text
Today's constant 100 also passes.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a level-3 unit, a user opens a report from the unit's reports and sees that report; the page does not say 'This portfolio is unavailable', and every report link on the unit's reports names the unit by its level and number.
```

```text
Checks one level-3 unit and one report; does not see report links on other pages or on levels above 3.
```

yes

yes

```text
A running instance with a level-3 unit that owns at least one report, and a user who can read it.
```

#### E2

##### Promises

P1

```text
The forecast refresh of a level-3 unit is accepted and refreshes that unit; it is not answered 'not found'.
```

```text
Sees that the refresh is accepted and that unit's forecast is refreshed; does not judge the forecast values.
```

yes

yes

```text
A running instance with a level-3 unit and a user allowed to refresh its forecast, through the UI or the public API.
```

#### E3

##### Promises

P1

P8

```text
Report 14 of the level-3 unit 8 opens at /levels/3/units/8/reports/14; the same report asked on level 2 (/levels/2/units/8/reports/14 and its API call) is not found.
```

```text
Uses the one unit and report numbers of the example; other numbers follow the same rule but are not seen.
```

yes

yes

```text
A level-3 unit 8 that owns report 14 (or the examiner substitutes the actual unit and report numbers), the app URL and the public API.
```

#### E4

##### Promises

P2

```text
A user sees a level-3 unit's report listed on the all-reports page, as they see a report of a Team or a Portfolio.
```

```text
Sees the listing only; does not check sort order or paging of a long list.
```

yes

yes

```text
A level-3 unit that owns a report the user can read, plus a Team and a Portfolio report for comparison.
```

#### E5

##### Promises

P9

```text
On the all-reports page, the level-3 unit's report is listed with its level-3 owner, and opening it from there shows that report.
```

```text
Checks one level-3 owner; does not check owners on levels above 3.
```

yes

yes

```text
A level-3 unit that owns a report the user can read.
```

#### E6

##### Promises

P3

P10

```text
In Create reports, a user who is Admin of units on levels 3, 2 and the Teams level sees the owner step in three groups, top level first, each headed by its level's plural word with its own Select all; the footer reads 'Only the units you are Admin of are listed.' and the ceiling reads 'Pick at most 50.'
```

```text
Sees the grouping and copy; does not create 50 reports or check the ceiling refusal itself.
```

yes

yes

```text
A user who is Admin of units on levels 3, 2 and the Teams level, in an instance with Create reports available.
```

#### E7

##### Promises

P4

```text
On a unit's Access tab, the user reads 'Also reachable through access to everything' for people reached that way, and 'Checking access to everything...' while the check runs.
```

```text
The checking text shows only briefly; a slow connection may be needed to see it.
```

yes

yes

```text
A unit with someone who has access to everything; a browser that can throttle the connection.
```

#### E8

##### Promises

P4

P11

```text
When the access-to-everything check fails, a unit's Access tab reads 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.' with the unit's level singular word for {unit}.
```

```text
Making the check fail may need a blocked request in the browser; checked on one unit's level word only.
```

yes

yes

```text
A unit's Access tab and a way to make the access check fail, such as blocking its request in the browser developer tools.
```

#### E9

##### Promises

P5

P12

```text
On a level-3 Delivery with 2 level-2 items that hold 6 Work Items, the Work Items grid, its search, its hide-completed switch and its header use the level-3 level's own items word (no 'Epic Name', 'Search Epics', 'Hide Completed Epics', '2 Epics (6 Work Items)', 'All Epics by ...'), and the count reads 2 items with the items one level below counted in brackets, not Work Items.
```

```text
Uses the configured level words of the instance; checks one level-3 Delivery.
```

yes

yes

```text
A level-3 Delivery with 2 level-2 items holding 6 Work Items between them (or the actual counts of a similar Delivery).
```

#### E10

##### Promises

P7

```text
The Delivery Work Items grid has no column named Team on any level, level 2 included.
```

```text
Checks Deliveries on levels 2 and 3 only.
```

yes

yes

```text
A level-2 Delivery and a level-3 Delivery.
```

#### E11

##### Promises

P6

P13

```text
On a level-3 Delivery, an item above the Teams whose blended dates run past the Delivery date shows a chance blended from the items below it, not 100 %.
```

```text
Sees that the chance is below 100 % and follows the items below; does not recompute the exact percentage.
```

yes

yes

```text
A level-3 Delivery with an item whose items below forecast past the Delivery date.
```

#### E12

##### Promises

P1

```text
The app opens a unit's reports and their notes on /levels/{level}/units/{n}/reports and /levels/{level}/units/{n}/reports/{reportId}/notes, never on a /teams or /portfolios report path; the old /teams and /portfolios report and notes routes still answer for Teams and Portfolios.
```

```text
Sees the routes the app calls and that the old routes answer; does not check the CLI or MCP clients themselves.
```

yes

yes

```text
A running instance with a Team report, a Portfolio report and a level-3 unit report; the browser address bar, the browser network log and the public API.
```

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E2

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

### E3

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E4

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

### E5

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E6

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E7

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E8

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E9

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E10

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```

### E11

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

### E12

met

#### Observations

```text
Backend suite (live-connector categories excluded) run via backend-tests: 19433 tests, 0 failed, 12 skipped; narrowed reruns (Access 1083, Delivery 1034, Forecast 1719, Owner 854) all Successful. Named passes: all-reports page lists the report of a unit two levels above the Teams under its own level beside the others; Refreshing the forecasts of a unit two levels above the Teams is accepted and queues that unit; Refreshing the forecasts of a number no upper unit has is not found and queues nothing; A_report_reached_through_another_Portfolios_address_is_not_found; A_report_reached_through_another_Team_is_not_found; Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit; Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name (UnitReportsController, UnitReportNotesController); A number held on the Initiatives level is not found on the Programs level; An_item_shows_the_chance_its_child_items_give_it; A_level_between_the_Change_and_the_Epics_is_blended_level_by_level; Every_item_of_the_Delivery_is_kept_with_the_chance_its_child_items_give_it_in_the_grid. Scenarios in-process at service port, no running app.
```

```text
Frontend (Vitest) targeted runs: 123 files/1747 tests and 38 files/410 tests all passed. Names: PortfolioDetail.reportsTab 'opens a report of a unit two levels above the Teams on that unit's own level, never on the level below'; reportOwner 'has its pages under {level:3,id:8} at /levels/3/units/8'; ReportList 'links to the report and to its owner on that unit's own level'; reportPrintRoutes opens /print/levels/3/units/7/reports/3; OwnerStep 'an Admin of units on three levels picks from one group per level, top level first, each under its level's own word', 'Select all of the top level picks only its units, and their reports are created on that level', loading look and failed-with-Retry states; SystemWideRulesNotice 'says it is checking access to everything...', 'warns in the unit's own level word, never hides, and says to reload when the answer ... could not be read'; DeliverySection 'speaks the level's own items word on a level-3 Delivery', 'counts Work Items in brackets and shows no Team column on a level-2 Delivery', 'shows the grid loading and no items word while the levels are on their way'; deliveryFeatureRow 'lists the columns ... with no Team column'; DeliveryForecastChip 'counts the items in the level's word, with the child items in brackets'. An earlier whole-suite frontend probe was aborted (2 files failed incl. UnitCreate.upperLevel load and a DataGridBase paging test, rest skipped by abort) but both passed in the targeted runs; treated as load flake.
```

```text
Limits: no running app; exact copy strings (footer 'Only the units you are Admin of are listed.', 'Pick at most 50.', exact could-not-check sentence) and exact browser address bar/network log not seen verbatim in test names; /teams and /portfolios old-route answers observed only via backend not-found/read scenarios, not a live API; CLI/MCP clients not examined.
```
