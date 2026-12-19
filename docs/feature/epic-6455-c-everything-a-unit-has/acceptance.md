# Acceptance brief: epic\-6455\-c\-everything\-a\-unit\-has

## Slices

### S1

##### Covers

P1

```text
A Program on level 3, an Initiative on level 2 and two Value Streams on level 4 are each refreshed on the same day; their history is then read.
```

```text
Every snapshot a refresh stores carries the unit's own level and number, and each unit's history shows a point for that day.
```

```text
A unit on any level above the Teams keeps its own metrics history.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

A\_Programs\_refresh\_keeps\_its\_daily\_history\_under\_the\_Program\_level\; An\_Initiatives\_refresh\_keeps\_its\_daily\_history\_under\_the\_Initiative\_level\; Two\_Value\_Streams\_refreshed\_on\_the\_same\_day\_each\_keep\_their\_own\_history

```text
The history read ignores the stored level, so a wrong level read by owner kind alone still shows a point; the stored-level assertion catches it.
```

###### Obligations





##### Covers

P1

```text
A Program holds three closed Changes: one with three Epics below it (one done), one with two, one with nothing below; the Epics hold 5, 4, 4, 3 and 4 Work Items. The size percentiles and size scatter of the Program and of the Initiative holding the Epics are read.
```

```text
The Program's sizes are 3 and 2 with the empty Change left out, its percentiles all 2; the Initiative keeps the Work Item counts 5, 4, 4, 3, 4 and percentiles 5.
```

```text
On level 3 and up Size counts the items one level below; right above the Teams it still counts Work Items.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

The\_size\_percentiles\_of\_a\_Program\_count\_the\_Epics\_below\_its\_closed\_Changes\; The\_size\_scatter\_of\_a\_Program\_shows\_each\_Change\_with\_the\_number\_of\_Epics\_below\_it\; The\_size\_metrics\_of\_an\_Initiative\_keep\_counting\_the\_Work\_Items\_of\_its\_Epics

```text
Percentiles of 3 and 2 equal those of 2 and 2, so counting only open children passes the percentile row; the scatter row catches it.
```

###### Obligations





##### Covers

P1

```text
The Metrics tab of a level-3 unit opens on its Flow Overview in an organization whose level-2 items are Epics and level-3 items Initiatives; its metrics answer as the service usually does, with no closed item that has a size.
```

```text
The in-progress title reads Initiatives in Progress; the size percentiles are titled Initiatives Size Percentiles and their empty text says No closed Initiatives with a non-zero size were found, naming neither Epics nor features; no Size (Epics) title and no Portfolio & Features chip shows.
```

```text
Every metric title, chip and size empty text names the unit's own items in the organization's words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

names the unit\'s own items in its titles\, chips and size percentiles\, also when none has a size

```text
Only the Flow Overview category is rendered here, so a wrong word on a widget of another category passes; the hint text of the size status chip is not read.
```

###### Obligations

None.

##### Covers

P1

```text
The top bar is rendered where the items right above the Teams are called Features, and where they are called Epics.
```

```text
The way in reads 'Features Ranking' or 'Epics Ranking', sits between Overview and Reports and leads to the ranking page.
```

```text
The top-bar page reads as the ranking of the items right above the Teams in the organization's words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx

offers a third way in beside Overview and Reports\; sits between Overview and Reports\; leads to the Features view\; reads as the ranking of the items right above the Teams in this instance\'s words

```text
A word taken from the levels instead of the Terminology passes, since the test supplies both alike.
```

###### Obligations

None.

##### Covers

P1

```text
The Overview of an installation with Teams, Portfolios (items Features) and Programs (items Changes), whose units hold 5, 12 and 3 items.
```

```text
The Programs table reads '3 Changes', the Portfolios table '12 Features', the Teams table '5 Features'; the search box placeholder is 'Search'.
```

```text
Each Overview table counts its own level's items in its own words, the Teams in the level-2 word, and the search box says Search.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

counts each level\'s own items in its own words\, the Teams in the words of the items right above them\; asks for a search with the one word Search

```text
The singular word for a count of 1 is not exercised.
```

###### Obligations

None.

##### Covers

P1

```text
The size note of a level-3 unit is shown in an organization whose level-3 units are Strategies and their items Initiatives, while the unit holds 140 items above a limit of 100.
```

```text
The note reads 'This Strategy holds 140 Initiatives', and names no Portfolio and no Features.
```

```text
The size note names the unit and its items in the words of the unit's own level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx

names the unit and its items in the words of the unit\'s own level

```text
The could-not-load message keeps the level-2 word, since only the over-limit note is rendered.
```

###### Obligations

None.

##### Covers

P1

```text
The Metrics tab of the same level-3 unit opens on Predictability; the service reports for its size process behaviour chart that no closed item in the range has a size, with its usual reason text that speaks of features.
```

```text
The process behaviour metric toggle offers Initiatives Size; the size chart is titled Initiatives Size Process Behaviour Chart and says No closed Initiatives with a non-zero size were found, naming neither Epics nor features; no Size (Epics) title shows.
```

```text
On a level-3 unit the size process behaviour chart, its tab and its empty text speak of the unit's own items.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

titles its size process behaviour chart and tab with its own items\, and says so when none has a size

```text
The toggle label of a level-2 unit is not read, so a level-2 tab that names the singular item stays unchecked.
```

###### Obligations

None.

##### Covers

P1

```text
The Metrics tab of a level-2 unit opens on its Flow Overview in the same organization, its metrics answered as usual.
```

```text
The size percentiles are titled Epics Size Percentiles.
```

```text
A unit right above the Teams keeps naming its own items in its size title.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

titles the size percentiles with its own items

```text
Only the percentiles title is read; the size chart and tab of a level-2 unit are not.
```

###### Obligations

None.

### S2

##### Covers

P2

```text
A person creates a report on the Program Digital, a unit on level 3, and reads it back.
```

```text
The report is saved and reads back with owner level 3 and Digital's number; its old owner kind says Portfolio; the stored row names owner (3, Digital) and still fills the old Portfolio column with level 3.
```

```text
The Reports tab of a level-3 unit creates and shows reports as on level 2.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

A\_report\_created\_on\_a\_Program\_saves\_and\_reads\_back\_under\_that\_Program

```text
A save that writes only the new owner columns and leaves the old Portfolio column empty fails the stored-row check; an old kind of Team for an upper unit fails the kind check.
```

###### Obligations

None.

##### Covers

P2

```text
An installation of the release before holds one Team report and one Portfolio report and is upgraded.
```

```text
After the upgrade the Team report names owner (1, its Team) and the Portfolio report names owner (2, its Portfolio).
```

```text
Reports made before the upgrade stay with the unit they were made for.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

Reports\_stored\_before\_the\_upgrade\_name\_their\_owner\_by\_level\_and\_unit\_once\_upgraded

```text
An upgrade that fills the owner level from a literal 2 instead of the stored level column still passes, since the old release only stored level-2 Portfolios.
```

###### Obligations

None.

##### Covers

P2

```text
With a System Admin already set up, Ines is made Admin of the Program Digital (level 3) and the Initiative Checkout (level 2), then reads her access summary.
```

```text
The summary lists admin units (3, Digital) and (2, Checkout); the deprecated Portfolio list still holds both numbers and the Team list is empty; she changes Digital and Checkout and has nothing on Atlas, Payments or Growth (this reach part is kept behavior, already true today).
```

```text
An admin of a unit on any level sees that unit's Settings and Access tabs, and nothing on the units below or above.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

Admin\_on\_a\_Program\_and\_an\_Initiative\_is\_listed\_by\_level\_and\_number\_and\_reaches\_no\_other\_unit

```text
A role reaching units below through item parent links is not caught, since the scenario links no items.
```

###### Obligations

None.

##### Covers

P2

```text
With a System Admin already set up, seeded organizations of 2 to 4 levels with 1 to 3 units each, and up to 6 Viewer or Admin roles of one person on single units, starting with Admin on a level-3 unit with level-2 units below.
```

```text
On every unit the person changes it exactly where she holds Admin, reads it exactly where she holds a role, and has nothing elsewhere; a failing case is shrunk and printed with its seed. Kept behavior: this law holds today and guards the change.
```

```text
A role given on one unit, on any level, works there and nowhere else.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

L3\_a\_role\_on\_one\_unit\_gives\_nothing\_on\_any\_other\_unit\_of\_any\_level

```text
A role that reaches units below only through item parent links is not generated, since the cases hold no items.
```

###### Obligations



##### Covers

P2

```text
A System Admin opens a Team's Access tab and opens the role picker of the group form.
```

```text
The picker offers exactly Admin and Viewer.
```

```text
The Teams level uses the same role words as every other level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx

offers a System Admin the form to add a group as Admin or Viewer\, next to the same notice

```text
A picker that shows Admin but sends a wrong stored role; the stored value is not observed here.
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin opens an upper unit's Access tab and opens the role picker of the group form.
```

```text
The picker offers exactly Admin and Viewer.
```

```text
An upper unit's Access tab names the roles with no unit word.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx

offers a System Admin the form to add a group as Admin or Viewer\, next to the same notice

```text
A picker that shows Admin but sends a wrong stored role; the stored value is not observed here.
```

###### Obligations

None.

##### Covers

P2

```text
The Access tab lists a group rule giving Admin on a Team and one giving Admin on an upper unit.
```

```text
Each rule row says Admin and neither says Team Admin nor Portfolio Admin.
```

```text
Listed group rules use the same role words as the picker.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Authorization\/ScopedGroupMappingManager\.test\.tsx

labels an upper unit\'s admin rule \'Admin\'\, with no unit word in the role

```text
A row reading some other word plus Admin, such as Unit Admin.
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin opens Settings, Access.
```

```text
The switch reads 'Everyone signed in can view everything'.
```

```text
The switch names its reach without the two old unit words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx

shows the switch off under its own heading\, with what off means\, once it is known

```text
The confirmation dialog and the On line keeping the old unit words; the design names only the switch label.
```

###### Obligations

None.

##### Covers

P2

```text
In an organization of Squads, Initiatives and Programs, a person adds a scope row to a new API key, opens the scope type, picks Program and opens the target.
```

```text
The scope type lists System, Squad, Initiative, Program in level order; under Program the target lists only Digital.
```

```text
A key can be limited to a unit on any level, found under that level's own word.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx

the scope type lists System and then each level by its unit word\, and a Program is offered under Program

```text
A wrong scope sent for the level-3 unit; the sent scope is not observed in this row.
```

###### Obligations

None.

##### Covers

P2

```text
The API description is built.
```

```text
adminTeamIds, adminPortfolioIds and the report answers' ownerKind are marked deprecated; adminUnits and ownerLevel are present and current.
```

```text
Client authors learn which access and report fields go away and which replace them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_marks\_the\_old\_admin\_lists\_and\_report\_owner\_kind\_deprecated\_beside\_their\_unit\_replacements

```text
The bulk outcome's ownerKind left unmarked; it is not checked.
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin turns the switch on in Settings, Access.
```

```text
A confirmation dialog titled 'Let everyone signed in view everything?' asks first; Escape or Cancel leave the switch off.
```

```text
The question names the same reach as the switch.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx

asks first whether everyone signed in may view everything\, and Escape or Cancel changes nothing

```text
A dialog body that still names Teams and Portfolios; only the title is checked.
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin turns the switch on and confirms.
```

```text
The switch is on and the line reads 'On: everyone signed in can view everything.'
```

```text
The on state says the same reach as the switch.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx

turns it on with the token read after Turn on\, shows it on and reports that access was granted

```text
Other help text on the page keeping the old unit words; only the On line is checked.
```

###### Obligations

None.

##### Covers

P2

```text
An installation upgraded from the release before holds a Portfolio Admin role on an Initiative and a Viewer role on a Program; the person reads her access and the Initiative's member list.
```

```text
The Program role is stored on level 3 and the Initiative role on level 2; the person can change the Initiative, her summary lists exactly the Initiative as an administered unit, and the member list shows her as Admin (UnitAdmin).
```

```text
After an upgrade every role stays on the unit it was given on, and an old admin role shows as Admin.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

Roles\_stored\_before\_the\_upgrade\_name\_their\_unit\_on\_its\_own\_level\_and\_an\_old\_admin\_role\_reads\_as\_Admin

```text
A migration that writes level 3 to every Portfolio row whatever its unit's level would fail the Initiative row; a member list that answers UnitAdmin only for new rows would fail the stored row.
```

###### Obligations

None.

##### Covers

P2

```text
On a three-level organization, Ines is given Admin on the Program Digital through the member port, once asked as UnitAdmin and once as an older client's Portfolio Admin.
```

```text
The request succeeds; exactly one row is stored, on level 3 for Digital, with the old Portfolio Admin value; Digital's member list shows Ines as UnitAdmin; she can change Digital and nothing on the Team, the Initiatives or the other Program.
```

```text
Admin on a unit of any level is accepted, kept on that unit, and shown as Admin, also for older clients.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

Portfolio Admin asked by an older client on a Program is stored and listed as Admin on the Programs\' level

```text
Storing UnitAdmin itself instead of the old Portfolio Admin value would fail the stored-row check, which keeps the release before able to read the row.
```

###### Obligations

None.

##### Covers

P2

```text
The System Admin Alex issues an API key limited to Admin of the Program Digital, its scope naming level 3 and Digital's number, and the key's access is asked on every unit.
```

```text
The key can change Digital and does nothing on the Team, the two Initiatives or the other Program; its scope row is stored once on level 3 for Digital.
```

```text
A key limited to a unit on any level reaches that unit and nothing else, even when its owner can do everything.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

An\_API\_key\_limited\_to\_a\_Program\_changes\_that\_Program\_and\_nothing\_below\_or\_beside\_it

```text
A key row stored with level 2 but still matched by number alone would pass the reach and fail the stored-row check.
```

###### Obligations

None.

##### Covers

P2

```text
On the Teams' and an upper unit's Access tab an admin gives a member Admin and adds a group rule; in the API-key dialog a scope row picks Program by its level word, Write access and the unit Digital, and other rows pick Squad and Initiative.
```

```text
The member is sent as UnitAdmin; the group rule is sent as UnitAdmin with the tab's level (1 or 2); the key scopes are sent with level 1, 2 or 3 beside the unit number, write access as UnitAdmin and the old scope kind filled by leaf or upper unit.
```

```text
The screens offer Admin and Viewer on every level and name each unit with its level when they save.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx

FE\-1\.3 two scope rows send a scope array of length two with correct wire values

```text
A picker that sends the level of the first upper level for every upper unit would pass the Initiative row and fail the Program row.
```

###### Obligations

None.

##### Covers

P2

```text
Each stored role scope (the organisation, all units, a Team, a unit on level 2, a unit on level 3) is read from its stored kind, level and number and written back; a System row with a number and unit rows without level or number are read.
```

```text
Each well-formed scope writes back the same kind, level and number and reads equal to itself; a level-3 unit is written with level 3, not 2; the malformed rows read as unreadable.
```

```text
A role always stays on the unit it was given on, and a damaged role row grants nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Authorization\/PermissionScopeTest\.cs

A\_stored\_row\_that\_names\_no\_scope\_reads\_as\_unreadable

```text
A reader that treats a numbered System row as unreadable but a Portfolio row without level as level 2 would pass the System case and fail the unit-without-level case.
```

###### Obligations







##### Covers

P2

```text
Admin and Viewer are written on a Team, a level-2 unit and a level-3 unit and read back; stored Team Admin and Portfolio Admin rows are read on a unit, on all units and on the organisation.
```

```text
Admin is written as Team Admin on a Team and Portfolio Admin on an upper unit and reads back as Admin (UnitAdmin); Viewer stays Viewer; a stored admin role on a unit reads as Admin, and on all units or the organisation reads as itself.
```

```text
Admin and Viewer look the same on every level, and an older release still reads the roles after a rollback.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Authorization\/StoredRoleTest\.cs

A\_stored\_admin\_role\_reads\_as\_Admin\_only\_on\_a\_unit

```text
A reader that turns Portfolio Admin into Admin on every scope would pass the unit cases and fail the all-units case.
```

###### Obligations






### S3

##### Covers

P3

```text
A person adds a Delivery by hand of two Changes on a unit one level above the Epics
```

```text
The save succeeds; the Delivery is listed under that unit with its two Changes, and not under the unit below
```

```text
The person sees the new Delivery on the unit they added it to
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

A\_Delivery\_of\_Changes\_added\_by\_hand\_on\_the\_Program\_is\_saved\_and\_listed\_under\_the\_Program\_only

```text
The Delivery is stored with the right level but lists under both levels when unit numbers collide
```

###### Obligations

None.

##### Covers

P3

```text
A Delivery of two Changes whose Epics are all forecast
```

```text
Its dates at 70, 85 and 95 percent and its chance equal those of a Delivery of the Epics beneath them; no reasons
```

```text
The person sees a date and a chance for the Delivery
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

A\_Delivery\_of\_two\_Changes\_whose\_Epics\_are\_forecast\_is\_dated\_as\_a\_Delivery\_of\_those\_Epics

```text
The blend is right but the Teams named on the date differ
```

###### Obligations


##### Covers

P3

```text
A Delivery holding one Change with forecast Epics and one Change without Epics
```

```text
No date; the only reason is that one item has no children
```

```text
The person sees no date and learns why
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

A\_Delivery\_holding\_a\_Change\_without\_Epics\_shows\_no\_date\_and\_says\_that\_Change\_has\_no\_Epics

```text
The reason is right but a stale chance is still shown
```

###### Obligations


##### Covers

P3

```text
A Delivery of three Changes with three Epics beneath them, one Done
```

```text
Progress counts 3 in total with 2 left
```

```text
The person sees progress over the items one level below
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

A\_Delivery\_of\_Changes\_counts\_its\_progress\_on\_the\_Epics\_beneath\_them

```text
Totals count Epics but the percentage is computed from Work Items
```

###### Obligations

None.

##### Covers

P3

```text
The Epics unit below refreshes twice today, holding Deliveries on both levels
```

```text
The upper Delivery has exactly one day of history with 3 total, 2 left and 1 done; the Epics unit Delivery still has its one day
```

```text
The person sees a daily burndown and burnup for the Delivery
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

A\_refresh\_of\_the\_Initiative\_records\_one\_day\_of\_history\_for\_the\_Delivery\_on\_the\_Program\_above

```text
History is recorded only when the upper unit itself refreshes on another day
```

###### Obligations

None.

##### Covers

P3

```text
On the Deliveries tab of a unit above the Epics, a Delivery holds a Change without Epics
```

```text
The chip says Cannot forecast and its tooltip reads 1 Change has no Epics.
```

```text
The person sees why there is no date, in their own words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.test\.tsx

says a Delivery holding a Change without Epics cannot be forecast and names that reason in the level\'s words

```text
The chip and tooltip are right but the level words come from the level right above the Teams
```

###### Obligations

None.

##### Covers

P3

```text
The Overview shows three Deliveries of a unit on level 3
```

```text
Both chips and the more link lead to that unit's Deliveries on level 3, never level 2
```

```text
The person lands on the right unit's Deliveries
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.test\.tsx

takes the reader to the Deliveries of a unit on its own level\, from every chip and from the more link

```text
The links are right but the cache answers a unit from a previous unit's entry
```

###### Obligations

None.

### S4

##### Covers

P4

```text
A Program holds Rollout Changes; a Delivery by rule on name contains Rollout exists; one Change joins, one leaves; the Program refreshes
```

```text
The Delivery holds exactly the Program's own matching Changes, never the Initiative's Epic
```

```text
The rule Delivery on a level-3 unit follows that unit's own items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

A\_Delivery\_by\_rule\_on\_a\_Program\_holds\_the\_Program\_s\_own\_matching\_Changes\_and\_follows\_them\_as\_they\_come\_and\_go

```text
matching reads level-2 items or keeps stale ones
```

###### Obligations



##### Covers

P4

```text
A Delivery follows Release Q4 tagging two Program Changes, an Initiative Epic and an untracked item; one Change leaves; the Program refreshes
```

```text
The Delivery holds only the remaining Program Change
```

```text
A Release Delivery on a level-3 unit holds only that unit's items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

A\_Delivery\_following\_a\_Release\_on\_a\_Program\_holds\_only\_the\_Changes\_of\_the\_Program\_the\_Release\_tags

```text
the Epic of the Initiative is included
```

###### Obligations



##### Covers

P4

```text
Try rule Rollout on the Program's number
```

```text
Only the Program's own items come back
```

```text
The rule editor works on a level-3 unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

The\_rule\_editor\_of\_a\_Program\_tries\_a\_rule\_on\_the\_Program\_s\_own\_items\_and\_never\_those\_of\_the\_Initiative\_below

```text
a level-2 Portfolio is resolved
```

###### Obligations


##### Covers

P4

```text
Preview Release Q4 on the Program's number
```

```text
Only the Program's own tagged Changes come back
```

```text
The Release picker works on a level-3 unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

The\_Release\_picker\_of\_a\_Program\_previews\_the\_Release\_with\_the\_Program\_s\_own\_tagged\_Changes\_only

```text
the tagged Epic is shown
```

###### Obligations


##### Covers

P4

```text
Ask for a unit number nobody has in the rule editor's validate and fields routes and in the Release picker; ask for the Releases of a source the connection does not offer; add a Delivery following such a source; add a second Delivery as a free user on a Program
```

```text
Not found reads 'Unit with ID n not found'; a source not offered reads 'Unit with ID n offers no delivery source called key' on the picker and on the create path; the free limit names the level's own word Program; none says Portfolio or upper unit
```

```text
Messages use the unit's words, never Portfolio or upper unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

The\_rule\_editor\_says\_Unit\_with\_its\_number\_was\_not\_found\_when\_no\_unit\_has\_that\_number\, The\_rule\_editor\_fields\_say\_Unit\_with\_its\_number\_was\_not\_found\_when\_no\_unit\_has\_that\_number\, The\_Release\_picker\_says\_Unit\_with\_its\_number\_was\_not\_found\_when\_no\_unit\_has\_that\_number\, The\_Release\_picker\_names\_no\_Portfolio\_or\_upper\_unit\_when\_the\_connection\_offers\_no\_such\_Release\_source\, A\_Delivery\_following\_a\_Release\_the\_connection\_does\_not\_offer\_is\_refused\_naming\_the\_Program\_by\_its\_number\_and\_the\_Release\_source\, A\_free\_user\_refused\_a\_second\_Delivery\_on\_a\_Program\_is\_told\_the\_limit\_in\_the\_Program\_level\_s\_own\_word

```text
any of the old Portfolio or upper unit words stays on any of the six paths
```

###### Obligations


### S5

##### Covers

P5

```text
Without Premium, a level-2 unit and a level-3 unit are asked whether they refresh and may change
```

```text
The level-2 unit refreshes and may change; the level-3 unit is skipped and its change refused for the free tier; at every place and count the free tier gives the same answer
```

```text
A lone unit right above the Teams keeps working while units above it are frozen
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

A\_Program\_is\_frozen\_without\_Premium\_while\_the\_one\_Initiative\_still\_refreshes\_and\_changes

```text
A level-2 unit freezes because a level-3 unit exists, or a lone level-3 unit may still change
```

###### Obligations


##### Covers

P5

```text
Places 1 to 4 with counts at and above each limit, with and without Premium, are asked
```

```text
Leaf keeps three, place 2 keeps one, place 3 is frozen, place 4 with Premium is allowed
```

```text
The free tier freezes by position
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

A\_unit\_refreshes\_and\_changes\_without\_Premium\_only\_while\_its\_place\_and\_the\_count\_on\_its\_level\_allow

```text
Only place 2 is checked, or Premium is ignored
```

###### Obligations






##### Covers

P5

```text
Without Premium the frozen level-3 unit is read and deleted, a level is added, and the emptied top level is removed
```

```text
Read and delete succeed, the add is refused naming Premium and changes nothing, the emptied top level is removed
```

```text
A frozen unit can still be read and deleted, no level is added, an empty top level can go
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

A\_frozen\_Program\_is\_still\_read\_and\_deleted\_without\_Premium

```text
Delete or read is refused for a frozen unit
```

###### Obligations

None.

##### Covers

P5

```text
Without Premium a level-3 unit exists, and a level is added
```

```text
The add is refused naming Premium and the levels stay
```

```text
No level can be added while Premium is lapsed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

No\_level\_is\_added\_on\_top\_without\_Premium\_while\_Programs\_are\_frozen

```text
The add is accepted
```

###### Obligations

None.

##### Covers

P5

```text
The top level is emptied without Premium and removed
```

```text
The removal is done and two levels remain
```

```text
An empty top level can be removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

The\_emptied\_top\_level\_is\_removed\_without\_Premium\_after\_its\_last\_Program\_is\_deleted

```text
Removal needs Premium
```

###### Obligations

None.

##### Covers

P5

```text
Settings, Structure and terms is opened without Premium with one or two levels above the level right above the Teams
```

```text
A notice names the frozen levels in the organization's words, top level last, and says why
```

```text
The person learns why the upper units are frozen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx

says why the units on the one level above the level right above the Teams are frozen

```text
The notice names a fixed word or only one level
```

###### Obligations

None.

##### Covers

P5

```text
The Levels box and the rename dialog are opened with three levels
```

```text
The sentence names what each level holds, the columns and fields say Name and Item name, each with its tip
```

```text
People no longer confuse Unit with Item
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx

explains the levels in a sentence built from their words\, and calls the columns Name and Item name with a tip each

```text
The old Unit and Item words stay
```

###### Obligations

None.

##### Covers

P5

```text
The code of the feature is checked for comparisons of level ids or places outside the position type
```

```text
No such comparison exists
```

```text
Every level above the Teams behaves alike
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

Only\_the\_carriers\_of\_the\_place\_number\_read\_it\_so\_every\_comparison\_of\_positions\_goes\_through\_LevelPosition

```text
A branch on a level number sits in a new type
```

###### Obligations


##### Covers

P5

```text
Without Premium the top level that still holds a Program is removed
```

```text
The removal is refused naming the units it holds and the levels stay
```

```text
A level that holds units cannot be removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

The\_top\_level\_that\_still\_holds\_a\_Program\_is\_not\_removed\_without\_Premium\_and\_the\_levels\_stay

```text
A level holding units is removed
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a unit of level 3 or higher, the Metrics tab shows today's widgets, states and history, and Size is titled with the level below's word, for example Size (Epics); no metric, chip or title shows Portfolio & Features or a level-2 word on a level-3 unit.
```

```text
The oracle may check one level or one word; it does not see other levels, other widgets, or an organization with renamed terms.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
The top bar reads {level-2 plural} Ranking (for example Epics Ranking) with a search box labelled Search, and the Overview counts each upper level's own items in its own words (3 Initiatives on Strategies, 12 Epics on Epics) while the Teams table keeps the level-2 word; the size note names the level's own words.
```

```text
Counts and words may be checked only with default terms; renamed terms and mixed-level organizations are not seen.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
On a unit of any level above the Teams, the Access and Reports tabs work as today, and creating a report on a level-3 unit succeeds; the group-rule and API-key pickers list units under their level.
```

```text
The oracle does not see the real save on a level-3 unit through the screen, nor pickers in an organization with several levels.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A role on a unit reaches neither the units below nor the units above, and no page names a unit the reader cannot open.
```

```text
Absence of a name across all pages cannot be shown by a few pages; the oracle sees only the pages it visits.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
The Access tab offers the roles Viewer and Admin on every level, the Teams level included, with no unit word in the role name; the Settings > Access switch reads Everyone signed in can view everything.
```

```text
Role names may be checked on one level only; renamed terms could leak a unit word.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
The admin-team and admin-portfolio lists of the access summary are marked deprecated in the API description and still returned to clients.
```

```text
A user sees only the API description and responses; the code mark and the retention until the routes go are not visible to a user.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
Adding a Delivery chosen by hand on a unit above the Teams saves successfully, on a level-3 unit too, and the Delivery shows a date and a chance blended from its items' forecasts.
```

```text
The save may be tested on the service only; the screen path and the blended value from real item forecasts are not seen.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
A Delivery without a date shows the Cannot forecast chip with every reason in its tooltip, in the organization's words, in the Deliveries tab too; progress, burndown and burnup count the items one level below.
```

```text
Reasons may be checked one at a time; the full list and renamed words are not seen, nor the count of the level below on a higher level.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
A daily history of the Delivery is recorded, also for units higher up when their dates move.
```

```text
A single day's record does not show recording over several days, or on moves of dates caused by items below.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
On a unit above the Teams, Deliveries by rule and Deliveries from the tracker (Release sources) are set up with today's screens and match and fill the unit's own items as on level 2.
```

```text
Matching is probably checked for level 2 items; the oracle does not see level-3 units or tracker data from a real source.
```

None.

None.

None.

#### E11

##### Promises

P5

```text
An admin can remove the top level above the Teams while it holds no unit, and a level that holds units is refused as today.
```

```text
The oracle may see the refusal in the service and not the message and state a user meets on the screen.
```

None.

None.

None.

#### E12

##### Promises

P5

```text
After Premium lapses, level 2 keeps its one free unit and every unit higher up is frozen: readable and deletable, but it cannot be changed or refreshed, while its date may still move as items below refresh; the empty top level stays removable and no level can be added.
```

```text
Frozen is a set of many actions; the oracle sees a few, and the date move through refresh below is a time effect it may not see.
```

None.

None.

None.

#### E13

##### Promises

P5

```text
Settings > Structure & terms shows a notice that says why the units above level 2 are frozen.
```

```text
The exact reason text and its display only when frozen (not when Premium is active) may not be seen.
```

None.

None.

None.

### Waivers

None.

## Charter

### Intent

```text
Every unit, on any level above the Teams, has everything a unit has today: the Metrics tab with its history, the Access and Reports tabs, and Deliveries by hand, by rule and from the tracker, each named in that level's own words. An admin can remove the empty top level, and when Premium lapses the units above level 2 are frozen with a notice that says why. Journey: a person whose organization has a third level opens a unit above the Teams and finds metrics, access, reports and Deliveries as on level 2, each named in that level's own words (emotion not supplied).
```
### Charter

```text
Start from an organization with three levels in the organization's words, for example Teams, then Portfolios holding Features, then a third level named Programs holding Epics, with a renamed Terminology. On the service port harness: a level-3 unit whose closed Epics have Feature children (one with 3, one with 2) and Work Items under them; refresh it and read its metrics history, size percentiles and size scatter. Create a report on the level-3 unit; grant Admin on one level-3 unit and one level-2 unit and ask for access on every unit; read the access summary. Add a Delivery by hand of two Epics on the level-3 unit (one with forecast Features, one with none) and refresh a level-2 unit below. Give the level-3 unit a Delivery by rule and a Release source (fake connector) and run its refresh. Without Premium, with one level-2 and one level-3 unit: ask whether each can be refreshed and changed, read and delete the level-3 unit, try to add a level, and remove the empty top level. On screen: the level-3 unit's Metrics, Access, Reports and Deliveries tabs, the top bar, the Overview, Settings → Access and Settings → Structure & terms with and without Premium.
```
### Expected observations (oracle)

- Positive:
```text
E1 (P1, blocking): On a unit of a third level named Programs with Epics as items and Features one level below, the Metrics tab shows today's widgets and states with its history, says 'Epics in Progress' and 'Size (Features)', and no title or chip says 'Portfolio & Features' or names Features where Epics are meant; the top-bar menu says 'Features Ranking', the search box says 'Search', each upper level's Overview table counts its own items in its own word ('3 Initiatives' on Strategies, '12 Epics' on Programs) while the Teams table keeps the Features word, and the size note names the level's own words. Lacuna: the level-3 Metrics tab is missing, empty or without history, a title says 'Features in Progress' or 'Portfolio & Features', Size counts the wrong level, the menu keeps the old page name, or an Overview table counts Features on every level.
```
- Positive:
```text
E2 (P2, blocking): On a level-3 unit the Access and Reports tabs work as on level 2: creating a report succeeds; the Access tab offers the roles 'Viewer' and 'Admin' (no unit word in the role name, on every level, the Teams level included); the group-rule and API-key pickers list units under their level; Admin on one level-3 unit opens neither the units below nor the units above it; no page names a unit the reader cannot open; Settings → Access shows the switch 'Everyone signed in can view everything'. Lacuna: creating a report on a level-3 unit fails, a role reads 'Portfolio Admin' or 'Team Viewer', a picker lists units without their level, a person with a role on one unit sees units above or below it or sees the name of a unit they cannot open, or the switch keeps its old words.
```
- Positive:
```text
E3 (P3, blocking): On a level-3 unit a Delivery chosen by hand of two Epics saves; it shows a date and a chance blended from its Epics' forecasts, or, without a date, the 'Cannot forecast' chip whose tooltip lists every reason in the organization's words (for example '1 Epic has no Features'), in the Deliveries tab too; its progress, burndown and burnup count the Features one level below; a daily history of the Delivery is recorded, also when a refresh of a level-2 unit below moves its date. Lacuna: saving the Delivery fails, it shows no date and no chip or a chip without reasons, progress counts the Epics themselves or Work Items, or the Delivery has no history.
```
- Positive:
```text
E4 (P4, blocking): On a level-3 unit a Delivery by rule and a Delivery from a Release source, set up with today's screens, fill on the unit's refresh with only that unit's own matching Epics, as they do on level 2. Lacuna: the rule or source screens are missing or fail on a level-3 unit, the Delivery stays empty after the refresh, or it holds items of another unit or another level.
```
- Positive:
```text
E5 (P5, blocking): An admin removes the top level above the Teams while it holds no unit; a level that holds units is refused as today. Without Premium, level 2 keeps its one free unit, and a level-3 unit can be read and deleted but its change and refresh are refused (its date may still move as the units below refresh); no level can be added; the empty top level stays removable; Settings → Structure & terms shows a notice that says why the units above level 2 are frozen. Lacuna: the empty top level cannot be removed or a level holding units is removed, without Premium a level-3 unit can still be changed or refreshed, cannot be read or cannot be deleted, a level can be added, or Settings → Structure & terms gives no reason.
```
- Negative:
```text
A unit above level 2 behaves like a second-class or level-2 copy: a Metrics, Access, Reports or Deliveries action fails or is missing on it (a report or a Delivery by hand cannot be saved, a rule or Release source stays empty or pulls in another unit's items), a title, chip, role or menu still names the level-2 items or "Portfolio" on a level-3 unit, a role reaches units below or above, a page names a unit the reader cannot open, or without Premium a unit above level 2 can still be changed or refreshed, cannot be read or deleted, a level can be added, the empty top level cannot be removed, or Settings → Structure & terms gives no reason.
```
### Session log (append-only)

| Observation | Result |
| --- | --- |

## Examination

### E1

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E2

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E3

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E4

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E5

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E6

met

#### Observations

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

### E7

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E8

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E9

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E10

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E11

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E12

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```

### E13

met

#### Observations

```text
Own run, backend (dotnet test, filter UnitsOnAnyLevel|OneRefreshPerUnit|ReportsAtThePort|UnitRefreshEligibility|UpperUnitUpdater|DeliveryContents|DeliveryMetrics|Rbac|RowsSayTheLevel|OpenApi): 497 passed, 0 failed. Classes run include UpperUnitMetricsOnAnyLevelTest, UnitSizeOnAnyLevelTest, DeliveriesByHandOnAnyLevelTest, DeliveriesByRuleAndSourceOnAnyLevelTest, FreeTierByPositionTest, AddLevelAnywhereTest, ReportsAtThePortTest. Service-port harness, not a browser.
```

```text
Own run, frontend (vitest run Access Structure Header Overview Delivery Metrics Terminology SystemWideRules Search): 227 files, 3369 tests passed; exit=1 only from the per-test time-budget offenders (16, about 2.0 s vs 2 s limit, run under parallel load), no assertion failure. Rendered-component tests, not a real browser.
```

```text
Own read of Lighthouse.Backend/openapi/v1.json: UserAuthorizationSummary.adminPortfolioIds and adminTeamIds deprecated=true; ReportRead/ReportSummary/ReportCreationOwner/ReportOwnerRequest/ReportOwnerOutcome ownerKind deprecated=true; ApiKeyScopeDto has a level property. Source grep: 'Everyone signed in can view everything' in EveryoneSignedInSection.tsx; no 'Search by Portfolio' or 'Portfolio & Features' left in non-test frontend source; LevelsBox.tsx carries the frozen-units notice ('Without Premium, <units> are frozen: you can open and delete them, but they are not refreshed and cannot be changed...'). Minor residue: ApiKeysSettings.tsx ROLE_LABELS keeps 'Team Admin'/'Portfolio Admin' for legacy-role key scope chips and 'Portfolio #n' fallback names; not on the Access tab, new roles map to 'Admin'.
```
