# Acceptance brief: epic\-6455\-r\-review\-fixes

## Slices

### S1

##### Covers

P1

```text
A System Admin opens the create form of a unit on level 1, 2 or 3 and loads the board that holds the type mapped on that level
```

```text
The Work Item Types box offers exactly that level's mapped type, says the types come from that level's unit term, shows no 'Pick at least one type' and reports no type as not mapped
```

```text
On a level 3 unit the box offers Initiatives from the level 3 unit term, never the types of the level above the Teams
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

on level \$level\, loading the board that holds \$type offers \$type from the \$unit level

```text
A form pinned to the level above the Teams still offers the right type on level 2, so only the level 3 row catches it
```

###### Obligations




##### Covers

P1

```text
A System Admin loads the board that holds Initiatives on the level 3 create form, sees the box, fills in the states, goes on and presses Create
```

```text
The box offers Initiatives from the level 3 unit term before Create, and the unit is created on level 3 with Initiatives ticked
```

```text
The level 3 unit is saved with its Initiatives
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

saves a level 3 unit with its level 3 type ticked from the board

```text
A form that offers the type but ticks nothing from the board
```

###### Obligations


##### Covers

P1

```text
A System Admin makes a level 3 unit as a copy of another, which opens the edit form of an upper unit
```

```text
The box offers Initiatives from the level 3 unit term, no 'Pick at least one type', no not-mapped line
```

```text
The copy form of a level 3 unit offers level 3's types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

offers the level 3 types when a level 3 unit is made as a copy of another

```text
A create wizard fixed to level 3 while the edit form stays pinned to the level above the Teams
```

###### Obligations


##### Covers

P1

```text
A System Admin opens the settings of a level 3 unit
```

```text
The box offers Initiatives from the level 3 unit term, no 'Pick at least one type', no not-mapped line
```

```text
The settings of a level 3 unit offer level 3's types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

offers the level 3 types in the settings of a level 3 unit

```text
Create and copy forms fixed while the settings form stays pinned to the level above the Teams
```

###### Obligations


##### Covers

P1

```text
The mapping of the connection cannot be read on the level 3 create form
```

```text
The box shows its could-not-load look and offers no types
```

```text
The admin sees the types could not be loaded, not a list or an empty box
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

says the types could not be loaded on level 3\, and offers no other level\'s types

```text
A pinned level: the mapping is read per connection, so this row pins the failure look only and cannot tell a pinned level
```

###### Obligations

None.

##### Covers

P1

```text
The frontend sources are read for any place that names the level right above the Teams
```

```text
Only the listed places tied to that level, a legacy route or a usage-data key name it, no listed place is stale, and a failure lists the offending files
```

```text
No upper-unit form or page reads the level above the Teams in place of its own level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

names it only in the places tied to it\, and lists no place that no longer names it

```text
A pinned level written under another name than the constant is not seen
```

###### Obligations


### S2

##### Covers

P2

```text
An admin removes the only type of the third level after being shown its readers, on an upgraded installation where a second-level unit reads Epic
```

```text
The second-level unit still reads Epic, is not marked as reading no types, and the upgrade notes list no unit needing types
```

```text
After editing the third level the admin finds the second-level unit unchanged and no configuration issue listed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

A\_unit\_on\_the\_second\_level\_keeps\_its\_types\_when\_a\_type\_is\_removed\_from\_the\_third\_level

```text
A fix that only hides the unit from the notes but still empties its types fails the types and flag assertions
```

###### Obligations



##### Covers

P2

```text
An admin asks who reads a type on the third level while a second-level unit reads Epic
```

```text
No unit is named as a reader
```

```text
The removal dialog does not ask the admin to confirm units of another level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

The\_readers\_of\_a\_type\_on\_the\_third\_level\_name\_no\_unit\_of\_the\_second\_level

```text
Returning an empty list for every level would pass here and is caught by the narrowing test that expects the third-level unit named
```

###### Obligations


##### Covers

P2

```text
An admin copies a mapping that drops a type from the third level onto a connection holding a second-level unit and a third-level unit, after seeing the preview
```

```text
The preview shows no unit stopping to read a type, the copy is done, the second-level unit still reads Epic and the third-level unit still reads Initiative
```

```text
Copying a mapping leaves units of every level reading their types
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

A\_copy\_onto\_a\_connection\_with\_second\_and\_third\_level\_units\_leaves\_the\_second\_level\_unit\_reading\_its\_types

```text
A fix that skips narrowing on copy entirely would pass here
```

###### Obligations



##### Covers

P2

```text
An admin removes a type from the third level that a third-level unit reads, after seeing the readers
```

```text
Only the third-level unit is shown as a reader and ends reading no types; the second-level unit still reads Epic
```

```text
Only the unit that read the type is affected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

A\_type\_removed\_from\_the\_third\_level\_narrows\_the\_unit\_that\_reads\_it\_on\_that\_level\_alone

```text
Narrowing no unit at all would leave the shown readers empty and fail the reader assertion
```

###### Obligations



##### Covers

P2

```text
A System Admin opens Structure and terms with upgrade notes to show
```

```text
The box listing configuration issues is headed Configuration issues
```

```text
The admin sees the box named Configuration issues
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

shows a System Admin a unit that reads no types with the way to its settings\, and a type on both levels with Dismiss\, above the Levels box

```text
Any other heading text would fail; a heading that keeps the old words fails the lookup
```

###### Obligations


##### Covers

P2

```text
An admin adds a type to the third level, then asks who reads it, while a second-level unit reads Epic
```

```text
The add is done, the second-level unit still reads Epic and is not flagged, the notes list no unit needing types and no unit is named as a reader
```

```text
Adding a type on one level changes nothing on another level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

A\_unit\_on\_the\_second\_level\_keeps\_its\_types\_when\_a\_type\_is\_added\_to\_the\_third\_level

```text
A fix that narrows nothing on removal would pass the unit assertions here
```

###### Obligations



### S3

##### Covers

P3

```text
Open the Levels table of an organization with two levels, then with three levels (Teams, Portfolios, Programs) as a System Admin with Premium
```

```text
Rows read top level first and Teams last; no row carries a plus; exactly one button, named Add a level above the top level's units, sits above the table
```

```text
The admin sees the top level first, Teams last, and one clear place to add a level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

lists the top level first and the Teams last\, with one Add button above the table and no plus on a row\, given \%s

```text
The rows are top first and the single button exists but a per-row plus remains, or the button sits below the table
```

###### Obligations



##### Covers

P3

```text
Read the Edit and Remove buttons of the three-level Levels table, all levels empty
```

```text
Every row has Edit; Remove exists on the top row only
```

```text
Editing and removing work as before, Remove only for the top level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

keeps Edit on every row and Remove on the top row only

```text
Remove is offered on a level below the top
```

###### Obligations

None.

##### Covers

P3

```text
Press Add a level above Programs, type the four names Solution, Solutions, Outcome, Outcomes and press Add
```

```text
The dialog opens with empty names; the level is saved by one add-on-top call carrying exactly those names, the levels are read again and the dialog closes
```

```text
The new level appears on top after the add
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

saves the typed names as a new top level and reads the levels again

```text
The add is sent with a level below it, or the levels are not read again
```

###### Obligations

None.

##### Covers

P3

```text
Open the Levels table with two levels, then three levels, as a System Admin without Premium, hover and press the Add button
```

```text
The button is disabled, its tooltip says the feature requires a premium license, no dialog opens and nothing is saved
```

```text
The admin learns Premium is needed and no level is added
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

disables Add with the Premium tooltip when \%s exist without Premium and saves nothing

```text
The button is disabled without any tooltip, or only the two-level case is disabled
```

###### Obligations

None.

##### Covers

P3

```text
Open the Levels table with the Teams alone as a System Admin without Premium and press Add a level above Teams
```

```text
The button is enabled and opens the names dialog
```

```text
The second level can still be added without Premium
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

lets an organization with the Teams alone add its second level without Premium

```text
The button is disabled for every count without Premium
```

###### Obligations

None.

##### Covers

P3

```text
Add a level on top of the Teams alone, of two levels and of four levels with all four names typed
```

```text
One LevelAdded usage event reports the new level's place counted from the Teams: Second, Third, FifthOrHigher
```

```text
None directly; usage counts the right place
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

reports the new level on its place from the Teams after an add on top of \%s

```text
The reported place counts from the level below the top instead of the new level
```

###### Obligations

None.

##### Covers

P3

```text
Open the names dialog from the Add button and read its fields; submit an add the server refuses for Premium; submit an add that never answers; look as a viewer
```

```text
Four empty fields without placeholder and Add disabled until all four are typed; the refusal text shows, levels are read again, nothing is reported; Add stays busy while saving; a viewer has no Add button
```

```text
The admin sees why an add failed, never a half-saved level; a viewer cannot add
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

opens the four names empty with no placeholder and keeps Add disabled until all four are typed

```text
The dialog opens prefilled with seeded words or the refusal text is replaced by a generic one
```

###### Obligations

None.

##### Covers

P3

```text
With one level held, open the Levels box as a System Admin and press Add a level above Teams
```

```text
The names dialog opens; nothing is added and no usage is reported until names are saved
```

```text
Adding the second level goes through the same dialog as every other level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

shows level 1 only with one level and opens the names dialog from Add\, without adding or reporting usage yet

```text
Pressing Add still adds a default level at once without asking for names
```

###### Obligations

None.

##### Covers

P3

```text
Add a level on top through the settings hook
```

```text
Every unit list is asked again, the levels are read again and the words are read again
```

```text
Unit pages and words show the new level at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx

asks the Portfolios again after a level is added on top

```text
Only the levels are read again and unit lists stay stale
```

###### Obligations

None.

##### Covers

P3

```text
Add a named level on top through the levels client
```

```text
The four names are posted to the levels with no level below it
```

```text
The server receives exactly the names of the new top level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

adds a named level on top by posting the four names and no level below it

```text
The post still carries a below level
```

###### Obligations

None.

##### Covers

P3

```text
The first-run set-up as a System Admin chooses to keep Teams and Portfolios
```

```text
No level is removed, added on top or renamed and no usage is reported
```

```text
Keeping the levels changes nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

changes nothing when the System Admin chooses to have Teams and Portfolios

```text
The stepper adds a level when the admin keeps the levels
```

###### Obligations

None.

##### Covers

P3

```text
Add levels on top of structures of one to eight levels, with ids spaced as if levels in between had been removed (a gap in ids), including the Teams alone
```

```text
The new level takes the highest id held plus one on the next place; every held level keeps its id and place
```

```text
Levels already used stay as they were
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureAddAnywhereTest\.cs

An\_add\_on\_top\_gives\_the\_new\_level\_the\_highest\_id\_plus\_one\_on\_the\_next\_place\_and\_moves\_no\_held\_level

```text
The level is inserted below the top or an id is reused, the three-level case still ending the same
```

###### Obligations




##### Covers

P3

```text
Add a level with padded names to two levels, with blank names, without Premium, with the Teams alone without Premium
```

```text
Padded names are trimmed and the level lands on top leaving the level right above the leaf unchanged; blank names are all named and refused; a third level is refused without Premium; a second level is still added; nothing changes on a refusal
```

```text
A refused add leaves the structure unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureAddAnywhereTest\.cs

A\_level\_added\_to\_two\_levels\_sits\_on\_top\_and\_the\_level\_right\_above\_the\_leaf\_stays\_the\_same

```text
The level is inserted directly above the leaf
```

###### Obligations

None.

##### Covers

P3

```text
Save a level on top of levels whose ids have a gap, through the level service
```

```text
The saved levels are the held ones with the new level on the next place with the highest id plus one; it is announced once with the level right above the leaf unchanged; refusals announce nothing
```

```text
Levels already used stay as they were
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddAnywhereServiceTest\.cs

A\_level\_saved\_on\_top\_of\_levels\_with\_a\_gap\_in\_their\_ids\_keeps\_every\_held\_id\_and\_place

```text
The new level reuses a free low id or is inserted below the top
```

###### Obligations


##### Covers

P3

```text
Add a level on top as a Premium admin, then add another, then remove the top and add again, with Premium, with a blank name and with a second admin saving first
```

```text
The new level takes the highest id held plus one on the next place; every held level keeps id, place, settings and items; Premium, blank-name and overtaken adds change nothing and announce nothing
```

```text
Levels already used stay as they were and a refused add leaves the structure unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

A\_Premium\_admin\_adds\_a\_level\_on\_top\_and\_it\_gets\_id\_three\_with\_no\_types\_ticked

```text
The level is inserted below the top while the three-level case still ends the same
```

###### Obligations

None.

##### Covers

P3

```text
Two admins add a level on top at once
```

```text
One add is saved; the other is told the levels changed meanwhile and announces nothing
```

```text
The second admin sees the new levels before deciding again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Of\_two\_admins\_adding\_a\_level\_at\_once\_one\_is\_saved\_and\_the\_other\_is\_told\_the\_levels\_changed\_meanwhile

```text
Both adds are saved and two levels appear
```

###### Obligations

None.

##### Covers

P3

```text
Post a level with a below field of 1, then of 9 naming a level that does not exist; post when Premium is missing and when another admin saved first
```

```text
Both below values add on top and are not refused; Premium answers 403 level-needs-premium; an overtaken add answers 409 level-changed-meanwhile
```

```text
Clients that still send a below level keep working and land on top
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs

A\_client\_that\_still\_names\_a\_level\_to\_add\_above\_adds\_on\_top\_and\_is\_not\_refused

```text
An unknown below level is still answered not found
```

###### Obligations

None.

##### Covers

P3

```text
Create a unit on a level added on top of an upgraded installation and refresh it
```

```text
The unit is listed on that level and lists the items of its level
```

```text
Units on a new top level work like units on any level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

A\_unit\_on\_a\_fourth\_level\_is\_listed\_on\_that\_level\_and\_lists\_the\_items\_of\_its\_level\_after\_its\_refresh

```text
The level added for the scenario lands below the top
```

###### Obligations

None.

##### Covers

P3

```text
Scan the frontend sources for places that name a level number
```

```text
Level numbers are named only in the places tied to them
```

```text
None directly; screens do not branch on a level number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

names it only in the places tied to it\, and lists no place that no longer names it

```text
A new place names a level number without being listed
```

###### Obligations


##### Covers

P3

```text
Scan the compiled application and API code for types that build a level
```

```text
Only the structure and the migration copy of given places build a level; no application or API type decides where a level goes
```

```text
None directly; levels are placed in one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

OnlyTheOrganisationStructureDecidesWhereALevelIsPlaced\_NoApplicationOrApiTypeBuildsALevel

```text
A type outside the application and API namespaces places levels, or a type orders levels without building one
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
When a unit is created or edited on any upper level, the form and saved view show that level's own Work Item types, words and board mapping, not those of the level directly above Teams.
```

```text
Observes only the upper levels and units a capture creates or edits; does not see unedited existing units, levels with unusual mappings, or whether the words and board mapping shown equal the stored mapping.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
After the upgrade, an upper unit still shows the Work Item types it showed before the upgrade, and the box listing configuration issues is named Configuration issues.
```

```text
Observes one pre-upgrade fixture and one upgrade path; does not see other data shapes, other upper units, or whether the box name appears on every screen where issues are listed.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A new level can be added only through one button placed above the Levels table, and the Levels table lists the top level first and the Teams level last.
```

```text
Observes the visible add control and table order in captured screens; does not prove no other add path exists (API, other screens, or direct data edits) and does not see orderings under deeper or unusual hierarchies.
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
