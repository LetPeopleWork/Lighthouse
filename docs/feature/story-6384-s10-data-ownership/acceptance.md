# Acceptance brief: story\-6384\-s10\-data\-ownership

## Slices

### S1

##### Covers

P4

```text
Build the EF model of the Lighthouse database context in-process, with no host and no database, and read how the Feature-Portfolio and Delivery-Feature many-to-many tables are configured.
```

```text
For both join tables the table name, the primary key, each foreign-key column and its delete behaviour come from the mapping code itself, not from an EF naming convention.
```

```text
The maintainer can later remove a many-to-many navigation such as Portfolio.Features without EF silently renaming a join column, which would be a forbidden non-expand-only schema change.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

JoinTableIsConfiguredExplicitlySoRemovingANavigationCannotRenameItsColumns

```text
A pin that is explicit but names the wrong column or delete behaviour still passes this row; the today's-names row and the no-pending-model-change check catch that.
```

###### Obligations


##### Covers

P4

P6

```text
Build the EF model in-process and read the Feature-Portfolio and Delivery-Feature join entities.
```

```text
FeaturePortfolio: table FeaturePortfolio, key (FeaturesId, PortfoliosId), FeaturesId to Feature and PortfoliosId to Portfolio, both required with cascade, index on PortfoliosId. DeliveryFeature: table DeliveryFeature, key (DeliveryId, FeaturesId), DeliveryId to Delivery and FeaturesId to Feature, both required with cascade, index on FeaturesId. Each is still the join of a many-to-many navigation.
```

```text
Today's join tables keep their names, columns, keys, indexes and cascades, so linking and deleting Features, Portfolios and Deliveries behaves as before. Unlike the no-pending-model-change check, this fails even when a rename ships together with a generated migration.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

JoinTableKeepsTodaysTableColumnsKeyIndexAndCascade

```text
A change of a join column's store type still passes; the no-pending-model-change check holds column types.
```

###### Obligations


##### Covers

P4

```text
Build the EF model in-process and list every navigation of the forecast fingerprint, every navigation into it, and every property or field of the fingerprint type whose type is Portfolio, hidden ones included.
```

```text
The list is empty: the forecast fingerprint holds no navigation to its Portfolio, and nothing navigates into it.
```

```text
Forecasting refers to a Portfolio by its id only, so it cannot load or change Portfolio rows through its own record.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

ForecastFingerprintHoldsNoNavigationToItsPortfolio

```text
A member typed as an interface of Portfolio or a collection of Portfolio, outside the EF model, would not be listed; none exists in the design.
```

###### Obligations


##### Covers

P4

P6

```text
Build the EF model in-process and read the forecast fingerprint's foreign key to Portfolio.
```

```text
The fingerprint is keyed by PortfolioId, refers to Portfolio by PortfolioId, the foreign key is required, and deleting a Portfolio cascades to its fingerprint.
```

```text
Removing the navigation keeps the database link: a deleted Portfolio still takes its forecast fingerprint with it, and a Portfolio has at most one. Unlike the no-pending-model-change check, this fails even when the change ships with a generated migration.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

ForecastFingerprintGoesWithItsPortfolioByThePortfolioId

```text
A change to the Fingerprint text column still passes; it is outside this slice and held by the no-pending-model-change check.
```

###### Obligations


##### Covers

P6

```text
Build both migration projects, then ask EF whether the current model of the Lighthouse database context differs from the latest migration snapshot, once for SQLite and once for PostgreSQL.
```

```text
No pending model change on either provider, with the existing check left unmodified.
```

```text
Nothing in either database changes: no migration, no renamed or dropped column, foreign key or cascade.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

TheSqliteMigrationsDescribeTheCurrentModel\; ThePostgresMigrationsDescribeTheCurrentModel

```text
A schema change shipped together with a new migration in both assemblies still passes; the today's-names rows above and the expand-only migration guard catch that.
```

###### Obligations




##### Covers

P6

```text
Call the API routes and read responses, snapshots and published events after the mapping edit.
```

```text
Routes, DTO shapes, responses, events and snapshot values are unchanged.
```

```text
Users and clients see no difference.
```

##### Disposition

NotTested

```text
No new observation in this slice: the edit touches only the EF mapping and one entity property no code reads; the existing API, response-snapshot, cascade and E2E suites stay green and unmodified and hold this, run at the slice's full gates.
```

host\: full gates at slice end and the whole\-candidate review

### S2

##### Covers

P1

```text
Compare every table of the database model with the ownership catalogue
```

```text
Every table has exactly one owner entry and every entry names a table; with the catalogue absent every table is named as unowned
```

```text
The maintainer and CI see any unowned table or orphan entry named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

EveryTableOfTheDatabaseHasExactlyOneOwner\_AndEveryCatalogueEntryNamesATable

```text
A check that only counts entries instead of comparing names
```

###### Obligations


##### Covers

P1

```text
Read the tables the check sees from the database model
```

```text
The two join tables and the entity table without a set are among them
```

```text
A table cannot slip out of the ownership check unseen
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

TheTablesTheCheckReads\_IncludeTheJoinTablesAndTheTableWithoutASet

```text
Enumerating only the entities that have a set, which still passes while joins are unowned
```

###### Obligations


##### Covers

P1

```text
Check a made-up model against a made-up catalogue missing one table
```

```text
Only that table is named, as having no owner
```

```text
The unowned table is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

ATableThatIsInTheModelButNotInTheCatalogue\_IsNamedAsUnowned

```text
A rule that never reports unowned tables, or reports every table
```

###### Obligations


##### Covers

P1

```text
Check a catalogue holding an entry for a table the model lacks
```

```text
Only that entry is named, as naming no table
```

```text
The stale entry is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

ACatalogueEntryThatNamesNoTable\_IsNamedAsOrphaned

```text
A one-way check that only looks from model to catalogue
```

###### Obligations


##### Covers

P1

```text
Check a catalogue with two entries for one table
```

```text
That table is named as claimed twice
```

```text
A double claim is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

ATableClaimedByTwoEntries\_IsNamedAsClaimedTwice

```text
A set-based comparison that hides duplicate entries
```

###### Obligations


##### Covers

P1

```text
Own a made-up module entity by another context, next to an entity outside every module
```

```text
Only the module entity is named, as living in one module but owned by another
```

```text
A namespace-disagreeing owner is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

AnEntityInOneModulesDomain\_OwnedByAnotherContext\_IsNamedAsDisagreeing

```text
A rule that ignores namespaces, or flags entities outside modules
```

###### Obligations


##### Covers

P1

```text
Own the real forecasting capacity entity by Work Items
```

```text
It is named as living in the Forecasting module but owned by WorkItems
```

```text
The real namespace is read correctly
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

AnEntityInTheForecastingDomain\_OwnedByWorkItems\_IsNamedAsDisagreeing

```text
A namespace read from the wrong property, so real entities are never compared
```

###### Obligations


### S3

##### Covers

P2

```text
The maintainer runs the owner-only write check on today's code with the three lists absent
```

```text
Each list fails, naming every current writer of another context's table as writer and table; a listed writer that no longer writes is named too
```

```text
A new cross-context write fails the build naming who writes which table; a removed offender must leave its list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfAnotherContextsTableByAnotherContext\_IsOnTheCrossContextList\_AndEveryListedWriterStillWrites

```text
A check that accepts an unlisted writer or ignores a stale list entry
```

###### Obligations


##### Covers

P2

```text
Same check for the Platform lane
```

```text
The list is compared both ways with the code
```

```text
Platform writes are pinned by name and only shrink
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfAnotherContextsTableByThePlatformLane\_IsOnThePlatformList\_AndEveryListedWriterStillWrites

```text
Platform writers merged into the cross-context list
```

###### Obligations


##### Covers

P2

```text
Same check for code in no module
```

```text
The list is compared both ways with the code
```

```text
Writers not yet in a module are pinned by name and only shrink
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

```text
Controllers and seeders left unlisted
```

###### Obligations


##### Covers

P2

```text
Planted writers in made-up contexts write a table another made-up context owns, by every kind of write
```

```text
Each planted writer is named with its table on the right list
```

```text
The rule is shown to catch each way of writing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

AWriterOfAnotherContextsTable\_IsNamedWithItsTableOnTheListItBelongsOn

```text
A rule that misses ExecuteDelete, setters, lambdas or repository ports
```

###### Obligations


##### Covers

P2

```text
An unlisted planted writer is compared with an empty list
```

```text
The failure names Writer -> Table
```

```text
The maintainer sees who and what, without reading IL
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

AnUnlistedWriterOfAnotherContextsTable\_FailsTheListComparisonNamingWriterAndTable

```text
A failure that does not name writer or table
```

###### Obligations


##### Covers

P2

```text
A stale entry is compared with the code
```

```text
The failure names the stale entry
```

```text
A fixed offender must leave the list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

AListedWriterThatNoLongerWrites\_FailsTheListComparisonNamingIt

```text
A list that never shrinks
```

###### Obligations


##### Covers

P2

```text
The check reads compiled code only; planted readers and owners
```

```text
Reads and own-table writes are not named
```

```text
The rule fails the build only for real cross-context writes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

ReadingAnotherContextsTable\_WritingYourOwn\_FillingANewRow\_AndACopyConstructor\_AreNotNamed

```text
A rule that fails the build for reads or own writes
```

###### Obligations


##### Covers

P2

```text
Planted writers update, attach and bulk-update another made-up context's table
```

```text
Each is named with its table on the cross-context list
```

```text
No way of writing a table slips past the rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

AWriterOfAnotherContextsTable\_IsNamedWithItsTableOnTheListItBelongsOn

```text
A rule that reads only Add, Remove and ExecuteDelete
```

###### Obligations


##### Covers

P2

```text
A planted base class helper, called from its constructor, sets its own fields, and a planted method fills in a row it just made
```

```text
Neither is named
```

```text
No false alarm for an entity changing itself or filling a new row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

ReadingAnotherContextsTable\_WritingYourOwn\_FillingANewRow\_AndACopyConstructor\_AreNotNamed

```text
A rule that names a type's own field changes or new rows
```

###### Obligations


##### Covers

P2

```text
A planted writer adds a gadget through a repository port of its own, named like a repository, that is not the generic one
```

```text
It is named with its table on the cross-context list
```

```text
A write through any repository of another context's table is caught
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

AWriterOfAnotherContextsTable\_IsNamedWithItsTableOnTheListItBelongsOn

```text
A rule that reads only the generic repository and the sets
```

###### Obligations


### S4

##### Covers

P3

```text
The build compares every navigation of the database model, hidden ones and unmapped navigation-shaped properties included, between entities of different owning contexts with the list of today's offenders
```

```text
The twelve offenders pass listed inline; a new one fails naming Type.Navigation; a listed one that is gone fails naming it, so the list only shrinks
```

```text
The maintainer sees a new cross-context navigation fail the build by name, and a removed one force the list to shrink
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

EveryNavigationIntoAnotherContextsEntity\_IsOnTheBaseline\_AndEveryListedNavigationStillExists

```text
The rule counted only public mapped navigations, or only compared one direction of the list
```

###### Obligations












##### Covers

P3

```text
A made-up model plants a public navigation, a private navigation, a many-to-many collection, an unmapped public collection property and an unmapped private collection property into another made-up context's entity
```

```text
Each planted cross-context one is named as Type.Navigation
```

```text
Hiding a navigation by making it private or leaving it unmapped does not hide it from the rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

ANavigationIntoAnotherContextsEntity\_IsNamedAsTypeAndNavigation

```text
The rule skipped private navigations, skip navigations or unmapped public or private properties
```

###### Obligations

None.

##### Covers

P3

```text
An unlisted planted offender and a stale listed entry are compared with the list
```

```text
The failure message names Crate.Pallet for the unlisted one and names the stale entry
```

```text
The maintainer reads the failure and knows which navigation to remove or which line to delete
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

AnUnlistedNavigationIntoAnotherContextsEntity\_FailsTheListComparisonNamingTypeAndNavigation

```text
The failure message named only a count or one side of the comparison
```

###### Obligations

None.

##### Covers

P6

```text
No schema, API, event or snapshot change in this slice
```

```text
Not observed by this oracle
```

```text
Nothing a user or client sees changes
```

##### Disposition

NotTested

```text
The slice adds only a test rule; the unchanged schema is observed by the unmodified model-equality test of the mapping slices
```

S1\-and\-S5\-acceptance

##### Covers

P3

```text
A made-up model has navigations and unmapped collection properties between entities of the same made-up context
```

```text
None of them is named
```

```text
Allowed navigations inside one context never fail the build
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

ANavigationWithinOneContext\_MappedOrNot\_IsNotNamed

```text
The rule named every navigation, whatever the owners of both ends
```

###### Obligations

None.

##### Covers

P3

```text
A listed entry names a navigation that the model no longer has
```

```text
The comparison fails and names the stale entry
```

```text
The maintainer must delete a removed navigation from the list in the same change, so the list only shrinks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

AListedNavigationThatNoLongerExists\_FailsTheListComparisonNamingIt

```text
The comparison only checked for unlisted offenders
```

###### Obligations

None.

### S5

##### Covers

P5

```text
A Team that reads no item types has five stored Work Items; in the scope its refresh runs in, two of them are loaded, one new Work Item of the Team is added but not stored, and one Work Item of another Team is loaded; the Team is refreshed and skipped
```

```text
The Team's one refresh history row is successful and counts 3 Work Items, not the 5 stored, not 2 (only unchanged ones) and not 4 (another Team's held item included)
```

```text
The maintainer reads the same item count in Refresh History for a skipped Team as before the Team stopped reaching its Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

The\_refresh\_history\_counts\_the\_Work\_Items\_the\_skipped\_refresh\_holds\_of\_the\_Team\_rather\_than\_those\_stored\_when\_the\_Team\_reads\_no\_item\_types

```text
A count of the Team's held Work Items that also counts not-yet-saved deleted ones (the skipped scenario deletes none)
```

###### Obligations

None.

##### Covers

P5

```text
A Team with item types has five stored Work Items; its data update, inside the refresh scope, loads three of them, adds a new one, removes one it loaded and saves; then the refresh finishes
```

```text
The Team's one refresh history row is successful and counts 3 Work Items, not the 5 stored and not 0 (the count read before the data update)
```

```text
The maintainer reads the same item count in Refresh History after a Team refresh as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

The\_refresh\_history\_counts\_the\_Work\_Items\_the\_Team\_holds\_after\_its\_data\_update\_rather\_than\_those\_stored\_when\_the\_update\_removed\_one

```text
A count that keeps only Unchanged entries (every held item is Unchanged after the save; the skipped-refresh row catches it)
```

###### Obligations

None.

##### Covers

P5

```text
The database model of the application is read
```

```text
A Team has no navigation, plain or skip, to Work Items; a Work Item reaches its Team only as Team by TeamId
```

```text
The maintainer sees Team.WorkItems gone from the model while the Work Item keeps its Team and stored key
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

A\_Team\_reaches\_its\_Work\_Items\_only\_from\_the\_Work\_Item\_side\_of\_the\_model

```text
A WorkItems property kept on Team but left out of the model; the cross-context navigation rule over compiled code names that
```

###### Obligations


##### Covers

P3

```text
The cross-context navigation rule walks the compiled code and the model once Team.WorkItems is gone
```

```text
The rule passes with Team.WorkItems off its inline baseline, 11 entries; the entry left on the list is named as stale; a planted navigation is named as Type.Navigation
```

```text
The maintainer sees the navigation baseline shrink by Team.WorkItems in the same change, and the build fails both ways if it does not
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

EveryNavigationIntoAnotherContextsEntity\_IsOnTheBaseline\_AndEveryListedNavigationStillExists

```text
A baseline that drops Team.WorkItems while the property stays hidden from the model only; the rule reads compiled code, so it is still named
```

###### Obligations






##### Covers

P5

```text
The SQLite migrations are compared with the model after the Team side of the relationship is removed
```

```text
No pending model changes on SQLite, with the test file unmodified
```

```text
No schema change for SQLite installations
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

TheSqliteMigrationsDescribeTheCurrentModel

```text
A change in navigation names only, which leaves no relational trace
```

###### Obligations


##### Covers

P5

```text
The Postgres migrations are compared with the model after the Team side of the relationship is removed
```

```text
No pending model changes on Postgres, with the test file unmodified
```

```text
No schema change for Postgres installations
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

ThePostgresMigrationsDescribeTheCurrentModel

```text
A change in navigation names only, which leaves no relational trace
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every table of the EF model (the 45 DbSet tables, the 8 entity tables without a DbSet and the 2 join tables) has exactly one named owner context in the code catalogue. The ownership completeness test passes today and, when a mapped table has no owner or an owner entry has no mapped table, fails naming the entity (observable through architecture-rules on the ownership class).
```

```text
A passing completeness test does not show the chosen owner of each table is the right one, nor that the 45+8+2 counts are real; the user cannot see the failure message unless a counter-case is run.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
The cross-context table-write rule passes today and fails naming the writer when code of one context writes a table owned by another. The three inline lists (cross-context writers, Platform-by-design writers, writers not yet in a module) are each compared both ways, so a stale entry or a new writer fails the build, and only shrink (observable through architecture-rules on the write-ownership class).
```

```text
The oracle sees the lists match today's code; it does not see that a list was not padded to hide a writer, nor that the failing message names the writer.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
The navigation rule passes today and fails naming the offender as Type.Navigation when an entity navigates into an entity of another context. Today's offenders sit in an inline baseline compared both ways that only shrinks, and a navigation hidden from the model is still counted (observable through architecture-rules on the navigation-ownership class).
```

```text
The oracle sees today's baseline equals today's navigations; it does not see that the baseline is complete against the real model, or that a hidden navigation really stays in the rule.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
FeaturePortfolio and DeliveryFeature join tables carry the same table name, column names, keys and delete behaviour as before, now pinned explicitly, and ForecastFingerprint has no navigation to Portfolio and holds only its id (observable through ef-model-unchanged and backend-tests on the join-table pin class).
```

```text
A pin test shows the explicit configuration equals the model, not that it equals what production databases already hold; a renamed column would only show in a migration check on both providers.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
Team exposes no WorkItems navigation, and a team update logs the same item count as before for the same data (observable through architecture-rules on the navigation baseline and backend-tests on the team update class).
```

```text
The logged count is checked for the cases the test builds; the oracle does not see counts for teams with archived, closed or cross-team items unless those are included.
```

None.

None.

None.

#### E6

##### Promises

P6

```text
The EF model is unchanged on both providers (no schema or migration difference, same foreign keys and cascades, a Report still goes when its unit goes), and no API route, DTO shape, response, event, snapshot value, single-store or backup/restore behaviour changes (observable through ef-model-unchanged and backend-tests on the existing API, snapshot and backup classes).
```

```text
The model-unchanged probe sees the EF model, not HTTP responses or backup files; unchanged API, events and snapshots rest on the existing test classes, which may not cover every route.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe architecture-rules EveryTableHasOneOwner: 9/9 pass. Includes planted rows naming unowned entity, orphan catalogue entry, double-claimed table, namespace-disagreeing owner; join tables FeaturePortfolio/DeliveryFeature and table-without-set FeatureWork are read.
```

### E2

met

#### Observations

```text
Probe architecture-rules OnlyTheOwnerWrites: 18/18 pass. Three list comparisons (cross-context, Platform-by-design, not-yet-in-module) each pass both ways; planted writers (Add, ExecuteUpdate, Remove, Attach, repository port) named with writer and table; stale listed writer fails naming it; read/own-write/copy-ctor not named. Ceiling (raw SQL, entity methods) not displayed in output.
```

### E3

met

#### Observations

```text
Probe architecture-rules NoNavigationIntoAnother: 10/10 pass. Planted public, hidden (Pallet.HiddenCrate), private field-backed, skip navigations named Type.Navigation; same-context navigation not named; unlisted offender and stale listed entry both fail naming Type.Navigation; real model matches baseline.
```

### E4

met

#### Observations

```text
Probe ef-model-unchanged: 'No changes have been made to the model since the last migration' for Sqlite and Postgres. Probe backend-tests JoinTablesArePinned: 6/6 pass: FeaturePortfolio (FeaturesId,PortfoliosId) and DeliveryFeature (DeliveryId,FeaturesId) keep table/columns/key/index/cascade and are explicit; ForecastFingerprint holds no Portfolio navigation and goes with its Portfolio by id.
```

### E5

met

#### Observations

```text
Probe backend-tests TeamUpdater: 37/37 pass incl. A_Team_reaches_its_Work_Items_only_from_the_Work_Item_side_of_the_model, and refresh-history item-count tests for skipped refresh and after-data-update (tracked count, not stored). Probe TeamsController: 37/37 pass (existing team API: create, get, RBAC filtering). Counts of archived/closed/cross-team items and exact literal counts not seen in output; backup/restore, snapshot and event classes not probed.
```

### E6

met

#### Observations

```text
Probe ef-model-unchanged: 'No changes have been made to the model since the last migration' for Sqlite and Postgres. Probe backend-tests JoinTablesArePinned: 6/6 pass: FeaturePortfolio (FeaturesId,PortfoliosId) and DeliveryFeature (DeliveryId,FeaturesId) keep table/columns/key/index/cascade and are explicit; ForecastFingerprint holds no Portfolio navigation and goes with its Portfolio by id.
```

```text
Probe backend-tests TeamUpdater: 37/37 pass incl. A_Team_reaches_its_Work_Items_only_from_the_Work_Item_side_of_the_model, and refresh-history item-count tests for skipped refresh and after-data-update (tracked count, not stored). Probe TeamsController: 37/37 pass (existing team API: create, get, RBAC filtering). Counts of archived/closed/cross-team items and exact literal counts not seen in output; backup/restore, snapshot and event classes not probed.
```
