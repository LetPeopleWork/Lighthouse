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
