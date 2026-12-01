# Acceptance brief: epic\-6474\-c\-levels\-in\-organization

## Slices

### S1

##### Covers

P1

```text
The application has started and level 1 was renamed Squad, Squads, Task, Tasks; the levels are read as GET levels answers them.
```

```text
Two levels in ordinal order: level 1 Squad, Squads, Task, Tasks; level 2 Portfolio, Portfolios, Feature, Features.
```

```text
Any signed-in user gets the levels in the organization's own words.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

The\_levels\_read\_in\_their\_order\_with\_the\_words\_the\_organisation\_gave\_them

```text
The levels controller is missing or not open to every signed-in user; this read sits below the route.
```

###### Obligations

None.

##### Covers

P1

```text
The levels are read before the start-up step has built them.
```

```text
The read says the levels are not built, not an empty list of levels.
```

```text
The Levels box can show its failure look instead of an organization with no levels.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Before\_the\_levels\_are\_built\_the\_read\_says\_they\_are\_not\_built\_rather\_than\_answering\_no\_levels

```text
The controller maps not built to 200 with no levels instead of 503 levels-not-built.
```

###### Obligations

None.

##### Covers

P1

```text
100 seeded cases: both levels renamed with generated names of letters, digits, spaces and accented letters, and each of the eight Terminology rows left empty or holding another word; the first case leaves all rows empty.
```

```text
Terminology answers every one of the eight structure words exactly as the levels name it, and the levels hold the given names.
```

```text
Every screen shows the words the levels hold, also where the Terminology row is empty.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Terminology\_answers\_each\_structure\_word\_as\_the\_levels\_name\_it

```text
Terminology answers from the level only for rows that hold a value outside the generated domain, such as names longer than 40 characters.
```

###### Obligations




##### Covers

P1

```text
Look up the Organization tab at the address terminology and at its earlier address configuration.
```

```text
The tab is labelled Structure & terms, keeps its address and its test id, and the earlier address still opens it.
```

```text
The person finds levels and terms on one tab named Structure & terms, with every old link still working.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab is the Organization tab that was called Terminology\, at the same address

```text
A second tab named Structure & terms is added while the old Terminology tab stays; the lookup by address would then still find the old one and fail, so it is caught.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels answer level 1 Squad, Squads, Task, Tasks and level 2 Portfolio, Portfolios, Feature, Features, and Terminology holds its default words.
```

```text
Your organization has two levels. One row per level: 1, Squad · Squads, Task · Tasks, Where the work is done; 2, Portfolio · Portfolios, Feature · Features, Groups the level below. No Team · Teams, no types column; the box sits above the Terminology list.
```

```text
The person sees the structure Lighthouse holds in their own words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab shows the two levels in the words the levels hold\, above the Terminology list

```text
Rows listed with level 2 first; the order of rows is not promised, so it is accepted.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels never answer.
```

```text
A spinner shows, the box is dimmed, no unit or item names and no failure message show.
```

```text
On a slow connection the person sees the box loading, never seeded or stale names as if loaded.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab dims the Levels box under a spinner and shows no names while the levels are on their way

```text
The dimmed element is another element on the tab rather than the Levels box; the check finds any element at the loading opacity.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels fail once, then press Try again, after which they answer the two levels.
```

```text
Could not load the levels. with a Try again button and no names or two-levels sentence; after Try again the two levels show and the failure message is gone, the levels having been asked twice.
```

```text
A failed load never looks like an organization without levels, and Try again recovers.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab says the levels could not be loaded\, never no levels\, and Try again loads them

```text
Try again reloads the whole page instead of asking the levels again; the second ask is still counted.
```

###### Obligations

None.

##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
New types of the slice stay in their Organisation set-up layers.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
A type placed in a namespace the rule does not scan.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
Any domain event lives in the contracts of the context that publishes it.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

DomainEventsLiveWithTheirPublisherArchUnitTest

```text
An event declared outside any module namespace the rule scans.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
No repository or database context is reached outside the module adapters.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

RepositoryLeakRatchetArchUnitTest

```text
A database context reached through a type the ratchet already allows.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
Usage events stay name-only and go through the usage-data seam.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

UsageDataPayloadPurityTest

```text
A usage event sent by a path the purity test does not scan.
```

###### Obligations


##### Covers

P1

```text
After the application has started, a signed-in viewer who is no admin asks GET levels under the latest and the v1 API.
```

```text
200 with a JSON list of two levels in ordinal order, keys Team and Portfolio, each carrying level, ordinal, unitSingular, unitPlural, itemSingular and itemPlural, named Team · Teams / Work Item · Work Items and Portfolio · Portfolios / Feature · Features.
```

```text
Any signed-in user, not only an admin, can read the levels the box shows.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_reads\_the\_two\_levels\_in\_their\_order

```text
The route answers the seeded words while a renamed level holds others; the renamed words are pinned one layer below, at the read the route translates.
```

###### Obligations

None.

##### Covers

P1

```text
A signed-out caller asks GET levels.
```

```text
401 or 403; the levels are not given out.
```

```text
Only signed-in users read the organization's structure.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_signed\_out\_caller\_is\_turned\_away

```text
The route answers 403 instead of 401; either is accepted as a refusal.
```

###### Obligations

None.

##### Covers

P1

```text
A signed-in viewer asks GET levels before the start-up step has built the levels.
```

```text
503 with the problem code levels-not-built, never 200 with an empty list.
```

```text
Before the upgrade has built the levels, the Levels box shows its failure look instead of an organization without levels.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Before\_the\_levels\_are\_built\_the\_read\_is\_answered\_503\_levels\_not\_built

```text
The problem message does not say that the start-up step builds the levels; only the status and code are pinned.
```

###### Obligations

None.

##### Covers

P1

```text
An installation whose eight Terminology words were never changed, with their rows empty, is upgraded and Terminology is read.
```

```text
Each of the eight words answers an empty value with its default, as before the upgrade, on SQLite and Postgres.
```

```text
A word nobody changed keeps showing its default, as it did before the upgrade.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

The\_eight\_words\_of\_Terminology\_read\_the\_same\_after\_the\_upgrade

```text
A word equal to its default answered as its default text instead of empty, if screens read both alike; the test compares value and default.
```

###### Obligations


### S2

##### Covers

P2

```text
After an upgrade where the Jira Team Roadmap Crew reads no item types and the Jira connection lists Epic for Teams and for Portfolios, an admin reads the upgrade notes
```

```text
One line for the Team Roadmap Crew on letpeoplework.atlassian.net and one line for Epic on letpeoplework.atlassian.net; nothing for the Azure DevOps connection, whose Teams do not read Epic
```

```text
The admin learns which unit is not refreshed and which type sits on both levels
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

An\_admin\_learns\_which\_unit\_reads\_no\_types\_and\_which\_type\_a\_connection\_lists\_on\_both\_levels

```text
Lines carry a wrong order inside one connection; a third connection's lines are not present in this example (the property covers that)
```

###### Obligations

None.

##### Covers

P2

```text
The admin dismisses Epic on the Jira connection, spelled epic, and the notes are read again in a new request
```

```text
The dismissal is done; the Epic line is gone and the Roadmap Crew line stays
```

```text
A dismissed type line is gone for every admin; a unit that reads no types cannot be hidden by it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

A\_type\_line\_dismissed\_in\_another\_case\_is\_gone\_for\_every\_admin\_and\_the\_unit\_that\_reads\_no\_types\_stays

```text
A dismissal stored per user would also pass, since the port takes no user; the read in a fresh request is the only guard
```

###### Obligations



##### Covers

P2

```text
The admin ticks the type Bug on Roadmap Crew through the unit settings
```

```text
The save goes through and the Roadmap Crew line leaves the notes; the Epic line stays
```

```text
A unit's line leaves by itself once it reads a type
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

A\_unit\_that\_reads\_no\_types\_leaves\_the\_notes\_once\_a\_type\_is\_ticked\_on\_it

```text
Lines derived from the unit's type list instead of its mark would pass here too
```

###### Obligations

None.

##### Covers

P2

```text
The admin dismisses Epic on the Azure DevOps connection, where only the Portfolio level lists it
```

```text
Refused as not found; no dismissal stored; both lines unchanged
```

```text
Only a line that exists can be dismissed; nothing is hidden in advance
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

A\_type\_that\_is\_not\_on\_both\_levels\_of\_the\_connection\_cannot\_be\_dismissed\_and\_nothing\_is\_stored

```text
A refusal with another outcome name than not found fails; a stored-then-ignored row is caught by the count
```

###### Obligations

None.

##### Covers

P2

```text
The admin dismisses Epic on the Jira connection twice: Epic then Epic, and Epic then EPIC
```

```text
Both dismissals done; exactly one dismissal stored
```

```text
Clicking Dismiss twice, or two admins at once, gives no error and one dismissal
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

Dismissing\_a\_type\_line\_twice\_is\_the\_same\_as\_dismissing\_it\_once

```text
An implementation that refuses the second with an error would fail; one that stores two rows would fail
```

###### Obligations




##### Covers

P2

```text
200 seeded installations: up to 3 connections, each listing 0 to 4 types per level in random case, up to 5 Teams or Portfolios with a random reads-no-types mark, and random dismissals in random case; the notes are read
```

```text
The unit lines are exactly the marked units ordered by connection and name; the type lines are each connection's types on both levels, ignoring case, in the Team level's spelling, minus the pairs dismissed on that connection, ordered by connection; each dismissal is done exactly when its pair is on both levels, otherwise refused as not found
```

```text
The notes never miss a line, never show a dismissed one, and a dismissal on one connection hides nothing on another
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

The\_notes\_name\_exactly\_the\_undismissed\_types\_on\_both\_levels\_and\_the\_units\_that\_read\_no\_types

```text
The order of type lines within one connection is not pinned (the comparer for mixed-case type names is undeclared)
```

###### Obligations



##### Covers

P2

```text
A System Admin opens Structure & terms; the notes hold Roadmap Crew on letpeoplework.atlassian.net and Epic on both levels there
```

```text
A box After the upgrade above the Levels box with: Roadmap Crew (letpeoplework.atlassian.net) reads no Work Item types and is not refreshed until one is ticked. with a control to its settings and no Dismiss; the Epic sentence with Dismiss; the control opens that Team's settings
```

```text
The admin sees what needs action and reaches the unit to fix it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade shows a System Admin a unit that reads no types with the way to its settings\, and a type on both levels with Dismiss\, above the Levels box

```text
The control may be a button or a link; its label is not pinned (undeclared)
```

###### Obligations

None.

##### Covers

P2

```text
The organisation calls Work Items Ticket, Features Initiative, Teams Squads and Portfolios Tribes; a System Admin opens the tab
```

```text
Both sentences say Ticket, Initiative, Squads and Tribes
```

```text
The notes speak the organisation's words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade says both lines in the organisation\'s own words for Teams\, Portfolios\, Work Items and Features

```text
Singular forms Team and Portfolio are not in the copy, so they are not checked
```

###### Obligations

None.

##### Covers

P2

```text
The System Admin clicks Dismiss on the Epic line
```

```text
The service is asked to dismiss Epic on connection 3; the Epic line leaves; the Roadmap Crew line stays
```

```text
One click hides the type line
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade hides a type line once the System Admin dismisses it\, and keeps the unit that still reads no types

```text
Hiding by refetch or by local removal both pass
```

###### Obligations

None.

##### Covers

P2

```text
The System Admin clicks Dismiss and the dismissal fails
```

```text
Could not save. Try again. shows and the Epic line stays
```

```text
A failed dismissal is never mistaken for a done one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade keeps a type line and says the dismissal could not be saved when it fails

```text
Where the message sits relative to the line is not pinned
```

###### Obligations

None.

##### Covers

P2

```text
The notes answer no lines
```

```text
No After the upgrade box
```

```text
No empty box
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade shows no box when the upgrade left nothing to say

```text
Passes before the box exists; it guards a later empty box
```

###### Obligations

None.

##### Covers

P2

```text
The notes never answer
```

```text
No box and no failure line while the notes load
```

```text
No empty box while loading
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade shows no box while the upgrade notes are on their way

```text
Passes before the box exists; it guards an empty box or spinner while loading
```

###### Obligations

None.

##### Covers

P2

```text
The permissions never answer while the notes hold both lines
```

```text
No box
```

```text
A user whose role is not known yet is never shown the notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade shows no box while the permissions are on their way\, even when the notes have lines

```text
Passes before the box exists; it guards the permissive fallback of the permissions
```

###### Obligations

None.

##### Covers

P2

```text
The notes fail once, then the admin clicks Try again
```

```text
Could not load the upgrade notes. with Try again; after it, both lines and no failure line
```

```text
A failed load says so and can be retried
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade says the upgrade notes could not be loaded\, and Try again loads them

```text
Whether the heading shows with the failure line is not pinned
```

###### Obligations

None.

##### Covers

P2

```text
A Team Admin who is no System Admin opens the tab; the notes hold both lines
```

```text
No box, no failure line
```

```text
Other users never see the notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Structure \& terms tab after the upgrade never shows the box to a user who is no System Admin

```text
Passes before the box exists; it guards a box shown to everybody
```

###### Obligations

None.

##### Covers

P2

```text
Level 2 is removed while a type sits on both levels of a connection
```

```text
No type line while level 2 is removed
```

```text
After removing level 2 the box does not talk about a level that is gone
```

##### Disposition

NotTested

```text
Level 2 cannot be removed before the remove operation exists
```

S4 oracle \(remove and add back level 2\)

##### Covers

P2

```text
A signed-in user who is no System Admin asks the browser route for the upgrade notes
```

```text
403
```

```text
Other users never get the notes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

A\_user\_who\_is\_no\_System\_Admin\_cannot\_read\_the\_upgrade\_notes

```text
Already passes: the guard came with the signature step; a 401 would fail it
```

###### Obligations

None.

##### Covers

P2

```text
A signed-in user who is no System Admin posts a dismissal of Epic on the Jira connection
```

```text
403
```

```text
Only a System Admin hides a line for everybody
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

A\_user\_who\_is\_no\_System\_Admin\_cannot\_dismiss\_a\_type\_line

```text
Already passes: the guard came with the signature step
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin reads the upgrade notes over the route; Roadmap Crew reads no types and Epic is on both levels of the Jira connection
```

```text
200 with needsItemTypes and typesOnBothLevels; one unit line with unitKind, unitId, unitName, connectionName, unitKind Team; one type line with connectionId, connectionName, type
```

```text
The box gets the names it reads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

A\_System\_Admin\_reads\_the\_notes\_with\_the\_names\_the\_box\_reads

```text
Extra fields are allowed; values other than the unit line's kind, name and connection are not pinned here (the port tests pin them)
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin posts a dismissal of epic on the Jira connection, where Epic is on both levels
```

```text
204
```

```text
The box hides the line on success
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

A\_System\_Admin\_dismissing\_a\_type\_line\_that\_is\_shown\_is\_answered\_no\_content

```text
A 204 that stores nothing passes here; the port tests catch it
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin posts a dismissal of Story on the Jira connection, listed only for Teams
```

```text
400 with code upgrade-note-not-found
```

```text
A dismissal of a line that does not exist is refused with a code the browser can tell apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

A\_System\_Admin\_dismissing\_a\_type\_that\_is\_not\_on\_both\_levels\_is\_refused\_with\_upgrade\_note\_not\_found

```text
Already passes: the mapping to 400 came with the signature step; message wording is not pinned
```

###### Obligations

None.

### S3

##### Covers

P3

```text
A System Admin renames level 1 from Team, Teams, Work Item, Work Items to Squad, Squads, Task, Tasks.
```

```text
The rename is done; the levels answer Squad, Squads, Task, Tasks for level 1 and level 2 unchanged; Terminology shows the same four words; the four Terminology rows of level 1 hold them; level 1 is announced as renamed exactly once.
```

```text
Every screen, and a previous release rolled back to, shows Squad and Task; a rename is counted once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

An\_admin\_renames\_level\_one\_and\_the\_levels\_and\_Terminology\_answer\_the\_new\_words

```text
The announcement is published before the save, so a lost save is still announced; the overtaken-rename row catches that.
```

###### Obligations


##### Covers

P3

```text
A System Admin renames level 1 leaving each of the 15 combinations of the four names empty or spaces only.
```

```text
Each rename is refused naming exactly the empty or blank fields; the levels and Terminology are unchanged; nothing is announced.
```

```text
An admin who leaves a name empty is told which names are missing and nothing changes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

A\_rename\_with\_a\_field\_left\_empty\_is\_refused\_naming\_every\_empty\_field\_and\_nothing\_changes

```text
The Terminology rows of the level are written before the refusal while the answered words stay from the level; rows are not read on a refusal.
```

###### Obligations




##### Covers

P3

```text
A System Admin renames a level Epic, which Lighthouse does not hold.
```

```text
The rename is refused as not found; levels and Terminology are unchanged; nothing is announced.
```

```text
A rename of a level that is gone says so instead of looking saved.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

A\_rename\_of\_a\_level\_that\_does\_not\_exist\_is\_refused\_and\_nothing\_changes

```text
Rows of an unknown level written somewhere invisible to Terminology.
```

###### Obligations


##### Covers

P3

```text
A System Admin renames level 1 to Squad while another admin renames it to Crew between the first admin's read and save.
```

```text
The rename is refused as changed meanwhile; level 1 keeps Crew, Crews, Job, Jobs; nothing is announced.
```

```text
Two admins renaming at once never overwrite each other silently; the second sees the new state.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

A\_rename\_that\_another\_admin\_overtook\_is\_refused\_and\_keeps\_the\_other\_admins\_words

```text
A compare-and-set that fails but leaves the overtaken Terminology rows written; Terminology answers from the level so rows are not observed.
```

###### Obligations


##### Covers

P3

```text
For 100 seeded cases, a System Admin renames level 1 or 2 to four names drawn from letters, digits, punctuation, accents and spaces, some padded with spaces, some equal to the defaults or differing only in case, with the level's rows empty or holding other words before.
```

```text
Each rename is done; the levels answer the four names trimmed; Terminology shows the four names trimmed for that level's keys; the other level is unchanged; the level is announced once.
```

```text
Whatever names an admin types, every screen shows exactly those names, and the other level keeps its own.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

Any\_four\_names\_are\_answered\_trimmed\_by\_the\_levels\_and\_by\_Terminology\_and\_the\_other\_level\_keeps\_its\_words

```text
Names trimmed on the level but stored untrimmed in the Terminology rows, which Terminology does not answer while the level exists.
```

###### Obligations



##### Covers

P3

```text
Terminology is changed with team set to Squad and cycleTime set to Lead Time.
```

```text
The change is refused naming exactly team; no Terminology row changes, cycleTime included.
```

```text
A structure word cannot be changed in Terminology, and the refusal does not half-save the other words.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

A\_Terminology\_change\_holding\_a\_word\_that\_names\_a\_level\_is\_refused\_whole

```text
A refusal that names the keys in another order or casing than sent.
```

###### Obligations


##### Covers

P3

```text
For 100 seeded cases, Terminology is changed with 1 to 10 of its keys and random values: only structure keys, only other keys, and mixes.
```

```text
A change holding a structure key is refused naming every structure key in it and saves nothing; any other change is saved, changing exactly the given keys.
```

```text
Terminology changes are saved whole or not at all, and a refusal names every word to drop.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

A\_Terminology\_change\_is\_saved\_whole\_or\_refused\_whole\_naming\_every\_word\_that\_names\_a\_level

```text
Values saved after trimming or normalising, for values that have no surrounding spaces.
```

###### Obligations



##### Covers

P3

```text
On the wire, a System Admin with Premium sends PUT terminology with team and cycleTime.
```

```text
400 with code terminology-key-on-level, naming team and PUT api/latest/levels/{level}/names; cycleTime is not saved.
```

```text
A client script changing a structure word learns to rename the level instead.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

Changing\_a\_word\_that\_names\_a\_level\_through\_Terminology\_is\_refused\_pointing\_to\_the\_level\_rename

```text
A body naming team only in its message text and not as a listed key.
```

###### Obligations


##### Covers

P3

```text
On the wire, a System Admin with Premium sends PUT levels/Team/names with Squad, Squads, Task, Tasks, then reads GET terminology/all.
```

```text
204; Terminology answers team as Squad with namesALevel true, and cycleTime with namesALevel false.
```

```text
A client renames a level and reads the new word back, and can tell which words name a level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

A\_System\_Admin\_with\_Premium\_renames\_a\_level\_and\_Terminology\_then\_reads\_the\_new\_word

```text
namesALevel set on structure keys but omitted rather than false on others; the cycleTime assertion catches the omission.
```

###### Obligations


##### Covers

P3

```text
On the wire, renames with an empty item plural, of level Epic, and overtaken by another admin.
```

```text
400 level-name-missing naming itemPlural; 404 level-not-found; 409 level-changed-meanwhile.
```

```text
A client tells a missing name, an unknown level and a concurrent change apart by their codes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

A\_rename\_with\_an\_empty\_name\_is\_refused\_with\_level\_name\_missing\_naming\_the\_field\; A\_rename\_of\_a\_level\_that\_does\_not\_exist\_is\_refused\_with\_level\_not\_found\; A\_rename\_another\_admin\_overtook\_is\_refused\_with\_level\_changed\_meanwhile

```text
Only the first empty field named when several are empty; the port row on every combination catches that.
```

###### Obligations


##### Covers

P3

```text
On the wire, a viewer, and a System Admin without Premium, send PUT levels/Team/names.
```

```text
Both are answered 403.
```

```text
Only a System Admin with Premium renames a level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

A\_user\_who\_is\_no\_System\_Admin\_cannot\_rename\_a\_level\; A\_System\_Admin\_without\_Premium\_cannot\_rename\_a\_level

```text
A 403 that saved the rename anyway; no read follows the refusal.
```

###### Obligations


##### Covers

P3

```text
A Premium System Admin opens Rename level 1 from the Levels box, clears Work Items and sets Teams to spaces.
```

```text
The dialog opens titled Rename level 1 with Team, Teams, Work Item, Work Items; both fields show Needs a name; Save is disabled; nothing is sent.
```

```text
An admin cannot save a level with a missing name and sees which field needs one.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

opens with the level\'s names and refuses to save while a name is empty or blank

```text
Needs a name shown before the field is touched.
```

###### Obligations


##### Covers

P3

```text
A Premium System Admin renames level 1 to Squad, Squads, Task, Tasks and saves.
```

```text
The rename is sent once for Team with the four names; the dialog closes; LevelRenamed is reported once; another screen reads Squad for the Team word; the Levels box shows Squad · Squads.
```

```text
After saving, every screen shows the new words and the rename is counted once.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

saves the new names once\, closes\, counts the rename and every screen reads the new words

```text
Usage reported before the save answered; the failed-save row catches that.
```

###### Obligations


##### Covers

P3

```text
A Premium System Admin saves a rename and the save fails.
```

```text
Save is disabled while saving; then the dialog stays open with Could not save. Try again., keeps the typed names, Save is enabled again, nothing is reported.
```

```text
A failed save loses nothing the admin typed and says to try again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

keeps the dialog and what was typed when the save fails\, and disables Save while it saves

```text
A dialog that closes and reopens with the typed names.
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin without Premium opens Structure & terms and points at Edit of level 1.
```

```text
Edit is disabled and its tooltip reads This feature requires a premium license.
```

```text
A free-tier admin sees why renaming is not available.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

disables Edit without Premium and explains it with the Premium explanation

```text
A different extra sentence after the shared Premium explanation.
```

###### Obligations

None.

##### Covers

P3

```text
A Team admin who is no System Admin opens Structure & terms.
```

```text
Once the levels, Terminology and permissions have arrived, level 1's row offers no Edit.
```

```text
Only System Admins are offered renaming.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

shows no Edit to someone who is no System Admin

```text
An Edit shown elsewhere than in the level's row.
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin opens Structure & terms where Terminology marks the eight structure words as naming a level.
```

```text
The Terminology list offers Cycle Time and none of Team, Teams, Work Item, Work Items, Portfolio, Portfolios, Feature, Features.
```

```text
Structure words are renamed in one place, the Levels box.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

leaves the words that name a level out of the Terminology list

```text
A list that hides the eight words by a copy of their keys rather than by namesALevel; both pass here.
```

###### Obligations


### S4

##### Covers

P4

```text
A System Admin removes level 2 while it still holds 2, then 1, of the organisation's Initiatives.
```

```text
The removal is refused naming the count and the word Initiatives; both levels stay, the levels read counts 5 Squads and the Initiatives left; nothing is announced as removed.
```

```text
An admin learns how many Initiatives to delete first, and nothing changes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Level\_two\_cannot\_be\_removed\_while\_it\_holds\_Portfolios\_and\_nothing\_changes

```text
The refusal counts the units of level 1 instead of level 2; the two counts differ (5 against 2 or 1).
```

###### Obligations


##### Covers

P4

```text
A System Admin removes level 2 after both Initiatives were deleted.
```

```text
The removal is done; the levels read answers level 1 only (Squads, 5 units); level 2 is announced as removed exactly once; Terminology still answers all eight structure words, Squad and Squads for level 1.
```

```text
Lighthouse holds the Teams only, and every screen keeps its words.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

An\_admin\_removes\_the\_empty\_level\_two\_and\_Lighthouse\_holds\_Teams\_only

```text
The removal is announced before the save; the overtaken-removal rows catch an announcement of a lost save.
```

###### Obligations

None.

##### Covers

P4

```text
A System Admin removes level 2 a second time after it is gone.
```

```text
Refused as not found; level 1 only; still one announcement.
```

```text
A removal of a level that is gone says so instead of looking saved.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Removing\_level\_two\_again\_once\_it\_is\_gone\_is\_refused\_as\_not\_found

```text
Any refusal other than not found would fail; none known.
```

###### Obligations


##### Covers

P4

```text
Someone creates a Portfolio while level 2 is removed.
```

```text
The create is refused as level removed; no Portfolio is stored; no unit is announced as created; the levels stay level 1 only.
```

```text
Nobody can create a Portfolio while the organisation works with Teams only.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Creating\_a\_Portfolio\_while\_level\_two\_is\_removed\_is\_refused\_and\_stores\_nothing

```text
The Portfolio is inserted and then deleted again; the stored count is read after the request so a transient row is not seen.
```

###### Obligations

None.

##### Covers

P4

```text
The Payments Squad is refreshed, then level 2 is removed, and in a second case removed and added back.
```

```text
Payments shows the same daily throughput over 30 days, total Work Item Age, Work Item Age and cycle time percentiles and When forecast for 10 items (50/70/85/95) before and after.
```

```text
Teams keep their throughput, flow metrics and forecasts through removal and add-back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_Teams\_numbers\_stay\_the\_same\_through\_removal\_and\_add\_back

```text
A change to a metric not read here (a process behaviour chart) would pass; the forecast and the throughput it reads are covered.
```

###### Obligations


##### Covers

P4

```text
On an empty install, level 2 is removed and added back: with default words, after a rename to Program/Programs/Initiative/Initiatives, and after level 1 was renamed Squad/Squads/Task/Tasks.
```

```text
Add back is done; the levels read answers level 1 as it was and level 2 as Portfolio, Portfolios, Feature, Features with 0 units; Terminology shows the seeded words for the four keys; the four rows of level 2 hold the empty default; one removal announced and nothing for the add-back.
```

```text
Level 2 comes back with the seeded words whatever it was called before, and the leaf keeps its words.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Adding\_level\_two\_back\_brings\_the\_seeded\_words\_whatever\_it\_was\_called\_before

```text
Seeded words taken from a hard-coded list instead of the rows' default; equal on every install the seeder wrote.
```

###### Obligations




##### Covers

P4

```text
A System Admin adds a level above the Teams while level 2 exists.
```

```text
Refused as already there; the levels are unchanged (Initiatives keep their name).
```

```text
Lighthouse never holds a third level or overwrites level 2.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Adding\_level\_two\_while\_it\_is\_there\_is\_refused\_and\_nothing\_changes

```text
None known.
```

###### Obligations


##### Covers

P4

```text
A removal of the empty level 2 is overtaken by another admin renaming level 1 between its read and its save.
```

```text
Refused as changed meanwhile; both levels stay; nothing announced as removed.
```

```text
An admin who decided on an old structure sees the new one before anything goes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_removal\_another\_admin\_overtook\_is\_refused\_and\_level\_two\_stays

```text
None known; a save without compare-and-set removes the level.
```

###### Obligations

None.

##### Covers

P4

```text
A removal of the empty level 2 is overtaken by someone creating a Portfolio between its read and its save.
```

```text
Refused, by count or as changed meanwhile; the new Portfolio is stored and level 2 stays; nothing announced.
```

```text
No Portfolio is ever left without its level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_removal\_overtaken\_by\_a\_Portfolio\_create\_is\_refused\_and\_the\_new\_Portfolio\_keeps\_its\_level

```text
Counting the units after the read catches the race without compare-and-set; the Quint model covers the interleaving where the count is read first.
```

###### Obligations


##### Covers

P4

```text
A Portfolio create is overtaken once, then twice, by a rename of level 1 between its read and its save.
```

```text
The create is saved and the Portfolio is stored once (3 Portfolios with the 2 of the install).
```

```text
Creating a Portfolio succeeds even when an admin renames a level at the same moment.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_Portfolio\_create\_overtaken\_by\_a\_rename\_is\_tried\_again\_and\_stored\_once

```text
A create that never compares and sets saves too; the three-times row and the removal-race row catch it.
```

###### Obligations

None.

##### Covers

P4

```text
A Portfolio create is overtaken three times by a rename of level 1.
```

```text
Refused as changed meanwhile; no Portfolio added (2 stored).
```

```text
A create that cannot get a quiet moment gives up cleanly instead of storing half.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_Portfolio\_create\_overtaken\_three\_times\_is\_refused\_and\_stores\_nothing

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
A Portfolio create is overtaken by the removal of the empty level 2 between its read and its save.
```

```text
Refused as level removed; no Portfolio stored; levels read level 1 only.
```

```text
No Portfolio is ever created on a level that is gone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_Portfolio\_create\_overtaken\_by\_the\_removal\_of\_level\_two\_is\_refused\_and\_stores\_nothing

```text
None known.
```

###### Obligations


##### Covers

P4

```text
Jira lists Epic and Initiative on both levels with Initiative dismissed; level 2 is removed.
```

```text
The upgrade notes list no type line.
```

```text
After removing level 2 the box does not talk about a level that is gone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Type\_lines\_leave\_the\_upgrade\_notes\_while\_level\_two\_is\_removed

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
Same mapping and dismissal; level 2 removed, then added back.
```

```text
The upgrade notes list Epic on the Jira connection only.
```

```text
Adding level 2 back brings back the undismissed type lines and keeps a dismissal.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

The\_undismissed\_type\_lines\_come\_back\_when\_level\_two\_is\_added\_back

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
Level 2 is removed, a previous release stores a Portfolio, and Lighthouse starts again.
```

```text
The levels read answers level 2 back as Portfolio, Portfolios, Feature, Features with 1 unit.
```

```text
After a rollback and upgrade no Portfolio is ever without its level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

A\_start\_that\_finds\_Portfolios\_without\_level\_two\_adds\_it\_back\_with\_the\_seeded\_words

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
On the free tier a System Admin sends DELETE levels/Portfolio with 2 Portfolios stored.
```

```text
409 code level-holds-units, detail Delete the 2 Portfolios first to remove this level.; both levels stay.
```

```text
A client sees the refusal and how many units are left, in the organisation's word.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Removing\_level\_two\_while\_it\_holds\_Portfolios\_is\_refused\_with\_level\_holds\_units\_naming\_how\_many

```text
None known.
```

###### Obligations


##### Covers

P4

```text
On the free tier a System Admin sends DELETE levels/Portfolio with no Portfolio.
```

```text
204; GET levels lists Team only with unitCount 0.
```

```text
A client removes level 2 on any licence and reads the unit count.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_System\_Admin\_on\_the\_free\_tier\_removes\_the\_empty\_level\_two\_and\_the\_levels\_read\_lists\_the\_Teams\_only

```text
None known.
```

###### Obligations


##### Covers

P4

```text
DELETE levels/Portfolio once level 2 is gone.
```

```text
404 code level-not-found, detail There is no level above Teams to remove.
```

```text
A client learns the level is gone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Removing\_level\_two\_once\_it\_is\_gone\_is\_refused\_with\_level\_not\_found

```text
A removal answering 404 while level 2 exists; the 204 row catches it.
```

###### Obligations


##### Covers

P4

```text
DELETE levels/Team.
```

```text
400 code leaf-level-cannot-be-removed, detail The level where the work is done cannot be removed.; both levels stay.
```

```text
The level where the work is done can never be removed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Removing\_the\_Team\_level\_is\_refused\_with\_leaf\_level\_cannot\_be\_removed

```text
None known.
```

###### Obligations


##### Covers

P4

```text
POST portfolios with a valid Portfolio while level 2 is removed.
```

```text
409 code level-removed, detail There is no Portfolio level. A System Admin adds it back in Organization, Structure & terms.; no Portfolio stored.
```

```text
A client sees the refused create and where to add the level back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Creating\_a\_Portfolio\_while\_level\_two\_is\_removed\_is\_refused\_with\_level\_removed

```text
None known.
```

###### Obligations


##### Covers

P4

```text
On the free tier a System Admin sends POST levels with level 2 removed.
```

```text
201 with Portfolio 2 Portfolio, Portfolios, Feature, Features; GET levels lists both.
```

```text
A client adds level 2 back on any licence.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_System\_Admin\_on\_the\_free\_tier\_adds\_level\_two\_back\_and\_gets\_it\_in\_its\_seeded\_words

```text
None known.
```

###### Obligations


##### Covers

P4

```text
POST levels while level 2 exists.
```

```text
409 code level-exists, detail The level above Teams exists already.
```

```text
A client cannot add a third level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Adding\_level\_two\_while\_it\_is\_there\_is\_refused\_with\_level\_exists

```text
None known.
```

###### Obligations


##### Covers

P4

```text
A viewer sends DELETE levels/Portfolio and POST levels.
```

```text
Both 403; levels unchanged.
```

```text
Only a System Admin shapes the structure.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_user\_who\_is\_no\_System\_Admin\_can\_neither\_remove\_nor\_add\_a\_level

```text
None known.
```

###### Obligations


##### Covers

P4

```text
A free-tier System Admin opens the Levels box where level 2 holds 2 Portfolios and points at its Remove.
```

```text
Remove is shown on level 2 only and disabled; its tooltip reads Delete the 2 Portfolios first to remove this level.
```

```text
An admin on any licence sees why level 2 cannot be removed yet.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

disables Remove on a level holding Portfolios and says how many to delete first\, on the free tier too

```text
The reason shown inline instead of in the tooltip; the test finds the text either way.
```

###### Obligations

None.

##### Covers

P4

```text
With level 2 empty, the admin clicks Remove, then Cancel.
```

```text
The dialog asks Remove the Portfolio level? Lighthouse then shows Teams only.; on Cancel it closes, nothing is called or reported, level 2 still shows.
```

```text
Cancelling changes nothing.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

asks before removing an empty level and changes nothing when the admin cancels

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
With level 2 empty, the admin clicks Remove and confirms.
```

```text
The removal is called once, LevelRemoved is reported, and the box shows Your organization has one level. without level 2.
```

```text
The admin sees Teams only right after confirming; the removal is counted.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

removes the empty level once confirmed\, reports it\, and then shows one level

```text
Reporting before the 204; the failed-removal row asserts no report.
```

###### Obligations

None.

##### Covers

P4

```text
The admin confirms a removal that fails.
```

```text
The confirmation stays open with Could not save. Try again.; nothing is reported.
```

```text
A failed removal is visible and can be tried again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

keeps the confirmation open with Could not save\. Try again\. when the removal fails

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
A free-tier System Admin opens the box with one level and clicks + Add a level above Teams.
```

```text
The box reads Your organization has one level. with level 1; the add-back is called once; nothing is reported.
```

```text
An admin on any licence brings level 2 back from the box.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

shows level 1 only with one level and adds the level above back\, without reporting usage

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
A viewer opens the box with one level.
```

```text
No Add a level above and no Remove.
```

```text
Only a System Admin shapes the structure.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

offers a viewer neither Remove nor Add a level above

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
The header renders once the levels say there is one level.
```

```text
No Features link.
```

```text
With Teams only, no screen offers Features.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

offers no Features link once the levels say there is one level

```text
Hiding the link during loading as well; the loading rows catch it.
```

###### Obligations

None.

##### Covers

P4

```text
The header renders while the levels are on their way.
```

```text
The Features link shows as today.
```

```text
An installation with two levels never flashes a Teams-only header.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

keeps the Features link while the levels are on their way

```text
A header that never reads the levels; the call to the levels read is asserted.
```

###### Obligations

None.

##### Covers

P4

```text
The Overview of an install with one Team and no Portfolio renders once the levels say there is one level.
```

```text
No Portfolios heading and no Add Portfolio; Add Team shows.
```

```text
With Teams only, the Overview offers no Portfolios.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

shows no Portfolios and no Add Portfolio once the levels say there is one level

```text
Hiding them during loading as well; the loading rows catch it.
```

###### Obligations

None.

##### Covers

P4

```text
The Overview with one Team and no Portfolio renders while the levels are on their way.
```

```text
Portfolios and Add Portfolio show as today.
```

```text
A two-level install never flashes a Teams-only Overview.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

keeps Portfolios and Add Portfolio while the levels are on their way

```text
An Overview that never reads the levels; the call to the levels read is asserted.
```

###### Obligations

None.

##### Covers

P4

```text
On an empty install level 2 is removed, added back, and removed again.
```

```text
The second removal is done; the levels read answers level 1 only; level 2 is announced as removed twice, once per removal.
```

```text
An organisation can go back to Teams only after adding level 2 back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Level\_two\_added\_back\_can\_be\_removed\_again

```text
None known.
```

###### Obligations


##### Covers

P4

```text
The header renders when the levels read fails; the test waits until the shared levels read is in error.
```

```text
The Features link still shows.
```

```text
A failed levels read hides nothing from the header.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

keeps the Features link when the levels could not be read

```text
None known; a probe that hides the link on a failed read went red.
```

###### Obligations

None.

##### Covers

P4

```text
The Overview renders when the levels read fails; the test waits until the shared levels read is in error.
```

```text
Portfolios and Add Portfolio still show.
```

```text
A failed levels read hides nothing from the Overview.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

keeps Portfolios and Add Portfolio when the levels could not be read

```text
None known; a probe that hides them on a failed read went red.
```

###### Obligations

None.

##### Covers

P4

```text
With one level, a System Admin clicks + Add a level above Teams and the add fails.
```

```text
Could not save. Try again. shows; + Add a level above Teams is still offered and enabled.
```

```text
A failed add-back is visible and can be tried again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

shows Could not save\. Try again\. under the box and keeps Add when adding the level above fails

```text
The message shown in a dialog rather than under the box; the text is found either way.
```

###### Obligations

None.

##### Covers

P4

```text
With one level, a System Admin clicks + Add a level above Teams and the add is still on its way.
```

```text
The button is disabled; the add is called once.
```

```text
A second click cannot send a second add.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

disables Add a level above while the add is on its way

```text
None known.
```

###### Obligations

None.

##### Covers

P4

```text
With level 2 shown empty, a System Admin confirms Remove and the server refuses because the level still holds Portfolios.
```

```text
The levels are read again.
```

```text
The disabled reason then shows the current count instead of a stale empty level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

reads the levels again when the removal is refused because the level still holds Portfolios

```text
Reading the levels again after every failure, not only this refusal; allowed by the promise.
```

###### Obligations

None.

##### Covers

P4

```text
DELETE levels/Portfolio on an empty level 2, overtaken by another admin renaming level 1.
```

```text
409 code level-changed-meanwhile, detail Someone changed the levels meanwhile. Load them again and retry.
```

```text
A client learns to load the levels again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_removal\_another\_admin\_overtook\_is\_refused\_with\_level\_changed\_meanwhile

```text
None known.
```

###### Obligations


##### Covers

P4

```text
POST levels with level 2 removed, overtaken by another admin renaming level 1.
```

```text
409 code level-changed-meanwhile with the same detail.
```

```text
A client learns to load the levels again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

An\_add\_back\_another\_admin\_overtook\_is\_refused\_with\_level\_changed\_meanwhile

```text
None known.
```

###### Obligations


##### Covers

P4

```text
POST portfolios overtaken by a rename of level 1 on all three attempts.
```

```text
409 code level-changed-meanwhile with the same detail; no Portfolio stored.
```

```text
A client sees the create refused cleanly and can retry.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

A\_Portfolio\_create\_overtaken\_on\_every\_attempt\_is\_refused\_with\_level\_changed\_meanwhile

```text
None known.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
As a signed-in user I open Organization and see the tab named 'Structure & terms' (no longer 'Terminology'), with a Levels box above the Terminology list saying 'Your organization has two levels.'
```

```text
An oracle on the box text does not see tab naming, order of box versus list, or what a non-admin user sees.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Each level row shows its number, unit (singular · plural), item (singular · plural) in my configured words, and 'Where the work is done' for level 1 or 'Groups the level below' for level 2; there is no types column and, for a read-only viewer, no Edit.
```

```text
Does not see custom terminology renders, or that words stay the configured ones rather than defaults.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
While levels load the box is dimmed under a small spinner and shows no level names; if loading fails it reads 'Could not load the levels.' with a Try again that works.
```

```text
Does not see a slow connection showing stale or empty-looking names, or that Try again actually recovers.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
Any signed-in user, not only admins, can read the levels from GET /api/latest/levels.
```

```text
Does not see access for a non-admin, non-premium user or an unauthenticated refusal.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
A System Admin sees an 'After the upgrade' box on Structure & terms above Levels; a unit reading no item types gives a line naming unit and connection with a button to that unit's settings, which disappears by itself once a type is ticked and has no dismiss.
```

```text
Does not see the line leaving after ticking a type in the real settings, or lack of a Dismiss control.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
A type that sits on both levels of a connection gives the line 'On {connection}, {type} is a {work item} type and a {feature} type...' in configured words; Dismiss hides it for all admins, not just me.
```

```text
Does not see a second admin's view after dismiss, or exact wording with renamed terms.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
With no lines, or while loading, there is no box; if the notes fail to load a single line reads 'Could not load the upgrade notes.' with Try again; non-admin users never see the box.
```

```text
Does not see a non-admin session, or the loading look versus an empty box.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
A Premium System Admin clicks Edit on a level row, gets a 'Rename level N' dialog with unit and item singular and plural; one save publishes one LevelRenamed and every screen then shows the new words.
```

```text
Does not see screens beyond the Levels box adopting the words, or exactly one event per save.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
In the rename dialog an empty field disables Save with 'Needs a name'; a failed save keeps the dialog open showing 'Could not save. Try again.'
```

```text
Does not see whether typed input survives the failed save.
```

None.

None.

None.

#### E10

##### Promises

P3

```text
On the free tier Edit is disabled with the same Premium explanation the Terminology list shows; users who are not System Admins see no Edit at all.
```

```text
Does not see explanation text parity with the Terminology list or role-based hiding for a Premium non-admin.
```

None.

None.

None.

#### E11

##### Promises

P3

```text
The Terminology list no longer lists Team(s), Work Item(s), Portfolio(s), Feature(s); PUT /terminology refuses those eight terms; level names are written via PUT /levels/{id}/names, requiring Premium and System Admin.
```

```text
Does not see direct API refusal for each of the eight terms, or refusal for non-admin and free-tier callers on the levels endpoint.
```

None.

None.

None.

#### E12

##### Promises

P4

```text
A System Admin on any licence sees Remove for level 2; while it holds Portfolios Remove is disabled with 'Delete the {n} {Portfolios} first to remove this level.' using the right count and configured word.
```

```text
Does not see free-tier admins, or count updating after deleting Portfolios.
```

None.

None.

None.

#### E13

##### Promises

P4

```text
With level 2 empty, Remove asks 'Remove the {Portfolio} level? Lighthouse then shows {Teams} only.'; cancelling changes nothing; confirming leaves the Levels box showing level 1 only.
```

```text
Does not see that cancel leaves state unchanged after reload.
```

None.

None.

None.

#### E14

##### Promises

P4

```text
After removal the box offers '+ Add a level above {Teams}', free on every licence, and using it brings back level 2 with Portfolio, Portfolios, Feature, Features.
```

```text
Does not see a free-tier add, or seeded names versus previously renamed words.
```

None.

None.

None.

#### E15

##### Promises

P4

```text
While level 2 is removed no screen offers Portfolios, Features or Deliveries, creating a Portfolio is refused, and Teams keep throughput, flow metrics and forecasts unchanged.
```

```text
Does not see every screen and navigation entry, nor numeric equality of Team metrics before and after.
```

None.

None.

None.

### Waivers

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
UpgradeNotesTest.A_unit_that_reads_no_types_leaves_the_notes_once_a_type_is_ticked_on_it drives the application port; UpgradeNotesBox.test.tsx pins a unit line with no Dismiss control.
```

#### E11

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
LevelsController.RenameLevel carries LicenseGuard(RequirePremium) and RbacGuard(SystemAdmin), checked for every action by EveryActionDeclaresItsAccessArchitectureTest; TerminologyKeyOnLevelWireContractTest pins the Terminology refusal of the eight structure words and the Premium admin rename.
```

#### E15

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
RemoveLevelAboveTest pins the removal and the refused Portfolio create; OverviewDashboard.levels.test.tsx and Header.teamsOnlyNav.test.tsx pin the Overview and navigation without Portfolios, Features or Deliveries at one level; the examiner observed Team metrics unchanged.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E2

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E3

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E4

met

#### Observations

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E5

unmet

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
UpgradeNotesTest.A_unit_that_reads_no_types_leaves_the_notes_once_a_type_is_ticked_on_it drives the application port; UpgradeNotesBox.test.tsx pins a unit line with no Dismiss control.
```

### E6

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E7

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E8

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E9

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E10

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

### E11

unmet

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
LevelsController.RenameLevel carries LicenseGuard(RequirePremium) and RbacGuard(SystemAdmin), checked for every action by EveryActionDeclaresItsAccessArchitectureTest; TerminologyKeyOnLevelWireContractTest pins the Terminology refusal of the eight structure words and the Premium admin rename.
```

### E12

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E13

met

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E14

met

#### Observations

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

### E15

unmet

#### Observations

```text
Probe frontend-tests (LevelsBox,Structure,UpgradeNotes,Terminology,RenameLevel,LevelService): 13 files, 82 passed, 0 failed. Named rows show: tab 'Structure & terms' same address; two levels in configured words above Terminology list; dim under spinner with no names while loading; 'Could not load the levels' + Try again loads; viewer gets no Edit/Remove/Add; Edit disabled without Premium with Terminology's explanation; no Edit for non-admin; rename dialog refuses empty/blank, saves once, closes, reports, all screens read new words; failed save keeps dialog and typed text; Terminology list omits level words; upgrade box for System Admin only, no box loading/empty, failure line+Try again, dismiss hides type line, unit line keeps going; Remove disabled with count, confirm asks, cancel changes nothing, one level shows Add; Header drops Features link at one level, keeps it while loading/failed. Simulated component tests, not a live instance.
```

```text
Probe backend-tests Level: 599 passed, 0 failed. Rows: non-admin signed-in user reads two levels at /api/latest/levels (and v1); 503 before built; empty rename field refused naming fields, nothing changes; rename without Premium refused; Premium rename then Terminology reads new word; Terminology change holding a level word refused whole (property cases); removal refused naming count in org word; free-tier admin removes empty level 2 and adds back with seeded words even after renames (Program/Squad cases); Portfolio create after removal refused and stores nothing; Team throughput/flow metrics/forecast same after removal and add-back; dismissal stored per connection, case-spelling, returns when level re-added. Not seen by name: needs-a-type line leaving after a tick; non-admin refusal on PUT /levels/{id}/names; Overview/Deliveries/navigation hiding beyond Header; dismissal visible to a second admin. Test runs only, no live instance.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T16:47:32Z
```

```text
The admitted examine probes run only the test suites, not a running instance, so this expectation cannot be observed source-blind. Maintainer waived it on 2026-12-01.
```

```text
RemoveLevelAboveTest pins the removal and the refused Portfolio create; OverviewDashboard.levels.test.tsx and Header.teamsOnlyNav.test.tsx pin the Overview and navigation without Portfolios, Features or Deliveries at one level; the examiner observed Team metrics unchanged.
```
