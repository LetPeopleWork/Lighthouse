# Acceptance brief: epic\-6474\-d\-connection\-mapping

## Slices

### S1

##### Covers

P1

```text
A System Admin reads the mapping of an upgraded Jira connection whose Team level lists Story, Bug, Spike from Teams A, B and C and whose Portfolio level lists Epic
```

```text
Both levels in order, Team level with 3 units and Story, Bug, Spike, Portfolio level with 0 units and Epic, uses item types, a version
```

```text
The admin sees each level's types in order and how many units could read them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

The\_mapping\_read\_lists\_each\_levels\_types\_in\_order\_with\_how\_many\_units\_could\_read\_them

```text
A read that answers the unit count of the whole connection instead of per level would fail; a read ordering levels by name would also fail; a version that never changes would still pass here and is caught by the outdated-removal test
```

###### Obligations


##### Covers

P1

```text
The admin adds Task to the Team level with the version they read
```

```text
Done; Task last on the Team level; Teams A, B and C keep their types and marks; nothing is asked to fetch again
```

```text
A new type is offered on the level and no Team starts reading it until it ticks it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Adding\_a\_type\_puts\_it\_last\_on\_its\_level\_and\_ticks\_it\_for\_no\_Team

```text
An add that also ticks the type for Teams that read every type would fail on Team A; an add that inserts the type first would fail on the order
```

###### Obligations


##### Covers

P1

```text
After the admin added Story to the Portfolio level (still on its create defaults), a Portfolio naming Initiative is created
```

```text
The create is refused naming Initiative; the mapping is unchanged
```

```text
Once an admin wrote a level only the admin decides what it lists
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

An\_add\_makes\_the\_level\_the\_admins\_so\_a\_Portfolio\_naming\_a\_type\_it\_does\_not\_list\_is\_refused

```text
Marking only the Team level as written by the admin would fail; the Team level, already filled from units, cannot show the mark and relies on the removal test
```

###### Obligations


##### Covers

P1

```text
Story was added to the Portfolio level, then level 2 is removed, then the mapping is read
```

```text
Only the Team level, Story not flagged
```

```text
A removed level is neither shown nor counted for the warning
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

With\_level\_two\_removed\_the\_read\_answers\_the\_Team\_level\_only\_and\_flags\_no\_type

```text
A flag computed over stored rows rather than the levels the structure holds would fail
```

###### Obligations


##### Covers

P1

```text
After Spike was removed, Team C is saved reading Story and Spike
```

```text
Refused naming Spike; C keeps Story
```

```text
No Team can read a type the admin removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

After\_a\_removal\_a\_Team\_saving\_the\_removed\_type\_is\_refused

```text
A removal that keeps the level on its defaults would widen the list and fail
```

###### Obligations


##### Covers

P1

```text
Team C saved Story and Spike before the admin looked; the admin removes Spike confirming A, B and C
```

```text
Done; C keeps Story; the fetch-shape change names A, B and C
```

```text
A Team that ticked the type before the admin looked is narrowed too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_Team\_that\_ticked\_the\_type\_before\_the\_admin\_looked\_is\_narrowed\_too

```text
Narrowing only the units from an older readers list would fail on C
```

###### Obligations


##### Covers

P1

```text
The admin saw A and B reading Spike; then Team C saved Spike; the admin removes Spike confirming A and B
```

```text
ChangedMeanwhile; mapping, Teams and events unchanged
```

```text
A removal never narrows a unit the admin was not shown
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_removal\_confirmed\_for\_fewer\_Teams\_than\_read\_the\_type\_changes\_nothing

```text
A removal that narrows only the confirmed units and leaves C ticking Spike would fail on the outcome and C
```

###### Obligations


##### Covers

P1

```text
The admin read the version, another add of Task followed, then the admin removes Bug with the old version
```

```text
ChangedMeanwhile; Task stays, Bug stays, no Team changes, no event
```

```text
A removal decided on an outdated view changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_removal\_decided\_on\_an\_outdated\_mapping\_changes\_nothing

```text
A version that never changes would fail; a write checking only the confirmed units would fail
```

###### Obligations


##### Covers

P1

```text
Team C is saved reading Story and Spike; after the save resolved its types, a removal of Spike confirmed for A and B commits
```

```text
Removal Done; the save is refused as a conflict; C keeps Story; Team level Story, Bug
```

```text
No Team keeps fetching a type the admin removed while it was being saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_Team\_save\_that\_read\_the\_list\_before\_a\_removal\_committed\_is\_refused\_and\_the\_Team\_keeps\_its\_types

```text
A save that confirms nothing would commit Spike and fail; a removal reading units before taking the row would still pass here and is the model mutant m1
```

###### Obligations


##### Covers

P1

```text
Team A is saved reading Story and Spike while Team B's save of Bug and Spike commits in between
```

```text
Both saved with their types
```

```text
Two Teams saving at once never refuse each other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Two\_Teams\_saved\_at\_the\_same\_moment\_on\_one\_level\_are\_both\_saved

```text
Bumping the level version on every unit save would fail
```

###### Obligations


##### Covers

P1

```text
The admin adds Story, or story, to the Portfolio level while the Team level lists Story
```

```text
Done; Story is flagged on both levels on each level; nothing is asked to fetch
```

```text
A type may sit on both levels and is shown with a warning on each
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_type\_added\_to\_the\_Portfolio\_level\_that\_the\_Team\_level\_lists\_is\_accepted\_and\_flagged\_on\_both\_levels

```text
A flag compared ordinally would fail the story case; a flag set on the added level only would fail on the Team level
```

###### Obligations




##### Covers

P1

```text
The admin reads who ticks Spike, then removes Spike confirming those Teams
```

```text
Readers A and B; Done; Team level Story, Bug; A reads Story, Bug; B reads none and needs item types; C keeps Story; one fetch-shape change naming A and B
```

```text
The admin is told exactly who stops reading the type, and only those Teams are narrowed and fetched again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Removing\_a\_type\_narrows\_exactly\_the\_Teams\_the\_admin\_was\_shown\_and\_asks\_for\_their\_data\_again

```text
A removal that announces every Team of the connection would fail on the event; one that leaves B unmarked would fail; a readers list in another order would fail
```

###### Obligations



##### Covers

P1

```text
The admin reads a Linear connection and adds Issue
```

```text
usesItemTypes false; add refused as connector uses no item types; mapping unchanged
```

```text
Linear has nothing to map
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_Linear\_connection\_has\_no\_types\_to\_map\_and\_refuses\_an\_add

```text
A Linear read with usesItemTypes true would fail; a refusal that still writes the type would fail
```

###### Obligations

None.

##### Covers

P1

```text
The admin reads the mapping of a connection that does not exist
```

```text
Refused as connection not found
```

```text
The tab reloads the connections when one is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Reading\_the\_mapping\_of\_a\_connection\_that\_does\_not\_exist\_is\_refused\_as\_not\_found

```text
Answering create defaults for any id would fail
```

###### Obligations

None.

##### Covers

P1

```text
The admin adds bug next to Bug, a blank type, a type to a level the structure does not hold, a type to a missing connection, and removes a type the level does not list
```

```text
AlreadyOnLevel Bug, TypeMissing, LevelNotFound, ConnectionNotFound, NotOnLevel Task; mapping, Teams and events unchanged
```

```text
Each refused write says why and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

A\_refused\_write\_changes\_nothing

```text
An already-on-level answer in the caller's spelling would fail; a case-sensitive duplicate check would fail
```

###### Obligations


##### Covers

P1

```text
Level lists and unit subsets drawn from a pool of eight type names in random case, including a case variant of a listed type and an empty level list, narrowed to the level
```

```text
The narrowed subset equals the level list filtered to members of the subset ignoring case, in list spelling and order
```

```text
A unit keeps every type still listed, in the list's spelling, and loses only the removed ones
```

##### Disposition

NotTested

```text
The seeded generated law is on ConnectionMapping.NarrowedSubset, a domain member the declared signatures the oracle compiles against do not include, and its generator over many cases is too slow at the port; the port scenarios observe its removal examples. The crafter adds the seeded unit property in a new unit test file once the member exists
```

nw\-software\-crafter

##### Covers

P1

```text
A signed-in viewer reads the mapping under api/latest and api/v1
```

```text
200 with connectionId, usesItemTypes, version, levels with level, unitCount, types with name and onBothLevels, Team level first
```

```text
The tab and the clients read the mapping in one stable shape
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_reads\_a\_connections\_mapping\_by\_level

```text
Extra fields are allowed; renamed fields or a level order by name would fail
```

###### Obligations


##### Covers

P1

```text
A System Admin reads who ticks Spike, adds Task, and removes Spike for the two confirmed Teams over the wire
```

```text
Readers with level, id and name; 204 on add and removal, with the list changed accordingly
```

```text
The dialogs and clients send and read the units by level and id
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_System\_Admin\_removes\_a\_type\_for\_the\_units\_confirmed\_and\_is\_answered\_no\_content

```text
A body read with other field names leaves the list unchanged and fails; the add and readers rows run in the same class
```

###### Obligations


##### Covers

P1

```text
Over the wire: a duplicate add, a removal with an outdated version, an add to Linear, and a viewer's add
```

```text
409 item-type-already-on-level, 409 mapping-changed-meanwhile, 400 connector-uses-no-item-types, each with a detail; 403 for the viewer with the mapping unchanged
```

```text
Callers tell refusals apart by code, and only System Admins change a mapping
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

Adding\_a\_type\_already\_on\_the\_level\_is\_answered\_409\_item\_type\_already\_on\_level

```text
A refusal with the right status and another code would fail; the other refusal rows are sibling tests in the same class
```

###### Obligations


##### Covers

P1

```text
The module boundary rule runs over the new mapping types
```

```text
Domain reaches only the kernel and Models; Application reaches no API, adapter or EF Core
```

```text
Not user-visible: the mapping code stays in its layers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
An existing rule, already satisfied; it covers every later type of the module
```

###### Obligations


##### Covers

P1

```text
The repository leak rule runs over the new store members
```

```text
No repository or DbContext outside the module adapters
```

```text
Not user-visible: the compare-and-set lives in the store adapter
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

RepositoryLeakRatchetArchUnitTest

```text
An existing rule, already satisfied
```

###### Obligations


##### Covers

P1

```text
A System Admin of an organization calling its Teams Squads and its Portfolios Initiatives opens Organization, Connection mapping on a Jira connection where Story is on both levels
```

```text
The tab right after Structure & terms; Story chips on both levels with the warning icon, Bug, Spike, Epic once; two + Add type; one line: Story is on both levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each Squad's and Initiative's query decides which Story items it reads.
```

```text
The admin sees each level's types and which type is on both levels, in the organization's own words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

shows a System Admin the tab after Structure \& terms\, a row of chips per level and the warning for a type on both levels

```text
A warning on every chip would fail on Bug; seeded words instead of the configured ones would fail the line
```

###### Obligations

None.

##### Covers

P1

```text
The admin clicks + Add type on the Squad row and adds Task
```

```text
The dialog says 3 Squads on this connection could read it. None reads it until it is ticked.; the add is sent with the Jira id, Team, Task and the read version
```

```text
The admin knows who could read the type before adding it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

adds a type after saying how many Squads could read it\, sending the version it read

```text
A count of all units of the connection would show 3 here too; the port test pins the per-level count
```

###### Obligations

None.

##### Covers

P1

```text
The admin deletes the Spike chip and cancels, then deletes it again and confirms
```

```text
Cancel closes the dialog, sends nothing and keeps the chip; the second dialog names Team A and Team B and To move it to another level, Squads must tick it again there.; nothing is sent until Remove; then the removal is sent with the version and both Teams by level and id
```

```text
The admin can back out of a removal, and confirms exactly who stops reading the type
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

names the Teams that stop reading a removed type and removes it for exactly those Teams once confirmed

```text
A dialog that names readers in another wording would pass as long as both names show; a Cancel that removes and re-adds the type would fail on the removal call
```

###### Obligations

None.

##### Covers

P1

```text
The admin opens the Linear sub-tab
```

```text
Linear does not use types; nothing to map.; no chips, no + Add type
```

```text
Linear shows nothing to map
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

says a Linear connection has nothing to map\, with no chips and no \+ Add type

```text
Showing the line beside empty rows with + Add type would fail
```

###### Obligations

None.

##### Covers

P1

```text
The mapping never answers
```

```text
A spinner, no + Add type, no failure line
```

```text
While loading the admin sees a spinner, never an empty mapping
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

shows a lone spinner\, never an empty mapping\, while the mapping is on its way

```text
A spinner beside an empty level row without + Add type would still pass
```

###### Obligations

None.

##### Covers

P1

```text
The mapping read fails once, then the admin clicks Try again
```

```text
Could not load the mapping. with Try again and no + Add type; after Try again the chips show
```

```text
A failed load is said as such and can be retried
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

says it could not load the mapping\, never an empty one\, and shows it after Try again

```text
A Try again that reloads the whole page would pass
```

###### Obligations

None.

##### Covers

P1

```text
A person who is no System Admin opens Organization, Connection mapping
```

```text
No Connection mapping tab, no mapping read
```

```text
The tab is for System Admins only
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

is not offered to a person who is no System Admin\, and reads no mapping for them

```text
Passes before the tab exists; after GREEN a tab shown to everyone would fail
```

###### Obligations

None.

##### Covers

P1

```text
A System Admin opens Connection mapping with a Jira connection named Jira Cloud whose address is https://letpeoplework.atlassian.net/ and a Linear connection named Linear with no address
```

```text
Sub-tabs Jira Cloud and Linear, named as System, Connections names them; no sub-tab named after the host letpeoplework.atlassian.net
```

```text
Each connection is found by the name it has on System, Connections
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

names each connection\'s sub\-tab after the connection\'s name\, as System\, Connections does\, even when it has an address

```text
A label of the host of the address for a connection that has one; a label of the full URL
```

###### Obligations

None.

### S2

##### Covers

P2

```text
A System Admin previews copying one Jira connection's mapping onto another whose Team level lists Story, Spike, Bug and whose Platform Team ticks Story and Spike and Ops Team ticks Spike only
```

```text
Result per level Story, Bug, Task and Epic, Initiative; removed Spike (Team level); Platform Team and Ops Team stop reading Spike; only Ops Team is left with no type; not already the same; distinct versions
```

```text
The admin sees what the copy would do before making it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

The\_preview\_shows\_each\_levels\_new\_list\_the\_removed\_types\_and\_the\_Teams\_that\_stop\_reading

```text
A preview that lists the merged lists, names only Ops Team as stopping, or lists Platform Team as left with none
```

###### Obligations





##### Covers

P2

```text
The admin copies after the preview, confirming the Teams it named
```

```text
The target lists Story, Bug, Task and Epic, Initiative, replacing Spike; the source mapping is unchanged
```

```text
The second connection gets the first one's mapping in one step
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

The\_copy\_makes\_the\_target\_list\_what\_the\_source\_lists\_on\_both\_levels\_and\_leaves\_the\_source\_as\_it\_was

```text
A copy that merges the lists, keeps Spike, or writes the source
```

###### Obligations




##### Covers

P2

```text
The admin copies after the preview
```

```text
Platform Team reads Story only, Ops Team reads nothing and needs a type, the untouched source Team keeps its types, and one fetch-shape announcement names exactly Platform Team and Ops Team; that the Team needing a type is then not fetched is pinned by the existing updater test TriggerUpdate_TeamNeedsItemTypes_LeavesItsRefreshLogRowSayingSoWithoutReadingTheTracker in TeamUpdaterTest
```

```text
Teams stop reading what the target no longer lists and refresh once, the one with no type waits
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

The\_copy\_narrows\_the\_Teams\_that\_read\_a\_removed\_type\_marks\_the\_one\_left\_with\_none\_and\_asks\_for\_their\_data\_again

```text
A copy that keeps Spike for a Team, marks Platform Team, or announces nothing or each Team separately
```

###### Obligations





##### Covers

P2

```text
After a copy, a Portfolio naming Theme is created and the same copy is previewed again
```

```text
The Portfolio is refused for the unlisted type; the second preview reports already the same
```

```text
A copied level belongs to the admin and a repeated copy shows nothing to do
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

After\_a\_copy\_a\_Portfolio\_naming\_a\_type\_the\_copied\_list\_does\_not\_hold\_is\_refused\_and\_a\_second\_preview\_is\_already\_the\_same

```text
A copy that leaves the Portfolio level on its create defaults, or a second preview that still reports changes
```

###### Obligations



##### Covers

P2

```text
The admin copies a mapping that already equals the source
```

```text
The copy is refused as already the same, the target is unchanged and nothing is announced
```

```text
Nothing is written when nothing would change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_copy\_when\_the\_mapping\_is\_already\_the\_same\_changes\_nothing\_and\_asks\_for\_nothing

```text
A copy that writes again and announces a fetch
```

###### Obligations


##### Covers

P2

```text
The source lists Story on the Team level and story on the Portfolio level and is copied
```

```text
The copy is done and the preview and the target flag the type on both levels, whatever its case
```

```text
A type on both levels is allowed and warned about
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_type\_the\_copy\_puts\_on\_both\_levels\_is\_allowed\_and\_flagged\_on\_both\_in\_the\_preview\_and\_the\_target

```text
A copy refused for a type on both levels, or one that flags only a level
```

###### Obligations




##### Covers

P2

```text
A preview and a copy from the same connection, from an Azure DevOps connection onto Jira, from a missing connection, onto a missing connection, and between two Linear connections
```

```text
Each is refused with its own reason (same connection, different tracker kind, connection not found, connector uses no item types); the target mapping, Teams and announcements are unchanged
```

```text
A copy across tracker kinds or onto itself never happens
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_refused\_copy\_changes\_nothing

```text
A copy across kinds that succeeds, a refusal that writes before refusing, or a missing source treated as a mapping
```

###### Obligations


##### Covers

P2

```text
The source mapping gains a type after the preview, then the copy is made with the old versions
```

```text
The copy answers changed meanwhile and nothing is written, narrowed or announced
```

```text
A copy never differs from the preview the admin saw
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_copy\_decided\_before\_the\_source\_mapping\_changed\_changes\_nothing

```text
A copy that ignores the source version and writes a different result
```

###### Obligations


##### Covers

P2

```text
The target mapping gains a type after the preview, then the copy is made with the old versions
```

```text
The copy answers changed meanwhile and nothing is written, narrowed or announced
```

```text
A copy never overwrites an edit the admin did not see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_copy\_decided\_before\_the\_target\_mapping\_changed\_changes\_nothing

```text
A copy that ignores the target version and overwrites the new type
```

###### Obligations


##### Covers

P2

```text
The copy confirms only Ops Team although Platform Team also stops reading
```

```text
The copy answers changed meanwhile and nothing is written or announced
```

```text
Teams are narrowed only after the admin confirmed all of them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_copy\_confirmed\_for\_fewer\_Teams\_than\_stop\_reading\_changes\_nothing

```text
A copy that narrows the unconfirmed Platform Team anyway
```

###### Obligations


##### Covers

P2

```text
200 generated pairs of mappings, with shared types in different case, empty levels and each source type dropped in turn, plus a respelled-only and a reordered-only target of each source, are copied for both levels and for the Team level only
```

```text
Each copied level lists exactly the source list in source spelling and order, written by the admin; removed types are the target types the source lacks ignoring case; already the same equals ordinal per-level equality of the lists; a second copy is already the same; uncopied levels are untouched
```

```text
A copy gives exactly the source's list, never a mix
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

Copy\_replaces\_every\_level\_with\_the\_source\_list\_and\_a\_second\_copy\_is\_already\_the\_same\_for\_the\_seed

```text
A merge, a copy keeping the target spelling, or already the same answered true for a list that differs only in case or order
```

###### Obligations




##### Covers

P2

```text
A System Admin on an installation with no Premium licence asks for the copy preview on the latest and on the v1 route
```

```text
200 with the preview names, levels in order, removed, stopping units and the unit left with none by level and id, versions, alreadyTheSame false
```

```text
Clients and the dialog read one stable preview shape on any licence
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_System\_Admin\_reads\_what\_a\_copy\_would\_change\_per\_level\_and\_per\_unit

```text
A preview that renames a field, drops a unit's level or id, or is refused without a Premium licence
```

###### Obligations


##### Covers

P2

```text
A System Admin on an installation with no Premium licence posts the copy with from, both versions and the confirmed units
```

```text
204 and the target Team level lists Story, Bug, Task
```

```text
The dialog closes when the copy is done, on any licence
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_System\_Admin\_copies\_the\_mapping\_with\_the\_versions\_and\_units\_the\_preview\_named\_and\_is\_answered\_no\_content

```text
A copy that answers 200 with a body, ignores the posted names, or needs a Premium licence
```

###### Obligations


##### Covers

P2

```text
A signed-in viewer asks for the preview and posts a copy body built without any admin read
```

```text
403 for both and the target mapping unchanged
```

```text
Only System Admins copy a mapping
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_can\_neither\_preview\_nor\_copy\_a\_mapping

```text
A guard on one route only, or a copy that writes before refusing
```

###### Obligations


##### Covers

P2

```text
A preview and a copy from an Azure DevOps connection and from the same connection
```

```text
400 with code different-tracker-kind and same-connection and a detail
```

```text
The admin learns why the copy is refused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_preview\_or\_copy\_across\_tracker\_kinds\_or\_onto\_itself\_is\_answered\_400\_with\_its\_code

```text
A 404 or an unnamed 400 for these refusals
```

###### Obligations


##### Covers

P2

```text
A copy is posted after an identical copy was done
```

```text
409 with code mapping-already-the-same and a detail
```

```text
The admin is told the mapping is already the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_copy\_when\_the\_mapping\_is\_already\_the\_same\_is\_answered\_409\_mapping\_already\_the\_same

```text
A 204 for a copy that changes nothing
```

###### Obligations


##### Covers

P2

```text
A copy is posted after the target gained a type since the preview
```

```text
409 with code mapping-changed-meanwhile and the target keeps its list
```

```text
The admin is told to look again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_copy\_sent\_with\_an\_outdated\_version\_is\_answered\_409\_mapping\_changed\_meanwhile

```text
A copy that overwrites the new type
```

###### Obligations


##### Covers

P2

```text
The dialog opens on the target with a preview answered
```

```text
Heading Copy mapping to the target's name, Squad level and Program level lists, Removed: Spike (Squad level), Platform Team stops reading Spike, Ops Team reads no Work Item types, each line before the Copy mapping button, Copy mapping enabled
```

```text
The admin reads the copy's effect in the organization's words before the button
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

shows\_the\_result\_per\_level\_the\_removed\_types\_the\_Squads\_that\_stop\_reading\_and\_the\_one\_left\_with\_no\_type\_before\_Copy\_mapping

```text
A dialog that shows tracker words, omits the unit left with none, or puts the button above the preview
```

###### Obligations


##### Covers

P2

```text
The admin clicks Copy mapping
```

```text
The copy is sent with both versions and both stopping units, and the tab is told
```

```text
The copy is exactly the one previewed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

copies\_with\_the\_versions\_it\_was\_shown\_and\_every\_Squad\_the\_preview\_named\_then\_tells\_the\_tab\_it\_is\_done

```text
A copy that sends no confirmed units or other versions
```

###### Obligations


##### Covers

P2

```text
The admin picks the second connection in From
```

```text
The preview of the second connection is asked for and shown; the first preview is gone
```

```text
The admin picks the source
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

shows\_the\_preview\_of\_the\_connection\_picked\_in\_From\_not\_the\_first\_one

```text
A dialog that keeps the first source's preview
```

###### Obligations


##### Covers

P2

```text
The preview lists Story on both levels
```

```text
One warning line names Story in the words Squad and Program
```

```text
A type on both levels is warned about once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

warns\_about\_a\_type\_the\_copy\_puts\_on\_both\_levels\_in\_the\_words\_of\_the\_levels

```text
No warning, or one line per level
```

###### Obligations


##### Covers

P2

```text
The preview says already the same
```

```text
The mapping is already the same. is shown and Copy mapping is disabled and sends nothing
```

```text
Nothing to copy
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

says\_the\_mapping\_is\_already\_the\_same\_and\_does\_not\_allow\_the\_copy

```text
A copy button that stays enabled
```

###### Obligations


##### Covers

P2

```text
The preview has not answered
```

```text
A spinner is shown with no lists, no error and Copy mapping disabled
```

```text
The admin sees it is loading
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

shows\_a\_lone\_spinner\_while\_the\_preview\_loads\_with\_no\_result\_no\_error\_and\_no\_way\_to\_copy\_yet

```text
A dialog that shows an empty result that looks like no change
```

###### Obligations


##### Covers

P2

```text
The preview fails
```

```text
Could not copy. Try again. is shown, the dialog stays open, nothing is copied
```

```text
A failed load is never an empty preview
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

says\_it\_could\_not\_copy\_when\_the\_preview\_fails\_keeps\_the\_dialog\_open\_and\_copies\_nothing

```text
A closed dialog or an empty area
```

###### Obligations


##### Covers

P2

```text
The copy fails and is tried again
```

```text
Could not copy. Try again. is shown, the dialog stays open with the preview, onCopied is not called, and the second try copies
```

```text
A failed copy loses nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

says\_it\_could\_not\_copy\_when\_the\_copy\_fails\_keeps\_the\_dialog\_open\_with\_the\_preview\_and\_lets\_the\_admin\_try\_again

```text
A dialog that closes on failure or tells the tab it is done
```

###### Obligations


##### Covers

P2

```text
A System Admin visits the sub-tabs, named after the connections, of two Jira, one Azure DevOps and two Linear connections
```

```text
The button shows above the rows only on a Jira sub-tab and opens the dialog named after that connection; Azure DevOps with no same-kind source and both Linear sub-tabs show none (non-admins never reach the tab, which the existing tab oracle observes)
```

```text
Only a connection with a source offers a copy
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

offers\_the\_button\_above\_the\_level\_rows\_of\_a\_Jira\_connection\_that\_has\_a\_Jira\_source\_and\_on\_no\_Azure\_DevOps\_connection\_without\_one\_and\_no\_Linear\_connection

```text
A button on Linear or on the only connection of its kind
```

###### Obligations


##### Covers

P2

```text
A target that differs from the source only in the case of a type, only in order, or not at all is copied
```

```text
Already the same only for identical lists; the result takes the source's spelling and order
```

```text
Copy stays available when it would respell or reorder the target
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

A\_copy\_is\_already\_the\_same\_only\_when\_the\_lists\_are\_identical\_in\_spelling\_and\_order

```text
A copy that calls a respelled or reordered target already the same and disables Copy
```

###### Obligations



##### Covers

P2

```text
A System Admin previews a copy from a source connection id that does not exist
```

```text
404 with code connection-not-found and a detail
```

```text
The admin learns the connection is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_preview\_of\_a\_source\_connection\_that\_does\_not\_exist\_is\_answered\_404\_connection\_not\_found

```text
An empty 404 or a 400
```

###### Obligations


##### Covers

P2

```text
A System Admin previews and copies between two Linear connections
```

```text
400 with code connector-uses-no-item-types and a detail on both routes
```

```text
The admin learns Linear has no types to copy
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_preview\_or\_copy\_between\_Linear\_connections\_is\_answered\_400\_connector\_uses\_no\_item\_types

```text
A 204 or a different-tracker-kind answer
```

###### Obligations


##### Covers

P2

```text
A System Admin posts a copy whose from names a connection that does not exist
```

```text
404 with code connection-not-found and a detail
```

```text
The admin learns the source connection is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

A\_copy\_from\_a\_source\_connection\_that\_does\_not\_exist\_is\_answered\_404\_connection\_not\_found

```text
A 400 or a 204 for a missing source
```

###### Obligations


##### Covers

P2

```text
The count of guarded controller actions is checked after the two new System Admin routes, copy-preview and copies, join the other guarded actions
```

```text
266 guarded actions, the two new ones counted
```

```text
A new route cannot ship without its System Admin guard
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessHttpAdaptersLayoutArchUnitTest\.cs

TheNumberOfControllerActionsThatCarryAGuardOrAMarker\_IsTheNumberMeasuredBeforeTheMove

```text
A new route left without its guard while the count is not raised
```

###### Obligations


##### Covers

P2

```text
The first copy is refused as changed meanwhile, the dialog says Could not copy. Try again., and the admin tries again while the preview now answers other versions
```

```text
The preview is read again and the second copy carries the new versions
```

```text
Try again copies what the admin can now see, not the outdated preview
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

answers\_a\_copy\_refused\_as\_changed\_meanwhile\_by\_reading\_a\_fresh\_preview\_and\_sends\_the\_versions\_of\_that\_preview\_on\_the\_next\_try

```text
A dialog that re-sends the old preview's versions and is refused again every time
```

###### Obligations


### S3

##### Covers

P3

```text
A System Admin opens the settings of a Squad ticking Story and Bug on the only connection, which maps Story, Bug and Task to the Squad level
```

```text
Story, Bug and Task are checkboxes under From the Squad level on this connection, Story and Bug ticked, Task not; no add control or type-name field; no connection field; the mapping of that connection is read
```

```text
The Squad picks its types from what its connection maps and cannot add one, even as System Admin
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

shows the Squad level\'s types as checkboxes with the Squad\'s own ticked\, no way to add one\, and no connection field when only one connection exists

```text
the checkboxes sit outside the group headed by the level sentence; an add control named without the word add
```

###### Obligations

None.

##### Covers

P3

```text
A Squad ticking Story and Bug unticks Bug and ticks it again
```

```text
Bug unticks, then is ticked again; Story stays ticked; the form is told Bug was removed and then added
```

```text
The Squad can take back an untick
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

unticks a type and ticks it again

```text
ticking Task, mapped but never ticked, is refused
```

###### Obligations

None.

##### Covers

P3

```text
A Squad on a connection that maps nothing to the Squad level, with nothing ticked
```

```text
Pick at least one type. shows, no checkbox, no add control
```

```text
The Squad is told it must pick a type
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

asks for a pick when the connection maps nothing to the Squad level

```text
the sentence shows but the parent form still saves
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin opens the settings of a Squad on a Linear connection
```

```text
Item types are not used by Linear shows in the settings form where the types would be; no pick request, no add control
```

```text
A Linear Squad is told why it has no types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

says in the Squad settings that a Linear connection does not use item types\, where the types would be

```text
the line names Linear for another connector that uses no types
```

###### Obligations

None.

##### Covers

P3

```text
A Squad ticking Story and Bug while the mapping read never answers
```

```text
Story and Bug show as chips that cannot be removed, beside a spinner; no checkbox, no add control
```

```text
The Squad sees its selection while the types load
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

shows the Squad\'s own types as read\-only chips beside a spinner while the mapping is on its way

```text
the chips show another selection than the stored one
```

###### Obligations

None.

##### Covers

P3

```text
A Squad ticking Story and Bug when the mapping read fails
```

```text
Could not load the types. Your selection is kept. shows, Story and Bug still shown, no spinner, the selection is neither added to nor removed from
```

```text
The Squad keeps its selection when the types cannot load
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

keeps the Squad\'s selection and says so when the mapping cannot be loaded

```text
the selection is replaced wholesale through another settings change than add or remove
```

###### Obligations

None.

##### Covers

P3

```text
An Initiative ticking Epic opens its settings on the only connection, which maps Epic to both levels
```

```text
Epic is a ticked checkbox under From the Initiative level on this connection with a warning whose accessible name is Epic is on both levels; Story (Squad level only) is not offered
```

```text
The Initiative, also through a screen reader, learns which of its types sits on both levels
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

warns on a type the connection also maps to the other level

```text
the named warning sits elsewhere on the form than beside Epic
```

###### Obligations

None.

##### Covers

P3

```text
In the settings of a Squad ticking Story and Bug a System Admin completes Load from board answering Story and Sub-task
```

```text
The ticks become Story alone (Bug unticked, Sub-task never ticked); Sub-task is not mapped on this connection. A System Admin can add it in Organization. shows
```

```text
The board replaces the ticks with its mapped types and names what is not mapped
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

in a Squad\'s settings\, leaves only the mapped board type ticked and names the one that is not mapped

```text
an earlier tick of Story spelled differently from the level is kept beside Story
```

###### Obligations

None.

##### Covers

P3

```text
In the Squad create wizard a System Admin loads a board answering Story and Bug, goes back and loads the board again, now answering Story and Sub-task
```

```text
On Configure Story is ticked, Bug is unticked, Sub-task is no checkbox, and Sub-task is not mapped on this connection. A System Admin can add it in Organization. shows
```

```text
Creating a Squad from a board ticks only the board's mapped types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

in the create wizard\, unticks a type the board does not list\, ticks the mapped board type and names the one that is not mapped

```text
the wizard still holds Sub-task in the types it would send while rendering only mapped checkboxes
```

###### Obligations

None.

##### Covers

P3

```text
In the create wizard a Squad with Story and Bug from the board goes back and chooses a connection whose Squad level lists story only
```

```text
From the Squad level on this connection shows; story is ticked in the level's spelling, Bug is no checkbox, and Bug is not mapped on this connection, so it was unticked. A System Admin can add it in Organization. shows
```

```text
A connection change in the wizard keeps what still applies and says what was unticked
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

keeps Story in the level\'s spelling and says Bug was unticked when the new connection maps only story

```text
the dropped line shows on a later step only
```

###### Obligations

None.

##### Covers

P3

```text
In the create wizard the same Squad changes to a connection that maps nothing to the Squad level, then fills in the query and one state per column
```

```text
Pick at least one type. shows and Next stays disabled although everything else is filled in
```

```text
The Squad cannot be created without a type on a connector that uses types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

asks for a pick and will not go on\, with everything else filled in\, when the new connection maps nothing to the Squad level

```text
Next is enabled through another step check when a type is later ticked and unticked
```

###### Obligations

None.

##### Covers

P3

```text
Load from board on any board and level type lists of up to eight types, case variants included, and a board spelling a listed type in another case
```

```text
Ticked equals the board types the level lists, in the level's spelling, ignoring case; named equals the rest; each board type in exactly one part
```

```text
No unmapped type is ticked and none is lost
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.test\.ts

L7\: ticks exactly the board types the level lists\, in the level\'s spelling even when the board spells one in another case\, and names every other board type once

```text
the order of ticked or named differs from the board's order
```

###### Obligations



##### Covers

P3

```text
A connection change on any ticked list and level list of up to eight types, case variants included, a ticked type the level spells in another case, and a level listing none of the ticked types
```

```text
Kept equals the ticked types the level lists, ignoring case, in the level's spelling; dropped equals the rest in their own spelling; each ticked type in exactly one part
```

```text
No unmapped type stays ticked and none is lost over a case difference
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.test\.ts

L8\: keeps exactly the ticked types the level lists\, in the level\'s spelling even when it spells one in another case\, and drops every other ticked type once\, in its own spelling

```text
the order of kept or dropped differs from the ticked order
```

###### Obligations




##### Covers

P3

```text
In the settings of a Squad ticking Story and Bug on Northwind Jira, a System Admin changes the connection to one whose Squad level lists story only and waits past the autosave delay
```

```text
story is ticked in the level's spelling, Bug is no checkbox, Bug is not mapped on this connection, so it was unticked. A System Admin can add it in Organization. shows, and the Squad is saved on the new connection with story as its only type
```

```text
A connection change in the settings keeps and saves what still applies and says what was unticked
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

keeps Story in the level\'s spelling and says Bug was unticked when the new connection maps only story

```text
the Squad is saved twice, once with Bug still in its types
```

###### Obligations

None.

##### Covers

P3

```text
In the settings of a Squad ticking Story and Bug, a System Admin changes the connection to one that maps nothing to the Squad level and waits past the autosave delay
```

```text
Pick at least one type. shows and the settings are not saved
```

```text
A Squad is never saved without a type on a connector that uses types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

asks for a pick and saves nothing when the new connection maps nothing to the Squad level

```text
the save is blocked but the empty-type reason of the save blockers is missing
```

###### Obligations

None.

##### Covers

P3

```text
In the create wizard a Squad with Story and Bug from the board changes to a connection whose Squad level lists story only, then fills in the query and one state per column
```

```text
Next is enabled
```

```text
With a kept type and the rest filled in the Squad can go on, so a disabled Next means a missing type
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

goes on from Configure once the kept type and everything else is filled in

```text
Next is enabled whatever the types once query and states are filled
```

###### Obligations

None.

##### Covers

P3

```text
In the settings of a Squad ticking Story and Bug, a System Admin changes the connection to one whose mapping answers late, then to one whose Squad level lists story only, and only then the first mapping answers
```

```text
story stays ticked, Bug is no checkbox, the Bug-unticked line stays, and no Pick at least one type. appears
```

```text
A slow answer for a connection no longer chosen never rewrites the Squad's types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

follows the connection chosen last when the mapping of the one chosen before answers late

```text
the late answer is applied to the saved settings but not to what the form shows
```

###### Obligations

None.

##### Covers

P3

```text
In the settings of a Squad ticking Story and Bug, a System Admin changes the connection to one whose Squad level lists story only, and its mapping answers only after the autosave delay
```

```text
No save is made while the mapping loads; once it answers, the Squad is saved on the new connection with story as its only type
```

```text
A connection change never sends the old types to a connection that may refuse them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

saves nothing while the new connection\'s mapping is on its way\, and then saves the kept types

```text
a save made while loading carries no types at all
```

###### Obligations

None.

### S4

##### Covers

P4

```text
A System Admin with Premium opens the Overview first-run set-up; the levels are Squads/Tasks and Portfolios/Features, no Portfolio exists
```

```text
The set-up says: Squads work on Tasks, which roll up into Features of Portfolios., offers Rename in Organization, asks Do you also group Squads into Portfolios? with Yes, Squads and Portfolios and Squads only, you can add the level above later in Organization., and still lists the Add Portfolio step
```

```text
The first admin sees the two levels in their own words and a choice before setting anything up
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

shows a Premium System Admin the two levels in the configured words\, a way to rename them\, and the Teams\-only choice

```text
A sentence in the default words Team and Work Item, or the sentence without the choice
```

###### Obligations

None.

##### Covers

P4

```text
A System Admin on the free tier opens the same set-up
```

```text
The sentence and the question show; Rename in Organization does not
```

```text
A free-tier admin sees the structure but is not offered a rename that needs Premium
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

offers a System Admin on the free tier the sentence and the choice but no rename

```text
Rename shown to every System Admin regardless of license
```

###### Obligations

None.

##### Covers

P4

```text
A Team Admin who is not a System Admin opens the Overview
```

```text
No sentence, no Rename in Organization and no Teams-only question appear
```

```text
Only an admin who can change the structure is asked about it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

shows a Team Admin no sentence\, no rename and no choice

```text
Rename or the choice leaking to a non-admin that happens to see the panel
```

###### Obligations

None.

##### Covers

P4

```text
The System Admin chooses Squads only
```

```text
The level above is removed through the levels service, LevelRemoved is reported, the set-up then says Squads work on Tasks., the question is gone and no Add Portfolio step remains
```

```text
Choosing Teams only really leaves the organization with one level and a shorter set-up
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

removes the level above\, reports it\, and shows the shorter sentence and no Portfolio step when the System Admin chooses Teams only

```text
Hiding the Portfolio step locally without removing the level, or removing it without refreshing the sentence
```

###### Obligations

None.

##### Covers

P4

```text
The System Admin chooses Yes, Squads and Portfolios
```

```text
No write of any kind reaches the levels service (no removal, add, rename or dismissal) and nothing is reported; the two-level sentence and the Add Portfolio step stay
```

```text
Choosing both levels changes nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

changes nothing when the System Admin chooses to have Teams and Portfolios

```text
Yes also removing the level or dropping the Portfolio step
```

###### Obligations

None.

##### Covers

P4

```text
The set-up opens while one Portfolio already exists
```

```text
The two-level sentence shows but neither the question nor the Squads only answer
```

```text
An organization that already uses Portfolios is never asked to drop them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

asks no Teams\-only question once a Portfolio exists

```text
The choice shown whenever level 2 exists, even with a Portfolio
```

###### Obligations

None.

##### Covers

P4

```text
The set-up opens when the organization already has one level
```

```text
Squads work on Tasks. shows, with no question and no Add Portfolio step
```

```text
A Teams-only organization sees the shorter sentence and no Portfolio step
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

shows the shorter sentence and no question while the organization already works with Teams only

```text
The two-level sentence shown for one level
```

###### Obligations

None.

##### Covers

P4

```text
The set-up opens while the levels fail to load, and again while they are still loading
```

```text
The steps show; no sentence, no Rename and no question appear
```

```text
A failed or slow levels read never shows a wrong sentence or an unanswerable choice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

shows the steps without sentence and choice when the levels cannot be loaded

```text
A default-words sentence or the choice shown while levels are unknown (also covered while loading by the next test in the file)
```

###### Obligations

None.

##### Covers

P4

```text
A units ticked types are narrowed to a level list over seeds 1 to 200 and chosen cases
```

```text
Types still listed are kept in the lists spelling and order; only unlisted types are dropped; matching units are unchanged, checked against a reference filter. Already green since the mapping slice; no new test
```

```text
Narrowing never loses a type that is still listed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMappingNarrowingTest\.cs

Narrowing\_keeps\_the\_listed\_types\_in\_the\_lists\_spelling\_and\_order\_and\_drops\_only\_the\_unlisted\_ones

```text
A narrowing that matches case-sensitively, if the seeds never drew it (the chosen cases pin it)
```

###### Obligations


##### Covers

P4

```text
The sentence is asked for two levels (Squads/Tasks and Portfolios/Features) given with the upper level first, for non-default words, and for one level
```

```text
Two levels read: Squads work on Tasks, which roll up into Features of Portfolios., in either order; one level reads: Squads work on Tasks.
```

```text
The set-up names the levels in the organizations own words however the levels arrive
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.test\.ts

reads the same when the upper level arrives first

```text
Words taken from the defaults or from the order received; the one-level sentence still naming a second level
```

###### Obligations




## Expectations

### Rows

#### E2

##### Promises

P1

```text
On a sub-tab, each level shows its item types as chips with '+ Add type'. Adding a type shows '{n} {Teams} on this connection could read it. None reads it until it is ticked.' and no unit reads it afterwards.
```

```text
Oracle sees the message at most; does not see that no unit's selection changed or that the count and configured terminology are right.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
Removing a chip that units read first names the units that stop reading it plus 'To move it to another level, {Teams} must tick it again there.'; cancelling changes nothing; confirming makes those units stop reading it, and a unit left with no type is told it needs a type.
```

```text
Oracle may cover confirm only; does not see cancel leaving state intact or the left-with-none consequence for the user.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
A type on both levels shows a warning on each chip and one line under the rows with the stated wording ('{type} is on both levels. Lighthouse is not meant to be used this way...'), using the user's own terminology; nothing blocks it.
```

```text
Oracle sees text presence; does not see per-chip placement, single line count, or terminology substitution.
```

None.

None.

None.

#### E5

##### Promises

P1

```text
A Linear connection's sub-tab reads 'Linear does not use types; nothing to map.' with no chips or add control.
```

```text
Oracle does not see absence of editing controls on Linear.
```

None.

None.

None.

#### E6

##### Promises

P1

```text
While the mapping loads the tab shows only a spinner; if it cannot load it shows 'Could not load the mapping.' with Try again, never an empty or stale mapping, and Try again recovers.
```

```text
Oracle sees states in isolation; does not see slow-connection transitions, absence of the old/empty mapping, or retry recovery.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
'Copy mapping from…' appears on a non-Linear sub-tab only when another connection of the same tracker kind exists, and only for System Admins; Linear never shows it.
```

```text
Oracle may test one positive case; does not see hidden-when-none, cross-kind exclusion, or non-admin.
```

None.

None.

None.

#### E8

##### Promises

P2

```text
The dialog 'Copy mapping to {connection}' lets the admin pick a source and shows, per level, the resulting types, types removed, units that stop reading a type and units left with no type, before the 'Copy mapping' button.
```

```text
Oracle does not see completeness of the preview or that it precedes any change.
```

None.

None.

None.

#### E9

##### Promises

P2

```text
Confirming Copy replaces the target's mapping on both levels in one go, as removal plus add (units lose removed types, added types are read by none), shows the two-level warning where a type lands on both levels, and leaves the source unchanged.
```

```text
Oracle does not see atomicity across levels, source untouched, or unit side effects after the copy.
```

None.

None.

None.

#### E10

##### Promises

P2

```text
When the copy would change nothing the dialog says 'The mapping is already the same.' and Copy is disabled.
```

```text
Oracle does not see the disabled state or the equal-after-order/case edge.
```

None.

None.

None.

#### E11

##### Promises

P2

```text
The dialog shows a lone spinner while loading; when copying fails it shows 'Could not copy. Try again.', stays open, and the target mapping is unchanged.
```

```text
Oracle does not see dialog staying open or unchanged mapping after failure.
```

None.

None.

None.

#### E12

##### Promises

P3

```text
A Team's or Portfolio's settings and create wizard list the types its connection maps to the unit's level as checkboxes labelled 'From the {Team} level on this connection', with the both-levels warning on such a type; the unit can untick but offers no way to add a type, even for a System Admin.
```

```text
Oracle may check the list; does not see absence of an add path for admins or the warning in both Team and Portfolio forms.
```

None.

None.

None.

#### E13

##### Promises

P3

```text
Load from board ticks the board's types that are mapped and names the others ('{type} is not mapped on this connection. A System Admin can add it in Organization.').
```

```text
Oracle does not see unmapped types being left out of the selection or each one named.
```

None.

None.

None.

#### E14

##### Promises

P3

```text
Changing the connection keeps the types the new one maps on that level, names the dropped ones, and when none is left shows 'Pick at least one type.' with Save disabled.
```

```text
Oracle does not see kept-versus-dropped selection or Save disabled in the empty case.
```

None.

None.

None.

#### E15

##### Promises

P3

```text
The connection field is shown and pickable when several connections exist and hidden when only one exists; Linear units read 'Item types are not used by Linear' with no checkboxes.
```

```text
Oracle does not see hidden-field single-connection case or Linear variant.
```

None.

None.

None.

#### E16

##### Promises

P3

```text
While types load, read-only chips with a spinner show; if they cannot load, 'Could not load the types. Your selection is kept.' shows and the unit's existing selection is unchanged.
```

```text
Oracle does not see selection kept through failure or read-only state during loading.
```

None.

None.

None.

#### E17

##### Promises

P4

```text
First-run set-up shows '{Teams} work on {Work Items}, which roll up into {Features} of {Portfolios}.' in the user's terminology, with 'Rename in Organization' only for System Admins with Premium.
```

```text
Oracle does not see role/licence matrix or terminology substitution.
```

None.

None.

None.

#### E18

##### Promises

P4

```text
While no Portfolio exists, the set-up asks 'Do you also group {Teams} into {Portfolios}?' with 'Yes, {Teams} and {Portfolios}' and '{Teams} only — you can add the level above later in Organization.'; once a Portfolio exists the question is not shown.
```

```text
Oracle does not see disappearance once a Portfolio exists.
```

None.

None.

None.

#### E19

##### Promises

P4

```text
Choosing Teams only removes level 2, leaves out the Portfolio step and shortens the sentence to '{Teams} work on {Work Items}.'; choosing Yes keeps the Portfolio step and full sentence.
```

```text
Oracle does not see level 2 gone from the stored levels or the Yes path unchanged.
```

None.

None.

None.

#### E20

##### Promises

P4

```text
When the levels cannot be loaded, the set-up steps still show, without the sentence and without the choice.
```

```text
Oracle does not see that the flow remains usable on failure.
```

None.

None.

None.

#### E21

##### Promises

P1

```text
Each sub-tab of Connection mapping is named after the connection's name, as on System → Connections, also for a connection that has an address (amended P1; this replaces the naming part of E1).
```

```text
Oracle sees the tab names for one Jira and one Linear connection; it does not see a CSV or ServiceNow connection.
```

None.

None.

None.

#### E22

##### Promises

P1

```text
A System Admin sees a 'Connection mapping' tab in Organization after 'Structure & terms', with one sub-tab per connection; a non-admin never sees it, on any licence.
```

```text
Oracle may check tab presence for one role and licence; does not see ordering, one sub-tab per connection, or non-admin/licence variants.
```

None.

None.

None.

### Waivers

#### E3

```text
The maintainer, 2026-12-02, in the AFK session
```

```text
2026-12-02T18:18:21Z
```

```text
The third and last examination found no observation of cancelling the type-removal dialog; the maintainer chose to waive the gap without a new test.
```

```text
Removing a type, the units-stop-reading list and confirming are observed; cancelling the removal dialog leaving the mapping unchanged is not covered by any test.
```

## Charter

None.

## Examination

### E2

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E3

unmet

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

observation_gap

#### Waiver

```text
The maintainer, 2026-12-02, in the AFK session
```

```text
2026-12-02T18:18:21Z
```

```text
The third and last examination found no observation of cancelling the type-removal dialog; the maintainer chose to waive the gap without a new test.
```

```text
Removing a type, the units-stop-reading list and confirming are observed; cancelling the removal dialog leaving the mapping unchanged is not covered by any test.
```

### E4

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E5

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E6

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E7

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E8

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E9

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E10

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E11

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E12

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E13

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E14

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E15

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E16

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E17

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E18

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E19

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E20

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E21

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```

### E22

met

#### Observations

```text
Probe frontend-tests (ConnectionMapping,Mapping,Overview,ItemType,Team/Portfolio settings+wizards...): 74 files, 1195 passed, 0 failed. Rows seen: tab sub-tabs named after connection even with address; chips per level and both-levels warning; add after saying how many could read it; remove dialog names units, removes for exactly those; Linear nothing to map with no chips/+Add; lone spinner; could not load + Try again; non-admin not offered; Copy dialog preview per level with removed types, stops-reading units, left-with-none; already same disables copy; lone spinner; copy failure keeps dialog open; button hidden for no source/Linear; unit forms: checkboxes, no add path, untick/retick, warning on Initiative/Portfolio both-levels type, Load from board unmapped named, connection change in wizard and settings keeps/drops and requires pick with Save/Next blocked, Linear line, one-connection hides field, read-only chips with spinner while loading, selection kept on failure. Test names cite but do not quote exact texts for many rows; no test named for cancelling the remove dialog; no tab-per-licence variant seen for non-admin beyond one non-admin test.
```

```text
Probe backend-tests Mapping: 833 passed, 0 failed. Includes Linear read/add refusal 400, copy between Linear refused, ChangedMeanwhile refusal, copy request refusals, MappingRemoval publishes fetch-shape-changed event, only Linear uses no item types.
```

```text
Probe frontend-tests Setup,FirstRun,Onboarding,Organization/...: 29 files 170 passed. First-run set-up: Premium admin sees levels in configured words plus rename plus Teams-only choice; free-tier admin sentence and choice no rename; Team Admin none; Teams only removes level above, reports it, shorter sentence, no Portfolio step; Yes changes nothing; no question once Portfolio exists; steps shown without sentence and choice on load failure and while loading. Organization tab offers Structure & terms, Connection mapping, Calendar, Refresh & ordering in that order, opens on Structure & terms.
```
