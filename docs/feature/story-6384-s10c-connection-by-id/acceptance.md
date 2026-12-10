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

None.
