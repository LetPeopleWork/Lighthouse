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


### S3

##### Covers

P2

```text
Run the IL rule over the compiled backend and list every production type that reads, sets, loads or maps a Portfolio's Features
```

```text
Only the Portfolio and the model that maps its Features use them; the list of users is empty, so a Work Item service reading the Portfolio's Features or a repository including them is named and fails the rule
```

```text
The maintainer sees no code outside the Portfolio and the model reading the Portfolio's Features, so readers ask Work Items for them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

NothingOutsideThePortfolioReadsItsFeatures\_SoTheListOfReadersIsEmpty

```text
A reader that reaches the Features only inside a lambda, an async method or an Include expression
```

###### Obligations


##### Covers

P2

```text
Feed the rule made-up types that read, set, include or lambda-read a Portfolio-like member Features, plus one that reads another member and one Delivery-like type with its own Features
```

```text
Each made-up reader of the Portfolio-like Features is named with the member, lambdas are named with the writing type, the other-member and Delivery-like types are not named
```

```text
The maintainer reads a failure that names each remaining reader and nothing else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpReaderOrSetterOfThePortfolioFeatures\_FailsAndIsNamedWithTheMember

```text
A rule that names only direct getter calls but misses lambdas or loaded members, or that names any type with a Features member
```

###### Obligations



##### Covers

P3

```text
Compare the reader list in both directions and apply the fixed exemption of the Portfolio and the model
```

```text
A listed reader that no longer reads fails and is named for deletion; an exempt type may use the member without being named while a non-exempt one is named; the list stays empty so nothing is loosened
```

```text
No architecture rule or list is loosened, and the list shrinks only by deletion
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AListedReaderThatNoLongerReads\_FailsAndIsNamedUntilItIsDeleted

```text
A one-way comparison that ignores stale list entries, or an exemption that also hides non-exempt readers
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up reader of a Portfolio-like Features member written inside a lambda
```

```text
The reader is named with the type that wrote the lambda, not the compiler-made nested type
```

```text
The maintainer reads the real owner of a lambda reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpReaderInsideALambda\_IsNamedWithTheTypeThatWroteTheLambda

```text
A rule that skips compiler-made lambda types or names them by their nested name
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up async method that reads a Portfolio-like Features member
```

```text
The reader is named with the type that wrote the async method, not its state machine
```

```text
The maintainer reads the real owner of an async reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpAsyncReader\_IsNamedWithTheTypeThatWroteTheAsyncMethod

```text
A rule that skips async state machines or names them by their nested name
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up query that loads a Portfolio-like Features member through an expression
```

```text
The query's type is named with the member
```

```text
The maintainer sees a loading Include of the Features named as a reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpQueryThatLoadsThePortfolioFeatures\_FailsAndIsNamed

```text
A rule that follows only direct calls and ignores member handles in expressions
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up reader of another Portfolio-like member and a Delivery-like type with its own Features
```

```text
Neither is named
```

```text
The maintainer is not told about code that does not read the Portfolio's Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpTypeThatOnlyHoldsFeaturesOfItsOwn\_IsNotNamed

```text
A rule that names any type with a member called Features
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up declarer of the Portfolio-like Features once exempt and once not
```

```text
It is named when not exempt and not named when exempt
```

```text
The Portfolio and the model may keep using the member while everyone else is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpDeclarerOfThePortfolioFeatures\_IsNotNamedWhileItIsExemptAndIsNamedWhenItIsNot

```text
An exemption that hides non-exempt readers, or no exemption at all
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
