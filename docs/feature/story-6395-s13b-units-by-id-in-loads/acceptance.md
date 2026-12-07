# Acceptance brief: story\-6395\-s13b\-units\-by\-id\-in\-loads

## Slices

### S1

##### Covers

P1

```text
Run the IL rule over the compiled backend
```

```text
No type outside the closed set of navigation declarers reads, sets, loads or maps the Team of Feature work, the Teams of a Feature or the Teams of a Portfolio; the reader list is empty and compared both ways; a made-up offender per member, per setter, per lambda and per query load is named; the exempt declarers are not
```

```text
The maintainer sees one rule name every remaining user of the unit navigations, then pass once readers use the leaf unit id and ask the unit port for names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureWorkHoldsTheLeafUnitIdArchUnitTest\.cs

NothingReadsTheUnitsOfAFeatureItsWorkOrAPortfolio\_SoTheListOfReadersIsEmpty

```text
A reader that only moves from the getter to a query include or a mapped handle, or a reader hidden in a lambda or async method, would pass; the scan counts handles and walks compiler-made types
```

###### Obligations


##### Covers

P3

```text
Existing API, DTO, reader, snapshot and event tests and the EF model check run unmodified after the readers move
```

```text
They stay green; no table, column, key or join table changes
```

```text
Nothing a user sees or the database stores changes
```

##### Disposition

NotTested

```text
Carried by the existing unmodified API, DTO and reader tests and NoPendingModelChangesTest; this oracle adds no second observation of it
```

crafter

### S2

##### Covers

P1

```text
Build the database model of the application for SQLite and for PostgreSQL without connecting, and look at a Feature's work and the Feature
```

```text
A Feature's work has no navigation to its Team, the Team none back to the work, and neither the work nor the Feature has a member that holds a Team or a list of Teams
```

```text
Loading a Feature can no longer load the Team on the other side of the Work Items and Organisation boundary; a failure names each remaining member, such as FeatureWork.Team and Feature.Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.FeatureWorkHoldsOnlyTheTeamIdAndNoWayToLoadTheTeam

```text
A Team reached through an inherited base-class member of the work or Feature, or through another entity type the work navigates to; the IL rule on the navigations-into-another-context list covers that wider net
```

###### Obligations


##### Covers

P3

P1

```text
Build the database model for SQLite and for PostgreSQL without connecting, and read the foreign key from a Feature's work to its Team
```

```text
The foreign key is still there on column TeamId, required, pointing at the Team's id, deleting with the Team, and named FK_FeatureWork_Teams_TeamId, in table FeatureWork
```

```text
Deleting a Team still deletes the work rows assigned to it, and the stored schema does not change when the navigation goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.FeatureWorkStillPointsAtItsTeamByTodaysForeignKey

```text
A second, extra foreign key, or a changed type or nullability of the TeamId column itself; the pending-model-changes check on both providers catches those
```

###### Obligations



##### Covers

P3

```text
Build the database model for SQLite and for PostgreSQL without connecting, and read the indexes of a Feature's work
```

```text
A unique index on FeatureId then TeamId exists and is named IX_FeatureWork_FeatureId_TeamId
```

```text
A Feature still holds at most one work row per Team after the navigation goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.AFeatureHoldsAtMostOneWorkRowPerTeam

```text
Losing the separate index on TeamId alone; the pending-model-changes check on both providers catches that
```

###### Obligations



##### Covers

P3

```text
Compare the database model in code with the latest migration snapshot of SQLite and of PostgreSQL after the navigation is removed
```

```text
No pending model change on either provider, with the check left unmodified
```

```text
Removing the navigation changes no table, column, foreign key, cascade or index the database stores
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

NoPendingModelChangesTest

```text
A schema change recorded together with a new migration and snapshot; the expand-only migration guard and the slice review catch a new migration
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Loading a Feature's work shows only the id of its leaf unit; the unit's name still appears wherever a user sees it, taken through the unit reader, and the Team no longer arrives with the Feature.
```

```text
The oracle sees structure and load shape; it does not show that every screen, DTO and event still names the right unit, including for a Feature whose unit was renamed or removed.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A Portfolio no longer carries its Features: asking for a Portfolio's Features goes to Work Items and returns the same Features, and the rules over them (for example membership and limits) still hold; loading a Portfolio does not load the Feature graph.
```

```text
The oracle does not show every reader of a Portfolio's Features, nor that rules such as add, remove and cascade behave the same for an empty, large or archived Portfolio.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user sees no change and the stored data is unchanged: API responses, DTOs, snapshots, events and the database schema (tables, columns, keys, cascades) stay the same, and no existing test or architecture rule was loosened.
```

```text
Green tests do not show unchanged output on real data; edited or deleted tests could hide a change, and the oracle does not compare response bodies before and after.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
The architecture rules for B list no user, and the cross-context navigation list no longer contains Feature.Teams, FeatureWork.Team or Portfolio.Features, with the lists compared in both directions.
```

```text
A list can shrink while the navigation survives under another name, and a rule cannot prove that nothing else reaches the removed edges.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
The after-run for the unit side and the Portfolio load is on record in the KPI 13 measurements using the baseline's method, and the catalogue entries for these two navigations are closed.
```

```text
A recorded number does not show it was measured the same way as the baseline or that load really dropped; closed entries do not show the navigation is gone.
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
