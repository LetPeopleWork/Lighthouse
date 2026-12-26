# Acceptance brief: story\-6378\-a\-one\-implementation

## Slices

### S1

##### Covers

P2

```text
Two units on different levels have the same number: a leaf unit 3 and an upper unit 3 in either order, and two upper units 3 one level apart. Both are handed over as plain units and asked for the same metric, then both are asked again while the answers are remembered.
```

```text
Each unit gets the answer calculated for it, the first time and again when it is remembered.
```

```text
A unit never shows the numbers of another unit that happens to have the same number.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

Units\_on\_two\_levels\_with\_the\_same\_number\_each\_get\_their\_own\_answer

```text
A metrics service goes around the caches and remembers a metric itself; the architecture rule that only MetricsCache uses the process-wide cache covers that.
```

###### Obligations



##### Covers

P1

```text
The refresh interval is 10 minutes for leaf units and 40 minutes for upper units. A metric of a leaf unit, of an upper unit and of a unit one level higher is remembered and asked again one second before its level's interval is over, and once it is over.
```

```text
One second before, the remembered answer comes back; once the interval is over, the metric is calculated again. This holds for a leaf unit at 10 minutes and at 40 minutes for an upper unit on the second and on the third level.
```

```text
Numbers are as fresh as before: a unit's metrics are recalculated after the refresh interval set for its own level, on every level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

An\_answer\_is\_remembered\_until\_the\_refresh\_interval\_of\_the\_unit\_s\_own\_level\_is\_over

None.

###### Obligations



##### Covers

P2

P1

```text
Two metrics are remembered for one unit and one for another unit, then the first unit is dropped: leaf unit 3 beside upper unit 3, upper unit 3 beside leaf unit 3, and leaf unit 1 beside leaf unit 11.
```

```text
Both metrics of the dropped unit are calculated again. The other unit still gets its remembered answer.
```

```text
After a unit is refreshed its numbers are new, and no other unit loses its numbers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

Dropping\_a\_unit\_s\_answers\_drops\_all\_of\_them\_and\_none\_of\_another\_unit

None.

###### Obligations


### S2

##### Covers

P3

```text
Look at where each rule for age in state, time per state, flow efficiency and named cycle time is declared in the built product
```

```text
Each rule is declared once, on its own calculator among the module's pure rules, and on no contract; each calculator can be called without a metrics service
```

```text
A maintainer finds each state-time rule once, in a class named after what it does
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StateTimeRulesStandInTheDomainArchUnitTest\.cs

EachStateTimeRule\_IsDeclaredOnce\_OnItsOwnCalculatorInTheDomain

```text
A second copy of a rule under a different name stays on a metrics service
```

###### Obligations

None.

##### Covers

P3

```text
Look at which parts of flow metrics put an item's state changes in order
```

```text
Only the state history does
```

```text
A maintainer finds one walk over the state changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StateTimeRulesStandInTheDomainArchUnitTest\.cs

OnlyTheStateHistory\_PutsAnItemsStateChangesInOrder

None.

###### Obligations

None.

##### Covers

P3

```text
Look at what the age in state and time per state calculators use
```

```text
Both exist and neither uses the other
```

```text
A maintainer can change one of the two computations without moving the other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StateTimeRulesStandInTheDomainArchUnitTest\.cs

AgeInStateAndTimePerState\_DoNotDependOnEachOther

```text
Both reach each other through a third type
```

###### Obligations

None.

##### Covers

P3

```text
Look at what the shared base class still hands the metrics services, who fetches services and who uses the process-wide cache
```

```text
The list of members left on the base class is shorter by the moved ones and matches the product both ways; the other two lists are unchanged
```

```text
The base class only gets smaller
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

TheMetricsBaseClass\_HoldsOnlyTheMembersStillOnTheList

None.

###### Obligations


##### Covers

P1

```text
List the product files that use one of the two old metrics contracts
```

```text
The list matches both ways, so a new use fails; this step adds no use
```

```text
The old contracts do not spread
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OldMetricsContractsAreNotSpreadArchUnitTest\.cs

OldMetricsContractsAreNotSpreadArchUnitTest

```text
This step adds a use of an old contract, because the list test is written by a later step and does not exist yet
```

###### Obligations


##### Covers

P1

```text
Ask the API for time in state, flow efficiency, age in state and named cycle times of units on each level
```

```text
Every answer is the same as before; the existing API tests pass unmodified
```

```text
No chart or number changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs

CumulativeStateTimeReadApiIntegrationTest

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for age-in-state percentiles of twenty finished items over three states
```

```text
The percentiles never fall along the workflow, with the same values as before
```

```text
The age in state chart is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculatorTest\.cs

ComputeAgeInStatePercentiles\_AllReturnedStates\_RisesMonotonicallyLeftToRight

None.

###### Obligations


##### Covers

P1

```text
Ask for the items behind one state's bar
```

```text
The rows of the items add up to the bar, as before
```

```text
The time in state drill-down agrees with its bar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculatorTest\.cs

ComputeCumulativeStateTimeItems\_KnownState\_ReturnsOneRowPerContributingItemWhoseDaysSumToBarTotal

None.

###### Obligations


##### Covers

P1

```text
Ask for time in state when an item entered its current state after the window ends
```

```text
It adds nothing for that stay and never a negative amount
```

```text
No state shows time from after the chosen dates
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculatorTest\.cs

Cumulative\_InFlightItemEnteredCurrentStateAfterWindowEnd\_ContributesZeroOngoingNotNegative

None.

###### Obligations


##### Covers

P3

```text
Look at which parts of flow metrics outside its pure rules read the instant of a state change
```

```text
None does, so none can walk the changes by hand; writing a change from a feature's change stays allowed
```

```text
A maintainer finds no second walk, sorted or written by hand
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StateTimeRulesStandInTheDomainArchUnitTest\.cs

OnlyTheModulesDomain\_ReadsWhenAStateChangeHappened

```text
A hand-written walk reads the instant from a feature's own change before it is copied
```

###### Obligations

None.

### S3

##### Covers

P3

```text
Ask for items finished, created and started per day, with moments one minute either side of the instance's midnight and on the first and last day asked for
```

```text
Each item stands on the instance's day; items outside the days asked for are left out
```

```text
Daily counts match the instance's calendar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.Items\_are\_counted\_on\_the\_day\_of\_the\_instance\_from\_the\_first\_to\_the\_last\_day\_asked\_for

None.

###### Obligations



##### Covers

P3

```text
Ask for work in progress and total age per day for items starting and closing around midnight
```

```text
An item is in progress from its local start day to the day before its local closing day
```

```text
Work in progress and age are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.Work\_in\_progress\_and\_age\_per\_day\_start\_and\_end\_at\_midnight\_of\_the\_instance

None.

###### Obligations

None.

##### Covers

P1

```text
Compare hand-written current and previous totals, work in progress, Features being worked on, total age and predictability score, none of them zero before
```

```text
Totals, daily averages, direction, percentage or point change and date labels are the hand-written ones
```

```text
Count comparisons are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.A\_count\_is\_compared\_with\_the\_previous\_period

None.

###### Obligations

None.

##### Covers

P1

```text
Compare Cycle Time percentiles with an empty previous period and with an empty current period, and size percentiles with both periods empty
```

```text
No direction is given in each case; the current Cycle Time percentiles are still answered
```

```text
No trend is shown when there is nothing to compare with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.Percentiles\_report\_no\_trend\_when\_a\_period\_is\_empty

```text
size percentiles with an empty previous period and items now show any direction
```

###### Obligations

None.

##### Covers

P3

```text
Ask for the standard percentiles of twenty different values
```

```text
50th, 70th, 85th and 95th are 10, 14, 17 and 19
```

```text
Percentiles are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.The\_percentiles\_are\_the\_50th\_70th\_85th\_and\_95th

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for the three process behaviour charts of daily values against a valid baseline
```

```text
Hand-written average, limits, points, special causes and items
```

```text
Charts of daily values are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourChartsTest\.cs

ProcessBehaviourChartsTest\.A\_process\_behaviour\_chart\_of\_daily\_values\_is\_judged\_against\_the\_baseline

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for each of the four process behaviour charts with a baseline that is too short
```

```text
A chart with its reason and no points
```

```text
A bad baseline is reported, never ignored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourChartsTest\.cs

ProcessBehaviourChartsTest\.A\_baseline\_that\_is\_not\_valid\_gives\_a\_chart\_with\_its\_reason\_and\_no\_points

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for Cycle Time outliers with an item closed just after the instance's midnight, with a valid and with a too short baseline
```

```text
Only the item above the limit is an outlier, with the hand-written limit; without a valid baseline there are no limits
```

```text
Outliers are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.The\_outlier\_is\_the\_item\_above\_the\_limit\_of\_the\_baseline

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for both estimation charts with three valid estimates and one invalid
```

```text
Each estimate stands on its own item; the chart against Cycle Time gives each point its Cycle Time, the unit and the count of the invalid estimate
```

```text
Estimation charts are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/EstimationChartsTest\.cs

EstimationChartsTest\.The\_estimation\_charts\_place\_each\_estimate\_on\_its\_own\_item

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for the items closed in the dates, with items closed just after midnight on the first day, just before midnight on the last day, and just outside them
```

```text
The items whose closing day on the instance lies in the dates, and no other
```

```text
What was closed in the chosen dates follows the instance's calendar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.Items\_closed\_in\_the\_dates\_are\_told\_by\_the\_day\_of\_the\_instance

None.

###### Obligations



##### Covers

P1

```text
Compare throughput, arrivals and work in progress with a previous total of zero
```

```text
Direction is up, or flat when both totals are zero, and no percentage change is given
```

```text
A comparison with nothing before shows no percentage
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.A\_count\_of\_zero\_in\_the\_previous\_period\_gives\_no\_percentage\_change

None.

###### Obligations

None.

##### Covers

P1

```text
Compare Cycle Time and size percentiles of two periods that both have values
```

```text
Direction follows the median and the 50th and 85th of both periods are listed
```

```text
Percentile trends are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.Cycle\_Time\_and\_size\_percentiles\_are\_compared\_by\_their\_median

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for the Cycle Time process behaviour chart with items closed out of order, one started before and closed after the instance's midnight, and one not closed
```

```text
Closed items only, in closing order, with days counted on the instance's calendar against the hand-written limits
```

```text
The Cycle Time chart is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourChartsTest\.cs

ProcessBehaviourChartsTest\.The\_Cycle\_Time\_process\_behaviour\_chart\_counts\_days\_of\_the\_instance\_in\_closing\_order

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for a chart just after the instance's midnight with baselines ending the next day and the day after, and as of an earlier day than the baseline's end
```

```text
A baseline ending by the instance's next day is accepted; a later one, or one not yet ended on the day asked about, is reported as in the future
```

```text
A baseline is judged by the instance's day or the day asked about
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourChartsTest\.cs

ProcessBehaviourChartsTest\.A\_baseline\_is\_judged\_as\_of\_the\_day\_of\_the\_instance\_or\_the\_day\_asked\_about

None.

###### Obligations

None.

##### Covers

P3

```text
Ask for the named sample and its days between dates, with items reaching the end state either side of the instance's midnight, and for an unknown definition
```

```text
The items that reached the end state on a day in the dates, with their hand-written days; an unknown definition gives nothing
```

```text
Named Cycle Time samples are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

CountsAndChartsWithoutAMetricsServiceTest\.A\_named\_sample\_holds\_the\_items\_that\_reached\_the\_end\_state\_on\_a\_day\_in\_the\_dates

```text
named Cycle Time days are counted differently for moments where the UTC day and the instance day differ
```

###### Obligations

None.

### S4

##### Covers

P1

P3

```text
Store a leaf unit 3 and an upper unit 3 whose items carry the same numbers, and a unit next to each with a done item; ask the items of each unit 3
```

```text
One answer is exactly the done items of the unit, one exactly those in progress or done, one exactly all of them; none holds an item of another unit
```

```text
The metrics of a unit are made of its own items, also when a unit on the other level has the same number
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.A\_unit\_is\_answered\_its\_own\_items\_done\_in\_progress\_or\_done\_and\_all

```text
An answer for another selection of items is missing or wrong as long as the three asked for are right; the test finds the answers by what they hold, not by the name of the method.
```

###### Obligations

None.

##### Covers

P1

P3

```text
Ask the items of a leaf unit 3 and of an upper unit 3 whose items have the same numbers but different state changes
```

```text
Every item has its name, type, parent, state, created, started and closed date, link and its own state changes; the answer with all items also has the moment each item entered its state
```

```text
Time in state, age and Cycle Time are read from the item they belong to
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.Every\_item\_carries\_what\_the\_metrics\_read\_and\_its\_own\_state\_changes

```text
An answer other than the one with all items lacks the moment the state was entered, or a copy of a Feature lacks its estimate; both are so today.
```

###### Obligations

None.

##### Covers

P1

P3

```text
Ask the throughput of a leaf unit and of an upper unit for three days with a blackout day in the middle and items closed around midnight of the instance
```

```text
One answer has all three days, one leaves the blackout day out; each item stands on its closing day on the instance and an item closed outside the days is not counted
```

```text
Throughput and the forecasts made from it are unchanged on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.The\_throughput\_of\_a\_unit\_is\_counted\_per\_day\_of\_the\_instance\_with\_and\_without\_blackout\_days

None.

###### Obligations

None.

##### Covers

P1

P3

```text
Ask the throughput of a leaf unit three times: with the filter skipped, as the unit has it set, and applied
```

```text
Skipped leaves every item in; the setting of the unit and the applied filter each leave out their own items; a day that loses all its items stays a day without throughput
```

```text
The throughput filter of a leaf unit works as before, and one way of asking never answers with the numbers of another
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.The\_filter\_setting\_of\_a\_leaf\_unit\_is\_respected\_applied\_or\_skipped\_as\_asked

```text
The hint that the filter left items out is lost, because only the throughput itself is asked for.
```

###### Obligations

None.

##### Covers

P1

P3

```text
Ask the throughput of an upper unit 3 while the leaf unit 3 has a filter that would leave out every item of the upper unit
```

```text
The throughput has every item, with and without the blackout day, and the filter is never asked
```

```text
An upper unit has no throughput filter, and the one of a leaf unit with the same number does not change its numbers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.The\_throughput\_of\_an\_upper\_unit\_is\_never\_filtered

None.

###### Obligations

None.

##### Covers

P5

```text
Remember metrics for a leaf unit 3 and an upper unit 3, then let the reaction handle the refresh of the leaf unit
```

```text
The unit is saved once; at that moment its remembered metrics are gone and its update time is the moment of the refresh in UTC. That time is stored, and the upper unit keeps its remembered metrics
```

```text
After a refresh the unit shows new numbers and when it was updated
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.After\_a\_refresh\_the\_metrics\_are\_dropped\_and\_the\_update\_time\_is\_set\_before\_the\_unit\_is\_saved

```text
The update time is set before the metrics are dropped. Both happen before the save, and nobody can see which came first.
```

###### Obligations


##### Covers

P5

```text
Let the save after a refresh of a leaf unit fail once, then refresh again
```

```text
The refresh ends without an error, the save is not tried again, the later reactions run, the old metrics are gone, the stored update time is the one of before; the next refresh stores the new one
```

```text
A failing metrics step does not break a refresh, and the next one catches up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.When\_saving\_after\_a\_refresh\_fails\_the\_refresh\_goes\_on\_with\_dropped\_metrics\_and\_the\_next\_one\_stores\_the\_update\_time

```text
A later reaction to the same refresh saves something. It shares the unit of work with this one, so its save also stores the update time that failed to be stored here. This is so today; the later reaction in this test saves nothing.
```

###### Obligations


##### Covers

P5

```text
Delete a leaf unit 3 and then let the reaction handle its refresh, while an upper unit 3 has remembered metrics
```

```text
Nothing is saved, no error is raised, and the upper unit keeps its remembered metrics
```

```text
Deleting a unit while it is refreshed does no harm
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.A\_refresh\_of\_a\_leaf\_unit\_that\_was\_deleted\_saves\_nothing\_and\_drops\_no\_other\_unit\_s\_metrics

None.

###### Obligations


##### Covers

P3

```text
Look at every metrics class of the Flow metrics application
```

```text
None is abstract and none extends another class; today three do
```

```text
A maintainer can change one metric without touching a class every metric shares
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

UnitItemsTest\.No\_metrics\_class\_is\_built\_on\_a\_base\_class

```text
A shared base class comes back under a name without the word metrics and no metrics class extends it. The other composition rules are checked by the architecture test that the build of this slice extends.
```

###### Obligations


### S5

##### Covers

P1

P4

```text
Give a leaf unit 3 and an upper unit 3 items with the same dates, state changes and estimates, and ask each of them for every flow metric of 1 to 15 March
```

```text
Both levels answer every metric with the same written numbers, which are the numbers the two metrics services gave before
```

```text
Every flow metric keeps its numbers, whatever level the unit is on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.Items\_with\_the\_same\_dates\_and\_state\_changes\_give\_the\_same\_numbers\_on\_both\_levels

```text
A detail the answer is not compared on is wrong, such as which special cause a point of a chart has.
```

###### Obligations


##### Covers

P1

```text
Ask a leaf unit and an upper unit for the Cycle Time percentiles of dates in which nothing was finished, and compare a period with an earlier one in which nothing was finished
```

```text
There are no percentiles for the empty dates, and the comparison shows the current percentiles, a dash for each earlier one and no direction
```

```text
A unit without finished work shows no made-up Cycle Time and no made-up trend
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.Without\_a\_finished\_item\_in\_the\_dates\_there\_are\_no\_Cycle\_Time\_percentiles\_and\_no\_trend

None.

###### Obligations


##### Covers

P1

```text
Keep done items for 20 days, and ask a leaf unit and an upper unit for each of the five process behaviour charts, first as of today and then as of 1 March
```

```text
As of today the baseline is refused as too old; as of 1 March the chart is ready and has its usual numbers
```

```text
A chart recorded for a past day is judged as it was on that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.A\_process\_behaviour\_chart\_judges\_its\_baseline\_from\_the\_day\_it\_is\_asked\_about

None.

###### Obligations


##### Covers

P1

P4

```text
Let the leaf unit filter Bugs out of its throughput, and ask the predictability score and its comparison of both units for dates with one blackout day
```

```text
The forecast of the leaf unit is made without the blackout day and without the Bug and scores 0.3; that of the upper unit is made without the blackout day only and scores 0.4
```

```text
The predictability score still rests on the days and the items the unit wants counted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.The\_predictability\_score\_leaves\_out\_blackout\_days\_and\_on\_a\_leaf\_unit\_what\_its\_filter\_leaves\_out

None.

###### Obligations


##### Covers

P1

```text
Ask a leaf unit and an upper unit for a metric, add items, ask again, drop the metrics of the unit and ask a third time; do this for every metric
```

```text
The second answer is the first one, and the third one has the new items in it
```

```text
A metric is quick to open again, and it is up to date after each refresh of the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.A\_metric\_is\_remembered\_until\_the\_metrics\_of\_its\_unit\_are\_dropped

```text
The answer is remembered for a wrong length of time; another test covers how long an answer is kept.
```

###### Obligations


##### Covers

P1

```text
Ask an upper unit for its list of finished items with their Cycle Times, once by the default and once by a named Cycle Time; add items, ask again, drop its metrics and ask a third time
```

```text
The second list is the first one, and the third one has the new items in it
```

```text
The Cycle Time chart of an upper unit opens as quickly as that of a leaf unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.The\_Cycle\_Time\_list\_of\_an\_upper\_unit\_is\_remembered\_until\_its\_metrics\_are\_dropped

None.

###### Obligations

None.

##### Covers

P1

```text
Ask a unit for its lists of items and for every metric, among them the same metric for another state, for chosen items and for another Cycle Time; add items and ask for all of them again; do this on both levels, once with the lists first and once with the metrics first
```

```text
Every list and every metric gives its own written answer, and the items in progress on a past day keep the state each level shows for them
```

```text
A list of items and a metric never take each other's remembered answer, and neither do two metrics that differ only in the state, the chosen items or the Cycle Time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.The\_lists\_of\_items\_and\_the\_metrics\_of\_a\_unit\_keep\_their\_answers\_when\_they\_are\_asked\_in\_turns

None.

###### Obligations


##### Covers

P1

```text
Ask the leaf unit 3 and the upper unit 3 for their total Work Item Age, add items to both, drop the metrics of one of them and ask both again
```

```text
The unit whose metrics were dropped has the new items in its age; the other one still has its remembered age
```

```text
The refresh of one unit does not slow down a unit on another level that has the same number
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.Dropping\_the\_metrics\_of\_a\_unit\_keeps\_those\_of\_the\_unit\_with\_the\_same\_number\_on\_the\_other\_level

None.

###### Obligations


##### Covers

P1

P4

```text
Let the leaf unit filter Bugs out of its throughput, and ask both units for their predictability score and their throughput chart without saying how to filter
```

```text
Only the score of the leaf unit is made without the Bug; both throughput charts count all five finished items
```

```text
The filter of a leaf unit changes its forecasts and leaves its throughput chart as it is
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

LevelDifferencesStayAsTheyAreTest\.Only\_the\_predictability\_score\_of\_a\_leaf\_unit\_follows\_the\_throughput\_filter\_and\_no\_throughput\_chart\_does

None.

###### Obligations

None.

##### Covers

P1

P4

```text
Finish an item of 3 Work Items in the leaf unit and 5 in another leaf unit, and ask the leaf unit and the upper unit for their size percentiles
```

```text
The leaf unit answers 3 and the upper unit 8
```

```text
A leaf unit sees the size of its own work, and an upper unit the size of the whole item
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

LevelDifferencesStayAsTheyAreTest\.A\_leaf\_unit\_counts\_its\_own\_share\_of\_an\_item\_and\_an\_upper\_unit\_the\_whole\_item

None.

###### Obligations


##### Covers

P1

P4

```text
Ask both units for their size percentiles and the comparison with the period before, make the item larger and ask again; then drop the metrics of the upper unit and ask it a third time
```

```text
The leaf unit shows the new size at once; the upper unit shows the old size until its metrics are dropped
```

```text
A leaf unit never shows an old size after the refresh of an upper unit has changed it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

LevelDifferencesStayAsTheyAreTest\.The\_item\_sizes\_of\_a\_leaf\_unit\_are\_read\_anew\_and\_those\_of\_an\_upper\_unit\_are\_remembered\_until\_dropped

None.

###### Obligations


##### Covers

P1

P4

```text
Ask both units for their items in progress on 4 March, and ask the upper unit for the states of those items on that day
```

```text
The items of the leaf unit carry their state of 4 March; those of the upper unit carry their state of today, and the separate answer has their state of 4 March
```

```text
The items of a past day can be shown in the state they were in on that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

LevelDifferencesStayAsTheyAreTest\.On\_a\_past\_day\_an\_item\_of\_a\_leaf\_unit\_carries\_its\_state\_of\_that\_day\_and\_an\_upper\_unit\_answers\_it\_separately

None.

###### Obligations

None.

##### Covers

P1

```text
Ask a leaf unit and an upper unit for a metric of 1 to 15 March, and then for the same metric of other dates: once only the last day is another one, and once only the first day; do this for every metric, and only with another last day for a metric about one day
```

```text
The second answer differs from the first and is the one a unit gives that was never asked before
```

```text
A user who changes the dates sees the numbers of the new dates
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

UnitMetricsTest\.A\_metric\_asked\_for\_other\_dates\_is\_not\_the\_one\_remembered\_for\_the\_first\_dates

```text
The numbers for the other dates are wrong in the same way for a unit that was never asked before; the written numbers for 1 to 15 March are checked by another test.
```

###### Obligations


## Expectations

### Rows

#### E2

##### Promises

P2

```text
When a leaf unit and an upper unit have the same number and different work, each gets only its own numbers for every Flow metric, whichever of the two is asked first, also while earlier answers are still cached (seen in the output of a named test selection, or in a comparison whose database holds such a pair).
```

```text
Base-against-candidate equality cannot show this if the database has no pair with the same number, or if the base already mixed them. A test selection covers only the metrics and request orders it names.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
The structure rules of the code base pass on the candidate and include a rule that refuses a base class for metrics services, so a maintainer meets no such base class.
```

```text
A passing rule shows only what that rule checks. A shared base under another name or shape can escape it, and global absence is for candidate review.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
A maintainer can run the tests of each metric rule on its own: a named test selection for classes named after what they compute runs and passes with no metrics service involved.
```

```text
A test run shows that the selected rules are testable alone, not that every rule is covered or that no second copy of a rule exists elsewhere; finding each rule exactly once is for candidate review.
```

yes

None.

None.

#### E5

##### Promises

P4

```text
For the same work, a leaf unit and an upper unit get the same answer for each metric; every difference that remains is one the design lists with a reason, and no other difference between levels is observed (named test selection and metrics-answers-compare).
```

```text
Matching answers do not prove that one implementation computes them: two copies can agree on the tested data. A difference that shows only for data outside the tests and the compared database stays unseen; the single implementation is for candidate review.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
When a metrics step fails during the refresh of a leaf unit, the refresh is still reported as successful, as on the base (named test selection that makes a metrics step fail).
```

```text
A test selection shows only the failing step it provokes. A failure of another metrics step, or what is stored after a half-finished recomputation, can go unobserved.
```

yes

None.

None.

#### E8

##### Promises

P1

```text
For the same database, every Flow metrics answer of the API, for every unit on every level, is the same on the base ed0d4b561 and on the candidate, apart from three changes that were made on purpose. metrics-answers-compare shows which answers and units it compared, and every difference it prints is one of these: (1) when nothing was closed in the dates, a leaf unit answers no Cycle Time percentiles, as an upper unit already did, where the base answered four zeros; (2) when one of the two compared periods is empty, the comparison with the previous period reports no trend and names no periods; (3) items carry three added fields, startedDay, closedDay and currentStateEnteredDay, the days counted in the instance's time zone.
```

```text
The comparison covers only the compared database, requests and chosen dates. A unit kind, metric, date range or data shape that is not in them can change unseen, and a wrong answer that the base already gave stays equal.
```

yes

None.

None.

#### E9

##### Promises

P5

```text
After a refresh of a leaf unit, its metrics are recomputed and its update time is stored: for the same input, what the refresh stores and what reacts to it match the base ed0d4b561. refresh-reactions-compare reports no difference. The only differences refresh-answers-compare prints are the three added fields startedDay, closedDay and currentStateEnteredDay on items (the days counted in the instance's time zone, added on purpose), apart from the times of the run itself.
```

```text
A comparison covers only the refreshed units and inputs it uses. A stale value that equals the recomputed one looks the same, and an exact update time cannot be compared between two runs. Reactions the comparison calls not observable stay unseen.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E2

met

#### Observations

```text
backend-tests UnitMetrics passed: Units_on_two_levels_with_the_same_number_each_get_their_own_answer in both ask orders; Dropping_the_metrics_of_a_unit_keeps_those_of_the_unit_with_the_same_number_on_the_other_level both ways. UnitItems passed: A_unit_is_answered_its_own_items for Leaf (L-) and Upper (U-). The metrics comparison database holds team and portfolio pairs 1, 4, 5 whose answers differ from each other (team-1 vs portfolio-1 throughput).
```

### E3

met

#### Observations

```text
probe architecture-rules on d9a03d2ef: fragment Metrics 262/262 passed; fragment BaseClass 3/3 passed including 'TheMetricsBaseClass_DoesNotExist'.
```

### E4

met

#### Observations

```text
probe backend-tests by class-name fragment, all passed, none matched zero tests: DailyCounts 3, PeriodComparison 8, ProcessBehaviourCharts 4, CycleTimeSamples 4, EstimationCharts 1, StateHistory 11, AgeInState 24, CumulativeStateTime 34, FlowEfficiency 8, NamedCycleTime 44, CycleTimePercentiles 12, Predictability 37, UnitMetrics 385. Printed test names of DailyCounts, PeriodComparison, ProcessBehaviourCharts, CycleTimeSamples and EstimationCharts speak of items, periods, baselines and estimates, not of a metrics service.
```

### E5

met

#### Observations

```text
backend-tests UnitMetrics passed: Items_with_the_same_dates_and_state_changes_give_the_same_numbers_on_both_levels for 33 metrics on Leaf and Upper (66 cases). Level differences seen in tests: leaf unit filter setting applied to throughput and predictability, upper never filtered; cache lifetime by level. The design list of differences is not public. In the comparison both levels now answer empty percentiles when nothing is closed.
```

```text
Same metrics comparison, non-Day differences: teams 4 and 5 (leaf units, nothing closed) base cycleTimePercentiles answered 50/70/85/95 = 0, candidate answers an empty list; cycleTimePercentilesInfo base had four zero percentiles, detailRows, direction flat and period labels, candidate has percentiles [], detailRows null, direction none, labels null. predictabilityScoreInfo of teams 4 5 and portfolios 4 5: currentLabel and previousLabel base dated, candidate null.
```

### E7

met

#### Observations

```text
backend-tests Refresh: 725 passed, including A_failed_metrics_save_leaves_the_refresh_succeeded_the_Team_due_again_and_every_other_reaction_run, TeamDataRefreshed_MetricsReadThrows_DoesNotRethrow..., TeamRefresh_WhenTheWriterFails_...LetsTheRefreshFinish, RefreshUpdateTime_RefreshesLastUpdateTime.
```

### E8

met

#### Observations

```text
probe metrics-answers-compare ed0d4b561 vs d9a03d2ef: manifest names teams 1,4,5, portfolios 1,4,5, window 2026-07-20..2026-10-17, 366 requests per side, same database digests; 36 answers differ, 330 identical. All printed hunks applied to the base capture and compared field by field: (a) added startedDay, closedDay, currentStateEnteredDay on items (feature-list of all 6 units and other item lists); (b) cycleTimePercentiles and cycleTimePercentilesInfo of team-4 and team-5: four zero percentiles become an empty list; (c) cycleTimePercentilesInfo of team-4, team-5: comparison direction none, period labels and detailRows null; (d) predictabilityScoreInfo of team-4, team-5, portfolio-4, portfolio-5: direction flat to none, currentLabel, previousLabel, currentValue, previousValue, percentageDelta null where base said 0% vs 0%, score 0 unchanged. No other kind of difference. All multiitemforecastpredictabilityscore answers (plain and filtered) identical; predictabilityScoreInfo of team-1 and portfolio-1 identical. The printed output names differing answers and the units compared; identical answers are listed only as request files in the named capture folder.
```

### E9

met

#### Observations

```text
probe refresh-answers-compare ed0d4b561 vs d9a03d2ef: 403 answers per side over 10 scenarios, lastUpdated, creationTime, concurrencyToken masked; 220 differ. Captured folders of both sides compared field by field: the only differences are added startedDay, closedDay, currentStateEnteredDay on items and features; parent-placement 2600 compared, 0 different. lastUpdated is present in both sides' item and feature answers with a value that differs per run.
```

```text
probe refresh-reactions-compare ed0d4b561 vs d9a03d2ef: VERDICT IDENTICAL for all 3 observable reactions (team refresh recorded in refresh history, 22 Work Items in progress, 5 blocked, both sides; changed download refreshes the connection's teams; deleted team leaves the history). Blocked-period open/close reactions are reported NOT OBSERVABLE on both sides.
```

```text
probe backend-tests: UpdateTime 5/5 passed including RefreshUpdateTime_RefreshesLastUpdateTime; TeamDataRefreshed 58/58 passed including that a failing metrics read or save is not rethrown.
```
