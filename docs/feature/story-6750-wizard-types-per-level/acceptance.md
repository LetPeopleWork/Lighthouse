# Acceptance brief: story\-6750\-wizard\-types\-per\-level

## Slices

### S1

##### Covers

P1

```text
An admin asks for the proposed types of ServiceNow, Jira and Azure DevOps on an organisation with four levels
```

```text
ServiceNow Incident on the level where the work is done and no row above; Jira Story and Bug, then Epic, then none; Azure DevOps User Story and Bug, then Feature, then none
```

```text
A new connection starts with the types its tracker is known for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

A\_tracker\_that\_uses\_types\_proposes\_its\_fixed\_list\_for\_each\_level\_it\_fills

```text
Every tracker gets the same create defaults, or ServiceNow also gets a row above the leaf
```

###### Obligations




##### Covers

P1

```text
An admin asks for the proposed types of Linear and CSV
```

```text
No type on any level
```

```text
Trackers without item types start with nothing to map
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

A\_tracker\_without\_item\_types\_proposes\_no\_type

```text
Linear or CSV proposes the Jira list
```

###### Obligations


##### Covers

P1

```text
A new connection stores the lists the admin kept, changed or emptied, then Connection mapping is read
```

```text
Connection mapping shows exactly the stored lists per level, not the proposal
```

```text
Connection mapping shows what the admin kept or changed after Save
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

Connection\_mapping\_shows\_the\_lists\_the\_admin\_kept\_or\_changed

```text
The proposal is stored instead of the admin's lists, or an emptied level keeps its proposal
```

###### Obligations

None.

##### Covers

P1

```text
The wizard stores lists with a list on a level the tracker cannot fill, a Linear connection, a blank type beside a valid list, or a level not held
```

```text
The write is refused with its own reason and Connection mapping shows what it showed before
```

```text
A refused wizard write leaves the connection with its create defaults and the admin is told why
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

A\_refused\_starting\_write\_stores\_nothing

```text
Valid lists beside the refused one are stored, or the refusal reason is wrong
```

###### Obligations

None.

##### Covers

P1

```text
The wizard stores lists for a connection that does not exist
```

```text
Refused as connection not found
```

```text
The wizard reports the connection is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

A\_starting\_write\_for\_a\_connection\_that\_does\_not\_exist\_is\_refused\_as\_not\_found

```text
The write answers done for a missing connection
```

###### Obligations

None.

##### Covers

P1

```text
Generated sequences of wizard writes and admin adds and removals on one new connection of any tracker, with a write first, a write after an admin edit and two writes in a row
```

```text
Connection mapping always equals a model where only the first wizard write and the admin edits change the lists
```

```text
An admin's edits are never lost to the wizard and the wizard stores at most once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

A\_starting\_write\_never\_replaces\_lists\_an\_admin\_stored\_whatever\_the\_order\_of\_writes\_and\_edits

```text
The wizard write replaces lists an admin stored, or a second wizard write replaces the first
```

###### Obligations



##### Covers

P1

```text
An admin chooses ServiceNow and reaches the step after Configuration
```

```text
The stepper labels the step Item types per level, and the step shows its title, the hint proposed for ServiceNow, the Team row with Incident and no row above, and Next enabled
```

```text
The admin sees the tracker's proposed types before creating the connection
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

proposes ServiceNow\'s Incident on the level where the work is done and no row above\, and asks the proposals for the chosen tracker

```text
The step shows Jira's types, a Portfolio row for ServiceNow, or the stepper label is shortened
```

###### Obligations

None.

##### Covers

P1

```text
The levels are still being read when the step opens
```

```text
A lone spinner, no rows, no failure text
```

```text
The admin never sees an empty area that looks like no data
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

shows a lone spinner and no rows while the levels are being read

```text
The step shows an empty row list or the failure text while loading
```

###### Obligations

None.

##### Covers

P1

```text
The proposals cannot be read, or the levels cannot be read, then the admin presses Try again
```

```text
The exact sentence Could not read the levels. Try again. with Try again and Next disabled; after Try again the rows show and Next is enabled
```

```text
The admin can retry and never goes on over a failed read
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

says the levels could not be read when \%s cannot be read\, keeps Next disabled and shows the rows after Try again

```text
Next stays enabled over a failed read, only one of the two reads is guarded, or the sentence differs
```

###### Obligations

None.

##### Covers

P1

```text
The admin removes Bug from the Team row of a Jira proposal and creates the connection
```

```text
The connection is saved first, then its id and the kept lists per level are stored
```

```text
Connection mapping shows the types the admin kept after Save
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

stores the types the admin kept or changed for the saved connection\, after the connection is saved

```text
The unedited proposal is stored or the lists are stored before the connection exists
```

###### Obligations

None.

##### Covers

P1

```text
The saved connection's types are refused as the levels changed meanwhile
```

```text
The save error alert names the refusal and the wizard does not finish
```

```text
The admin is told the types were not stored and edits them on Connection mapping
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

names the refusal in the save error and does not finish when the types are refused after the connection is saved

```text
The refusal is swallowed and the wizard finishes
```

###### Obligations

None.

##### Covers

P1

```text
An admin creates a Linear or a CSV connection
```

```text
The step is skipped and no proposals are asked for
```

```text
Trackers without item types go straight to naming the connection
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

skips the step for \%s\, a tracker without item types\, and asks for no proposals

```text
The step shows for Linear or for CSV
```

###### Obligations

None.

##### Covers

P1

```text
The wizard and Connection mapping routes for proposals and starting types are called by a signed-in viewer and an admin
```

```text
Status and JSON member names as designed
```

```text
The wizard's calls reach the product in the promised shape
```

##### Disposition

NotTested

```text
The wire contract rows for the new routes belong to the wire contract oracle the design names, which is not among this slice's writable files; the existing wire contract test still passes
```

design

##### Covers

P1

```text
A new ServiceNow connection is created through the wizard in the browser and the first Team is created on it
```

```text
The board finds Incident items with no API work-around adding the type
```

```text
A new ServiceNow connection is usable at once
```

##### Disposition

NotTested

```text
A live Playwright observation of the ServiceNow end-to-end spec on the implemented candidate, run by the root; it needs the product and demo data and is no oracle row
```

root

### S2

##### Covers

P2

```text
A signed-in viewer asks the product which connections map each level
```

```text
One entry per held level with its number and the names of the connections that map it, in the promised JSON names
```

```text
The Levels table's call reaches the product in the promised shape
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_reads\_which\_connections\_map\_each\_level

```text
An answer with other member names, a missing level, or a route that refuses a viewer
```

###### Obligations


##### Covers

P2

```text
An admin asks which connections map each level when one Jira connection lists a type on level 1 only and stores an empty list on level 2
```

```text
Level 1 names the connection, level 2 names none
```

```text
The admin can tell level 2 needs setting up and level 1 does not
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsMappedOnTest\.cs

A\_level\_no\_connection\_lists\_a\_type\_on\_names\_no\_connection\_while\_the\_level\_one\_connection\_maps\_names\_it

```text
A stored empty list counted as mapped, or a level reported without its connection names
```

###### Obligations


##### Covers

P2

```text
An admin asks which connections map each level over generated sets of up to five connections of every tracker, with stored lists, empty lists, or nothing stored
```

```text
Each level names exactly the connections whose tracker fills it and that read no item types or list a type on it
```

```text
A level is never reported as set up when no unit there finds items, nor as not set up when a connection maps it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsMappedOnTest\.cs

A\_level\_names\_exactly\_the\_connections\_that\_map\_it\_in\_every\_generated\_world

```text
A Linear or ServiceNow connection counted on a level its tracker cannot fill, or a connection with nothing stored ignored
```

###### Obligations



##### Covers

P2

```text
The admin opens the Levels table while the mapping is still loading
```

```text
The table shows at once with a Mapped column and no marker and no could-not-read text
```

```text
A level never reads not set up yet by mistake
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx

shows the table at once and marks no level while the mapping is on its way

```text
A marker shown for every level until the mapping arrives
```

###### Obligations

None.

##### Covers

P2

```text
The admin opens the Levels table when the mapping cannot be read, then presses Try again
```

```text
The Mapped cell of the level row reads Could not read with Try again, table kept, no marker; after the retry the unmapped level is marked
```

```text
The admin is told the mapping could not be read, never that a level is not set up
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx

says could not read with Try again\, keeps the table and marks no level\, then marks the unmapped level once the retry answers

```text
Not set up yet shown on failure, a page-level message instead of the cell, or Try again that does not ask again
```

###### Obligations

None.

##### Covers

P2

```text
The admin opens the Levels table once the mapping is read, level 1 mapped on two connections and level 2 on none
```

```text
Level 1 names both connections with no marker; only level 2 reads not set up yet with a link Set up in Connection mapping to the Connection mapping tab
```

```text
The admin sees which level needs setting up and can go there
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx

names every connection on a mapped level\, marks only the unmapped level and links it to Connection mapping

```text
The marker on the mapped level, only one of its connections shown, or a link to the wrong place
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a ServiceNow connection, the create-connection wizard step Item types per level proposes exactly ServiceNow Incident on level 1 and nothing on the level above or higher levels, with one row per level the organisation has.
```

```text
Does not show proposals for the other trackers (Jira, Azure DevOps) or for an organisation with a different level count than the one exercised.
```

yes

no

None.

#### E2

##### Promises

P1

```text
For Jira and Azure DevOps the same step proposes the fixed types per level: Jira Story and Bug and Jira Epic above it; Azure DevOps User Story and Bug and Feature above it; higher levels none.
```

```text
Does not show whether the proposals are the same after a reload, or if an admin changed a proposed type before saving.
```

yes

no

None.

#### E3

##### Promises

P1

```text
After the admin saves the wizard with the types kept or changed, Connection mapping shows exactly those types for each level after Save.
```

```text
Does not show persistence across a new browser session, nor types removed from the proposal and then saved.
```

yes

no

None.

#### E4

##### Promises

P1

```text
Creating a Linear or CSV connection skips the Item types per level step entirely.
```

```text
Does not show whether a Linear or CSV connection that skipped the step is usable afterwards, only that the step is absent.
```

yes

no

None.

#### E5

##### Promises

P1

```text
While the levels load, the Item types per level step shows only a lone spinner; when the levels cannot be read it shows "Could not read the levels. Try again." with Try again and Next disabled, and Try again reloads the levels.
```

```text
Relies on forcing a slow or failing read; does not show timing of the transition from spinner to content, nor a late answer landing after a retry.
```

yes

yes

None.

#### E6

##### Promises

P2

```text
In the Levels table of Organization, a level that no connection maps shows the marker "not set up yet" with a link "Set up in Connection mapping" that opens Connection mapping.
```

```text
Does not show the marker when several connections exist or when a mapping is removed without reloading the table.
```

yes

no

None.

#### E7

##### Promises

P2

```text
A level mapped on a connection shows no marker in the Levels table.
```

```text
Does not show a level mapped on a second connection with a different tracker, nor the state after its mapping is deleted.
```

yes

no

None.

#### E8

##### Promises

P2

```text
The Levels table shows no marker while the mapping is loading, shows "Could not read" with Try again when the mapping cannot be read, and never shows "not set up yet" during loading or failure.
```

```text
Relies on forcing a slow or failing mapping read; does not show whether Try again recovers the table or a late answer overwrites a retry.
```

yes

yes

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

#### E7

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

#### E8

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe starting-types-show (public harness probe, one run, exit 0). Raw lines, unjoined: (1) proposal ServiceNow: 1:Incident (no level 2 entry). (1) proposal Jira: 1:Story,Bug|2:Epic. (1) proposal AzureDevOps: 1:User Story,Bug|2:Feature. (1) proposal Linear: 1:|2: (empty). (1) proposal Csv: 1:|2: (empty). (2) chosen lists: wrote Story on level 1 and Epic, Spike on level 2 (answer 204); Connection mapping then shows 1:Story|2:Epic,Spike. (3) second write: first answered 204, a second write over the stored list answered 409; Connection mapping still shows 1:Incident (the first write stands). Connection identity: the probe output names no connection on any line. Line (3) shows a first write of Incident, while line (2) wrote Story, so lines (2) and (3) are not the same write; they are treated as separate connections and not joined. The 'as expected' text is the probe own comparison and is not used as the verdict. Level count of the organisation and higher levels are not shown beyond level 2.
```

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

### E2

met

#### Observations

```text
Probe starting-types-show (public harness probe, one run, exit 0). Raw lines, unjoined: (1) proposal ServiceNow: 1:Incident (no level 2 entry). (1) proposal Jira: 1:Story,Bug|2:Epic. (1) proposal AzureDevOps: 1:User Story,Bug|2:Feature. (1) proposal Linear: 1:|2: (empty). (1) proposal Csv: 1:|2: (empty). (2) chosen lists: wrote Story on level 1 and Epic, Spike on level 2 (answer 204); Connection mapping then shows 1:Story|2:Epic,Spike. (3) second write: first answered 204, a second write over the stored list answered 409; Connection mapping still shows 1:Incident (the first write stands). Connection identity: the probe output names no connection on any line. Line (3) shows a first write of Incident, while line (2) wrote Story, so lines (2) and (3) are not the same write; they are treated as separate connections and not joined. The 'as expected' text is the probe own comparison and is not used as the verdict. Level count of the organisation and higher levels are not shown beyond level 2.
```

### E3

met

#### Observations

```text
Probe starting-types-show (public harness probe, one run, exit 0). Raw lines, unjoined: (1) proposal ServiceNow: 1:Incident (no level 2 entry). (1) proposal Jira: 1:Story,Bug|2:Epic. (1) proposal AzureDevOps: 1:User Story,Bug|2:Feature. (1) proposal Linear: 1:|2: (empty). (1) proposal Csv: 1:|2: (empty). (2) chosen lists: wrote Story on level 1 and Epic, Spike on level 2 (answer 204); Connection mapping then shows 1:Story|2:Epic,Spike. (3) second write: first answered 204, a second write over the stored list answered 409; Connection mapping still shows 1:Incident (the first write stands). Connection identity: the probe output names no connection on any line. Line (3) shows a first write of Incident, while line (2) wrote Story, so lines (2) and (3) are not the same write; they are treated as separate connections and not joined. The 'as expected' text is the probe own comparison and is not used as the verdict. Level count of the organisation and higher levels are not shown beyond level 2.
```

### E4

unmet

#### Observations

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

### E5

unmet

#### Observations

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:01Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

### E6

unmet

#### Observations

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

### E7

unmet

#### Observations

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```

### E8

unmet

#### Observations

```text
Coverage attempt, no admitted public command shows the create-connection wizard UI, the Item types per level step (title, hint, spinner, Could not read, Next disabled), the Linear/CSV step skip, the Organization Levels table marker, its loading or failed states, or Try again. Admitted list in .nwave/examine.json has no wizard or Levels-table probe; only starting-types-show touches the proposal and write API. The examination workspace index read returned no published files. First starting-types-show probe run was killed at the 120s shell limit (exit 137) with no output; a second run with a longer background limit completed. No further probe was run, per the three-probe budget.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-21T12:50:02Z
```

```text
Maintainer waived the observation gap on 2026-12-21 (M46): the admitted public commands print proposals and stored mappings but cannot render the wizard step or the Levels table, so the examiner could not observe this row.
```

```text
Covered by the slice oracles: CreateConnectionWizard.itemTypesStep.test.tsx (wizard rows, Linear and CSV skip, spinner and failure look), LevelsBox.mappedOn.test.tsx (marker, link, loading and failure looks), StartingTypesAtTheServicePortTest and LevelsMappedOnTest (backend rules); REDs observed before craft and all green at the accepted candidate.
```
