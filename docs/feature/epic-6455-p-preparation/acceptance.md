# Acceptance brief: epic\-6455\-p\-preparation

## Slices

### S1

##### Covers

P1

```text
A signed-in user reads the levels of an installation
```

```text
The levels answer 1 and 2 in order, with their names, and no word for a level
```

```text
The Organization pages list the two levels by number and keep showing their names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_reads\_the\_two\_levels\_in\_their\_order

```text
The level still answers as a word such as Team and Portfolio beside the number
```

###### Obligations


##### Covers

P1

```text
A System Admin renames level 1 by its number
```

```text
The rename answers no content and changes only the names of level 1
```

```text
Renaming a level in the Levels box works as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_System\_Admin\_renames\_the\_first\_level\_by\_its\_number\_and\_the\_other\_keeps\_its\_names

```text
The rename addresses a level by its word, or renames both levels
```

###### Obligations

None.

##### Covers

P1

```text
A System Admin removes the level above by its number
```

```text
The removal answers no content and only level 1 is left
```

```text
Removing the level above works as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_System\_Admin\_removes\_the\_level\_above\_by\_its\_number

```text
The removal still addresses the level by its word
```

###### Obligations


##### Covers

P1

```text
A user reads a connection's mapping and who reads a type on level 1
```

```text
The mapping names its levels 1 and 2 and each reader names level 1
```

```text
The Connection mapping tab lists its levels and readers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_connection\_mapping\_names\_its\_levels\_by\_number\_and\_its\_readers\_by\_the\_number\_of\_their\_level

```text
The mapping or the readers still name the level by its word
```

###### Obligations

None.

##### Covers

P1

```text
A System Admin reads and saves the data freshness of level 2
```

```text
The read names levels 1 and 2 by number and the save changes only level 2
```

```text
The Refresh settings show and save the freshness per level as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

The\_data\_freshness\_of\_each\_level\_is\_read\_and\_changed\_by\_the\_number\_of\_the\_level

```text
The freshness still names its levels by word
```

###### Obligations

None.

##### Covers

P1

```text
A System Admin reads the upgrade notes with a unit that reads no types
```

```text
The unit line names level 1 by number
```

```text
The After the upgrade box links to the unit settings as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

The\_upgrade\_notes\_name\_the\_level\_of\_a\_unit\_that\_reads\_no\_types\_by\_its\_number

```text
The line still names the unit kind as a word
```

###### Obligations

None.

##### Covers

P2

```text
The app reads levels, a mapping, a copy preview, upgrade notes and data freshness answered with level numbers
```

```text
Each is accepted whole with its level numbers
```

```text
The Organization, Connection mapping, upgrade notes and Refresh pages work with numbers
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

reads \$what when its levels are named by number

```text
A reader still demands a word for a level
```

###### Obligations

None.

##### Covers

P2

```text
The app is given each of those answers with the words Team and Portfolio as levels
```

```text
Each is refused as an unexpected answer
```

```text
An answer that names a level by word is not shown
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

refuses \$what when a level is named by a word

```text
A reader accepts any text as a level
```

###### Obligations

None.

##### Covers

P2

```text
The app removes the level above
```

```text
It calls /levels/2
```

```text
Removing the level above works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

removes level 2 at the address of its number

```text
The call still uses the word Portfolio
```

###### Obligations

None.

##### Covers

P1

P6

```text
A client renames a level with the address 0, 99, Team or Portfolio
```

```text
Every one answers 404 and no name changes
```

```text
A word or a level nobody has is never taken for a level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Renaming\_an\_address\_that\_is\_no\_level\_answers\_404\_and\_changes\_no\_name

```text
A word still renames the level it used to name, or the refusal is 400
```

###### Obligations



##### Covers

P1

P6

```text
A client removes a level with the address 0, 99, Team or Portfolio
```

```text
Every one answers 404 and both levels stay
```

```text
No level disappears through a wrong address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Removing\_an\_address\_that\_is\_no\_level\_answers\_404\_and\_keeps\_both\_levels

```text
A word still removes the level it names, or the refusal is 400
```

###### Obligations

None.

##### Covers

P1

P6

```text
A System Admin asks who reads a type on level 99 or on the word Team
```

```text
Both answer 404, not 400 and not an empty list
```

```text
A level nobody has is reported as not found
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Asking\_who\_reads\_a\_type\_on\_an\_address\_that\_is\_no\_level\_answers\_404

```text
Level 99 still answers 400, or Team still answers the readers of the Team level
```

###### Obligations

None.

##### Covers

P1

P6

```text
A System Admin adds a type on level 99 or on the word Team
```

```text
Both answer 404 and the mapping stays as it was
```

```text
A wrong address changes no mapping
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Adding\_a\_type\_on\_an\_address\_that\_is\_no\_level\_answers\_404\_and\_leaves\_the\_mapping\_as\_it\_was

```text
Team still adds the type or 99 still answers 400
```

###### Obligations

None.

##### Covers

P1

P6

```text
A System Admin saves data freshness for the word Team or for level 99
```

```text
Both answer 400 and no value changes
```

```text
A word or a missing level saves nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_data\_freshness\_for\_a\_word\_or\_a\_level\_nobody\_has\_is\_refused\_with\_400\_and\_changes\_nothing

```text
The word Team is still accepted as a level
```

###### Obligations

None.

### S2

##### Covers

P3

```text
Read how the finished items of a window are held
```

```text
They are a value that nobody can change after it is made
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

Throughput\_CannotBeChangedOnceItIsMade

```text
The constructor keeps the caller's own lists instead of a copy; the unit tests of the value see that
```

###### Obligations

None.

##### Covers

P3

```text
Read what Flow metrics answers and what a forecast is asked with
```

```text
The finished items of a Team or a Portfolio travel as that value, never as a run chart
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

TheFinishedItemsOfAUnit\_AreAnsweredAndForecastAsAThroughput

```text
A controller turns the value back into a run chart before it maps the answer
```

###### Obligations

None.

##### Covers

P3

```text
Read what a simulated run draws from
```

```text
The plan of the runs and the rule for enough data read the sample, and only the prediction of created items names a run chart
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

AForecast\_DrawsFromAForecastSampleAndNeverFromARunChart

```text
The forecast service takes a run chart for something other than created items
```

###### Obligations

None.

##### Covers

P3

```text
Read who names the sample a forecast draws from
```

```text
Only Forecasting names it
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

AForecastSample\_IsNamedOnlyInForecasting

```text
A type outside Forecasting counts the items of each day itself without naming the sample
```

###### Obligations

None.

##### Covers

P3

```text
Read who answers what a forecast draws from
```

```text
Forecasting answers it through a port of its own, and Flow metrics no longer does
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

TheStatusOfAForecastsThroughput\_IsForecastingsOwnAnswer

```text
A caller asks the port but ignores whether there is enough data
```

###### Obligations

None.

##### Covers

P3

```text
Read every call Flow metrics makes
```

```text
None reads a Team's forecast window or its rules
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

FlowMetrics\_NeverWorksOutATeamsForecastWindowOrRulesItself

```text
Flow metrics hard-codes a number of days
```

###### Obligations

None.

##### Covers

P3

```text
Read the questions Flow metrics asks Forecasting
```

```text
Three ports of Flow metrics that Forecasting answers, the window port included, and no question whether there is enough data
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

EachQuestionFlowMetricsAsksForecasting\_IsAPortOfItsOwnThatForecastingAnswers

```text
A port answers the wrong days; the pins of the risk of missing the SLE and of the recorded limits see that
```

###### Obligations


##### Covers

P3

```text
Read where the sentences about the forecast filter are written
```

```text
Each is written once, in Forecasting
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

WhatTheForecastFilterDid\_IsSaidInOnePlaceInForecasting

```text
A second copy of the filter that says nothing
```

###### Obligations

None.

##### Covers

P3

```text
A Team with an uneven fortnight and two Bugs its forecasts leave out is asked for its predictability, its throughput process behavior chart and when twenty items are done
```

```text
The numbers and the sentence that are read today
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

ATeamsForecastsAndCharts\_ReadTheSameNumbersAsBefore

```text
Only the numbers of a Team with blackout days or of a Portfolio change
```

###### Obligations

None.

##### Covers

P3

```text
Compare windows of finished items
```

```text
Only the same items on the same days are the same
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

AThroughput\_IsTheSameOnlyAsOneWithTheSameItemsOnTheSameDays

```text
Equality ignores the order of the items within one day
```

###### Obligations

None.

##### Covers

P3

```text
Clear the lists a window of finished items was made from
```

```text
The window still holds its items
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

AThroughput\_IsNotChangedThroughTheListsItWasMadeFrom

```text
The items themselves change; they are stored records that anyone may edit
```

###### Obligations

None.

##### Covers

P3

```text
A Team with an uneven fortnight of finished and of created items is asked when twenty items are done and how many items will be created
```

```text
The numbers that are read today
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

ATeamsForecastsAndCharts\_ReadTheSameNumbersAsBefore

```text
The order of the items within one day
```

###### Obligations


##### Covers

P3

```text
Keep some of the finished items of a window
```

```text
The window has as many days as before, also the ones left without items
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

KeepingSomeItems\_NeverChangesTheNumberOfDays

```text
The items of one day come back in another order and equality ignores that order
```

###### Obligations







##### Covers

P3

```text
Leave some days out of a window
```

```text
The other days hold the same items in the same order of days
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

LeavingOutDays\_NeverChangesTheItemsOfTheOtherDays

```text
A day that does not exist is refused instead of ignored
```

###### Obligations







##### Covers

P3

```text
Keep some items and leave out some days, in both orders
```

```text
Both orders give the same window
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

KeepingItemsAndLeavingOutDays\_CanBeDoneInEitherOrder

```text
Both orders make the same mistake; the two tests above see that
```

###### Obligations







##### Covers

P3

```text
Cut a window in two and keep some items of each part
```

```text
The parts hold what one window over both holds
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

TwoWindowsSideBySide\_KeepTheSameItemsAsOneWindowOverBoth

```text
A mistake on a day in the middle of both parts alike
```

###### Obligations







##### Covers

P3

```text
A Team with a history of no days, or of days without a finished item, is asked when twenty items are done
```

```text
There is not enough data and no date, as today
```

```text
Forecasts and charts read the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

ATeamThatFinishedNothing\_ForecastsTheSameAsBefore

```text
A history of no days is read as one of only empty days
```

###### Obligations



### S3

##### Covers

P4

```text
A Team's record is stored with other values than its columns; the Team list and the Team overview are read
```

```text
Both show the Feature WIP, the throughput window and the forecast filter flag of the record
```

```text
The Team list and overview show the settings the Team has
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_Team\_overview\_and\_the\_Team\_list\_show\_the\_forecasting\_inputs\_the\_Teams\_record\_holds

```text
A list that follows the record while the overview follows the columns
```

###### Obligations



##### Covers

P4

```text
A Team's record is stored with other values than its columns; the Team settings are read
```

```text
The settings show the record's Feature WIP, window dates and forecast filter
```

```text
The settings screen shows what the Team forecasts with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_Team\_settings\_show\_the\_forecasting\_inputs\_the\_Teams\_record\_holds

```text
Settings that read the filter from the column while the rest follows the record
```

###### Obligations


##### Covers

P4

```text
A blackout lies in the window of a Team's record but outside the window of its columns; list and overview are read
```

```text
Both flag the overlap
```

```text
A Team's blackout warning follows the window it forecasts with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_Team\_flags\_a\_blackout\_in\_the\_window\_of\_the\_Teams\_record\_and\_not\_in\_the\_window\_of\_its\_columns

```text
A flag judged on the window of the columns
```

###### Obligations


##### Covers

P4

```text
A Team's record holds a longer window than its column; the reality check runs
```

```text
The check samples the record's window among the standard ones
```

```text
The reality check judges the forecasts the Team really makes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_reality\_check\_samples\_the\_throughput\_window\_the\_Teams\_record\_holds

```text
A check that samples the standard windows and the column's window only
```

###### Obligations


##### Covers

P4

```text
A Portfolio's default size is stored with a percentile target its columns lack; the Portfolio list and overview are read
```

```text
Both show the target of the default size
```

```text
The Portfolio shows the target its Features are sized by
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_Portfolio\_overview\_and\_the\_Portfolio\_list\_show\_the\_feature\_size\_target\_the\_Portfolios\_default\_size\_holds

```text
A list that follows the record but an overview that follows the columns
```

###### Obligations


##### Covers

P4

```text
A Portfolio's default size says the size of a Feature is guessed while its column says it is not; the settings are read
```

```text
The settings say guessed, with the record's default size
```

```text
The settings screen shows whether the Portfolio guesses the size of a Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_Portfolio\_settings\_show\_whether\_the\_Portfolio\_guesses\_the\_size\_of\_a\_Feature\_as\_its\_default\_size\_holds\_it

```text
Settings that follow the column for whether the size is guessed
```

###### Obligations


##### Covers

P4

```text
Demo data is loaded into an empty database
```

```text
Every demo Team and Portfolio has its record, equal to its columns
```

```text
Demo units behave as units set up by hand
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

Demo\_data\_gives\_every\_Team\_and\_every\_Portfolio\_the\_record\_that\_holds\_the\_values\_of\_its\_columns

```text
Demo units stored without a record, or with a record that differs from the columns
```

###### Obligations

None.

##### Covers

P4

```text
Every production class is checked for reads of the Team and Portfolio settings columns
```

```text
Only the three stores, the records' copy methods, the three start-up copies and the table mapping read them
```

```text
No new answer can follow a column that goes stale
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitColumnsKeptInTwoPlacesArchUnitTest\.cs

OnlyTheStoresTheirRecordsAndTheStartUpCopies\_ReadTheSettingsColumnsAnotherModuleOwns

```text
A new reader of a column in any class outside the list
```

###### Obligations


##### Covers

P4

```text
A Team with no service level expectation has a record that looks back 5 days while its column says 30; the refinement view is read
```

```text
The yardstick is the cycle time over the 5 days the record holds
```

```text
The refinement yardstick follows the window the Team forecasts with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

The\_refinement\_yardstick\_falls\_back\_to\_the\_cycle\_time\_over\_the\_throughput\_window\_the\_Teams\_record\_holds

```text
A yardstick measured over the column's window
```

###### Obligations


##### Covers

P4

```text
A Portfolio's default size says the size of a Feature is guessed while its column says it is not; the Portfolio's Features are refreshed
```

```text
Each Feature without children is sized by the default size the record holds
```

```text
Features without Work Items yet are sized the way the Portfolio is set up to guess
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

A\_Feature\_without\_children\_is\_sized\_by\_the\_default\_size\_when\_the\_Portfolios\_record\_says\_the\_size\_is\_guessed\_and\_its\_column\_says\_it\_is\_not

```text
Sizing that follows the column, so no Feature gets the default size
```

###### Obligations


### S4

##### Covers

P5

```text
An installation on the schema of the release before holds, stored by plain SQL, a row of every kind in the nine unit-bound tables: Team and Portfolio history rows, permissions, group rules and key permissions for System, Team, Portfolio and all units, refresh logs for Team, Portfolio and Forecast, and type loss notices for both levels. The installation is upgraded and the level column of every row is read.
```

```text
Team rows say 1, Portfolio rows say 2, forecast refresh logs say 2, and system-wide and all-units rows say nothing; no table lacks the column.
```

```text
Nothing visible changes; every stored unit-bound row from before the upgrade now names the level of its unit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RowsSayTheLevelOfTheirUnitTest\.cs

Rows\_stored\_before\_the\_upgrade\_say\_the\_level\_of\_their\_unit\_once\_upgraded

```text
The column is added but left empty or 0 for old rows, or old Portfolio rows are filled with 1, or a system-wide row is given a level.
```

###### Obligations







##### Covers

P5

```text
Rows of every kind are written afresh on a current database through the stored models: history rows, permissions, group rules, key permissions, refresh logs and type loss notices, for both levels, the whole system and all units. The level column of every row is read.
```

```text
Team rows say 1, Portfolio and forecast rows say 2, system-wide and all-units rows say nothing.
```

```text
Rows saved after the upgrade name the level of their unit without any writer having to remember it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RowsSayTheLevelOfTheirUnitTest\.cs

Rows\_written\_after\_the\_upgrade\_say\_the\_level\_of\_their\_unit

```text
A new row of one table is written without a level, or a forecast log says 1, or a system-wide row gets a level.
```

###### Obligations







##### Covers

P5

```text
A Team's history row for one day exists in each of the four daily history tables, and a second row for the same Team and day is saved.
```

```text
The second row is refused and the first row stays the only one.
```

```text
A unit still has one history row per day, so nothing is counted twice.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RowsSayTheLevelOfTheirUnitTest\.cs

A\_unit\_keeps\_one\_history\_row\_a\_day

```text
The new unique index drops the unit or the day, so a duplicate is accepted.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
An API client asking for a unit's level gets 1 for Teams and 2 for the level above, and the words Team and Portfolio are neither accepted as a level nor returned in place of a level.
```

```text
Sees only the API answers the examiner captures; cannot show other endpoints, error bodies or documentation that still use the old words.
```

no

no

None.

#### E2

##### Promises

P6

```text
In an organization with levels 1 and 2, asking the API for level 99 returns 404, the same answer an unknown level gets today.
```

```text
Shows the single probed value 99 only; says nothing about other unknown numbers, Team or Portfolio words, or the response body.
```

no

no

None.

#### E3

##### Promises

P2

```text
The Organization pages, Connection mapping, upgrade notes and data freshness settings open, save and show the same values as before, with level numbers in place of the old names.
```

```text
No public examine command drives these pages; the examiner can only see what it captures through the documents and API answers it reads.
```

no

no

None.

#### E4

##### Promises

P3

```text
Forecasts, throughput charts, predictability and process behavior charts show the same numbers as before for the same data, and the upgrade causes no forecast to be computed again.
```

```text
The compare commands check the answers for their fixture data only; they do not prove absence of recomputation beyond the runs captured.
```

yes

no

None.

#### E5

##### Promises

P4

```text
Every Team and Portfolio setting shows and applies the value it had before the upgrade, including in demo data.
```

```text
No public examine command reads these settings or demo data; only settings the examiner captures through documents or the UI are seen.
```

no

no

None.

#### E6

##### Promises

P5

```text
Permissions, group rules and API key permissions carry the level number of their unit, for rows created before the upgrade and for new rows.
```

```text
The access compare covers the captured fixture rows only; it cannot show every permission or group rule in a real installation.
```

yes

no

None.

#### E7

##### Promises

P5

```text
Snapshots, refresh logs and type loss notices carry the level number of their unit, for rows created before the upgrade and for new rows.
```

```text
The refresh and deliveries compares cover captured fixture rows only; snapshots and notices outside those fixtures are not seen.
```

yes

no

None.

### Waivers

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-12T08:15:56Z
```

```text
No admitted public probe reads the level column of permission, group-rule or API-key rows; the maintainer skipped a third examination (2026-12-12).
```

```text
Oracle RowsSayTheLevelOfTheirUnitTest (rows stored before the upgrade, and rows written after it, carry Team 1, Portfolio 2, none for system-wide and all-units rows; RED observed before craft, GREEN on 1829dee11), StoredUnitKindTest level rows, the full filtered backend suite 18562/0 on ee045d916, and access-answers-compare IDENTICAL on all 10 answers (second examination).
```

#### E7

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-12T08:15:56Z
```

```text
No admitted public probe reads the level column of refresh logs or type loss notices; snapshots showed it in the first examination's metrics compare. The maintainer skipped a third examination (2026-12-12).
```

```text
Oracle RowsSayTheLevelOfTheirUnitTest for the four snapshot tables, refresh logs (forecast refresh = 2) and type loss notices, before and after the upgrade; UnitTypeLossNoticeTest; the first examination's metrics compare shows LevelId 1 for Teams and 2 for Portfolios on three snapshot tables against the feature's own base fdb219382.
```

## Charter

None.

## Examination

### E1

not_examined

```text
No declared public examine command drives this; observation O4 records the gap. Owner: evidence capture (add a probe).
```

### E2

not_examined

```text
No declared public examine command drives this; observation O4 records the gap. Owner: evidence capture (add a probe).
```

### E3

not_examined

```text
No declared public examine command drives this; observation O4 records the gap. Owner: evidence capture (add a probe).
```

### E4

unmet

#### Observations

```text
Probe forecast-answers-compare (base 39a7f598f vs HEAD ab21bad53, 2026-12-12): VERDICT DIFFERENT, 29 of 128 forecast answers differ (features 9/9, feature-list 18/22, deliveries 2/7). Candidate shows source Unknown instead of Forecast, empty remainingWork/totalWork, expectedDate = today instead of 2027-02-xx, missing percentiles. Manual how-many, when-and-how-many, reality-check, item-creation answers identical. metrics-answers-compare (base 7ec328cb6): DIFFERENT, diff shows added rows with a level column 1/2. Caveat: old bases, no same-revision control run.
```

```text
Probe refresh-answers-compare (base 8a785450c vs HEAD): DIFFERENT, 113 of 344 answers differ (forecast expectedDate shifted 2027-02-12 to 2027-01-19, hasNoChildWorkItemsYet flips). deliveries-answers-compare (base 2b7a00e54 vs HEAD): DIFFERENT, 4 of 23 (metrics-history totalWork 103 to 78, estimatedItemCount 25 to null, a delivery item missing). Bases predate other changes; no same-revision control, so cause (level change vs demo-data drift) is not separated.
```

```text
Probe access-answers-compare (base d7304b1e7 vs HEAD): IDENTICAL, 10 answers match (api-keys, my-summary, rbac-status, system-wide-rules). ef-model-unchanged: model equals last migration on Sqlite and Postgres. forecast-triggers-show: Team refresh triggers Portfolio forecast rows (OBSERVED); after host restart a forecast found unchanged before is computed again (Skipped=false). No probe reads the stored level column of permissions, group rules, snapshots, refresh logs or type-loss notices.
```

product_violation

#### Waiver

None.

### E5

not_examined

```text
No declared public examine command drives this; observation O4 records the gap. Owner: evidence capture (add a probe).
```

### E6

unmet

#### Observations

```text
Probe access-answers-compare (base d7304b1e7 vs HEAD): IDENTICAL, 10 answers match (api-keys, my-summary, rbac-status, system-wide-rules). ef-model-unchanged: model equals last migration on Sqlite and Postgres. forecast-triggers-show: Team refresh triggers Portfolio forecast rows (OBSERVED); after host restart a forecast found unchanged before is computed again (Skipped=false). No probe reads the stored level column of permissions, group rules, snapshots, refresh logs or type-loss notices.
```

observation_gap

#### Waiver

None.

### E7

unmet

#### Observations

```text
Probe refresh-answers-compare (base 8a785450c vs HEAD): DIFFERENT, 113 of 344 answers differ (forecast expectedDate shifted 2027-02-12 to 2027-01-19, hasNoChildWorkItemsYet flips). deliveries-answers-compare (base 2b7a00e54 vs HEAD): DIFFERENT, 4 of 23 (metrics-history totalWork 103 to 78, estimatedItemCount 25 to null, a delivery item missing). Bases predate other changes; no same-revision control, so cause (level change vs demo-data drift) is not separated.
```

```text
Probe access-answers-compare (base d7304b1e7 vs HEAD): IDENTICAL, 10 answers match (api-keys, my-summary, rbac-status, system-wide-rules). ef-model-unchanged: model equals last migration on Sqlite and Postgres. forecast-triggers-show: Team refresh triggers Portfolio forecast rows (OBSERVED); after host restart a forecast found unchanged before is computed again (Skipped=false). No probe reads the stored level column of permissions, group rules, snapshots, refresh logs or type-loss notices.
```

observation_gap

#### Waiver

None.
