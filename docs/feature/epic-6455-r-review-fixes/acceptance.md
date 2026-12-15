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
