# Acceptance brief: story\-6923\-level\-defaults

## Slices

### S1

##### Covers

P1

```text
A Jira connection kept as the previous release stored it, with every default set for the Teams and for the Portfolios, on an organisation of two or three levels; the installation starts after the upgrade.
```

```text
The connection shows one set of defaults per level: the Team level holds the Teams' parent sources and estimation, the level right above holds the Portfolios' five defaults, and a third level holds only the Portfolios' parent sources and estimation; every set is stored.
```

```text
An admin sees each level's shared defaults equal to what the Teams and Portfolios used before the upgrade.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

Each\_level\_held\_at\_the\_upgrade\_shows\_the\_default\_of\_the\_kind\_its\_units\_followed

```text
a level-3 set that also carries the Portfolio dependency, size and owner values while the read reports them as not offered would fail, because the stored values are compared too; it would still pass if the level rows were written on every start, which the later-start scenario catches
```

###### Obligations



##### Covers

P1

```text
A CSV connection kept as the previous release stored it, with every old default column filled, on three levels; the installation starts.
```

```text
Each level holds only what a CSV upload supports: estimation on every level and the feature owner field right above the Team level; parent sources, dependency and size estimate are neither offered nor held.
```

```text
An admin of a CSV connection sees only the shared defaults a CSV upload can use, per level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_CSV\_connection\_holds\_on\_each\_level\_only\_the\_settings\_a\_CSV\_upload\_supports

```text
a set that keeps an unsupported value while the read reports it not offered fails, since not-offered values must read none
```

###### Obligations



##### Covers

P1

```text
On three levels, each level has a unit that follows every default and one that owns every value; the installation starts after the upgrade.
```

```text
Every unit keeps what it follows and owns; owners read their own values; followers read their level's default, which equals the old kind default, except that a follower on level 3 reads no dependency, size estimate or feature owner field; each unit's fetch matches what it reads.
```

```text
After the upgrade every unit shows and fetches what it did before; a third-level unit no longer uses the dependency, size and owner fields that only the level right above offers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

Every\_unit\_keeps\_what\_it\_follows\_or\_owns\_and\_what\_it\_reads\_when\_the\_installation\_is\_upgraded

```text
units that keep reading the old kind columns would pass for every unit except the level-3 follower, which fails; a unit with mixed follow and own choices is covered only by the generated laws
```

###### Obligations





##### Covers

P1

```text
After the upgraded start, a level is added on top with a following unit on it, and the installation starts again.
```

```text
The added level offers parent sources and estimation but holds no defaults and no stored row; the levels held at the upgrade keep their values and versions; the start writes no level defaults; the new unit reads no default.
```

```text
A level added after the upgrade starts with no shared defaults, and restarts never fill or rewrite defaults.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_level\_added\_after\_the\_upgrade\_starts\_empty\_and\_a\_later\_start\_writes\_no\_defaults

```text
a start that rewrites identical rows through a connection the harness does not log would pass the statement check, but the unchanged versions still catch it
```

###### Obligations




##### Covers

P1

```text
After the upgraded start on three levels, the empty top level is removed, a level is added on top in its place, and the installation starts again.
```

```text
The new level, which takes the removed level's id, holds no defaults and no stored row.
```

```text
Removing a level and adding one back never brings back the old level's defaults.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_level\_added\_where\_a\_removed\_level\_held\_defaults\_starts\_empty

```text
a removal that keeps the rows fails here because the id is reused; a read that hides rows of levels not held is not distinguished
```

###### Obligations



##### Covers

P1

```text
After the upgraded start, the old per-kind default columns are changed in the database as a build one release back would after a downgrade.
```

```text
Followers on every level keep reading their level's stored default, not the changed columns; sources and fetches are unchanged.
```

```text
A unit's values come only from its level's defaults; the old columns no longer move them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_following\_unit\_keeps\_its\_levels\_default\_when\_the\_old\_default\_columns\_change

```text
a read that falls back to the old columns only when a level's row is empty is not exercised here
```

###### Obligations


##### Covers

P1

```text
After the upgraded start on three levels, an admin saves the connection with changed Team and Portfolio defaults through the connection save.
```

```text
The save is not refused; the Team level and the level right above take the saved values; the third level keeps the values it held.
```

```text
The connection page's defaults still save for one release and change only the two lowest levels.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

Saving\_the\_connections\_defaults\_moves\_the\_leaf\_and\_right\_above\_levels\_and\_keeps\_the\_levels\_above

```text
a save that rewrites the third level with the values it already held would pass; values that differ make it fail
```

###### Obligations


##### Covers

P1

```text
After the upgraded start, a new Jira connection with no defaults is stored and then saved with every default set.
```

```text
The new connection holds stored defaults on the Team level and the level right above; the third level holds none and has no stored row.
```

```text
A connection created after the upgrade gets its level defaults when it is first saved.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_connection\_made\_after\_the\_upgrade\_gets\_its\_leaf\_and\_right\_above\_defaults\_on\_its\_first\_save

```text
a save that also writes an empty stored row for the third level fails on the stored flag; none known that passes
```

###### Obligations


##### Covers

P1

```text
Two Jira connections in the previous shape; the database refuses every write for one of them during the start.
```

```text
The start completes; the other connection holds its defaults on every level; the refused connection shows every level not stored and empty; a warning is logged.
```

```text
One connection that cannot be upgraded does not stop Lighthouse from starting or the other connections from being upgraded, and the log says so.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_connection\_whose\_defaults\_cannot\_be\_stored\_leaves\_the\_others\_filled\_and\_the\_start\_logs\_a\_warning

```text
any warning passes, also one about something else; the wording is not pinned
```

###### Obligations


##### Covers

P1

```text
A start could not store one connection's defaults; the database accepts writes again and the installation starts once more.
```

```text
The connection now holds its defaults on every level, filled from the old kind defaults.
```

```text
The next start completes an upgrade that failed for a connection.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

The\_next\_start\_fills\_a\_connection\_whose\_defaults\_could\_not\_be\_stored

```text
a seeder that marks a connection as done before its save succeeds fails here; none known that passes
```

###### Obligations


##### Covers

P1

```text
The level defaults of a connection id nobody stored are read.
```

```text
The read answers that the connection is not found, naming the id asked for.
```

```text
The mapping page can tell a missing connection from one with empty defaults.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

Reading\_the\_level\_defaults\_of\_a\_connection\_nobody\_stored\_answers\_that\_it\_is\_not\_found

```text
a read that answers not found for every connection passes this row; the other rows require a found answer
```

###### Obligations


##### Covers

P1

```text
Each level place (Team level, right above, third, fourth) is asked which shared settings it offers on Jira, Azure DevOps, ServiceNow, Linear and CSV.
```

```text
Parent sources and estimation on every place, dependency, size estimate and feature owner only right above the Team level, each only where the tracker supports it: CSV estimation everywhere and feature owner right above; Linear and ServiceNow none.
```

```text
Each level offers exactly the shared settings that apply to its place and tracker.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

A\_level\_offers\_the\_settings\_its\_place\_and\_its\_tracker\_allow

```text
none in the finite table: every place and tracker combination is compared as a whole set
```

###### Obligations



##### Covers

P1

```text
Generated installations from a fixed seed, plus one fixed installation with a level-3 unit following the Dependency default: up to six units on up to four levels, each setting followed or owned, kind defaults from a small field pool including none; the installation starts after the upgrade.
```

```text
No unit follows a setting it owned or owns one it followed; on failure the smallest installation and the seed are printed.
```

```text
The upgrade never changes whether a unit follows or owns any setting.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

No\_unit\_changes\_what\_it\_follows\_or\_owns\_when\_the\_installation\_is\_upgraded

```text
a seeder that rewrites unit rows but keeps their sources passes this law; the values are checked by the next row
```

###### Obligations


##### Covers

P1

```text
The same generated installations, with a level-3 follower of the Portfolio parent sources and estimation always included; the installation starts after the upgrade.
```

```text
Every setting a unit holds and its level offers reads the value the previous release computed from the unit's own value or the kind default, and each unit fetches what it reads; on failure the smallest installation and the seed are printed.
```

```text
After the upgrade every unit reads and fetches the same values for every setting its level offers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsUpgradeTest\.cs

Every\_unit\_reads\_the\_values\_it\_read\_before\_the\_upgrade\_for\_every\_setting\_its\_level\_offers

```text
a level-3 follower still reading a Portfolio field default fails on its fetch, not on its value, since level 3 does not offer the field
```

###### Obligations


##### Covers

P1

```text
The compiled shared kernel types, including the level defaults value and the unit on its connection, are checked against the kernel catalogue.
```

```text
No shared kernel type depends on a module, and every new kernel type has its catalogue row.
```

```text
The level defaults stay readable by every module without tying the kernel to Organisation set-up.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

KernelCatalogueArchUnitTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


##### Covers

P1

```text
The compiled Organisation set-up module, with its level defaults read, catalogue and start-up step, is checked against the module's layer rules.
```

```text
Each new type sits in its layer and reaches only what its layer may reach.
```

```text
The level defaults are owned by Organisation set-up and reached only through its ports.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


##### Covers

P1

```text
The compiled code is searched for comparisons of level places.
```

```text
Only the level position type compares places; the setting catalogue asks it and compares no numbers.
```

```text
Which settings a level offers follows its place, also when levels are added.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

OnlyLevelPositionComparesPositionsArchUnitTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


##### Covers

P1

```text
The compiled code is searched for every builder of the fetch-changed event.
```

```text
The event is built only by its declared publishers, synchronously.
```

```text
Units whose fetch moved are refreshed once, by the one owner of that decision.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionFetchShapeChangedSinglePublisherArchUnitTest\.cs

ConnectionFetchShapeChangedSinglePublisherArchUnitTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


##### Covers

P1

```text
The migrations of both database providers are read.
```

```text
The new migration only adds; nothing is dropped or renamed.
```

```text
A downgrade to the previous release keeps working on the upgraded database.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

ExpandOnlyMigrationGuardTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


##### Covers

P1

```text
The test assembly is searched for types that start a web host.
```

```text
No new test starts a host, and touched host classes leave the list of host users still to move.
```

```text
The test suite stays fast.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

TestHostUseGuardTest

```text
an existing architecture rule that does not list the new types by name would pass for them; the rule must scan every type it governs
```

###### Obligations


### S2

##### Covers

P2

```text
An admin changes the Teams' parent list to Epic Link then the own parent and chooses to update now
```

```text
The edit is stored; exactly the two following Teams are named as moved and told to update; the owning Team, the Portfolio and the Value Stream are not
```

```text
Only the Teams that follow the changed list download again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

Only\_the\_Teams\_that\_follow\_a\_changed\_parent\_list\_are\_told\_to\_update\_when\_the\_admin\_updates\_now

```text
the owner or another level's followers are also told to update
```

###### Obligations



##### Covers

P2

```text
The same parent-list change answered with Save only
```

```text
The edit is stored; the two moved Teams are named; nobody is told to update
```

```text
Save only changes nothing until the next scheduled update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

A\_changed\_parent\_list\_saved\_only\_names\_the\_Teams\_whose\_fetch\_moved\_and\_tells\_none\_to\_update

```text
updates start whatever the admin answered
```

###### Obligations


##### Covers

P2

```text
An admin sets the Portfolios' dependency field to Blocked By and updates now
```

```text
Only the following Portfolio is told to update; the Value Stream, whose level holds no dependency field, is not
```

```text
Only units on the edited level refetch
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

Only\_the\_following\_Portfolio\_is\_told\_to\_update\_when\_the\_Portfolios\_dependency\_field\_changes

```text
followers of every level are told to update
```

###### Obligations


##### Covers

P2

```text
An admin sends the Teams the parent list they already hold
```

```text
Stored as done; nobody named as moved; nobody told to update
```

```text
An edit that changes nothing starts no download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_that\_sends\_the\_parent\_list\_the\_Teams\_already\_hold\_tells\_nobody\_to\_update

```text
every follower is told to update on any save
```

###### Obligations


##### Covers

P2

```text
An admin changes the Teams' estimation to Effort and updates now
```

```text
The estimation is stored; nobody is told to update, because estimation is not part of what a unit fetches
```

```text
An estimation change shows on the next page load without a download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

A\_changed\_estimation\_is\_stored\_and\_tells\_nobody\_to\_update

```text
the estimation is not stored but Done is answered
```

###### Obligations


##### Covers

P2

```text
An admin edits the Teams' estimation and the Portfolios' feature owner field
```

```text
The defaults the previous release reads for Teams and Portfolios show the new values
```

```text
Going back one build keeps the admin's edit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_of\_the\_Teams\_and\_of\_the\_Portfolios\_also\_writes\_the\_defaults\_the\_previous\_release\_reads

```text
only the level row is written
```

###### Obligations


##### Covers

P2

```text
An admin edits the Value Streams' parent list
```

```text
The following Value Stream is named as moved; the defaults the previous release reads stay as they were
```

```text
Editing a level above the Portfolios never changes what the previous build reads for Portfolios
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_of\_the\_Value\_Streams\_leaves\_the\_defaults\_the\_previous\_release\_reads\_as\_they\_were

```text
the Portfolio kind default is overwritten by any upper level
```

###### Obligations


##### Covers

P2

```text
An admin sends a dependency field for the Value Streams
```

```text
Refused as not held by that level; nothing written
```

```text
Levels above the Portfolios never hold a dependency field
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

A\_dependency\_field\_sent\_for\_the\_Value\_Streams\_is\_refused\_as\_not\_held\_by\_that\_level

```text
the field is stored and ignored
```

###### Obligations


##### Covers

P2

```text
An admin sends a Teams parent list naming Epic Link twice
```

```text
Refused as a parent list that cannot be kept; nothing written
```

```text
A broken list is never stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

A\_parent\_list\_naming\_a\_source\_twice\_is\_refused\_and\_nothing\_is\_written

```text
the duplicate is silently dropped and stored
```

###### Obligations


##### Covers

P2

```text
An admin saves the Teams' estimation with a version the level no longer holds
```

```text
Answered as changed meanwhile; the stored value kept; nothing written or published
```

```text
A stale edit never overwrites someone else's change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_made\_on\_an\_outdated\_version\_is\_refused\_and\_the\_stored\_value\_kept

```text
the version is ignored and the edit stored
```

###### Obligations


##### Covers

P2

```text
On a CSV connection's Value Stream level an admin sends a feature owner field, an estimation naming no field of the connection and a parent list in one edit
```

```text
One refusal answer with three refusals (not held by the level, names no field, not supported by the tracker); nothing written; nobody told to update
```

```text
The admin sees every problem at once and nothing changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

Every\_reason\_an\_edit\_cannot\_be\_stored\_is\_answered\_at\_once\_and\_nothing\_is\_written

```text
only the first refusal is answered, or a write happens before refusing
```

###### Obligations



##### Covers

P2

```text
An admin edits defaults of a connection that does not exist
```

```text
Answered connection not found
```

```text
The admin learns the connection is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_of\_a\_connection\_that\_does\_not\_exist\_is\_answered\_as\_not\_found

```text
any edit answers not found; the inert step already answers so, so this row passes before craft
```

###### Obligations

None.

##### Covers

P2

```text
An admin edits defaults of level 4 on a three-level organisation
```

```text
Answered level not found
```

```text
The admin learns the level does not exist
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

An\_edit\_of\_a\_level\_the\_organisation\_does\_not\_hold\_is\_answered\_as\_not\_found

```text
a missing level is answered as a missing connection
```

###### Obligations

None.

##### Covers

P2

```text
An admin saves the connection without the field Effort, which only the Value Streams' estimation default names
```

```text
The save is refused naming the Value Streams level's default; Effort stays on the connection
```

```text
A field a level default uses cannot be removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

A\_field\_only\_the\_Value\_Streams\_estimation\_default\_names\_cannot\_be\_removed\_from\_the\_connection

```text
the field-in-use check reads only the Teams' and Portfolios' old defaults
```

###### Obligations



##### Covers

P2

```text
A signed-in user reads a connection's mapping
```

```text
Each level carries defaults with only the settings it holds (Teams: parentSources and estimation; Portfolios: all five), null when not set, and a defaultsVersion
```

```text
The tab and the clients read each level's defaults
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_signed\_in\_user\_reads\_each\_levels\_defaults\_leaving\_out\_what\_the\_level\_does\_not\_hold

```text
every member is written on every level
```

###### Obligations


##### Covers

P2

```text
A System Admin puts a Team-level parent list with its version
```

```text
204, and the mapping then shows the stored list
```

```text
The edit closes on success
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_System\_Admin\_saves\_a\_levels\_defaults\_and\_is\_answered\_no\_content

```text
204 without storing
```

###### Obligations


##### Covers

P2

```text
A System Admin puts a dependency field for the Team level
```

```text
400 with code level-default-not-offered and a detail
```

```text
Callers tell the refusal apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_setting\_the\_level\_does\_not\_hold\_is\_answered\_400\_level\_default\_not\_offered

```text
the refusal carries another code
```

###### Obligations


##### Covers

P2

```text
A System Admin puts defaults with an outdated version
```

```text
409 with code mapping-changed-meanwhile
```

```text
A stale save is refused on the wire
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_defaults\_save\_on\_an\_outdated\_version\_is\_answered\_409\_mapping\_changed\_meanwhile

```text
the save is stored
```

###### Obligations


##### Covers

P2

```text
A System Admin puts defaults for level 9
```

```text
404 with code level-not-found
```

```text
A missing level is told apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_defaults\_save\_for\_a\_level\_that\_is\_not\_held\_is\_answered\_404\_level\_not\_found

```text
answered as connection-not-found
```

###### Obligations


##### Covers

P2

```text
A System Admin puts defaults for a connection that does not exist
```

```text
404 with code connection-not-found
```

```text
A missing connection is told apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_defaults\_save\_for\_a\_connection\_that\_does\_not\_exist\_is\_answered\_404\_connection\_not\_found

```text
a bare 404 without a code
```

###### Obligations


##### Covers

P2

```text
A signed-in user who is no admin puts a level's defaults
```

```text
403
```

```text
Only System Admins set level defaults
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_cannot\_save\_a\_levels\_defaults

```text
the route is unguarded
```

###### Obligations


##### Covers

P2

```text
A level's defaults are turned into rows for the tab
```

```text
A row per held setting in the order Parent sources, Estimation, Size Estimate, Feature Owner, Dependency, each value named by its field; no row for a setting the level does not hold
```

```text
The Level defaults block shows what each level holds
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.test\.ts

shows a row for every setting the level holds\, in the order of the Connection mapping tab\, each value named by its field

```text
rows chosen by level number rather than by the members present
```

###### Obligations

None.

##### Covers

P2

```text
A save of a parent list is judged for the usage data
```

```text
Counted only when it now lists several sources different from the stored ones
```

```text
Event 25 counts several-source lists saved on the new place
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.test\.ts

counts a save that now lists several parent sources where the level listed fewer or other ones

```text
every save is counted
```

###### Obligations

None.

##### Covers

P2

```text
The Portfolio level's block is shown
```

```text
Heading Level defaults and an Edit per held setting
```

```text
The admin finds each level's defaults on Connection mapping
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

shows the level defaults under their heading with an edit for each setting the level holds

```text
the heading says Shared settings
```

###### Obligations

None.

##### Covers

P2

```text
An admin changes the Portfolio feature owner and answers Save and update, or Save only
```

```text
The save carries the chosen field, the defaults version and updates on or off as answered
```

```text
The admin decides whether the followers update now
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

asks whether to update the following units now\, and saves with updates when the admin says so

```text
the save always updates
```

###### Obligations

None.

##### Covers

P2

```text
A save is on its way
```

```text
A small spinner shows over the saving row
```

```text
The admin sees the save is in progress
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

dims the row it saves under a small spinner until the save is answered

```text
nothing shows while saving
```

###### Obligations

None.

##### Covers

P2

```text
A save is refused as stale
```

```text
Someone changed this meanwhile. Reload to see the current value. and the chosen field stays selected
```

```text
Nothing typed is lost
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

says someone changed the level meanwhile and keeps what the admin chose when the save is refused as stale

```text
the editor resets to the stored value
```

###### Obligations

None.

##### Covers

P2

```text
A save is refused as invalid
```

```text
The refusal shows under the setting in the error colour
```

```text
The admin sees what to fix
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

shows the refusal under the setting in the error colour when the save is refused as invalid

```text
the refusal shows as a plain line
```

###### Obligations

None.

##### Covers

P2

```text
An admin saves the Portfolios' parent list with Epic Link added
```

```text
Usage event ParentSourcesSavedWithSeveralEntries is sent
```

```text
The new place is counted like the old
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

counts a saved list of several parent sources in the usage data

```text
the event is sent only from the connection page
```

###### Obligations

None.

##### Covers

P2

```text
An admin changes the Portfolio feature owner and answers Save only
```

```text
The save carries the chosen field and the defaults version with updates off
```

```text
Save only leaves the followers to their next scheduled update
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

saves without updates when the admin answers save only

```text
Save only also starts updates
```

###### Obligations

None.

##### Covers

P2

```text
The Team level's defaults, which hold only parent sources and estimation, both not set, are turned into rows
```

```text
Exactly the rows Parent sources and Estimation; no row for the three field settings
```

```text
A level shows only the settings it can hold, also when they are not set
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.test\.ts

shows no row for a setting the level does not hold\, and a row for a held one that is not set

```text
a held setting that is not set is left out, or a not-held one is shown
```

###### Obligations

None.

##### Covers

P2

```text
A save that lists one source, sends the same several sources again, or sends no parent list is judged for the usage data
```

```text
Not counted
```

```text
Event 25 is not inflated by saves that add nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/levelDefaultsEdit\.test\.ts

does not count a save that lists one source\, or that sends the same several sources again\, or sends no list

```text
every save with a parent list is counted
```

###### Obligations

None.

##### Covers

P2

```text
An admin opens Connection mapping where the Value Stream level was added after the upgrade and holds no defaults yet, adds Epic Link to its parent sources and saves only
```

```text
That level shows its Level defaults block like the others, and the save is sent for that level without a version
```

```text
A level added later can be given its first defaults
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.levelAddedLater\.test\.tsx

shows the level defaults of a level that holds none yet\, and saves its first defaults without a version

```text
the block shows but sends an invented version that the server then refuses as stale
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin puts the first defaults of a level that holds none, without a version
```

```text
204, and the level then answers a defaults version
```

```text
First defaults of a new level or connection are accepted on the wire
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_System\_Admin\_saves\_the\_first\_defaults\_of\_a\_level\_that\_holds\_none\_without\_a\_version

```text
a missing version is always refused as stale
```

###### Obligations


### S3

##### Covers

P3

```text
A Team that follows its level's parent sources opens its Settings tab
```

```text
The follow choice reads Level default: Is caused by, then Parent (default) and is checked
```

```text
The unit page names where the followed value comes from as the level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/AdvancedInputs\.parentSources\.test\.tsx

shows a follower the default in words\, with nothing to edit

```text
the radio is renamed but the follower is no longer checked
```

###### Obligations

None.

##### Covers

P3

```text
A Team that keeps its own list switches to its level's default
```

```text
A choice named Level default: Is caused by, then Parent (default) is offered and choosing it makes the Team follow
```

```text
The admin can go back to the level default
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/AdvancedInputs\.parentSources\.test\.tsx

lets a Team that keeps its own list follow its level\'s default

```text
the choice is offered under the old name
```

###### Obligations

None.

##### Covers

P3

```text
A unit follows its level's parent sources
```

```text
No text on its settings says Connection default
```

```text
The old wording is gone everywhere on the unit page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/AdvancedInputs\.parentSources\.test\.tsx

never calls the parent sources it follows a connection default

```text
only one of several labels is renamed
```

###### Obligations

None.

##### Covers

P3

```text
A Portfolio follows its level's Estimation, Dependency, Size Estimate and Feature Owner fields
```

```text
Each field shows Level default with the followed field Lead Developer, and nowhere Connection default
```

```text
Every shared setting says Level default
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/AdvancedInputs\/AdvancedInputs\.parentSources\.test\.tsx

shows its \%s as the level default it follows\, never as a connection default

```text
the parent sources radio is renamed but the field lists keep the old wording
```

###### Obligations

None.

##### Covers

P3

```text
An admin opens the connection page of a Jira connection that holds defaults
```

```text
No Defaults for Teams and Portfolios box; a link Mapping and level defaults: Organization › Connection mapping to that connection's Connection mapping tab; no Connection default text
```

```text
Level defaults are edited in one place, reached from the connection page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

shows no defaults box and links to the Connection mapping tab of this connection for the level defaults

```text
the link points to the tab without selecting this connection
```

###### Obligations

None.

##### Covers

P3

```text
An admin saves the connection page
```

```text
The connection page sends no event for several parent sources; only the level-defaults save does
```

```text
Event 25 is counted once, from the new place
```

##### Disposition

NotTested

```text
Once the box is gone the connection page offers no way to change a parent list, so no stimulus through it can reach the old call; its removal is checked in review together with the box
```

crafter and reviewer

##### Covers

P3

```text
A reader opens the usage-data page of the docs
```

```text
The row of event 25 says a level default
```

```text
The docs say where the event now comes from
```

##### Disposition

NotTested

```text
Prose, verified by review as the design states
```

reviewer

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every unit shows and fetches exactly the same values and items as before; a unit that follows its level's defaults shows the level's shared value, and each connection keeps one set of defaults per level.
```

```text
The oracle sees stored rows and values, not what a user sees on unit pages or in fetched items across several levels and connections.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
An admin edits a level's shared defaults on Connection mapping: all invalid fields are reported together in one refusal, and a stale edit is refused while the current saved value stays visible and unchanged.
```

```text
The oracle does not see whether the admin gets every error at once or sees the current value after a conflict.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
After a level default change that moves what a unit fetches, the admin is offered a refetch for exactly the affected units, and a field in use by a level default cannot be removed from the connection (the admin is told why).
```

```text
The oracle does not see which units are offered or whether removal is blocked in the real UI.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
The connection page no longer shows a defaults box, and unit settings tabs read 'Level default: ...' and never 'Connection default'.
```

```text
The oracle does not see all visible screens and wording in the running app, including units at every level.
```

None.

None.

None.

### Waivers

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T17:06:56Z
```

```text
Maintainer waived the observation gap on 2026-12-21: the admitted public commands print stored defaults and save outcomes but cannot render the connection page, the unit Settings tab, the refetch offer or the field-in-use refusal, so the examiner could not observe this row.
```

```text
Covered by the slice oracles, RED observed before craft and green at the accepted candidate: LevelDefaultsEditTest and AFieldInUseCannotBeRemovedTest (refetch offer, field-in-use refusal), LevelDefaultsBlock.test.tsx, AdvancedInputs.parentSources.test.tsx and ModifyConnectionSettings.test.tsx (box gone, Level default wording).
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T17:06:56Z
```

```text
Maintainer waived the observation gap on 2026-12-21: the admitted public commands print stored defaults and save outcomes but cannot render the connection page, the unit Settings tab, the refetch offer or the field-in-use refusal, so the examiner could not observe this row.
```

```text
Covered by the slice oracles, RED observed before craft and green at the accepted candidate: LevelDefaultsEditTest and AFieldInUseCannotBeRemovedTest (refetch offer, field-in-use refusal), LevelDefaultsBlock.test.tsx, AdvancedInputs.parentSources.test.tsx and ModifyConnectionSettings.test.tsx (box gone, Level default wording).
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe level-defaults-upgrade-show (exit 0): seeded 3-level Jira connection, restarted. Level rows stored per level: L1 Team values, L2 Portfolio values incl dependency/size/owner, L3 parent sources+estimation only. Every unit's parent sources and estimation identical before/after; level-2 units keep dependency/size/owner; level-3 followers' dependency/size/owner print as none after vs a stored kind value before (expected by the slice: those fields do not apply on level 3; probe's own verdict UNCHANGED). Level added later (L4) reads empty, not stored. Not observed: real UI pages or fetched items.
```

### E2

met

#### Observations

```text
Probe level-defaults-edit-show (exit 0): save of level 1 parent sources 204 and shown; stale version 409 mapping-changed-meanwhile, value kept; edit with a Dependency field plus an unknown estimation field 400 with both refusals in one answer, nothing saved; level 9 404. Not observed: refetch offer, field-in-use removal refusal, UI.
```

### E3

unmet

#### Observations

```text
Admitted probe commands tried/listed: level-defaults-upgrade-show, level-defaults-edit-show. None shows the refetch offer for affected units, the refusal to remove a field a level default uses (E3), nor the connection page or unit tab wording (E4); frontend-tests/backend-tests are producer test runs, not public observation.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T17:06:56Z
```

```text
Maintainer waived the observation gap on 2026-12-21: the admitted public commands print stored defaults and save outcomes but cannot render the connection page, the unit Settings tab, the refetch offer or the field-in-use refusal, so the examiner could not observe this row.
```

```text
Covered by the slice oracles, RED observed before craft and green at the accepted candidate: LevelDefaultsEditTest and AFieldInUseCannotBeRemovedTest (refetch offer, field-in-use refusal), LevelDefaultsBlock.test.tsx, AdvancedInputs.parentSources.test.tsx and ModifyConnectionSettings.test.tsx (box gone, Level default wording).
```

### E4

unmet

#### Observations

```text
Admitted probe commands tried/listed: level-defaults-upgrade-show, level-defaults-edit-show. None shows the refetch offer for affected units, the refusal to remove a field a level default uses (E3), nor the connection page or unit tab wording (E4); frontend-tests/backend-tests are producer test runs, not public observation.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T17:06:56Z
```

```text
Maintainer waived the observation gap on 2026-12-21: the admitted public commands print stored defaults and save outcomes but cannot render the connection page, the unit Settings tab, the refetch offer or the field-in-use refusal, so the examiner could not observe this row.
```

```text
Covered by the slice oracles, RED observed before craft and green at the accepted candidate: LevelDefaultsEditTest and AFieldInUseCannotBeRemovedTest (refetch offer, field-in-use refusal), LevelDefaultsBlock.test.tsx, AdvancedInputs.parentSources.test.tsx and ModifyConnectionSettings.test.tsx (box gone, Level default wording).
```
