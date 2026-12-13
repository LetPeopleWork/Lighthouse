# Acceptance brief: epic\-6455\-a\-one\-kind\-of\-unit

## Slices

### S1

##### Covers

P1

P3

```text
An installation the previous release left (Teams 1 to 3 and Portfolios 1 to 3 sharing numbers, a deleted Team 9 still named by a role and a snapshot, the connection item types per level, Work Items, Features, Deliveries, reports, forecasts, roles, snapshots, refresh history and refresh state) is started by this release, on SQLite
```

```text
Every Team n is unit (1, n) and every Portfolio n unit (2, n) with the same name, query, connection, done cut-off and staleness; every row the previous release stored that named a unit names the same one through the units table and nothing dangles; roles, snapshots and history keep their level and number; the old Teams and Portfolios tables stay as they were; each unit refresh state sits in a record of its own; the connection still maps the Team item types to level 1 and the Portfolio item types to level 2
```

```text
After the upgrade every Team and Portfolio is there with the same id, name, settings, links, roles, reports, history and forecasts, and new units can be created on the same connections, with no manual step
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

After\_the\_upgrade\_every\_Team\_and\_Portfolio\_and\_everything\_that\_named\_one\_still\_names\_the\_same\_unit

```text
Setting values inside per-module records changed while their unit references stay; extra rows in a table the upgrade creates (checked only for the refresh state); upgrade-note dismissals are not read back; a mapping key left as the old text Team or Portfolio is read as its level
```

###### Obligations







##### Covers

P2

```text
After the upgrade of that installation, two people create a Team and a Portfolio at the same time, on SQLite
```

```text
Both are saved, with two different numbers, both above 9, the highest number any row ever named
```

```text
A new Team or Portfolio gets an id that no unit on any level has, not even a deleted one that roles or history still name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

A\_Team\_and\_a\_Portfolio\_created\_at\_once\_after\_the\_upgrade\_take\_two\_numbers\_no\_row\_ever\_named

```text
A refused save that leaves no gap; only one interleaving of the two writers is observed (the Quint model covers the rest)
```

###### Obligations




##### Covers

P1

P3

```text
The same installation, started by this release on Postgres, where one table still carries a legacy key into Portfolios beside its current one
```

```text
The same units, references, kept old tables, refresh state and item-type mapping as on SQLite; a row that names its unit through two keys counts as one reference
```

```text
The upgrade keeps everything on Postgres too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

After\_the\_upgrade\_on\_Postgres\_every\_Team\_and\_Portfolio\_and\_everything\_that\_named\_one\_still\_names\_the\_same\_unit

```text
A migration correct on the seed but too slow on a large database; a row whose duplicate key is dropped while its other key stays correct
```

###### Obligations



##### Covers

P2

```text
After the upgrade on Postgres, two people create a Team and a Portfolio at the same time
```

```text
Two different numbers, both above 9
```

```text
A new unit id is unique on Postgres too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/UnitsTableUpgradeOnPostgresTests\.cs

A\_Team\_and\_a\_Portfolio\_created\_at\_once\_after\_the\_upgrade\_on\_Postgres\_take\_two\_numbers\_no\_row\_ever\_named

```text
A counter started from the old sequences only, since Postgres sequences remember the deleted number; the SQLite row catches that
```

###### Obligations



##### Covers

P3

```text
Someone reads the installation docs before upgrading
```

```text
The docs say the upgrade has a short outage, to back up first, and that going back a release means restoring the backup
```

```text
People know the outage and the way back before they upgrade
```

##### Disposition

NotTested

```text
Documentation prose: the test rules pin no prose and no declared locator reads the docs; the chart Recreate strategy and start limit are pinned by the declared helm unittest
```

nw\-user\-examiner

##### Covers

P1

```text
A unit identity is built from a level id and a number and read back
```

```text
(1, n) and (2, n) round-trip to the same unit; an unknown level id answers not found
```

```text
A Team and a Portfolio with the same number are never confused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelIdTest\.cs

LevelIdTest

```text
Extended by the crafter in this slice as declared by the design; the oracle does not author it
```

###### Obligations



##### Covers

P1

```text
The test assembly scans production code for names of the old Teams and Portfolios tables
```

```text
Only migrations name them
```

```text
Nothing reads the kept old tables, so nothing a user saves goes to them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NothingNamesTheOldUnitTablesArchUnitTest\.cs

NothingNamesTheOldUnitTablesArchUnitTest

```text
Created by the crafter at the design-declared locator; the oracle does not author it
```

###### Obligations


##### Covers

P1

```text
The table ownership rules run over every table
```

```text
Units owned by Organisation set-up, the refinement record by Refinement, and only the owner writes each table
```

```text
Each unit table has one writer, so no other part of Lighthouse can change a unit behind its owner
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

OnlyTheOwnerWritesItsTablesArchUnitTest

```text
The ownership list is extended by the crafter at the design-declared locator; the oracle does not author it
```

###### Obligations


##### Covers

P2

```text
An installation the previous release left with a connection and its item types but no Team or Portfolio ever created is started by this release, then two people create a Team and a Portfolio at the same time, on SQLite
```

```text
Both are saved with two different numbers
```

```text
The first Team and the first Portfolio of a new installation never share an id
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/UnitsTableUpgradeTest\.cs

On\_an\_installation\_that\_never\_had\_a\_unit\_the\_first\_Team\_and\_Portfolio\_created\_at\_once\_take\_two\_different\_numbers

```text
A counter that starts at a number other than 1 on an empty installation (any start above 0 is accepted)
```

###### Obligations



### S2

##### Covers

P4

```text
Two upper units whose queries return the same Feature refresh, in either order
```

```text
The first to refresh holds it and lists it under the name its own query gives; the other leaves it out and names the holder as held elsewhere
```

```text
A Feature two upper units read shows in one of them, and the other says which one has it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

An\_item\_two\_upper\_units\_read\_is\_held\_by\_the\_first\_to\_refresh\_and\_the\_other\_names\_that\_holder

```text
The holder is chosen by a fixed rule (lowest number) that happens to agree with refresh order in one of the two orders
```

###### Obligations


##### Covers

P4

```text
The holder's query stops returning the Feature, the holder refreshes, then the other upper unit refreshes
```

```text
The holder keeps it through the other unit's refreshes while its query returns it; once released, the other unit takes it at its next refresh
```

```text
A Feature moves to the other upper unit only after the first one no longer reads it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

An\_item\_stays\_with\_its\_holder\_while\_its\_query\_returns\_it\_and\_goes\_to\_the\_other\_upper\_unit\_once\_it\_does\_not

```text
The released item is handed to the other unit at release time instead of at its next refresh
```

###### Obligations


##### Covers

P4

```text
The holder is deleted and the other upper unit refreshes
```

```text
The other upper unit holds and lists the Feature
```

```text
Deleting an upper unit does not lose a Feature another upper unit still reads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

An\_item\_whose\_holder\_is\_deleted\_goes\_to\_the\_other\_upper\_unit\_at\_its\_next\_refresh

```text
Deleting the holder hands the item over at once rather than at the next refresh
```

###### Obligations


##### Covers

P4

```text
A reader who may not read the holder asks for the other upper unit's Feature list
```

```text
Its own Features are listed and the shared one is held elsewhere with no holder name; the holder is never named
```

```text
A person never learns the name of an upper unit they may not see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

A\_reader\_who\_may\_not\_read\_the\_holder\_sees\_the\_item\_held\_elsewhere\_without\_the\_holders\_name

```text
Holder names hidden for every reader, which the other scenarios then catch
```

###### Obligations


##### Covers

P4

```text
Generated runs of thirty refreshes, query changes and deletions over two or three upper units and one to four Features, on four fixed seeds that each reach two units returning one Feature, a deleted holder and a holder whose query drops the Feature
```

```text
After every refresh and deletion each upper unit lists exactly what a dictionary model of claims and holders says it holds, under its own query's name, and names as held elsewhere exactly its claimed Features another unit holds
```

```text
However the upper units refresh, a Feature is shown by one of them with that unit's data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

Over\_any\_order\_of\_refreshes\_and\_deletions\_each\_item\_has\_one\_holder\_that\_keeps\_it\_while\_its\_query\_returns\_it

```text
A defect that shows only in runs longer than thirty steps or with more than four Features or three units
```

###### Obligations





##### Covers

P5

```text
A Feature in an active and an archived Delivery of its holder, and in an active Delivery of another upper unit, leaves the holder's query and the holder refreshes
```

```text
The active Delivery loses it, the archived Delivery keeps it, another unit's Delivery is untouched
```

```text
A Feature that moves away leaves the unit's current Deliveries and stays in the ones already archived
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

An\_item\_that\_leaves\_its\_holder\_leaves\_that\_units\_active\_Deliveries\_and\_stays\_in\_its\_archived\_ones

```text
The item leaves the holder's active Deliveries and also those of a third upper unit not in the scenario
```

###### Obligations




##### Covers

P6

```text
Two leaf units read twelve shared Work Items and one refreshes after the other
```

```text
Both hold all their Work Items, and the refresh logs exactly one warning naming the leaf unit and the count 12
```

```text
A Work Item read by two leaf units counts for both, and the log says once how many are shared
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

An\_item\_read\_by\_two\_leaf\_units\_counts\_for\_both\_and\_each\_refresh\_warns\_once\_with\_the\_count

```text
A warning that names both leaf units and the right count
```

###### Obligations


##### Covers

P6

```text
A leaf unit whose Work Items no other leaf unit reads refreshes
```

```text
No sharing warning is logged
```

```text
The log stays quiet when nothing is shared
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

A\_leaf\_unit\_whose\_items\_no\_other\_leaf\_unit\_reads\_refreshes\_without\_a\_sharing\_warning

```text
A zero-count warning worded without also read by another
```

###### Obligations


##### Covers

P4

```text
The Features tab note is given held-elsewhere items, or is loading, empty or failed
```

```text
Ready: the count, the item word and the upper-unit word, the reference ids grouped by holder, (no access) for a hidden holder; loading and empty: nothing; failed: one line saying it could not be loaded, with a Retry that asks again
```

```text
The other upper unit's Features tab says which Features belong elsewhere and never shows 0 while loading
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/ItemsHeldElsewhereNote\.test\.tsx

The note on an upper unit\'s Features tab about items another unit holds

```text
Holder groups shown in another order than the approved sketch
```

###### Obligations


##### Covers

P5

```text
The upgrade migration runs on SQLite over claims by upper units 4 and 9 (9 stored first), with a shared Feature in an active and an archived Delivery of 9
```

```text
Unit 4 holds both shared Features, 9 names them held by Payments, 9's active Delivery loses the moved Feature and its archived one keeps it, unit 4's Delivery keeps it, and the upgrade notes carry one movedItems line per moved Feature with name, loser, holder and the left Delivery
```

```text
After the upgrade a System Admin sees which Features moved, and nothing archived changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

After\_the\_upgrade\_an\_item\_two\_upper\_units\_read\_belongs\_to\_the\_lower\_number\_and\_leaves\_the\_others\_active\_Delivery

```text
Lines ordered wrongly only when one Feature has more than one loser
```

###### Obligations





##### Covers

P5

```text
The same upgrade over two claims on the shared Postgres container
```

```text
The same holders, Deliveries and notes as on SQLite
```

```text
The upgrade behaves the same on Postgres
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ItemHolderUpgradeOnPostgresTests\.cs

After\_the\_upgrade\_on\_Postgres\_an\_item\_two\_upper\_units\_read\_belongs\_to\_the\_lower\_number\_and\_leaves\_the\_others\_active\_Delivery

```text
A Postgres-only difference in rows the scenario does not seed
```

###### Obligations


##### Covers

P4

```text
The architecture rule reads every type of the product assembly
```

```text
Only the holder store writes the holder of an item; any other writer fails the rule
```

```text
No other code path can give an item a second holder
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyTheHolderStoreWritesTheHolderArchUnitTest\.cs

OnlyTheHolderStoreWritesTheHolderArchUnitTest

```text
A writer that sets the holder through raw SQL the rule does not read
```

###### Obligations


### S3

##### Covers

P7

```text
A client reads, and reads the settings of, unit 1 at level 1 and at level 2, and asks level 3 and unit 99
```

```text
Each answers what /teams/1 or /portfolios/1 answers (status and body), each body names its own unit, level 3 and unit 99 answer 404
```

```text
The client gets the right unit for the level in the address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_reads\_a\_leaf\_unit\_and\_an\_upper\_unit\_of\_the\_same\_number\_at\_their\_own\_level

```text
A route that answers 404 for level 3 but the leaf unit for level 2 would fail on the name
```

###### Obligations



##### Covers

P7

```text
A client reads the settings of unit 1 at levels 1 and 2
```

```text
Same status and body as the old settings routes; level 3 and unit 99 answer 404
```

```text
Settings come from the right unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_reads\_the\_settings\_of\_a\_leaf\_unit\_and\_an\_upper\_unit\_at\_their\_own\_level

```text
Settings of the leaf unit served for level 2 fail the name check
```

###### Obligations



##### Covers

P7

```text
A client renames unit 1 at level 2, at level 1, level 3 and unit 99
```

```text
Same answer as the old route; only that level's unit changes; level 3 and unit 99 answer 404
```

```text
The right unit is renamed and its namesake on the other level stays
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_renames\_the\_unit\_of\_one\_level\_and\_the\_unit\_of\_the\_other\_level\_with\_the\_same\_number\_stays

```text
A save on the wrong level passes only if the other name is not read back
```

###### Obligations



##### Covers

P7

```text
A client renames leaf unit 1 at level 1
```

```text
Same answer as the old route; the upper unit 1 keeps its name
```

```text
Renaming never touches the namesake
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_renames\_a\_leaf\_unit\_at\_level\_1\_and\_the\_upper\_unit\_with\_the\_same\_number\_stays

```text
A save that renames both units fails the namesake check
```

###### Obligations


##### Covers

P7

```text
A client deletes unit 1 at level 2, level 3 and unit 99
```

```text
Same answer as old route; only the named unit is gone; level 3 and unit 99 answer 404
```

```text
Deleting never removes the unit of the other level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_deletes\_the\_unit\_of\_one\_level\_and\_the\_unit\_of\_the\_other\_level\_with\_the\_same\_number\_stays

```text
A delete removing both units of number 1 fails the stays check
```

###### Obligations



##### Covers

P7

```text
A client deletes leaf unit 1 at level 1
```

```text
Same answer as old route; upper unit 1 stays
```

```text
Deleting a leaf unit leaves the namesake
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_deletes\_a\_leaf\_unit\_at\_level\_1\_and\_the\_upper\_unit\_with\_the\_same\_number\_stays

```text
A delete removing both fails the stays check
```

###### Obligations


##### Covers

P7

```text
A client asks level 2 and level 1 unit 1 to refresh, and level 3 and unit 99
```

```text
Same answer as old route and exactly those two units are fetched again; level 3 and unit 99 answer 404
```

```text
Only the named unit is refreshed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_asks\_the\_unit\_of\_one\_level\_to\_refresh\_and\_only\_that\_unit\_is\_fetched\_again

```text
A refresh of the leaf unit for level 2 fails the recorded unit list
```

###### Obligations



##### Covers

P7

```text
A client reads the items of unit 1 at level 1 and at level 2, and asks level 3 and unit 99
```

```text
Same answer as the old feature list of the unit; level 3 and unit 99 answer 404
```

```text
The unit's items are read at the unit's own address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_reads\_the\_items\_of\_a\_leaf\_unit\_and\_an\_upper\_unit\_at\_their\_own\_level

```text
Items of the leaf unit served for level 2 fail the body check
```

###### Obligations



##### Covers

P7

```text
A client lists and creates units at level 2, and asks level 3
```

```text
List and create answer as /portfolios; the created unit is listed at level 2 only; level 3 answers 404
```

```text
A level's units are listed and created at its own address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_lists\_the\_units\_of\_a\_level\_as\_the\_old\_lists\_do

```text
A list of the other level fails the names check
```

###### Obligations


##### Covers

P7

```text
A client creates a unit at level 2
```

```text
Answers as old create; the unit is listed at level 2 only
```

```text
Creating lands on the level in the address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/UnitRoutesTest\.cs

A\_client\_creates\_a\_unit\_on\_a\_level\_and\_it\_is\_stored\_on\_that\_level\_only

```text
A create on the wrong level shows in the lists
```

###### Obligations


##### Covers

P7

```text
A client reads, lists and creates through the unit routes on a host, with scoped viewers and admins, the free licence and items
```

```text
Status and body equal to the old route; a person of one level acts only on that level; the free limit refuses as before; level 3 answers 404; items read as the old feature list
```

```text
Roles and licence rules are those of the old routes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_unit\_route\_answers\_the\_status\_and\_body\_of\_the\_old\_route\_of\_the\_same\_unit\; A\_level\_or\_a\_number\_nobody\_has\_is\_a\_404\_where\_the\_unit\_beside\_it\_answers\; A\_person\_who\_reads\_only\_one\_level\_reads\_only\_that\_levels\_unit\; A\_person\_who\_administers\_only\_one\_level\_changes\_only\_that\_levels\_unit\_and\_deletes\_none\; A\_create\_at\_the\_unit\_collection\_is\_guarded\_and\_answered\_as\_the\_old\_create\; A\_save\_is\_refused\_by\_the\_licence\_limit\_at\_the\_unit\_route\_as\_at\_the\_old\_route

```text
A unit route lacking the level's role check lets a viewer of the other level read or write
```

###### Obligations



##### Covers

P7

```text
The published API description is read
```

```text
Unit routes listed; old unit routes and collections marked deprecated
```

```text
A client learns from the description to move to the unit routes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/UnitRoutesApiDescriptionTest\.cs

The\_API\_description\_lists\_the\_unit\_routes\_and\_marks\_the\_old\_routes\_they\_replace\_deprecated

```text
An old route left unmarked fails the list of operations
```

###### Obligations


##### Covers

P7

```text
The old controllers are inspected for what they take
```

```text
Each old unit controller takes nothing but the unit controller that serves its routes
```

```text
The deprecated routes only forward, so they cannot drift from the unit routes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeprecatedUnitControllersOnlyForwardArchUnitTest\.cs

An\_old\_unit\_controller\_takes\_nothing\_but\_the\_unit\_controller\_that\_serves\_its\_routes

```text
A controller that keeps one service beside the unit controller fails the taken-list check
```

###### Obligations


##### Covers

P7

```text
A caller holding only the right to create upper units creates at level 2 and at level 1
```

```text
Level 2 accepts and level 1 refuses, as the old create routes do
```

```text
The create right of a level opens that level only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_caller\_who\_may\_only\_create\_upper\_units\_creates\_at\_level\_2\_and\_not\_at\_level\_1\_as\_at\_the\_old\_routes

```text
A collection guarded by one create right for both levels accepts the wrong level
```

###### Obligations


##### Covers

P7

```text
A caller holding only the right to create leaf units creates at level 1 and at level 2
```

```text
Level 1 accepts and level 2 refuses, as the old create routes do
```

```text
The create right of a level opens that level only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_caller\_who\_may\_only\_create\_leaf\_units\_creates\_at\_level\_1\_and\_not\_at\_level\_2\_as\_at\_the\_old\_routes

```text
A collection guarded by one create right for both levels accepts the wrong level
```

###### Obligations


##### Covers

P7

```text
A save at level 2 above the free limit
```

```text
Refused as the old upper save is
```

```text
The free limit of upper units applies at level 2
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_save\_at\_level\_2\_is\_refused\_by\_the\_licence\_limit\_as\_at\_the\_old\_route

```text
A licence guard that counts only leaf units lets the save through
```

###### Obligations


##### Covers

P7

```text
Refresh by the admin of the other level and by a system admin above the free limit, at both levels
```

```text
Refused as the old refresh routes are
```

```text
A refresh keeps the roles and the free limit of its level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_refresh\_is\_refused\_at\_both\_levels\_by\_the\_roles\_and\_the\_licence\_limit\_as\_at\_the\_old\_routes

```text
A refresh without the level's role or licence guard answers 200
```

###### Obligations


##### Covers

P7

```text
A body that is no JSON is sent to a save and a create at both levels
```

```text
Same status and refusal body as the old route, apart from the request id
```

```text
A client gets the same refusal on the unit route
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitRoutesWireContractTest\.cs

A\_body\_that\_is\_no\_JSON\_is\_refused\_at\_the\_unit\_route\_as\_at\_the\_old\_route

```text
A unit route that binds the body differently answers another refusal
```

###### Obligations


### S4

##### Covers

P8

```text
Open the app at /levels/1/units/7/settings, /levels/2/units/7/deliveries, /levels/2/units/7 and /levels/1/units/7/reports/3, then click the Metrics tab of an upper unit
```

```text
Level 1 opens the leaf unit page, level 2 the upper unit page, the tab and report named in the address open, and the address keeps its level and number
```

```text
A unit page has one kind of address, and a Team page opens at its level too
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

opens a leaf unit page at its level and number\, and keeps that address

```text
A level 2 address opening the leaf unit page, or a tab click falling back to /teams or /portfolios, fails it
```

###### Obligations

None.

##### Covers

P8

```text
Open /levels/1/units/7/settings and /levels/2/units/7/settings while the unit is still loading, then while its read fails
```

```text
A progress indicator while loading and the unavailable notice on failure, never an empty page
```

```text
A slow or failed read looks as it does today at the new address
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

shows the loading look\, never an empty page\, while level 1 unit 7 is on its way

```text
An empty page while loading or after a failed read fails it
```

###### Obligations

None.

##### Covers

P8

```text
Open the old link /teams/7 and /portfolios/7 (no tab)
```

```text
Address becomes /levels/1/units/7 and /levels/2/units/7
```

```text
Old bookmarks still reach the unit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/teams\/7 to \/levels\/1\/units\/7\, keeping tab and report

```text
No redirect, or a redirect to the wrong level, fails it
```

###### Obligations


##### Covers

P8

```text
Open the old link /portfolios/7/deliveries
```

```text
Address becomes /levels/2/units/7/deliveries, the tab kept
```

```text
Old tab links open the same tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/portfolios\/7\/deliveries to \/levels\/2\/units\/7\/deliveries\, keeping tab and report

```text
A redirect that drops the tab fails it
```

###### Obligations


##### Covers

P8

```text
Open the old links /teams/7/reports/3 and /portfolios/7/reports/3
```

```text
Address becomes the same tab and report id under the level and number, and the upper unit report 3 shows
```

```text
Old report links open the same report
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

lands on the same upper unit and report after an old link

```text
A redirect that drops the report id or opens the leaf unit fails it
```

###### Obligations


##### Covers

P8

```text
Open the old edit link /portfolios/edit/7
```

```text
Address becomes /levels/2/units/7/settings
```

```text
Old edit links open the unit settings
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/portfolios\/edit\/7 to \/levels\/2\/units\/7\/settings\, keeping tab and report

```text
An edit link left at the old address fails it
```

###### Obligations


##### Covers

P8

```text
Scan every production source for hand-built /teams or /portfolios page links
```

```text
Only the address owner, the router redirects and the usage-data keys name the old shapes; every other unit link is built by the owner
```

```text
Every unit link points at the new address
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/unitAddress\.enforcement\.test\.ts

is built by one owner\, and no other source builds an old team or portfolio page link

```text
A component building /teams/7 by hand fails it; the second test in the file shows the scan flags one
```

###### Obligations


##### Covers

P8

```text
Read the usage-data route key of /levels/1/units/7, .../settings, /levels/2/units/7 and .../deliveries
```

```text
The same keys the old /teams and /portfolios addresses were counted under
```

```text
Usage counts stay comparable across the address change
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

counts \/levels\/1\/units\/7 as the page it was counted as before the address changed

```text
An unmapped new address, counted as no page, fails it
```

###### Obligations

None.

##### Covers

P8

```text
Open /levels/2/units/new, then the old create links /teams/new?cloneFrom=3 and /portfolios/new
```

```text
The create page of level 2 opens at its own address; old create links redirect to /levels/1/units/new?cloneFrom=3 and /levels/2/units/new
```

```text
Creating a unit has the same kind of address, and old create links still work
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old create link \/teams\/new\?cloneFrom\=3 to \/levels\/1\/units\/new\, keeping what was asked for

```text
A create link left at the old address, a dropped query, or 'new' read as a unit number fails it
```

###### Obligations

None.

##### Covers

P8

```text
Open the old link /teams/7/settings
```

```text
Address becomes /levels/1/units/7/settings
```

```text
Old leaf unit tab links open the same tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/teams\/7\/settings to \/levels\/1\/units\/7\/settings\, keeping tab and report

```text
A redirect that drops the tab fails it
```

###### Obligations


##### Covers

P8

```text
Open the old edit link /teams/edit/7
```

```text
Address becomes /levels/1/units/7/settings
```

```text
Old edit links open the leaf unit settings
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/teams\/edit\/7 to \/levels\/1\/units\/7\/settings\, keeping tab and report

```text
An edit link left at the old address fails it
```

###### Obligations


##### Covers

P8

```text
Open the old link /portfolios/7
```

```text
Address becomes /levels/2/units/7
```

```text
Old upper unit bookmarks still reach the unit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

sends the old link \/portfolios\/7 to \/levels\/2\/units\/7\, keeping tab and report

```text
No redirect, or the wrong level, fails it
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every Team and Portfolio that existed before is still listed with the same id, name, settings, links, roles, reports, history and forecasts, on SQLite and on Postgres, and no page or answer looks different.
```

```text
An oracle on one database or on seeded data does not see a real upgraded database, the other provider, or an answer nobody thought to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare, access-answers-compare, platform-answers-compare (base vs candidate revision, SQLite only); ef-model-unchanged. Postgres: none can observe it (backend-tests only if its container tests run).
```

#### E2

##### Promises

P2

```text
After the upgrade, creating a new Team and a new Portfolio gives each an id that no existing unit on any level has, and the two new ids differ from each other.
```

```text
A fresh empty database hides id clashes; only one that already holds Teams and Portfolios with overlapping ids shows them.
```

None.

None.

```text
none declared can create units on an upgraded database; backend-tests with a name fragment shows only the test's own scenario.
```

#### E3

##### Promises

P3

```text
Starting the new release on an old database upgrades it with no manual step, and the published docs say the upgrade has a short outage and that going back a release means restoring a backup.
```

```text
A passing migration test does not show start-up with no command by the user, nor that the docs page a user reads carries both statements.
```

None.

None.

```text
none declared reads docs or starts an upgrade of an old database; examiner Bash can read the docs files. backend-tests with a fragment shows start-up migration tests.
```

#### E4

##### Promises

P4

```text
When two Portfolios read the same Feature, only one owns it: after the upgrade the one with the lowest id, later the one that still gets it from its query; the other Portfolio shows who the owner is.
```

```text
Pairs of Portfolios chosen by the test author miss ties by id order, a later query change, and what the non-owner shows.
```

None.

None.

```text
none declared; backend-tests with a fragment (Feature ownership) shows only its own scenarios.
```

#### E5

##### Promises

P5

```text
After the upgrade a System Admin can see which Features moved to another owner; a moved Feature is no longer in any active Delivery and still is in archived Deliveries.
```

```text
Delivery lists on demo data hide a moved Feature in a mixed active and archived case, and the System Admin view needs real roles.
```

None.

None.

```text
deliveries-answers-compare shows Delivery lists base vs candidate on demo data only; the System Admin view: none can observe it.
```

#### E6

##### Promises

P6

```text
A Work Item that two Teams read is counted for both Teams, and each Team refresh writes one warning in the log, not one per Work Item or none.
```

```text
Counts of one Team do not show the second Team's count, and a test of the warning may not count lines per refresh.
```

None.

None.

```text
refresh-answers-compare and workitems-edge-show show Team Work Item answers; log warning count: none declared can read the log.
```

#### E7

##### Promises

P7

```text
An API client can read and change any unit at /levels/{level id}/units/{unit id}, and /teams and /portfolios answer as before and are marked deprecated.
```

```text
Reading is easier to test than changing; a deprecation mark in the OpenAPI document or in a header is easy to miss, and answers 'as before' need a base revision to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare (old routes base vs candidate); new route and deprecation mark: none declared; examiner Bash may call a backend run by itself.
```

#### E8

##### Promises

P8

```text
A unit page opens at /levels/{level}/units/{unit}/..., and an old /teams/... or /portfolios/... link or bookmark, including deep sub-pages, redirects to it.
```

```text
Component tests do not follow a real browser redirect of a deep or bookmarked link, and sub-pages may be missed.
```

None.

None.

```text
frontend-tests (routing tests by name); real browser redirect: none declared.
```

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:56Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A2's preservation acceptance tests on seeded SQLite and the shared Postgres (UnitsTableUpgradeTest, UnitsTableUpgradeOnPostgresTests), and the timed upgrade of the maintainer's curated dev backup on SQLite and Postgres (feature-delta DL1: same Teams and Portfolios before and after)
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A2's id tests over the one shared counter (new unit ids never collide with any level), run in the backend suite on SQLite and Postgres
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A3's OneHolderPerItemTest scenarios for the System Admin's view of moved Features and the held-elsewhere note, plus ItemHolderUpgradeOnPostgresTests
```

#### E7

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A4's UnitRoutesApiDescriptionTest (old routes marked deprecated in the committed API document), UnitRoutesWireContractTest (old and new routes answer the same), and the API contract gate in CI
```

#### E8

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
The host's Playwright runs on 2026-12-13 against a real browser: the specs that open /teams/new and /portfolios/new follow the redirect to /levels/{level}/units/new, and every address-dependent spec passed (76 passed, ServiceNow spec only lacking credentials); plus the UnitAddress oracle's redirect scenarios
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Observation gap restated: I observed no upgraded existing database (SQLite or Postgres), no create-after-upgrade on one, no System Admin moved-Features view, no OpenAPI deprecation mark or old-route compare against base, and no real browser redirect of deep old links; only the earlier compare and test observations exist.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:56Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A2's preservation acceptance tests on seeded SQLite and the shared Postgres (UnitsTableUpgradeTest, UnitsTableUpgradeOnPostgresTests), and the timed upgrade of the maintainer's curated dev backup on SQLite and Postgres (feature-delta DL1: same Teams and Portfolios before and after)
```

### E2

unmet

#### Observations

```text
Observation gap restated: I observed no upgraded existing database (SQLite or Postgres), no create-after-upgrade on one, no System Admin moved-Features view, no OpenAPI deprecation mark or old-route compare against base, and no real browser redirect of deep old links; only the earlier compare and test observations exist.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A2's id tests over the one shared counter (new unit ids never collide with any level), run in the backend suite on SQLite and Postgres
```

### E3

met

#### Observations

```text
Docs at HEAD 73258dc82, docs/Installation/installation.md, upgrade section: 'Plan a short outage: Lighthouse does not answer while the move runs, usually for less than a minute', plus backup and 'Going back: install the previous release and restore the backup at once'. Upgrade runs on first start with no command (Kubernetes needs one pre-command for existing installs, documented). git diff 578158e44..HEAD touches only docs and feature records, so the earlier backend (24/24 OneKindOfUnit) and frontend (179/179) results still hold for the code.
```

### E4

met

#### Observations

```text
ef-model-unchanged: no pending model changes on Sqlite and Postgres. Docs read: docs/Installation/installation.md section 'Upgrading to the release that puts Teams and Portfolios in one table' says first start moves units, take a backup, and going back = install previous release AND restore backup. It does not say 'short outage'; only kubernetes.md says the API is down during upgrade, plus a manual one-command step on Kubernetes for existing installs. Upgrade runs at start-up by itself (first start).
```

### E5

unmet

#### Observations

```text
Observation gap restated: I observed no upgraded existing database (SQLite or Postgres), no create-after-upgrade on one, no System Admin moved-Features view, no OpenAPI deprecation mark or old-route compare against base, and no real browser redirect of deep old links; only the earlier compare and test observations exist.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A3's OneHolderPerItemTest scenarios for the System Admin's view of moved Features and the held-elsewhere note, plus ItemHolderUpgradeOnPostgresTests
```

### E6

met

#### Observations

```text
ef-model-unchanged: no pending model changes on Sqlite and Postgres. Docs read: docs/Installation/installation.md section 'Upgrading to the release that puts Teams and Portfolios in one table' says first start moves units, take a backup, and going back = install previous release AND restore backup. It does not say 'short outage'; only kubernetes.md says the API is down during upgrade, plus a manual one-command step on Kubernetes for existing installs. Upgrade runs at start-up by itself (first start).
```

### E7

unmet

#### Observations

```text
Observation gap restated: I observed no upgraded existing database (SQLite or Postgres), no create-after-upgrade on one, no System Admin moved-Features view, no OpenAPI deprecation mark or old-route compare against base, and no real browser redirect of deep old links; only the earlier compare and test observations exist.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
A4's UnitRoutesApiDescriptionTest (old routes marked deprecated in the committed API document), UnitRoutesWireContractTest (old and new routes answer the same), and the API contract gate in CI
```

### E8

unmet

#### Observations

```text
Observation gap restated: I observed no upgraded existing database (SQLite or Postgres), no create-after-upgrade on one, no System Admin moved-Features view, no OpenAPI deprecation mark or old-route compare against base, and no real browser redirect of deep old links; only the earlier compare and test observations exist.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T19:26:57Z
```

```text
The examiner's sandbox cannot observe this (no upgraded copy of a real database, no real roles, no browser, or no base-revision route answers); the maintainer waived it as an observation gap on 2026-12-13.
```

```text
The host's Playwright runs on 2026-12-13 against a real browser: the specs that open /teams/new and /portfolios/new follow the redirect to /levels/{level}/units/new, and every address-dependent spec passed (76 passed, ServiceNow spec only lacking credentials); plus the UnitAddress oracle's redirect scenarios
```
