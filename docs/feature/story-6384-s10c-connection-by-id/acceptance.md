# Acceptance brief: story\-6384\-s10c\-connection\-by\-id

## Slices

### S1

##### Covers

P2

```text
Scan the compiled production code for every member of the tracker ports, the dependency selection, the two refresh services and the fetch fingerprint, and for every type of Tracker integration
```

```text
No member takes a Team or a Portfolio without its connection, and no tracker type and not the fetch fingerprint reads the connection from a unit; every offender is named
```

```text
Every tracker fetches with the connection that came with the Team or Portfolio, so no refresh can run on a unit whose connection was not loaded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

NoTrackerPortAndNoRefreshStepTakesATeamOrAPortfolioWithoutItsConnection

```text
A connector hands the right value but fetches something else with it; the connector and refresh behaviour tests catch that
```

###### Obligations


##### Covers

P3

```text
Pair a Team and a Portfolio with the connection it is stored on, saved or not yet saved, and with another connection
```

```text
The right pair is built, equal to a second pair of the same two, and cannot be changed; the wrong pair is refused with both connection ids named
```

```text
A Team or a Portfolio never shows or fetches by the settings of another tracker connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

ATeamOrAPortfolioCannotBePairedWithAConnectionItIsNotStoredOn

```text
The value answers one inherited setting wrongly; the rows on the settings themselves belong to S2 and to the value's unit test
```

###### Obligations




##### Covers

P5

P6

```text
Refresh a Team through the real Team updater, reading an upload, once with one Feature of its Portfolio that needs the default size and once with six
```

```text
Both refreshes read Teams, Portfolios and connections the same number of times, and the default size goes to exactly the Features without Work Items, as today
```

```text
A Team refresh stays as quick with many Features as with one, and gives the same Features their default size
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

ATeamRefreshReadsTeamsPortfoliosAndConnectionsAsOftenForSixFeaturesOfDefaultSizeAsForOne

```text
The refresh reads a fixed number more per round; the number per round is pinned in S3
```

###### Obligations


### S2

##### Covers

P3

```text
Scan the compiled production code for members of a Team, a Portfolio or what they share that answer a setting it may inherit
```

```text
None: no member finds a default of the connection, directly or through another, none carries the name of an answer, and none takes a sent setting without the default. Today the check fails and names the 40 members still there
```

```text
The maintainer who forgets the connection gets a compile error, never a silent no setting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

ATeamOrAPortfolioAloneAnswersNoInheritedSetting

```text
A unit answers with its own value alone, under a name that no answer has today; a member that reads the connection is named under any name
```

###### Obligations


##### Covers

P3

P6

```text
Ask a Team and a Portfolio on its connection for its estimation and parent sources, and the Portfolio for its size, feature owner and dependency field, while it owns a value, owns none, inherits a default, and inherits where only the other level has a default; then save back what it inherits, and another value; then put a Team on no connection
```

```text
The own value, none, the default of its own level, and none, each with the name of the default beside it; saving back what it inherits keeps inheriting, saving another value owns it; no connection is refused, naming the Team and its stored connection. Today every answer row fails because the unit on its connection lacks the member; the same rows pass against the unit's own members
```

```text
Estimates, parents, sizes, owners and dependencies stay what they are today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

AUnitOnItsConnectionAnswersEachInheritedSetting

```text
Two members give the right setting of this unit but a reader asks for the wrong one of them; the tests of the readers see that
```

###### Obligations





##### Covers

P3

```text
Scan the compiled production code for who reads a Team's or a Portfolio's own value of an inherited setting, or asks the unit about one while supplying a default
```

```text
Only the units themselves and the unit on its connection, in plain code, a lambda, an async method or a query; the database mapping does not count. Nobody reads an own value today, and the second check, OnlyAUnitOnItsConnectionTellsAUnitTheDefault, fails today and names OwnerSettingRefusals, PortfolioExtensions and WorkTrackingSystemOptionsOwnerExtensions
```

```text
The build names code that would show an inherited setting as not set
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

OnlyAUnitOnItsConnectionReadsTheOwnValueOfAnInheritedSetting

```text
Code reads an own value by reflection, or through the list of fields a unit owns
```

###### Obligations


##### Covers

P5

P6

```text
Open five pages of a Team's metrics through their controller over relational SQLite, with one and with six work items, the Team inheriting its estimation
```

```text
Every row shows the connection's estimate, and six rows read Teams, Portfolios and connections as often as one. Holds today and has to stay so
```

```text
The metrics pages show the same estimates as today and do not get slower with more items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

AMetricsPageShowsTheInheritedEstimateAndReadsUnitsAndConnectionsAsOftenForSixItemsAsForOne

```text
A page reads the connection a few times more, but the same number for any number of items; the absolute count belongs to the last slice
```

###### Obligations


### S3

##### Covers

P1

```text
Read the database model of both databases
```

```text
No Team or Portfolio leads to its connection and no connection leads to its units
```

```text
The maintainer and the build can rely on a unit knowing its connection by id only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

NoTeamOrPortfolioLeadsToItsConnectionAndNoConnectionToItsUnits

```text
a unit keeps its connection as an object the database model does not map; the existing navigation rule names that one
```

###### Obligations


##### Covers

P6

```text
Read the database model of both databases for the tie between a unit and its connection
```

```text
One connection to many units, a required id, and deleting the connection deletes the unit
```

```text
Nothing changes in the database
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

AConnectionHasManyUnitsAndTakesThemWithItWhenItIsDeleted

```text
a column or index differs; the pending-model-changes check names that
```

###### Obligations

None.

##### Covers

P6

```text
Delete a connection that has a Team and a Portfolio while another connection has its own
```

```text
The Team and the Portfolio go with it and those of the other connection stay
```

```text
Deleting a connection does what it did
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

DeletingAConnectionDeletesItsTeamsAndPortfoliosAndNoOthers

```text
data below the Team or the Portfolio is left behind; earlier deletion tests cover it
```

###### Obligations

None.

##### Covers

P5

```text
Refresh a Team that works in one Portfolio and in three, without the reactions to a finished refresh
```

```text
At most 6 reads of Teams, Portfolios and connections plus one per Portfolio; 12 and 20 today
```

```text
A Team refresh reads less, and no more per Portfolio than before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

ATeamRefreshReadsTheTeamsEachPortfolioAndTheConnectionOnce

```text
a reaction to the finished refresh reads a connection; the reactions are not part of this count
```

###### Obligations

None.

##### Covers

P5

```text
Refresh a Team whose Portfolios, each with two Features of default size, are on its own connection, on one other, and on two others
```

```text
One read of a connection by its id for each distinct connection, the Team's own included; none today
```

```text
A Team refresh reads each connection once however many Portfolios and Features need it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

ATeamRefreshReadsEachConnectionOnceHoweverManyPortfoliosNeedItForTheDefaultSize

```text
the connection is read once but the list of Teams is read per Portfolio, as today
```

###### Obligations


##### Covers

P5

```text
Refresh a Team in two Portfolios on other connections where no Feature needs a default size
```

```text
Only the Team's own connection is read by its id; none is today
```

```text
A Team refresh reads no connection it does not need
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

ATeamRefreshDoesNotReadTheConnectionOfAPortfolioThatNeedsNoDefaultSize

```text
nothing nearer is accepted: any further read of a connection fails it
```

###### Obligations


##### Covers

P5

```text
Refresh a Portfolio with one Feature and with six, each needing a default size
```

```text
At most 7 reads of Teams, Portfolios and connections; 12 today
```

```text
A Portfolio refresh reads the same for few and many Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

APortfolioRefreshReadsThePortfoliosThePortfolioTheTeamsAndTheConnectionOnce

```text
a reaction to the finished refresh reads a connection; the reactions are not part of this count
```

###### Obligations


##### Covers

P5

```text
Forecast a Portfolio that writes its forecast back, once when that can be resolved and once when it cannot
```

```text
At most 5 reads of Portfolios and connections; 7 today; the update is staged, or nothing is
```

```text
A forecast reads its connection once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

AForecastReadsThePortfolioAndItsConnectionOnce

```text
the simulation itself reads more; it is stood in for here
```

###### Obligations

None.

##### Covers

P2

```text
Refresh a Team and a Portfolio with a tracker that adds a field to the connection it is handed
```

```text
The field is stored after the refresh
```

```text
The fields a tracker brings are still there after a refresh
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

AFieldTheTrackerAddsToTheConnectionItIsHandedIsStoredByTheRefresh

```text
a real tracker adds the field in another way; the tracker is stood in for
```

###### Obligations

None.

##### Covers

P2

```text
Refresh a Team and a Portfolio whose connection row was taken out of the database
```

```text
The refresh ends without an error and without an entry in the refresh history
```

```text
A refresh whose connection is gone ends quietly, as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

AUnitWhoseConnectionIsGoneIsNotRefreshed

```text
the read that counts the units against the licence limit changes
```

###### Obligations

None.

##### Covers

P5

```text
Save the settings of a Team and of a Portfolio, staying on the connection and moving to another
```

```text
At most 12 reads of Teams, Portfolios and connections, and 16 when it moves; 13 and 14 without a move today
```

```text
Saving settings reads no more than before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

SavingTheSettingsOfAUnitHandsItsConnectionOn

```text
a save asks for the list of Teams once more; there is room for one such read
```

###### Obligations

None.

##### Covers

P5

```text
Open a metrics page with inherited estimates, with one item and with six
```

```text
Every item shows its estimate, with at most 5 reads of Teams and connections; 4 today
```

```text
A metrics page shows the same estimates and reads no more per row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

AMetricsPageWithEstimatesReadsTheTeamAndItsConnectionOnce

```text
a Portfolio's metrics page reads per row; only the Team's page is opened
```

###### Obligations


##### Covers

P5

```text
Open a Feature's child items, three of each of two Teams, on one connection and on two
```

```text
Each item shows the estimate of its own connection; each Team is read once and each connection once; 8 reads of Teams today
```

```text
The child items show the same estimates and read no more per item
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

TheChildItemsOfTwoTeamsReadEachTeamAndEachConnectionOnce

```text
the item list itself is read in another way
```

###### Obligations



##### Covers

P4

```text
Save a connection with a field that now reads another tracker field, with a new parent default for Teams, and with only a new name
```

```text
All its units update; only the Team that inherits the parent updates; none updates; the other connection's units never do
```

```text
Saving a connection updates exactly the units whose fetch it changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

SavingAConnectionUpdatesExactlyTheUnitsWhoseFetchItChanged

```text
the units are compared on the tracked connection instead of the stored one, as the edit comes after the first comparison
```

###### Obligations




##### Covers

P6

```text
Read which shared types the compiled product holds
```

```text
Each shared type has one owner on the list and is held back only by what is measured; green before and after
```

```text
No list of rules is loosened
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryOwnedRow\_ClaimsExactlyTheBlockersMeasuredFromTheCompiledCodeAndTheDatabaseModel

```text
a type is listed under a wrong owner that nothing measures
```

###### Obligations


##### Covers

P1

```text
Read which inner services ask for a connection by id in the compiled product
```

```text
None of the nine inner services does; green before and after
```

```text
Only entry points read the connection by id
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

NoInnerServiceAsksTheConnectionReaderItself

```text
an inner service outside the nine asks for a connection by id
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A Team or Portfolio still shows and saves its tracker connection exactly as before, with nothing visibly depending on a direct unit-to-connection link; the connection is found by its id.
```

```text
Oracle sees structure (navigation gone, list entries removed); it does not show that a unit with a deleted/missing connection or a changed connection id behaves sensibly for the user.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
For each of Jira, Azure DevOps, Linear, ServiceNow and CSV, refreshing a Team, a Portfolio and the forecast fetches the same items and produces the same results as today; a Jira refresh still saves what it adds to the connection.
```

```text
Oracle does not see live trackers or each of the five trackers in each of three refresh paths; same-scope tracking is only observable through the saved result.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
Every inherited setting (estimation, parent sources, size field and others) reads the same value for a unit as before, and a unit's own value and the own-or-inherited choice are kept; a unit with no own value shows the connection's.
```

```text
Oracle does not see every setting on every tracker, nor that connectors never see defaults; compile-time forgetting-the-connection is not user-observable and goes to candidate review.
```

yes

None.

None.

#### E4

##### Promises

P4

```text
After a user edits and saves a connection, exactly the units whose fetch the edit changes are refreshed, and none whose fetch is unchanged.
```

```text
Oracle does not see an edit that changes several settings at once or a unit using the connection with an own override that masks the edit.
```

yes

None.

None.

#### E5

##### Promises

P5

```text
Refreshes, saving settings, the metrics page and the Feature child-items list do not do more reads as rows or items grow, and the stated counts are not exceeded.
```

```text
Counts show one sample size; growth with many rows is not observed, and pages with many rows may still be slow for the user.
```

yes

None.

None.

#### E6

##### Promises

P6

```text
A user or client sees no change: same API routes, response shapes, snapshot values and events, no database schema change on either provider, and no loosened rule or baseline list.
```

```text
Finite observations cannot show absence of every changed route or value; schema and baseline-list absence is architectural and goes to candidate review.
```

yes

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
Probe backend-tests AUnitKnowsItsConnectionById: 32/32 passed: connection delete cascades Team and Portfolio on SQLite and PostgreSQL; gone connection means unit not refreshed; Jira-added field stored by Team and Portfolio refresh; forecast, metrics (1 and 6 rows), portfolio refresh (1,6), team refresh, settings save, child items (1,2) each read unit and connection once; connection save refreshes exactly Crew/Own Crew/Roadmap for a changed field, Crew for parent-from-field, none for a rename; no navigation either way.
```

```text
refresh-answers-compare aea3dcc27 HEAD: IDENTICAL all 343 answers; metrics-answers-compare: IDENTICAL 366 responses and 3 snapshot tables; forecast-answers-compare: IDENTICAL all 128 answers. Not observed: live trackers (Jira, ADO, Linear, ServiceNow, CSV against real systems); read-count growth beyond 6 rows.
```

### E2

met

#### Observations

```text
Probe backend-tests AUnitKnowsItsConnectionById: 32/32 passed: connection delete cascades Team and Portfolio on SQLite and PostgreSQL; gone connection means unit not refreshed; Jira-added field stored by Team and Portfolio refresh; forecast, metrics (1 and 6 rows), portfolio refresh (1,6), team refresh, settings save, child items (1,2) each read unit and connection once; connection save refreshes exactly Crew/Own Crew/Roadmap for a changed field, Crew for parent-from-field, none for a rename; no navigation either way.
```

```text
Probes InheritedSettingsAreAnswered 76/76 passed (every inherited setting, own or inherited kept, Team and Portfolio); ConnectorsAreHandedAUnit 23/23 passed incl. no tracker code/port takes bare unit, six features read as often as one; architecture-rules DataOwnership 53/53 passed; ef-model-unchanged: no model changes on Sqlite and Postgres.
```

```text
refresh-answers-compare aea3dcc27 HEAD: IDENTICAL all 343 answers; metrics-answers-compare: IDENTICAL 366 responses and 3 snapshot tables; forecast-answers-compare: IDENTICAL all 128 answers. Not observed: live trackers (Jira, ADO, Linear, ServiceNow, CSV against real systems); read-count growth beyond 6 rows.
```

### E3

met

#### Observations

```text
Probes InheritedSettingsAreAnswered 76/76 passed (every inherited setting, own or inherited kept, Team and Portfolio); ConnectorsAreHandedAUnit 23/23 passed incl. no tracker code/port takes bare unit, six features read as often as one; architecture-rules DataOwnership 53/53 passed; ef-model-unchanged: no model changes on Sqlite and Postgres.
```

```text
refresh-answers-compare aea3dcc27 HEAD: IDENTICAL all 343 answers; metrics-answers-compare: IDENTICAL 366 responses and 3 snapshot tables; forecast-answers-compare: IDENTICAL all 128 answers. Not observed: live trackers (Jira, ADO, Linear, ServiceNow, CSV against real systems); read-count growth beyond 6 rows.
```

### E4

met

#### Observations

```text
Probe backend-tests AUnitKnowsItsConnectionById: 32/32 passed: connection delete cascades Team and Portfolio on SQLite and PostgreSQL; gone connection means unit not refreshed; Jira-added field stored by Team and Portfolio refresh; forecast, metrics (1 and 6 rows), portfolio refresh (1,6), team refresh, settings save, child items (1,2) each read unit and connection once; connection save refreshes exactly Crew/Own Crew/Roadmap for a changed field, Crew for parent-from-field, none for a rename; no navigation either way.
```

### E5

met

#### Observations

```text
Probe backend-tests AUnitKnowsItsConnectionById: 32/32 passed: connection delete cascades Team and Portfolio on SQLite and PostgreSQL; gone connection means unit not refreshed; Jira-added field stored by Team and Portfolio refresh; forecast, metrics (1 and 6 rows), portfolio refresh (1,6), team refresh, settings save, child items (1,2) each read unit and connection once; connection save refreshes exactly Crew/Own Crew/Roadmap for a changed field, Crew for parent-from-field, none for a rename; no navigation either way.
```

```text
Probes InheritedSettingsAreAnswered 76/76 passed (every inherited setting, own or inherited kept, Team and Portfolio); ConnectorsAreHandedAUnit 23/23 passed incl. no tracker code/port takes bare unit, six features read as often as one; architecture-rules DataOwnership 53/53 passed; ef-model-unchanged: no model changes on Sqlite and Postgres.
```

### E6

met

#### Observations

```text
Probe backend-tests AUnitKnowsItsConnectionById: 32/32 passed: connection delete cascades Team and Portfolio on SQLite and PostgreSQL; gone connection means unit not refreshed; Jira-added field stored by Team and Portfolio refresh; forecast, metrics (1 and 6 rows), portfolio refresh (1,6), team refresh, settings save, child items (1,2) each read unit and connection once; connection save refreshes exactly Crew/Own Crew/Roadmap for a changed field, Crew for parent-from-field, none for a rename; no navigation either way.
```

```text
Probes InheritedSettingsAreAnswered 76/76 passed (every inherited setting, own or inherited kept, Team and Portfolio); ConnectorsAreHandedAUnit 23/23 passed incl. no tracker code/port takes bare unit, six features read as often as one; architecture-rules DataOwnership 53/53 passed; ef-model-unchanged: no model changes on Sqlite and Postgres.
```

```text
refresh-answers-compare aea3dcc27 HEAD: IDENTICAL all 343 answers; metrics-answers-compare: IDENTICAL 366 responses and 3 snapshot tables; forecast-answers-compare: IDENTICAL all 128 answers. Not observed: live trackers (Jira, ADO, Linear, ServiceNow, CSV against real systems); read-count growth beyond 6 rows.
```
