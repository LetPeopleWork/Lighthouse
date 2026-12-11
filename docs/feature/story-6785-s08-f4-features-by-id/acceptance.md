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


### S4

##### Covers

P4

```text
Follow every way the database model gives from a Delivery to other stored things
```

```text
None of them leads to a Feature; today the Features of a Delivery do
```

```text
Nothing changes on screen; a Delivery holds only the ids of its Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

ADeliveryHoldsTheIdsOfItsFeaturesAndCannotLoadTheFeaturesThemselves

```text
A Delivery returned Features through a member the database model does not know; the rule on navigations between contexts catches that
```

###### Obligations


##### Covers

P2

```text
Somebody edits a Delivery that holds Checkout and Refunds and picks Reporting and Checkout by hand
```

```text
The edit is accepted; the Delivery holds exactly Checkout and Reporting by both reads; the other Delivery is unchanged
```

```text
A Delivery holds exactly the Features somebody picked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

AnEditThatTakesOneFeatureOutAndPutsAnotherInStoresExactlyTheNewFeaturesAndBothReadsBringThem

```text
The link that stays were deleted and written again
```

###### Obligations


##### Covers

P4

```text
Delete a Feature that two Deliveries hold
```

```text
Both Deliveries stay and hold only their other Feature
```

```text
Deleting a Feature takes it out of its Deliveries and deletes none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

DeletingAFeatureTakesItOutOfEveryDeliveryAndLeavesTheDeliveriesAndTheirOtherFeatures

```text
The cascade were lost on PostgreSQL only; the check that the model needs no migration covers both databases
```

###### Obligations

None.

##### Covers

P4

```text
Delete a Delivery that another session, still open, has just given new Features
```

```text
The delete is accepted; the Delivery and its links are gone; every Feature and the other Delivery stay
```

```text
Deleting a Delivery works right after a refresh and deletes no Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

DeletingADeliveryThatARefreshHasJustGivenNewFeaturesWorksAndLeavesTheFeaturesAndTheOtherDelivery

```text
A delete that read the Delivery before the refresh saved it were refused, as it is today
```

###### Obligations

None.

##### Covers

P4

```text
Compare every navigation between entities of two contexts with the list of those tolerated
```

```text
No entity of Promises leads into Work Items, and the list no longer names the Features of a Delivery
```

```text
Nothing changes on screen; the contexts stay apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

EveryNavigationIntoAnotherContextsEntity\_IsOnTheBaseline\_AndEveryListedNavigationStillExists

```text
The navigation of today stayed and stayed on the list; the first row of this slice catches that
```

###### Obligations


##### Covers

P2

P3

```text
Two Deliveries hold Checkout and Refunds. While a refresh runs, one is archived elsewhere. The refresh then takes Refunds out of both, puts Reporting in, saves, and later saves something else
```

```text
The refresh answers that it let go; the archived Delivery still holds Checkout and Refunds and keeps its archive date; the other holds Checkout and Reporting. Today the archived one loses Refunds
```

```text
An archived Delivery keeps its Features even when a refresh was running; the other Delivery is up to date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

ADeliveryArchivedDuringARefreshThatTookOneFeatureOutAndPutOneInKeepsItsFeaturesAlsoAfterTheNextSaveAndTheOtherGetsItsNewOnes

```text
The other Delivery were stored at once instead of with the next save
```

###### Obligations

None.

##### Covers

P2

P4

```text
While a refresh runs, one of two Deliveries is deleted elsewhere; the refresh picks the Features of both again, saves, and later saves something else
```

```text
The refresh answers that it let go and its later save works; the deleted Delivery and its links stay gone; the other holds Checkout and Reporting
```

```text
A deleted Delivery stays deleted and a refresh goes on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

ADeliveryDeletedDuringARefreshStaysDeletedWithoutFeaturesAndTheOtherGetsItsNewOnesWithTheNextSave

```text
The other Delivery were stored at once instead of with the next save
```

###### Obligations

None.

##### Covers

P2

P4

```text
A refresh takes Refunds out of a Delivery, and Refunds is deleted elsewhere before the refresh saves
```

```text
The refresh saves and the Delivery holds Checkout and Reporting
```

```text
Deleting a Feature while a refresh runs does not break the refresh
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

AFeatureDeletedDuringARefreshThatTakesItOutOfADeliveryDoesNotStopTheRefreshFromStoringTheNewFeatures

```text
A Feature the refresh puts in, deleted at that moment, made the refresh fail, as it does today
```

###### Obligations

None.

##### Covers

P2

```text
A Delivery holds Checkout and Refunds; a refresh finds that its rule picks Reporting and Checkout
```

```text
It holds exactly Checkout and Reporting, read back in a new session by the read that shows it and the read that edits it; its version moved
```

```text
After a refresh a Delivery holds what its rule picks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

ARefreshThatTakesOneFeatureOutAndPutsAnotherInStoresExactlyTheNewFeaturesAndBothReadsBringThem

```text
The link that stays were deleted and written again
```

###### Obligations



##### Covers

P2

```text
A refresh runs again and finds the same Features, in another order than they are stored
```

```text
Nothing is written and the version of the Delivery stays
```

```text
Somebody who has the Delivery open can still save it after a refresh that changed nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

ARefreshThatFindsTheSameFeaturesInAnotherOrderWritesNothingAndKeepsTheVersion

```text
An edit by hand that picks the same Features moved the version, as it does today
```

###### Obligations



##### Covers

P2

P3

```text
Give an archived Delivery other Features, and change it in every other way
```

```text
Each change is refused and the Delivery stays as it closed
```

```text
An archived Delivery never changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

A\_change\_asked\_of\_an\_archived\_Delivery\_is\_refused\_and\_leaves\_it\_as\_it\_closed

```text
The Features were lost between the model and the database; the rows on stored Features catch that
```

###### Obligations



##### Covers

P2

P3

```text
The Release an archived Delivery followed hands over a new name, date and Features
```

```text
It is refused and the Delivery keeps what it had
```

```text
An archived Delivery never changes, whatever its source says
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

A\_retired\_Delivery\_is\_never\_written\_to\_by\_the\_Release\_it\_used\_to\_follow

```text
The Features were lost between the model and the database; the rows on stored Features catch that
```

###### Obligations



##### Covers

P2

```text
Pick the Features of a Delivery that follows a Release by hand, or change what else the Release owns
```

```text
Each is refused and the Delivery stays as it was
```

```text
A Delivery that follows a Release is changed by that Release only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

A\_source\_bound\_Delivery\_refuses\_every\_hand\_write\_to\_the\_fields\_the\_Release\_owns

```text
The Features were lost between the model and the database; the rows on stored Features catch that
```

###### Obligations



##### Covers

P2

```text
The Release a Delivery follows hands over a new name, date and Features
```

```text
The Delivery takes all three
```

```text
A Delivery that follows a Release shows what the Release now has
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

A\_Delivery\_following\_a\_Release\_takes\_the\_name\_date\_and\_Features\_the\_Release\_now\_has

```text
The Features were lost between the model and the database; the rows on stored Features catch that
```

###### Obligations



### S5

##### Covers

P2

```text
Read the compiled backend and collect every member of a Delivery that names a Feature, in what it takes, gives, holds or does
```

```text
None is found
```

```text
Putting Features into a Delivery gives the same Features and the same refusals as before; the Delivery is handed their ids only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

PuttingFeaturesIntoADeliveryTakesTheirIdsAndNeverTheFeatures

```text
The Delivery takes the Features under a more general type than Feature, or a caller passes ids it did not check; the existing selection and refusal tests catch the second
```

###### Obligations


##### Covers

P2

```text
Read the compiled backend and collect every member of the repository of the Deliveries that takes or gives a Feature
```

```text
None is found
```

```text
Reading and saving Deliveries gives the same Features as before; Features are read in one place only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

TheRepositoryOfTheDeliveriesTakesAndHandsOutNoFeature

```text
The class behind the repository still reads Features in a member that the repository does not offer
```

###### Obligations


##### Covers

P2

```text
Run the same check on a made-up Delivery that holds, takes and asks for a Feature, and also holds ids and links
```

```text
Each member that names a Feature is found; the ids and the links are not
```

```text
A later change that hands Features to a Delivery again is noticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

AMadeUpDeliveryThatNamesAFeatureIsCaughtMemberByMemberAndItsFeatureIdsAndLinksAreNot

```text
The check misses a Feature named under a more general type
```

###### Obligations


##### Covers

P2

```text
Run the same check on a made-up repository that gives Features by id, takes Features, and finds a Delivery by the id of a Feature
```

```text
The two members that give or take Features are found; the third is not
```

```text
A later change that reads Features through the Deliveries again is noticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

AMadeUpRepositoryThatTakesOrHandsOutAFeatureIsCaughtAndAReadByFeatureIdIsNot

```text
The check misses a member inherited from another type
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

### E1

met

#### Observations

```text
Probe DeliveriesReadTheirFeaturesById: 11/11 pass. Includes ShowingADeliveryListsItsFeatureIdsAscending, ADeliveryStillCountsTheWorkOfAFeatureThatLeftThePortfolio (screen + recorded day), RecordingTodayLeavesEveryColumnOfYesterdaysRecordedDayAsItWas, ShowingFiveDeliveriesWithThirtyFeaturesTakesAsManyDatabaseStatementsAsShowingOneWithTwo, RecordingFiveDeliveriesWithThirtyFeatures...AsOftenAsRecordingOneWithTwo, ReadingDeliveriesLoadsNoneOfTheWork (3 variants).
```

```text
Probe DeliveryNamesNoForecast: 6/6 pass: Delivery names no forecast/work type; made-up offenders caught; ReadingThePortfoliosDeliveriesShowsTheSameLikelihoodDatesWorkAndTeamsWithoutAForecastAsBefore; RecordingTheDayKeepsTheSameLikelihoodDatesWorkAndEstimatedItemsOfEachDeliveryAsBefore. Probe DeliveryForecastPublishingService: 26/26 pass incl What_reaches_the_Release_is_what_the_Lighthouse_screen_shows, The_block_carries_the_three_percentiles, calendar read over whole Portfolio.
```

### E2

met

#### Observations

```text
Probes DeliveryFeatureSelectionScope 9/9 (feature of another portfolio refused on update/create for admin and system admin, feature in no portfolio refused, AnUpdateKeepsAStoredFeatureThatHasLeftThePortfolio, left-feature cannot be added back once dropped, rule-based ignores payload ids); DeliveryRuleServiceTest 38/38 (recompute rule-based updates features, clears existing, manual untouched, stored rule reading as no rule leaves features); DeliverySourceSyncServiceTest 36/36 (bound Delivery takes Features its Release has; refusal/no-answer cases leave Delivery as is); DeliveriesControllerTest 70/70 (by hand/by rule/from Release create+update, NotFound for nonexistent Feature, 403/400/404/503 refusals, GetByPortfolio order, likelihood, progress).
```

```text
Probe DeliveryStoresTheIds 9/9: edit and refresh store exactly new Feature set; same features in another order writes nothing, keeps version; archived-during-refresh keeps its features; deleted-during-refresh stays deleted; DeletingAFeatureTakesItOutOfEveryDeliveryAndLeavesTheDeliveries; DeletingADelivery ARefreshJustGaveNewFeatures leaves features and other delivery. Probe ArchivedDelivery 40/40: ChangeFeatures_ArchivedDelivery_IsRefusedAndLeavesTheFeaturesItClosedWith, ArchivedDelivery_AfterTheRefresh_StillListsEveryFeatureRowItClosedWith, ReadEitherSideOfARefreshThatChangesItsFeatures_ReadsIdentically, ReadAfterFourRefreshes_StillReadsAsItDidAtClosure, MetricsHistory stays readable, Delete archived still removes it. Probe DeliveryKnowsItsPortfolio 4/4 incl DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio. ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.'
```

### E3

met

#### Observations

```text
Probe DeliveriesReadTheirFeaturesById: 11/11 pass. Includes ShowingADeliveryListsItsFeatureIdsAscending, ADeliveryStillCountsTheWorkOfAFeatureThatLeftThePortfolio (screen + recorded day), RecordingTodayLeavesEveryColumnOfYesterdaysRecordedDayAsItWas, ShowingFiveDeliveriesWithThirtyFeaturesTakesAsManyDatabaseStatementsAsShowingOneWithTwo, RecordingFiveDeliveriesWithThirtyFeatures...AsOftenAsRecordingOneWithTwo, ReadingDeliveriesLoadsNoneOfTheWork (3 variants).
```

```text
Probe DeliveryStoresTheIds 9/9: edit and refresh store exactly new Feature set; same features in another order writes nothing, keeps version; archived-during-refresh keeps its features; deleted-during-refresh stays deleted; DeletingAFeatureTakesItOutOfEveryDeliveryAndLeavesTheDeliveries; DeletingADelivery ARefreshJustGaveNewFeatures leaves features and other delivery. Probe ArchivedDelivery 40/40: ChangeFeatures_ArchivedDelivery_IsRefusedAndLeavesTheFeaturesItClosedWith, ArchivedDelivery_AfterTheRefresh_StillListsEveryFeatureRowItClosedWith, ReadEitherSideOfARefreshThatChangesItsFeatures_ReadsIdentically, ReadAfterFourRefreshes_StillReadsAsItDidAtClosure, MetricsHistory stays readable, Delete archived still removes it. Probe DeliveryKnowsItsPortfolio 4/4 incl DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio. ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.'
```

### E4

met

#### Observations

```text
Probe DeliveryStoresTheIds 9/9: edit and refresh store exactly new Feature set; same features in another order writes nothing, keeps version; archived-during-refresh keeps its features; deleted-during-refresh stays deleted; DeletingAFeatureTakesItOutOfEveryDeliveryAndLeavesTheDeliveries; DeletingADelivery ARefreshJustGaveNewFeatures leaves features and other delivery. Probe ArchivedDelivery 40/40: ChangeFeatures_ArchivedDelivery_IsRefusedAndLeavesTheFeaturesItClosedWith, ArchivedDelivery_AfterTheRefresh_StillListsEveryFeatureRowItClosedWith, ReadEitherSideOfARefreshThatChangesItsFeatures_ReadsIdentically, ReadAfterFourRefreshes_StillReadsAsItDidAtClosure, MetricsHistory stays readable, Delete archived still removes it. Probe DeliveryKnowsItsPortfolio 4/4 incl DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio. ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.'
```

### E5

met

#### Observations

```text
Probe DeliveriesReadTheirFeaturesById: 11/11 pass. Includes ShowingADeliveryListsItsFeatureIdsAscending, ADeliveryStillCountsTheWorkOfAFeatureThatLeftThePortfolio (screen + recorded day), RecordingTodayLeavesEveryColumnOfYesterdaysRecordedDayAsItWas, ShowingFiveDeliveriesWithThirtyFeaturesTakesAsManyDatabaseStatementsAsShowingOneWithTwo, RecordingFiveDeliveriesWithThirtyFeatures...AsOftenAsRecordingOneWithTwo, ReadingDeliveriesLoadsNoneOfTheWork (3 variants).
```
