# Acceptance brief: story\-6785\-s08\-f4\-features\-by\-id

## Slices

### S1

##### Covers

P4

```text
Read the database model EF builds and the members of a Delivery
```

```text
Nothing on a Delivery leads to a Portfolio; today its Portfolio member does
```

```text
Nothing changes on screen; a Delivery is tied to its Portfolio by id alone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ADeliveryHoldsTheIdOfItsPortfolioAndCannotLoadThePortfolioItself

```text
The Delivery reached its Portfolio through a list or another entity; the rule on navigations between contexts catches that
```

###### Obligations


##### Covers

P4

```text
On SQLite, store a Portfolio with two Deliveries and another with one, and delete the first Portfolio
```

```text
Only the other Portfolio's Delivery is left
```

```text
Deleting a Portfolio removes its Deliveries and touches no other Portfolio's
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio

```text
The cascade were lost on PostgreSQL only; the check that the model needs no migration covers both databases
```

###### Obligations

None.

##### Covers

P4

```text
Read the Deliveries of one of two Portfolios
```

```text
Exactly that Portfolio's Deliveries, each with its Portfolio id
```

```text
A Portfolio shows its own Deliveries and no others
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ReadingTheDeliveriesOfAPortfolioBringsOnlyItsOwnEachWithThatPortfoliosId

```text
The Deliveries came back in another order, which is not promised here
```

###### Obligations

None.

##### Covers

P4

```text
Read one Delivery by its id
```

```text
That Delivery, with the id of the Portfolio it was stored with
```

```text
A Delivery opens under the Portfolio it belongs to
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ReadingOneDeliveryByItsIdSaysWhichPortfolioItBelongsTo

```text
Its Features were missing; that belongs to the slices about Features
```

###### Obligations

None.

### S2

##### Covers

P1

```text
Read the compiled backend and collect every member of a Delivery that names a forecast, the work of a Feature or the numbers of a Delivery
```

```text
None is found; today ten members are found and named, among them the calculation of the metrics and the Teams without a forecast
```

```text
The numbers of a Delivery are worked out in one place outside the Delivery
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

ADeliveryNamesNoForecastAndNoWorkOfAFeatureSoItWorksOutNoNumberItself

```text
A Delivery kept a calculation that names neither a forecast nor work, such as counting its Features. That is no number of the promise.
```

###### Obligations


##### Covers

P1

```text
Run the same check on a made-up Delivery with eight members that name a forecast, work or a number, one of them only inside a lambda, and three harmless members
```

```text
Exactly the eight members are named
```

```text
A later change that brings a calculation back into the Delivery is noticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

AMadeUpDeliveryThatWorksOutNumbersIsCaughtMemberByMemberAndItsFeatureIdsAndDateAreNot

```text
The check missed a forecast named in an attribute only. An attribute works nothing out.
```

###### Obligations


##### Covers

P1

```text
Read the compiled backend and collect every type of Promises that combines the forecasts of several Teams itself
```

```text
Only the completion forecast of a Delivery does, today and after the calculation moved to Promises
```

```text
The chance of a Delivery several Teams work on stays right
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

InPromisesOnlyTheCompletionForecastOfADeliveryCombinesTheForecastsOfItsTeams

```text
The new calculation combined forecasts by hand without calling one of the two ways of combining. The two scenarios with literal numbers then fail.
```

###### Obligations


##### Covers

P1

```text
Run the same check on three made-up types: one takes the slowest Team, one multiplies Teams, one carries the name of the type that may
```

```text
The first two are named, the third is not
```

```text
A later change that combines Teams in the wrong place is noticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

AMadeUpTypeThatCombinesTheForecastsOfTeamsIsCaughtAndTheOneThatMayIsNot

```text
A second type of the permitted name appeared in another folder. The literal numbers still guard the result.
```

###### Obligations


##### Covers

P1

```text
A Portfolio has a Delivery of two Features and two Teams that share one Feature, and a second Delivery with a Feature nothing was forecast for; one day nobody works; show its Deliveries
```

```text
The first is 72 percent likely, with 28 March, 7 April and 7 April as its dates, 8 of 16 items left and its Features at 90 and 76 percent; the second is unknown without dates, 8 of 19 items left, and names Crew Beta
```

```text
The Deliveries screen shows the same numbers, Features in the same order and Teams without a forecast as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

ReadingThePortfoliosDeliveriesShowsTheSameLikelihoodDatesWorkAndTeamsWithoutAForecastAsBefore

```text
The numbers changed only for an empty or a finished Delivery. The existing joint-forecast tests pin both and move with the code.
```

###### Obligations



##### Covers

P1

```text
The same two Deliveries; their forecasts were updated, so the numbers of the day are recorded
```

```text
The first is recorded at 72 percent with its four dates, 8 done and 8 left of 16, 6 of them estimated, and one Feature marked as default size; the second without a likelihood and dates, 11 done and 8 left of 19
```

```text
The metrics history of a Delivery goes on with the same numbers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

RecordingTheDayKeepsTheSameLikelihoodDatesWorkAndEstimatedItemsOfEachDeliveryAsBefore

```text
An earlier day was changed as well. That belongs to the promise of the slice that changes the reads.
```

###### Obligations



### S3

##### Covers

P5

```text
Read Deliveries that hold three Features: those of a Portfolio, those to record or publish, one by its id
```

```text
The Deliveries come back and no Feature work is loaded with them
```

```text
Reading Deliveries fetches no Feature work nobody asked for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ReadingDeliveriesLoadsNoneOfTheWorkOfTheirFeatures

```text
The plain Feature rows still come with the Delivery; they go when the Delivery stores ids
```

###### Obligations

None.

##### Covers

P3

P5

```text
Show the Deliveries of a Portfolio whose Deliveries are all archived
```

```text
No Feature work is loaded
```

```text
An archived Delivery shows what was kept, with no look at its Features of today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ShowingAPortfolioWhoseDeliveriesAreAllArchivedLoadsNoneOfTheWorkOfTheirFeatures

```text
The plain Feature rows still come with the Delivery
```

###### Obligations

None.

##### Covers

P5

```text
Show the Deliveries of a Portfolio: one Delivery with 2 Features, and five with 30 in all
```

```text
Both take the same number of database statements
```

```text
The Deliveries screen does not slow down by a read per Delivery or per Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ShowingFiveDeliveriesWithThirtyFeaturesTakesAsManyDatabaseStatementsAsShowingOneWithTwo

```text
A fixed number of reads more than today
```

###### Obligations

None.

##### Covers

P5

```text
Record the day for one Delivery with 2 Features, and for five with 30 in all
```

```text
Both read the Deliveries, Features, work and forecasts with the same number of statements
```

```text
Recording the day does not slow down by a read per Delivery or per Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

RecordingFiveDeliveriesWithThirtyFeaturesReadsDeliveriesFeaturesAndForecastsAsOftenAsRecordingOneWithTwo

```text
The lookup and write of the row of the day, one per Delivery today and left as it is
```

###### Obligations

None.

##### Covers

P1

```text
Show a Delivery whose Features rank opposite to their ids
```

```text
The Feature ids come back ascending
```

```text
The Features of a Delivery are listed in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ShowingADeliveryListsItsFeatureIdsAscendingThoughTheirRankIsTheOpposite

```text
The reader sorts nothing and the database returns ascending ids by itself
```

###### Obligations

None.

##### Covers

P1

P3

```text
Archive a Delivery whose Features rank opposite to their ids, then show it
```

```text
The kept Features are all three, by ascending id
```

```text
An archived Delivery lists its Features in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ArchivingADeliveryKeepsItsFeaturesByAscendingIdThoughTheirRankIsTheOpposite

```text
The reader sorts nothing and the database returns ascending ids by itself
```

###### Obligations

None.

##### Covers

P1

```text
A Delivery holds three Features, one of which has left the Portfolio; show it and record the day
```

```text
10 of 25 left, on the screen and in the recorded day
```

```text
Work of a Feature that left the Portfolio still counts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ADeliveryStillCountsTheWorkOfAFeatureThatLeftThePortfolioOnTheScreenAndInTheRecordedDay

```text
Features that no Delivery holds were loaded too but not counted
```

###### Obligations

None.

##### Covers

P1

```text
Show and record a Delivery that holds no Feature, beside one that does
```

```text
It is shown with no Feature and no work, and its day is recorded with no work
```

```text
An empty Delivery stays visible
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

ADeliveryWithoutFeaturesIsStillShownAndRecordedWithNoWork

```text
Its recorded likelihood or dates changed
```

###### Obligations

None.

##### Covers

P3

```text
A day was recorded yesterday; record today
```

```text
Every column of the row of yesterday is the same, and today has a row of its own
```

```text
The past of a Delivery never changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

RecordingTodayLeavesEveryColumnOfYesterdaysRecordedDayAsItWas

```text
A row older than yesterday changed
```

###### Obligations


##### Covers

P1

```text
Check which types of other contexts Promises reaches
```

```text
Features are reached through a contract of Work Items, with no new tolerated edge
```

```text
Nothing a user sees changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

PromisesModuleBoundariesArchUnitTest

```text
Promises calls a Work Items contract that is not the new one
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Showing Deliveries gives the same likelihood, dates, sizes, work left, Feature order and set of Teams lacking a forecast, in the Deliveries view, its metrics history and what is published to the source: named scenarios show each number, the order and the lacking Teams unchanged.
```

```text
Wire status codes, stored data read back and any comparison with the code before the change are not seen; only named scenario lines are.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Putting Features into a Delivery by hand, by rule, from its source and at a refresh gives the same Features and the same refusals; a Feature that left the Portfolio stays in the Delivery: named scenarios show the resulting Feature set and each refusal for each of the four ways.
```

```text
Refusal status codes and messages on the wire and stored links are not seen; only named scenario lines are.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
An archived Delivery never changes its Features or numbers, also when a refresh is under way while it is archived, and earlier recorded days never change: named scenarios show the archived Features and numbers unchanged after a refresh and the earlier days unchanged.
```

```text
A true race between archive and refresh and stored history read back are not seen; only named scenario lines are.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
Deleting a Feature, a Delivery or a Portfolio removes and leaves the same things, and no stored table changes: named scenarios show what each delete removes and what it leaves, and the model-unchanged probe shows no table change.
```

```text
Stored rows read back and comparison with the code before the change are not seen; the model-unchanged probe sees schema only, not data.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
Showing Deliveries takes the same number of database reads however many Deliveries and Features there are: named scenarios show the read count with few and with many Deliveries and Features is equal.
```

```text
Read counts on the real database and real load times are not seen; only the scenario's counted reads are.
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
