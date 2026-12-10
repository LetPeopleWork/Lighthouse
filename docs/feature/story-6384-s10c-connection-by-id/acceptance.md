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


## Expectations

None.

## Charter

None.

## Examination

None.
