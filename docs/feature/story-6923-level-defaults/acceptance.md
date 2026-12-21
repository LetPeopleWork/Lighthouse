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

None.

## Charter

None.

## Examination

None.
