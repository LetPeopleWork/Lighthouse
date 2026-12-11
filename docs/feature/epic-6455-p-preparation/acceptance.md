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

None.

## Charter

None.

## Examination

None.
