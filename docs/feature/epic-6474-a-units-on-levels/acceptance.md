# Acceptance brief: epic\-6474\-a\-units\-on\-levels

## Slices

### S1

##### Covers

P1

```text
Load the demo data, and separately an installation shaped like real upgrades (Jira, Azure DevOps, Linear, ServiceNow and CSV Teams, a Jira Portfolio reading Epic and Change on the same connection as a Team reading Epic, an Azure DevOps Portfolio reading Epic, a Team spelling its type bug, a Linear Team with no types, Teams called Squads and Portfolios called Initiatives); refresh every Team and Portfolio from its tracker, forecast every Portfolio with pinned random draws, and read every unit's numbers twice on fresh databases
```

```text
For every Team and Portfolio, the item counts by type, the throughput over the last 90 days, the total Work Item Age and its percentiles, and every Feature's When forecast at 50, 70, 85 and 95 percent equal the numbers recorded in the expectation file beside the test, and the two recordings agree with each other
```

```text
Nobody's numbers change: a later change that moves any number fails and names the unit by kind, id and name, the number, what it was and what it is now
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

NumbersStayTheSameTest\.Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree\(DemoData\)

```text
A change that alters only the spelling of a stored item type a unit reads while every count, throughput, age and forecast stays equal, or a change to a number this recording does not read (cycle time percentiles, How Many forecasts, start forecasts, a Team's own When forecast)
```

###### Obligations

None.

##### Covers

P1

```text
Same recording over the upgrade fixture: one Team stops reading Bug
```

```text
The recording fails naming Team 1 Payments, its Bug count (was 5, now not shown) and its throughput over 90 days (was 6, now 3), plus the Work Item Age and the Portfolio forecasts that moved with it
```

```text
A deliberate change that moves a number is caught and named with its unit and number
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

NumbersStayTheSameTest\.Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree\(UpgradeFixture\)

```text
A Team that stops reading a type none of its tracker records carry, which changes no number a user reads
```

###### Obligations

None.

##### Covers

P1

```text
The upgrade laws of the restructuring itself: level lists as the union of their units' types, spelling and create defaults, a unit's subset within its level, the one-commit startup migrator, create-on-first-need mappings, the boundary and expand-only architecture checks, and the dual-written type list read by the previous release
```

```text
Each is observed by the oracle of the slice that builds it, and this recording stays green after each of those slices
```

```text
Not shown by this slice: it adds only the check that numbers stay the same, and changes no production code
```

##### Disposition

NotTested

```text
Slice 01 has no production target; the planner, the connection mapping, the migrator and the dual-write these laws govern do not exist until slices 02 to 07, and the architecture and contract tests are declared at their own locators
```

acceptance designer of slices S2 to S5\, and the architecture and contract test locators declared in the design

### S2

##### Covers

P2

```text
An installation whose Terminology calls Teams Squads and Portfolios Initiatives is upgraded and started, on SQLite and on Postgres
```

```text
Exactly two levels: level 1 Squad/Squads with Work Item/Work Items, level 2 Initiative/Initiatives with Feature/Features
```

```text
The organisation's own words name its two levels after the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.The\_upgrade\_gives\_two\_levels\_named\_in\_the\_organisations\_own\_words

```text
The levels were built from the seeded words while the Terminology rows kept the custom ones; tightened by the custom-words fixture, which seeded words cannot satisfy
```

###### Obligations


##### Covers

P3

```text
After the upgrade, the connections' types on both levels are read
```

```text
Jira reports Epic on both levels (its Team and its Portfolio both read it); Azure DevOps reports none
```

```text
A type a Team and a Portfolio of one connection both read stays on both levels and blocks nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.A\_type\_a\_Team\_and\_a\_Portfolio\_of\_one\_connection\_both\_read\_sits\_on\_both\_levels

```text
The Feature level winning would drop Epic from the Jira Team level and fail both this and the per-connection test
```

###### Obligations


##### Covers

P2

```text
The eight Terminology words are read before the upgrade, the application starts, and they are read again
```

```text
Each of the eight entries answers the same value and the same default as before; a word nobody changed keeps its empty value with its default
```

```text
Every screen and API that shows these words, the Terminology settings included, shows the same words after the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.The\_eight\_words\_of\_Terminology\_read\_the\_same\_after\_the\_upgrade

```text
Words served from the old Terminology rows instead of the levels; the rename test catches that, as a rename must land on the level
```

###### Obligations


##### Covers

P2

```text
After the upgrade, Terminology is updated: team Crew, teams Crews, feature Outcome, features Outcomes
```

```text
Level 1 is named Crew/Crews with Work Item/Work Items, level 2 keeps Initiative/Initiatives and its items become Outcome/Outcomes; Terminology answers the four new values and every other entry exactly as before, an untouched word with its empty value and its default
```

```text
Renaming through Terminology renames the level, and the Terminology settings show what they showed before plus the rename
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.Renaming\_through\_Terminology\_after\_the\_upgrade\_lands\_on\_the\_level

```text
A rename written to the Terminology rows only would leave the level names unchanged and fail; answering an untouched word's default as its value fails too
```

###### Obligations


##### Covers

P3

```text
An upgraded installation is started a second time
```

```text
The levels and every connection's mapping read exactly as after the first start
```

```text
Restarting the application never changes the levels or the item types a connection offers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.A\_second\_start\_leaves\_the\_levels\_and\_the\_mappings\_as\_the\_first\_start\_left\_them

```text
A second start that rewrites the same values; accepted, since what is read is identical
```

###### Obligations


##### Covers

P3

```text
The upgrade plans 200 generated installations of 1-3 connections with Teams and Portfolios reading types from a pool of six in any case, plus one installation with a type on both levels, bug and Bug on two Teams, a connection with no Portfolio and a Linear Team with no types
```

```text
Per connection with units, each level lists the union of its units' types once each ignoring case, a type both levels read on both, and today's defaults on a level with no units (nothing on Linear)
```

```text
No unit loses or gains a type when its connection gets its item types per level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.Each\_level\_of\_a\_connection\_lists\_every\_type\_its\_units\_read\_once\_whatever\_the\_case

```text
Wrong spelling or order of the listed types; pinned by the finite planner cases instead
```

###### Obligations


##### Covers

P3

```text
Jira Teams 1, 2 and 3 spell bug, Bug and Bug
```

```text
The Team level lists Bug once
```

```text
A type is offered in the spelling most units use
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.Two\_Teams\_spelling\_Bug\_and\_one\_spelling\_bug\_give\_the\_level\_the\_spelling\_most\_of\_them\_use

```text
Taking the lowest-numbered unit's spelling would give bug and fail; any rule that picks the majority passes
```

###### Obligations


##### Covers

P3

```text
Team 1 spells bug and Team 2 spells Bug on one connection
```

```text
The Team level lists bug
```

```text
A tie in spelling is settled the same way every time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.A\_tie\_in\_spelling\_goes\_to\_the\_Team\_with\_the\_lowest\_number

```text
Taking the spelling of the unit listed first: the test lists Team 2 first, so that fails
```

###### Obligations


##### Covers

P3

```text
Team 3 reads Bug, User Story and Team 7 reads User Story, Task on one connection
```

```text
The Team level lists Bug, User Story, Task in that order
```

```text
Item types are offered in a stable order
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.Types\_are\_listed\_in\_the\_order\_they\_first\_appear\_by\_unit\_number

```text
Alphabetical order would give Bug, Task, User Story and fail
```

###### Obligations


##### Covers

P3

```text
A Jira connection has a Team and no Portfolio
```

```text
Its Portfolio level lists Epic
```

```text
A level without units gets today's create default
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.A\_Jira\_connection\_with\_Teams\_and\_no\_Portfolio\_gets\_Epic\_on\_the\_Portfolio\_level

```text
No mapping row at all for the empty level would read as empty and fail
```

###### Obligations


##### Covers

P3

```text
A Linear connection has a Portfolio and no Team
```

```text
Its Team level lists nothing
```

```text
A tracker without item types gets no invented types
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.MappingFromUnitsTest\.A\_Linear\_connection\_with\_a\_Portfolio\_and\_no\_Team\_lists\_nothing\_on\_the\_Team\_level

```text
Absent and empty both pass; the design treats a level without a row as absent
```

###### Obligations


##### Covers

P2

```text
A user without Premium, or who is not a System Admin, updates Terminology
```

```text
The update is refused as today (403 without Premium; the update carries the System Admin guard)
```

```text
Renaming levels through Terminology keeps today's Premium and System Admin guard
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TerminologyControllerAuthorizationTests\.cs

Lighthouse\.Backend\.Tests\.API\.Integration\.TerminologyControllerAuthorizationTests\.UpdateTerminology\_AsNonPremiumUser\_Returns403

```text
The controller is unchanged in this slice; the System Admin guard is pinned by TerminologyControllerTest.UpdateTerminology_HasSystemAdminRbacGuardAttribute
```

###### Obligations

None.

##### Covers

P1

```text
Every unit's numbers of the demo data and the upgrade fixture are recorded on the slice's code
```

```text
Equal to the numbers recorded before the restructuring
```

```text
Nobody's numbers change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

Lighthouse\.Backend\.Tests\.Acceptance\.OneStructure\.NumbersStayTheSameTest\.Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree

```text
The recorder does not run the start-up step; numbers read from the units are unchanged as long as units are untouched, which holds in this slice
```

###### Obligations

None.

##### Covers

P2

P3

```text
A fresh install with seeded Terminology and no connection is started
```

```text
Two levels with the seeded words Team/Teams, Work Item/Work Items, Portfolio/Portfolios, Feature/Features, and no connection mapping
```

```text
A new installation starts with the same two levels and today's words
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.A\_fresh\_install\_gets\_two\_levels\_with\_the\_seeded\_words\_and\_no\_connection\_mappings

```text
Mappings invented for connections that do not exist would fail; levels built only when Teams exist fail the level assertion
```

###### Obligations


##### Covers

P3

```text
The upgrade fixture (Jira, Azure DevOps, Linear, ServiceNow and CSV Teams, Jira and Azure DevOps Portfolios) is upgraded and started
```

```text
Jira: Team level User Story, Bug, Epic and Portfolio level Epic, Change; Azure DevOps: User Story, Bug once (Bug and bug) and Epic; CSV: User Story, Bug and the default Epic; Linear: nothing on either level; ServiceNow Team level: Incident, Problem
```

```text
Each connection offers on each level exactly the item types its units there read, once each
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Lighthouse\.Backend\.Tests\.Integration\.Containers\.Acceptance\.OneStructure\.TwoLevelsFromTerminologyTest\.Each\_connection\_lists\_on\_each\_level\_the\_types\_its\_units\_there\_read\_once\_whatever\_the\_case

```text
A level listing the right types in another spelling or order; accepted, since spelling and order are pinned by the planner cases
```

###### Obligations



##### Covers

P3

```text
The architecture rules are checked over the planner the upgrade uses
```

```text
The planner depends on no database, clock or input/output type
```

```text
The upgrade's mapping decision is the same every time it is planned, whatever the database or the hour
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationStructurePlanPurityArchUnitTest\.cs

OrganisationStructurePlanPurityArchUnitTest

```text
A planner reading the database through an interface the rule does not list; the rule must name every EF, clock and I/O type it forbids
```

###### Obligations


### S3

##### Covers

P4

```text
List the units of the Team level and of the Portfolio level on an upgraded installation shaped like real installs
```

```text
The Team level lists Payments 1, Platform 2, Mobile 3, Service Desk 4 and Data 5 and the Portfolio level Checkout 1 and Roadmap 2, each with its own name and connection, in number order
```

```text
Every Team and every Portfolio is a unit on its level and keeps the number it is known by
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Every\_Team\_is\_a\_unit\_on\_the\_Team\_level\_and\_every\_Portfolio\_on\_the\_Portfolio\_level\_with\_its\_number\_name\_and\_connection

```text
the directory answered a level key it does not know with the Team units
```

###### Obligations

None.

##### Covers

P4

```text
Create Team Search on the Jira connection of the upgraded installation
```

```text
The answer says the unit was saved as Team 6, one announcement that Team 6 was created is made, and the Team level then lists Search as unit 6 after the five existing Teams
```

```text
A new Team lands on the Team level and the rest of Lighthouse learns of it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Creating\_a\_Team\_puts\_its\_unit\_on\_the\_Team\_level\_and\_announces\_it

```text
the announcement were made before the commit and the commit then succeeded
```

###### Obligations

None.

##### Covers

P4

```text
Create Portfolio Checkout Revamp on the Jira connection of the upgraded installation
```

```text
The answer says the unit was saved as Portfolio 3, one announcement that Portfolio 3 was created is made, and the Portfolio level then lists Checkout Revamp as unit 3 after Checkout and Roadmap
```

```text
A new Portfolio lands on the Portfolio level and the rest of Lighthouse learns of it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Creating\_a\_Portfolio\_puts\_its\_unit\_on\_the\_Portfolio\_level\_and\_announces\_it

```text
the announcement were made before the commit and the commit then succeeded
```

###### Obligations

None.

##### Covers

P4

```text
Delete Team 3 Mobile, which owns Portfolio 2 Roadmap, while Portfolio 3 exists, Team 1, Team 3 and Portfolio 3 have refresh history, and Team 3 and Portfolio 3 have a report
```

```text
Team 3 is answered deleted and announced once as deleted, referred to by Portfolio 2; the Team level lists 1, 2, 4, 5 and the Portfolio level 1, 2, 3; only the refresh history of Team 1 and Portfolio 3 remains; only Portfolio 3's report remains; Portfolio 2 alone is asked to forecast again
```

```text
Deleting a Team cleans up after that Team and no other unit, and the Portfolio that depended on it forecasts again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Deleting\_Team\_3\_cleans\_up\_after\_it\_reforecasts\_the\_Portfolio\_it\_owned\_and\_leaves\_Portfolio\_3\_as\_it\_was

```text
the three clean-up reactions ran in a different order than today, which the handler order check pins instead
```

###### Obligations

None.

##### Covers

P4

```text
Delete Portfolio 3 Checkout Revamp while Team 3, Portfolio 1 and Portfolio 3 have refresh history
```

```text
Portfolio 3 is answered deleted and announced once as deleted, referred to by no unit; the Portfolio level lists 1 and 2; only the refresh history of Team 3 and Portfolio 1 remains
```

```text
Deleting a Portfolio removes its refresh history and leaves the history of the Team with the same number
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Deleting\_Portfolio\_3\_removes\_its\_refresh\_history\_and\_leaves\_Team\_3s

```text
the orphaned Features of the deleted Portfolio were left behind, which this scenario does not read
```

###### Obligations

None.

##### Covers

P4

```text
Delete Portfolio 9, which does not exist
```

```text
The answer is that Portfolio 9 was not found, nothing is announced, and the Portfolio level still lists 1 and 2
```

```text
Deleting a unit that is not there is refused and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Deleting\_a\_Portfolio\_that\_does\_not\_exist\_is\_refused\_announces\_nothing\_and\_keeps\_every\_Portfolio

```text
deleting a Team that does not exist were answered deleted
```

###### Obligations

None.

##### Covers

P1

```text
Record every unit's numbers for the demo data and the upgrade fixture after the units move onto their levels
```

```text
Every item count by type, 90-day throughput, Work Item Age and When-forecast percentile equals the recorded expectation, and two recordings agree
```

```text
Nobody's numbers change when Teams and Portfolios become units
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

NumbersStayTheSameTest\.Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree

```text
a number nobody records, such as a How Many forecast, moved
```

###### Obligations

None.

##### Covers

P4

```text
Team 3, Portfolio 3 and Team 1 each have a person's permission, an SSO group mapping, a key limited to that unit, a report and a row in each of the four snapshot tables; one key is limited to Team 3 and Team 1, one to Team 3 and Portfolio 3; delete Team 3
```

```text
Every row of Team 3 is gone and its own key is deleted; the Team 3 and Team 1 key is limited to Team 1 only; the Team 3 and Portfolio 3 key is limited to Portfolio 3 only; every row and key of Portfolio 3 and Team 1 is unchanged
```

```text
Deleting a Team removes who may see it, its reports and its history, and no API key gains access because a unit it named is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Deleting\_Team\_3\_removes\_its\_members\_keys\_reports\_and\_snapshots\_and\_narrows\_the\_keys\_it\_shared

```text
the access clean-up removed rows of a third level or of System scope, which this installation has none of
```

###### Obligations

None.

##### Covers

P4

```text
With the same rows and keys, and Team 3 already deleted, delete Portfolio 3
```

```text
Every row of Portfolio 3 is gone, its own key is deleted, and the key once limited to Team 3 and Portfolio 3 is deleted now that it names no unit; Team 1 keeps every row and both its keys, the shared one limited to Team 1
```

```text
A key whose units are all deleted is deleted, never left reading with its owner's full access
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

UnitsOnLevelsTest\.Deleting\_Portfolio\_3\_after\_Team\_3\_removes\_its\_rows\_and\_deletes\_the\_key\_the\_two\_shared

```text
the clean-up ran twice for one deletion, since every removal is idempotent
```

###### Obligations

None.

##### Covers

P4

```text
On Postgres, a Team and a Portfolio share one API key and both are deleted at the same moment
```

```text
The shared key ends deleted, never present with no unit
```

```text
Two people deleting units at once cannot leave a key with its owner's full access
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsDeletedTogetherTest\.cs

UnitsOnLevelsDeletedTogetherTest\.A\_Team\_and\_a\_Portfolio\_sharing\_one\_key\_deleted\_at\_the\_same\_time\_leave\_the\_key\_deleted

```text
a racy clean-up whose bad interleaving this run did not happen to hit, since the overlap of the two transactions is not forced, so a single green run is not proof
```

###### Obligations

None.

##### Covers

P4

```text
On Postgres, a Team has a key limited to it; a new key limited to that Team is saved while the Team is deleted
```

```text
The earlier key is deleted; the new key's save is refused, or the key ends deleted, or it stays limited to the deleted Team; it is never present with no unit
```

```text
A key saved during a deletion never ends with its owner's full access
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsDeletedTogetherTest\.cs

UnitsOnLevelsDeletedTogetherTest\.A\_key\_saved\_for\_a\_Team\_while\_the\_Team\_is\_deleted\_ends\_deleted\_or\_still\_limited\_to\_that\_Team

```text
a clean-up that removes a late key's row by scope without claiming the key, when the save happened to land outside the deletion's transaction in this run; the overlap is not forced, so a single green run is not proof
```

###### Obligations

None.

##### Covers

P4

```text
Read the reactions the start-up code registers for a deleted unit
```

```text
They run as refresh log, forecast retrigger, orphaned Features, access rows, snapshots
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs

DomainEventHandlerOrderPinTest

```text
a reaction registered twice in the right position
```

###### Obligations


##### Covers

P4

```text
Read every dependency of the Access module
```

```text
Access reaches Organisation set-up only through its Contracts and lists its one edge into the platform's event handler
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AccessModuleBoundariesArchUnitTest

```text
an edge through a type both lists already allow
```

###### Obligations


##### Covers

P4

```text
Read every type that touches user permissions or group mappings
```

```text
Only the RBAC administration service reads or writes them
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessTablesSingleReaderArchUnitTest\.cs

AccessTablesSingleReaderArchUnitTest

```text
a reader through raw SQL text the IL scan cannot see
```

###### Obligations


##### Covers

P4

```text
Read the Access Application types and the RBAC service's public members
```

```text
The new reaction sits in the Access Application namespace and the service's members include the one unit clean-up member
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessApplicationLayoutArchUnitTest\.cs

AccessApplicationLayoutArchUnitTest

```text
a member added with the pinned name but another meaning
```

###### Obligations


##### Covers

P4

```text
Read every dependency of Organisation set-up's Application
```

```text
It reaches no Access, Work Items or API type
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
a dependency through a delegate resolved at run time
```

###### Obligations


##### Covers

P4

```text
Read the Flow metrics event handlers
```

```text
The snapshot clean-up sits in the module's Policies
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

FlowMetricsModuleLayoutArchUnitTest

```text
a handler placed in Policies that handles another event
```

###### Obligations


##### Covers

P4

```text
Read the composition root's handler registrations
```

```text
Each context's handlers, the two new clean-ups included, are named only in its ordered block
```

```text
The deletion clean-up stays where its owners are, so it keeps working as the code changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs

ProgramNamesModulesOnlyArchUnitTest

```text
a handler registered from a module extension the block does not list
```

###### Obligations


##### Covers

P4

```text
Ada creates an API key restricted to Team 3, and the database refuses its permission rows
```

```text
The create fails, and neither the key nor any permission row is stored
```

```text
A key whose restriction could not be saved does not exist, so it can never act with Ada's full access
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

ApiKeyServiceCreatesAllOrNothingTest\.A\_key\_for\_Team\_3\_whose\_permission\_rows\_cannot\_be\_saved\_is\_not\_created

```text
The key is saved first and deleted again by a separate clean-up save after the failure instead of one transaction; between the two saves another request could read the key with no row
```

###### Obligations

None.

##### Covers

P4

```text
In one request, Ada's key for Team 3 fails because its permission rows are refused, then Ada creates a key for Portfolio 2
```

```text
Only the Portfolio 2 key is stored, with its one row on Portfolio 2; nothing of the failed Team 3 key is written by the later save
```

```text
A failed key does not come back later in the same request, with or without its restriction
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

ApiKeyServiceCreatesAllOrNothingTest\.A\_key\_that\_could\_not\_be\_created\_leaves\_nothing\_behind\_for\_the\_next\_key\_created\_in\_the\_same\_request

```text
A retry of the Postgres execution strategy that writes the key a second time after a transient failure; SQLite runs no retry, so this row cannot see it
```

###### Obligations

None.

##### Covers

P4

```text
Ada creates an API key restricted to Team 3 and Portfolio 2
```

```text
The key is stored with exactly two permission rows, Viewer on Team 3 and Viewer on Portfolio 2, and no other row
```

```text
A restricted key is created with the access that was asked for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

ApiKeyServiceCreatesAllOrNothingTest\.A\_key\_for\_Team\_3\_and\_Portfolio\_2\_is\_stored\_with\_exactly\_those\_two\_permission\_rows

```text
The key and its rows are saved in two separate commits that both succeed; only the failure rows tell one transaction from two
```

###### Obligations

None.

##### Covers

P4

```text
Ada creates an API key with no scope
```

```text
The key is stored with no permission row, as before
```

```text
A key meant to carry Ada's full access is still created as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

ApiKeyServiceCreatesAllOrNothingTest\.A\_key\_created\_without\_a\_scope\_is\_stored\_with\_no\_permission\_row\_as\_before

```text
The key with no scope is saved outside the transaction; the stored result is the same
```

###### Obligations

None.

### S4

##### Covers

P5

```text
Save Team Payments, and separately Portfolio Checkout, on the upgraded Jira connection renamed and reading Spike
```

```text
Refused naming Spike, the Squad or Initiative level and the Jira connection; names, every unit's types and every connection's lists unchanged
```

```text
On a level the upgrade filled from units an unmapped type is refused on a Team and on a Portfolio and nothing is saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Saving\_a\_unit\_with\_a\_type\_its\_connection\_does\_not\_list\_for\_its\_level\_is\_refused\_and\_saves\_nothing

```text
the refusal is decided after the refused type was added to the level list
```

###### Obligations



##### Covers

P5

```text
Save Team Payments reading bug and User Story
```

```text
Saved, reads User Story, Bug in the mapping's order and spelling
```

```text
A type in another case is stored as the connection spells it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Saving\_a\_Team\_with\_a\_type\_in\_another\_case\_stores\_it\_as\_its\_connection\_spells\_it

```text
the stored lists are respelled but the old column keeps the request's case
```

###### Obligations

None.

##### Covers

P5

```text
Create a Jira Team reading User Story and Spike, and separately a Jira Portfolio reading Epic and Spike
```

```text
Refused naming Spike, the Squad or Initiative level and the connection; no unit added, nothing announced
```

```text
A create with an unmapped type is refused for a Team and a Portfolio
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Creating\_a\_unit\_with\_a\_type\_its\_connection\_does\_not\_list\_for\_its\_level\_is\_refused\_announces\_nothing\_and\_adds\_no\_unit

```text
a refused create still writes the connection's defaults row
```

###### Obligations


##### Covers

P5

```text
Ask to refresh the Jira, the Azure DevOps and the CSV Team with no types, each working on Portfolio Checkout
```

```text
Answered needs item types; no refresh started; its items stay; Checkout's forecast inputs unchanged
```

```text
A marked unit is not refreshed and keeps its data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Asking\_to\_refresh\_a\_Team\_with\_no\_types\_is\_refused\_and\_its\_items\_and\_its\_Portfolios\_forecast\_inputs\_stay

```text
the refusal is answered after the unit's refresh log was written
```

###### Obligations

None.

##### Covers

P5

```text
Ask to refresh Team Payments, which works on Portfolio Checkout
```

```text
Answered queued; Payments refreshed once; Checkout's forecast inputs forgotten
```

```text
Refreshing a unit with types works as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Asking\_to\_refresh\_Team\_Payments\_starts\_its\_refresh\_and\_forgets\_its\_Portfolios\_forecast\_inputs

```text
the forecast inputs are forgotten twice
```

###### Obligations

None.

##### Covers

P5

```text
A scheduled refresh reaches the Jira, the Azure DevOps and the CSV Team with no types
```

```text
Each keeps its items
```

```text
The schedule skips a marked unit and keeps its data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_scheduled\_refresh\_reaching\_a\_Team\_with\_no\_types\_leaves\_its\_items

```text
the fetch runs and returns nothing but the stored items are not replaced
```

###### Obligations

None.

##### Covers

P5

```text
Add a Jira connection after the upgrade and create a Team reading User Story
```

```text
Saved; the connection lists User Story, Bug on the Team level and Epic on the Portfolio level
```

```text
A new connection takes today's defaults
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Jira\_connection\_added\_after\_the\_upgrade\_gets\_todays\_defaults\_and\_takes\_a\_Team\_reading\_User\_Story

```text
the defaults row is saved in a second transaction after the Team
```

###### Obligations


##### Covers

P5

```text
Add a Linear connection after the upgrade and create a Team with no types
```

```text
Saved, not marked; the connection lists nothing on either level
```

```text
Connectors without types keep today's meaning
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Linear\_connection\_added\_after\_the\_upgrade\_takes\_a\_Team\_with\_no\_types\_that\_is\_not\_marked

```text
a Linear connection gets the Jira defaults while its Team stays unmarked
```

###### Obligations


##### Covers

P5

```text
Load the demo data after the first start
```

```text
Every demo unit with types reads them as its subset and in both stored lists
```

```text
Demo units load with their types
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Demo\_data\_loaded\_after\_the\_upgrade\_keeps\_every\_units\_types

```text
a demo type is respelled to a different case by the mapping
```

###### Obligations


##### Covers

P5

```text
Resolve generated requested lists, in any case, against generated Team and Portfolio lists whose levels are on their create defaults, filled from units or written by an admin
```

```text
The unit reads its share in the list's order and spelling; on a create-defaults level an unlisted type is appended in the requested spelling and the level stays on its defaults; on any other level the first unlisted type is named and refused
```

```text
A unit reads only its level's types; a level still on its defaults grows with what units name, and no other level does
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_requested\_list\_resolves\_to\_its\_share\_of\_the\_level\_list\_widening\_a\_level\_on\_its\_create\_defaults\_or\_names\_the\_first\_type\_the\_level\_does\_not\_list

```text
a widened level loses one of its create defaults or puts the new type first
```

###### Obligations



##### Covers

P5

```text
Read Team settings; save a Team and a Portfolio with Spike; refresh the typeless Team and the typeless Portfolio over the host
```

```text
workItemTypes in mapping spelling and needsItemTypes; 400 team-item-type-not-on-level or portfolio-item-type-not-on-level naming Spike, the level and the connection, nothing saved; 409 unit-needs-item-types on both routes
```

```text
Forms see the refusal as a save error
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs

UnmappedItemTypeWireContractTest

```text
the Portfolio settings payload leaves needsItemTypes out
```

###### Obligations

None.

##### Covers

P5

```text
An admin removes Bug from level 1, a Team is marked, Bug is re-added, then a start
```

```text
The marked Team is not re-ticked
```

```text
A removed and re-added type is not given back silently
```

##### Disposition

NotTested

```text
No public operation edits a connection's list in feature A; the Quint model covers the rule
```

acceptance designer of feature D \(slices 08 and 09\)

##### Covers

P5

```text
Read every unit's types on the upgraded installation with a respelled Jira Team and a Jira Team with no types
```

```text
Each unit reads its old list in its connection's spelling, the previous release's list holds the same, the typeless Jira Team is marked
```

```text
Nobody's units lose or gain a type at the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Every\_unit\_reads\_the\_types\_it\_read\_before\_in\_the\_spelling\_of\_its\_connections\_list

```text
the three lists agree but are written in the requested order instead of the mapping's
```

###### Obligations



##### Covers

P1

P5

```text
Read every unit's fetch before and after the upgrade
```

```text
Only the respelled Team fetches differently
```

```text
Only respelled units refetch once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Only\_the\_Team\_whose\_spelling\_changed\_fetches\_differently\_after\_the\_upgrade

```text
the fingerprint reads the subset without intersecting it with the mapping
```

###### Obligations

None.

##### Covers

P5

```text
The previous release sets Team Platform to bug and Task, then the application starts
```

```text
Platform reads bug only, Payments unchanged, mappings unchanged
```

```text
A rollback edit is re-read within the connection's list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Team\_the\_previous\_release\_edited\_is\_read\_again\_within\_its\_connections\_list\_on\_the\_next\_start

```text
every unit is re-derived on every start
```

###### Obligations



##### Covers

P5

```text
Read every dependency of Organisation set-up's Application, now including the unit settings service
```

```text
No Application type reaches the API layer; the allow-list does not grow
```

```text
The settings save stays inside Organisation set-up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
an API type reaches Application through an allow-listed entry
```

###### Obligations


##### Covers

P5

```text
Read every reference to Organisation set-up from other modules
```

```text
Only Contracts types are reached
```

```text
Other parts of Lighthouse read units only through the published contract
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

ContextContractsArchUnitTest

```text
Work Items reads the mapping through a Contracts type that carries a Domain type
```

###### Obligations


##### Covers

P5

```text
Read where each domain event lives
```

```text
UnitCreated and UnitDeleted live with Organisation set-up
```

```text
Each announcement is owned by the part that makes it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

DomainEventsLiveWithTheirPublisherArchUnitTest

```text
a new event is published from a module other than where it lives
```

###### Obligations


##### Covers

P5

```text
Read where the new domain types live
```

```text
The type-loss notice lives in Organisation set-up's Domain, not in Models
```

```text
The structure's rules stay in their own module
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest\.cs

ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest

```text
a domain type sits in the module folder but in another namespace
```

###### Obligations


##### Covers

P5

```text
Read the slice's migrations
```

```text
They only add columns and tables
```

```text
A rollback to the previous release still reads its data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

ExpandOnlyMigrationGuardTest

```text
a migration rewrites WorkItemTypes in place with an update statement
```

###### Obligations


##### Covers

P5

```text
Ask to refresh Jira Portfolio Partners, which reads no types
```

```text
Answered needs item types; no forecast asked; its forecast inputs unchanged
```

```text
A marked Portfolio is not refreshed and keeps its forecasts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Asking\_to\_refresh\_a\_Jira\_Portfolio\_with\_no\_types\_is\_refused\_asks\_for\_no\_forecast\_and\_keeps\_its\_forecast\_inputs

```text
the refusal is answered after the Portfolio's features were cleared
```

###### Obligations

None.

##### Covers

P5

```text
Ask to refresh Portfolio Checkout, which reads Epic and Change
```

```text
Answered queued; Checkout's forecast asked for once; its forecast inputs forgotten
```

```text
Refreshing a Portfolio with types works as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Asking\_to\_refresh\_Portfolio\_Checkout\_asks\_for\_its\_forecast\_and\_forgets\_its\_forecast\_inputs

```text
every Portfolio with no Features is refused as needing item types
```

###### Obligations

None.

##### Covers

P5

```text
Add a Jira connection after the upgrade and create a Team reading Story
```

```text
Created; the Team level of that connection lists User Story, Bug, Story and both levels are still on their create defaults; the Team reads Story
```

```text
A Team with Story can be set up on a new Jira connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Jira\_connection\_added\_after\_the\_upgrade\_takes\_a\_Team\_reading\_Story\_and\_adds\_Story\_to\_its\_Team\_level

```text
Story replaces the create defaults instead of being added after them
```

###### Obligations



##### Covers

P5

```text
On that new Jira connection, with a Team reading Story already created, create a second Team reading Story and Task
```

```text
Created; the Team level lists User Story, Bug, Story, Task and stays on its create defaults; the first Team still reads Story
```

```text
Every Team set up on a new connection keeps the types it chose
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_second\_Team\_reading\_Story\_and\_Task\_on\_that\_connection\_adds\_Task\_and\_the\_first\_Team\_still\_reads\_Story

```text
the second widening drops the type the first one added
```

###### Obligations


##### Covers

P5

```text
Add a Jira connection after the upgrade and create a Portfolio reading Feature
```

```text
Created; its Portfolio level lists Epic, Feature, its Team level still User Story, Bug, both on their create defaults
```

```text
A Portfolio with Feature can be set up on a new connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Portfolio\_reading\_Feature\_on\_a\_Jira\_connection\_added\_after\_the\_upgrade\_adds\_Feature\_to\_its\_Portfolio\_level

```text
Feature is added to the Team level instead of the Portfolio level
```

###### Obligations


##### Covers

P5

```text
Add a CSV connection after the upgrade and check, before any save, a Team reading User Story, Bug and Task
```

```text
Accepted; the Team reads User Story, Bug, Task; the connection has no list and no Team was added
```

```text
The check before a CSV Team is saved accepts its types and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Checking\_a\_Team\_reading\_Task\_on\_a\_CSV\_connection\_added\_after\_the\_upgrade\_accepts\_it\_and\_writes\_nothing

```text
the check stages a list that a later save in the same request commits
```

###### Obligations


##### Covers

P5

```text
On the upgraded CSV connection that had Teams and no Portfolio, create a Portfolio reading Initiative
```

```text
Created; its Portfolio level lists Epic, Initiative and stays on its create defaults; its Team level keeps User Story, Bug as filled by the upgrade
```

```text
The first Portfolio on an upgraded connection that had only Teams can be set up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Portfolio\_reading\_Initiative\_on\_an\_upgraded\_connection\_that\_had\_only\_Teams\_is\_created\_and\_adds\_Initiative\_to\_its\_Portfolio\_level

```text
one origin is kept for the whole connection, so the Teams' filled level decides
```

###### Obligations


##### Covers

P5

```text
On a new Jira connection whose Team level an admin wrote as User Story, Bug, create a Team reading Story
```

```text
Refused naming Story, the Squad level and the connection; no Team added, nothing announced; the level still lists User Story, Bug and is still written by the admin
```

```text
A level an admin wrote is not changed by a Team set-up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.A\_Team\_reading\_Story\_on\_a\_connection\_whose\_Team\_level\_an\_admin\_wrote\_is\_refused\_announces\_nothing\_and\_adds\_no\_Team

```text
an admin-written level is told apart only by its list differing from the defaults
```

###### Obligations


##### Covers

P5

```text
Team Search reads only Bug; an admin removes Bug from the Jira Team level, narrowing its Teams, then adds Bug back; the application starts
```

```text
Search still reads nothing and needs item types, its last list kept for the previous release; Payments reads User Story, Epic; Growth stays marked
```

```text
A type removed and added back is not ticked again silently for any Team
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

UnitReadsItsSubsetTest\.Bug\_removed\_from\_the\_Team\_level\_by\_an\_admin\_and\_added\_back\_is\_ticked\_again\_for\_no\_Team\_on\_the\_next\_start

```text
the start compares a unit's old column with its subset instead of with what this release last wrote
```

###### Obligations


##### Covers

P5

```text
Two people add a Team at the same moment to a Jira connection added after the upgrade, one reading Task and one reading Spike, both having read the connection's types before either is saved; once with no list stored for the connection yet, once after a first Team added Story to its Team level
```

```text
One Team is added and answered OK; the other is answered 409 with code concurrency-conflict; the connection holds exactly one list; its Team level lists User Story, Bug, any type an earlier Team added and the added Team's type, never the refused one; only the added Team is stored on the connection
```

```text
The person who saved second is told that someone else changed the list first and can save again; no type and no Team of the first person is lost, and no server error appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs

Two\_Teams\_added\_at\_once\_keep\_one\_list\_lose\_no\_type\_and\_the\_later\_one\_is\_told\_someone\_else\_changed\_it\_first

```text
The loser is answered 409 but its Team was stored by an earlier save of its own
```

###### Obligations


##### Covers

P5

```text
On the upgraded Jira connection, check the settings of Team Payments reading User Story and Spike, and of Portfolio Checkout reading Epic and Spike, through the routes the forms call before a save
```

```text
Each check is answered 400 with code team-item-type-not-on-level or portfolio-item-type-not-on-level, and no connection's list changes
```

```text
The form shows the refusal the save would give before the tracker is asked, and nothing is written
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs

Checking\_a\_units\_settings\_with\_a\_type\_its\_connection\_does\_not\_list\_is\_answered\_400\_and\_writes\_no\_list

```text
The check refuses with the right code but its detail names no type, level or connection
```

###### Obligations


##### Covers

P5

```text
On a Jira connection added after the upgrade, check a Team's settings reading Story and a Portfolio's settings reading Feature through the routes the forms call before a save
```

```text
Each check is answered OK by the tracker's check and the connection still holds no list
```

```text
A person setting up a unit on a new connection gets the save's answer from the check, and checking writes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs

Checking\_a\_units\_settings\_on\_a\_connection\_still\_on\_its\_create\_defaults\_is\_answered\_OK\_and\_writes\_no\_list

```text
The check accepts but would refuse the same types at the save
```

###### Obligations


### S5

##### Covers

P6

```text
An installation of the previous release with five Teams on today's defaults and one Team on fixed dates, Feature WIP 3 that adjusts itself and a filter for Bugs starts on this release
```

```text
Each of the six Teams has exactly one forecasting record holding the Feature WIP, adjust flag, fixed-dates flag, days, start and end dates and filter rules it held
```

```text
Nobody has to set their forecasting inputs again after the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Every\_Team\_of\_an\_upgraded\_installation\_holds\_forecasting\_inputs\_with\_the\_values\_it\_held\_before

```text
the copy took the values right but also skipped a Team added after the first start, which the create row covers
```

###### Obligations

None.

##### Covers

P6

```text
Every Team's settings are read before the upgrade and again after this release starts, the second time from the Team and its forecasting record through the one mapping the Team controllers use
```

```text
Each Team's settings payload serialises to the same JSON before and after, concurrency token included
```

```text
The settings screen and the clients read the same Team settings as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Every\_Teams\_settings\_read\_exactly\_as\_before\_the\_upgrade

```text
the mapping takes a payload field from the Team columns rather than the forecasting record while both still hold the same values; the save and forecast rows vary them apart
```

###### Obligations

None.

##### Covers

P6

```text
After the upgrade Team Payments is saved with Feature WIP 4 that adjusts itself, 45 days and a filter for Bugs, staged first and then saved with the Team
```

```text
The save answers saved; the forecasting record and the Team's own columns both hold the saved values
```

```text
A saved setting holds, and a rollback to the previous release forecasts on the saved values too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Saving\_a\_Teams\_forecasting\_inputs\_changes\_them\_and\_the\_columns\_the\_previous\_release\_reads

```text
the record and the columns are written in two commits rather than one; no fault is injected between them
```

###### Obligations


##### Covers

P6

```text
After the upgrade Team Payments is saved with Feature WIP 9 and a type Spike its Jira connection does not list for the Squad level
```

```text
The save is refused naming Spike, Squad and the connection; the forecasting record still holds today's values and the Team reads exactly as before
```

```text
A refused save leaves the Team's settings as they were
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_refused\_save\_changes\_neither\_the\_Teams\_forecasting\_inputs\_nor\_the\_Team

```text
a concurrency refusal keeps the staged record; only the type refusal is driven here
```

###### Obligations

None.

##### Covers

P6

```text
After the upgrade a Team Onboarding is created on Jira with Feature WIP 2 that adjusts itself, 60 days and a filter for Bugs, its forecasting inputs staged on it before the create
```

```text
The create answers saved with the new Team; its settings read Feature WIP 2, adjusts itself, rolling 60 days and the Bug filter; the creation is announced exactly once
```

```text
A new Team's settings open at once with the values it was created with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_Team\_created\_after\_the\_upgrade\_reads\_back\_the\_forecasting\_inputs\_it\_was\_created\_with\_and\_is\_announced\_once

```text
the new Team's start and end dates are stored wrong while fixed dates are off; only the rolling window is created here
```

###### Obligations

None.

##### Covers

P1

```text
The numbers of the demo data and of the upgrade fixture are recorded on this release
```

```text
Item counts by type, 90-day throughput, Work Item Age and every Feature's When percentiles equal the recorded expectation
```

```text
Nobody's numbers change when the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree

```text
a forecasting input moves a number no recorded Feature's forecast reads
```

###### Obligations

None.

##### Covers

P6

```text
The compiled modules are checked against the listed boundary rules
```

```text
Organisation set-up's Application reaches no Forecasting type, its Domain no Contracts type, and Forecasting's Domain no Contracts type
```

```text
Forecasting owns the inputs without Organisation set-up depending on it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

AListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

```text
a reach through reflection or a string type name, which compiled edges do not show
```

###### Obligations


##### Covers

P6

P1

```text
Team Payments looks back 30 days; only its forecasting record is saved to look back 90 days, its own columns untouched, and a manual When forecast of 5 items runs on pinned draws
```

```text
The 50, 70, 85 and 95 percent days equal those of a Team Payments that looked back 90 days before the upgrade, and differ from its 30-day forecast
```

```text
Manual forecasts answer from the Team's forecasting inputs, the same as before for the same inputs
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_manual\_forecast\_draws\_on\_the\_throughput\_window\_the\_Teams\_forecasting\_inputs\_hold

```text
the forecast reads Feature WIP or the filter rules from the Team columns; only the throughput window is varied here
```

###### Obligations

None.

##### Covers

P1

```text
Generated connections with Teams and Portfolios reading case variants of shared types, including a type on both levels, bug and Bug on two Teams, a connection with no Portfolio and a Linear unit with no types
```

```text
Each level lists the union of its units' types once ignoring case; no unit gains or loses a type
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Each\_level\_of\_a\_connection\_lists\_every\_type\_its\_units\_read\_once\_whatever\_the\_case

```text
a spelling rule error, which the finite spelling cases catch
```

###### Obligations






##### Covers

P1

```text
Two Teams read Bug and one reads bug on one connection
```

```text
The level lists Bug
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

Two\_Teams\_spelling\_Bug\_and\_one\_spelling\_bug\_give\_the\_level\_the\_spelling\_most\_of\_them\_use

```text
ties resolved wrongly, covered by the tie case
```

###### Obligations


##### Covers

P1

```text
Team 1 reads bug and Team 2 reads Bug
```

```text
The level lists bug
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

A\_tie\_in\_spelling\_goes\_to\_the\_Team\_with\_the\_lowest\_number

```text
order of first appearance wrong, covered by its own case
```

###### Obligations


##### Covers

P1

```text
A Jira connection with Teams and no Portfolio is upgraded
```

```text
Its Portfolio level lists Epic
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

A\_Jira\_connection\_with\_Teams\_and\_no\_Portfolio\_gets\_Epic\_on\_the\_Portfolio\_level

```text
other trackers' defaults wrong, Linear covered separately
```

###### Obligations


##### Covers

P1

```text
A Linear connection with a Portfolio and no Team is upgraded
```

```text
Its Team level lists nothing
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/MappingFromUnitsTest\.cs

A\_Linear\_connection\_with\_a\_Portfolio\_and\_no\_Team\_lists\_nothing\_on\_the\_Team\_level

```text
Jira defaults wrong, covered separately
```

###### Obligations


##### Covers

P1

```text
Generated level lists and requested lists with case variants, unmapped names, types mapped only on the other level and levels still on their create defaults
```

```text
The request resolves to its share of the level list in its spelling and order, a level on its create defaults widens to take it, or the first type the level does not list is named
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

A\_requested\_list\_resolves\_to\_its\_share\_of\_the\_level\_list\_widening\_a\_level\_on\_its\_create\_defaults\_or\_names\_the\_first\_type\_the\_level\_does\_not\_list

```text
a refusal message that names the type but the wrong level, covered by the save refusal rows
```

###### Obligations




##### Covers

P1

```text
The upgrade fixture starts on this release, on SQLite and on Postgres
```

```text
Two levels named in the organisation's words with the mappings derived once
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

The\_upgrade\_gives\_two\_levels\_named\_in\_the\_organisations\_own\_words

```text
a racing second instance, covered by the Quint model
```

###### Obligations


##### Covers

P1

```text
The upgraded installation starts a second time
```

```text
Levels and mappings are exactly as the first start left them
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

A\_second\_start\_leaves\_the\_levels\_and\_the\_mappings\_as\_the\_first\_start\_left\_them

```text
a re-derivation after a previous-release edit, covered by its own case
```

###### Obligations


##### Covers

P1

```text
The previous release sets Team 2's types to bug and Task, then this release starts
```

```text
Team 2 reads bug only and no mapping grows
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

A\_Team\_the\_previous\_release\_edited\_is\_read\_again\_within\_its\_connections\_list\_on\_the\_next\_start

```text
a removed and re-added type re-ticked on a marked Team, which its own slice 04 scenario drives
```

###### Obligations



##### Covers

P1

```text
A Jira connection is added after the upgrade and a Team reading User Story is created on it
```

```text
Saved; the connection lists User Story and Bug for Teams and Epic for Portfolios
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

A\_Jira\_connection\_added\_after\_the\_upgrade\_gets\_todays\_defaults\_and\_takes\_a\_Team\_reading\_User\_Story

```text
a refusal naming the wrong level, covered by the Story case
```

###### Obligations


##### Covers

P1

```text
A Linear connection is added after the upgrade and a Team with no types is created on it
```

```text
Saved, not marked, empty mapping
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

A\_Linear\_connection\_added\_after\_the\_upgrade\_takes\_a\_Team\_with\_no\_types\_that\_is\_not\_marked

```text
none known
```

###### Obligations


##### Covers

P1

```text
The demo data is loaded after the upgrade
```

```text
Every demo unit reads the types it was loaded with
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Demo\_data\_loaded\_after\_the\_upgrade\_keeps\_every\_units\_types

```text
none known
```

###### Obligations


##### Covers

P1

```text
An upgraded installation with a respelled Team and units with no types is read
```

```text
Each unit reads the types it read before in its connection list's spelling
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Every\_unit\_reads\_the\_types\_it\_read\_before\_in\_the\_spelling\_of\_its\_connections\_list

```text
none known
```

###### Obligations


##### Covers

P1

```text
The compiled modules are checked
```

```text
Cross-context access goes through Contracts only, so the Team controllers reach Forecasting through its store contract
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

EveryEdgeFromOneContextIntoAnotherOutsideItsContracts\_IsListed\_AndEveryListedEdgeIsStillMade

```text
reach through reflection or a string type name
```

###### Obligations


##### Covers

P1

```text
The compiled modules are checked
```

```text
Domain events live in the Contracts of the context that publishes them
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

EveryDomainEvent\_LivesInTheContractsOfTheContextThatPublishesIt

```text
reach through reflection or a string type name
```

###### Obligations


##### Covers

P1

```text
The compiled modules are checked
```

```text
Context-owned model types, the new forecasting record included, live in the Domain of their owner
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest\.cs

TheContextType\_IsFoundOnlyInTheDomainOfItsOwner

```text
reach through reflection or a string type name
```

###### Obligations


##### Covers

P1

```text
Every migration added after the baseline is checked
```

```text
No migration drops or narrows anything, so the new forecasting table is additive
```

```text
What earlier slices delivered stays as it is while the forecasting inputs move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

RealMigrations\_AddedAfterBaseline\_AreAdditiveOnly

```text
a data copy that loses values, covered by the upgrade copy scenario
```

###### Obligations


##### Covers

P6

P1

```text
On an upgraded installation where Team Payments' own column says it takes on four Features at once, only Forecasting's record of the Team is changed to one Feature at a time and committed, with no column of the Team touched; then Portfolio Checkout is forecast on pinned draws.
```

```text
Team Payments' column still says four; Portfolio Checkout's Feature forecasts equal those of an installation where the Team took on one Feature at a time before the upgrade, and the inputs the forecast is recognised by equal that installation's and differ from those of an installation taking on four.
```

```text
A Team's Feature WIP set in Forecasting decides how many Features its forecasts work on at once, and a change to it makes a skipped forecast compute again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_Portfolio\_forecast\_takes\_on\_as\_many\_Features\_at\_once\_as\_the\_Teams\_forecasting\_inputs\_say\_and\_not\_the\_column\_kept\_for\_the\_previous\_release

```text
The simulation reads the record's Feature WIP but the forecast's recognised inputs still render the Team column: the Feature forecasts match, the fingerprint assertion still fails, so it is caught.
```

###### Obligations



##### Covers

P6

P1

```text
On an upgraded installation where Team Payments has no filter rules in its column, only Forecasting's record of the Team is changed to filter rules that leave Bugs out and committed, with no column touched; then a manual When forecast of five items runs on pinned draws.
```

```text
The manual forecast says its filter was applied, names the Work Items it left out, and gives the same percentiles as a Team that left Bugs out before the upgrade.
```

```text
A Team's forecast filter rules held by Forecasting decide which Work Items its forecast throughput leaves out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_manual\_forecast\_leaves\_out\_the\_Work\_Items\_the\_Teams\_forecasting\_inputs\_filter\_out\_and\_not\_those\_of\_the\_column\_kept\_for\_the\_previous\_release

```text
A forecast that reads the record's rules for the chip but filters the throughput by the column: the percentiles differ from the reference, so it is caught; a cache that keeps an earlier unfiltered answer is not exercised because the scenario forecasts once after the change.
```

###### Obligations



##### Covers

P6

P1

```text
On an upgraded installation where Team Payments takes on one Feature at a time, Team Payments' settings are saved the way the Team controller saves them with Feature WIP 3; then Portfolio Checkout is forecast on pinned draws.
```

```text
Portfolio Checkout's Feature forecasts and its recognised inputs equal those of an installation where the Team took on three Features at once before the upgrade.
```

```text
After a Team's settings are saved, its next forecast works on as many Features at once as were saved.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_Portfolio\_forecast\_after\_a\_settings\_save\_takes\_on\_as\_many\_Features\_at\_once\_as\_were\_saved

```text
A save that writes only the column while Forecasting still reads the column: passes, which the record-alone row above catches instead.
```

###### Obligations



##### Covers

P6

```text
After the upgrade a Team Onboarding is created on Jira the way the Teams controller creates it, with Feature WIP 2, a 60-day window and filter rules leaving Bugs out.
```

```text
Forecasting's record of the new Team and the Team's own columns both hold Feature WIP 2, the 60-day window and those filter rules.
```

```text
A new Team's forecasting inputs are kept in Forecasting and in the columns a rolled-back release still reads.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_Team\_created\_after\_the\_upgrade\_holds\_its\_forecasting\_inputs\_in\_Forecasting\_and\_in\_the\_columns\_the\_previous\_release\_reads

```text
A create that stages the record from the Team's columns instead of the requested values: passes only while both are equal, as here by construction.
```

###### Obligations




##### Covers

P6

```text
On an installation of the previous release, before this release's start has copied anything, Forecasting is asked for Team Planning's forecasting inputs; Planning holds Feature WIP 3 and fixed dates from 1 September to 31 October 2026 with filter rules leaving Bugs out.
```

```text
Forecasting answers Planning's own values: Feature WIP 3, fixed dates, 61 days, 1 September to 31 October 2026 and the filter rules.
```

```text
A Team that has no record yet (demo data, an import, a host before the upgrade) still forecasts and reads its settings with its own values.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

A\_Team\_the\_upgrade\_has\_not\_reached\_yet\_answers\_the\_forecasting\_inputs\_its\_own\_columns\_hold

```text
A fallback that answers the Team's columns but today's default window instead of the fixed dates: caught, since the dates are compared.
```

###### Obligations



##### Covers

P6

```text
The compiled backend is read for every type outside Forecasting that reaches Forecasting's Domain, and for every edge from FlowMetrics' Application into Forecasting.
```

```text
Only the database context reaches Forecasting's Domain from outside, with its reason listed; FlowMetrics' Application reaches Forecasting only through its listed edges, and every listed edge is still made.
```

```text
Forecasting alone owns a Team's forecasting inputs; no other part of the product reaches into how it keeps them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

TheForecastingDomain\_IsReachedFromOutsideOnlyByTheListedTypes

```text
A new FlowMetrics Application edge into Forecasting that is also added to the list: passes the Domain rule; the FlowMetrics outbound rule names listed edges, so a reviewer sees it in the list diff.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
On the seeded demo data, every Team's and Portfolio's item counts by type, 90-day throughput, Work Item Age and every Feature's When-forecast percentiles (50/70/85/95) are identical before and after the restructuring.
```

```text
Oracle sees only the seeded demo data, not an upgrade fixture shaped like a real install, nor custom Terminology or odd type spellings; a deliberate number change being caught by name is not shown.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
A user sees the same unit and item words (singular and plural, eight Terminology entries) on every screen and API as before, custom or seeded, and renaming a term in Terminology shows up on its level.
```

```text
Oracle cannot see every screen and API surface or a rename round trip from the user's view; custom (non-seeded) terminology installs may be unobserved.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
For each connection, level 1 lists exactly the item types its Teams read and level 2 those its Portfolios read, each once ignoring case; a type read on both levels sits on both without blocking; a connection with no units on a level shows User Story and Bug (level 1) or Epic (level 2).
```

```text
Oracle may not cover mixed-case duplicates, same-type-on-both-levels, or connections that have no units on one level across several connection kinds.
```

yes

None.

None.

#### E4

##### Promises

P4

```text
Every existing Team and Portfolio is a unit with the same id, /teams/{id} or /portfolios/{id} route and payload; creating one creates its unit, and deleting one removes members, reports, snapshots and refresh log as today.
```

```text
Oracle may not observe each clean-up artifact (members, reports, snapshots, refresh log) after delete, nor payload byte-equality for existing records.
```

yes

None.

None.

#### E5

##### Promises

P5

```text
After upgrade each unit reads the same item types as its old list ignoring case; a write naming a type its connection does not map to the unit's level is refused with 400 naming type, level and connection (even for System Admins) and saves nothing; a Jira, Azure DevOps or CSV unit left with no types is marked as needing item types and not refreshed while keeping its data.
```

```text
Oracle may not exercise the System Admin refusal, the exact message wording, the nothing-saved check, or the no-refresh and data-kept behaviour for each connector kind.
```

yes

None.

None.

#### E6

##### Promises

P6

```text
Each Team's Feature WIP, automatic WIP adjustment, throughput window (days or fixed dates) and forecast filter rules keep today's values, the Team settings payloads are unchanged, and manual and automatic forecasts give the same answers as before.
```

```text
Oracle cannot see the ownership by Forecasting or the one-record-per-unit keying from the user's view; it sees values and forecasts only, and may not cover fixed-date windows or filter rules.
```

yes

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
Acceptance.OneStructure.NumbersStayTheSameTest (DemoData and UpgradeFixture cases compare counts by type, 90-day throughput, Work Item Age and When percentiles against unit-numbers.expected.json), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
TwoLevelsFromTerminologyTest (eight Terminology entries, seeded and custom, renamed term shows on its level) and TerminologyControllerAuthorizationTests, green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
MappingFromUnitsTest (per-connection level 1 and 2 type lists, case-insensitive dedupe, type on both levels, defaults for a connection without units), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
UnitsOnLevelsTest (same id, route and payload; create creates the unit) and UnitsOnLevelsDeletedTogetherTest (delete removes members, reports, snapshots, refresh log), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:21Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
UnitReadsItsSubsetTest (upgraded types, refusal naming type, level and connection, System Admin included, nothing saved) and UnmappedItemTypeWireContractTest (the 400 on the wire), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:21Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
LeafCapacityInForecastingTest (Feature WIP, throughput window, filter rules kept; settings payload unchanged; manual and Portfolio forecasts and fingerprint from the record) and NumbersStayTheSameTest (forecast answers unchanged); automatic WIP adjustment was removed on purpose by Story 6737, green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
Acceptance.OneStructure.NumbersStayTheSameTest (DemoData and UpgradeFixture cases compare counts by type, 90-day throughput, Work Item Age and When percentiles against unit-numbers.expected.json), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

### E2

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
TwoLevelsFromTerminologyTest (eight Terminology entries, seeded and custom, renamed term shows on its level) and TerminologyControllerAuthorizationTests, green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

### E3

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
MappingFromUnitsTest (per-connection level 1 and 2 type lists, case-insensitive dedupe, type on both levels, defaults for a connection without units), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

### E4

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:20Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
UnitsOnLevelsTest (same id, route and payload; create creates the unit) and UnitsOnLevelsDeletedTogetherTest (delete removes members, reports, snapshots, refresh log), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

### E5

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:21Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
UnitReadsItsSubsetTest (upgraded types, refusal naming type, level and connection, System Admin included, nothing saved) and UnmappedItemTypeWireContractTest (the 400 on the wire), green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```

### E6

unmet

#### Observations

```text
Public projection of /tmp/nwdes-examine-mobb4tqo is empty (read lists no documents). Admitted probes are only: architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform answers-compare, forecast-triggers-show, refresh-reactions-*, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, test-selection-show and selftests. None exposes unit levels, Terminology, delete clean-up, item-type refusal, or LeafCapacity. Probes run: feature-proof --help (usage only, no feature output), test-selection-show (all false), forecast-answers-compare HEAD~30 (killed at the 120s shell cap, exit 137, no output), backend-tests with a filter and forecast-triggers-show (no output, 120s cap). No stimulus-response of the feature was captured.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-29T17:20:21Z
```

```text
No admitted public examine probe observes this row (examiner O1: empty public workspace, probes cut by the 120 s shell limit); waiver authorized by the maintainer on 2026-11-29.
```

```text
LeafCapacityInForecastingTest (Feature WIP, throughput window, filter rules kept; settings payload unchanged; manual and Portfolio forecasts and fingerprint from the record) and NumbersStayTheSameTest (forecast answers unchanged); automatic WIP adjustment was removed on purpose by Story 6737, green in the whole-candidate review runs at 58271f2cd (touched classes 1102 passed, architecture 369, design checks 197) and the S5 oracle 11/11
```
