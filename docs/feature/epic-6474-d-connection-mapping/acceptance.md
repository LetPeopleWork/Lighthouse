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
Sub-tabs letpeoplework.atlassian.net and Linear; no sub-tab Jira Cloud
```

```text
Each connection is found by its address, or by its name when it has none
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

names each connection\'s sub\-tab after the host of its address\, or after its name when it has none

```text
A label of the full URL with scheme and slash would fail; a label of the name for every connection would fail
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin sees a 'Connection mapping' tab in Organization after 'Structure & terms', with one sub-tab per connection named by its address; a non-admin never sees it, on any licence.
```

```text
Oracle may check tab presence for one role and licence; does not see ordering, naming by address, or non-admin/licence variants.
```

None.

None.

None.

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

### Waivers

None.

## Charter

None.

## Examination

None.
