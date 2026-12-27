# Acceptance brief: story\-6378\-b\-one\-contract

## Slices

### S1

##### Covers

P1

P3

```text
Ask size percentiles of a leaf unit for two periods
```

```text
Its own share only, items without its work or sized by default left out, each period its own values
```

```text
A leaf unit sees its own item sizes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

A\_leaf\_unit\_counts\_its\_own\_share\_of\_the\_items\_it\_finished\_in\_each\_period

None.

###### Obligations


##### Covers

P1

P3

```text
Ask size percentiles of an upper unit for two periods
```

```text
Whole item sizes, items without work left out, each period its own values
```

```text
An upper unit sees whole item sizes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

An\_upper\_unit\_counts\_the\_whole\_item\_in\_each\_period\_and\_leaves\_out\_items\_without\_work

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the size comparison for both levels and a shorter period
```

```text
Percentiles, trend direction and previous values of the period right before
```

```text
The size widget shows the trend against the period before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_comparison\_of\_each\_unit\_sets\_a\_period\_next\_to\_the\_one\_right\_before\_it

None.

###### Obligations


##### Covers

P1

P3

```text
Ask sizes for a period without sized items on both levels
```

```text
No percentiles, no trend, the widget keeps its label
```

```text
No data shows no trend
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

A\_period\_without\_any\_sized\_item\_has\_no\_percentiles\_and\_no\_trend

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item to a leaf unit and ask again
```

```text
Percentiles and comparison change at once
```

```text
A leaf unit never shows old sizes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_sizes\_of\_a\_leaf\_unit\_are\_read\_anew\_on\_every\_question

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item to an upper unit, ask, drop, ask
```

```text
Same answer until the drop, new answer after it
```

```text
An upper unit answers from memory until refreshed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_sizes\_of\_an\_upper\_unit\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the upper unit then the leaf unit with the same number
```

```text
Each gets its own values
```

```text
Units with the same number do not mix
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

A\_leaf\_unit\_never\_sees\_the\_sizes\_remembered\_for\_the\_upper\_unit\_with\_its\_number

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the size chart for both levels and two periods
```

```text
Items closed in the period plus every open one
```

```text
The size chart shows the right items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_size\_chart\_shows\_the\_items\_closed\_in\_the\_period\_and\_every\_open\_item

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the size chart of an upper unit with a baseline for two periods
```

```text
Ready chart, baseline limits, sized items in closing order
```

```text
The behaviour chart of item sizes is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_size\_process\_behaviour\_chart\_judges\_the\_closed\_items\_against\_the\_baseline\_in\_closing\_order

None.

###### Obligations


##### Covers

P1

P3

```text
Ask it for a period where nothing closed has a size
```

```text
Not enough data and no points
```

```text
An empty period says so
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_size\_process\_behaviour\_chart\_has\_no\_points\_when\_nothing\_closed\_in\_the\_period\_has\_a\_size

None.

###### Obligations


##### Covers

P1

P3

```text
Ask it for today and as of a day before the baseline ended
```

```text
Ready today, invalid baseline as of the earlier day
```

```text
History as of a day judges the baseline on that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_size\_process\_behaviour\_chart\_judges\_the\_baseline\_as\_of\_the\_day\_asked\_for

None.

###### Obligations


##### Covers

P1

P3

```text
Ask size against estimate for two periods
```

```text
One estimate per item of the size chart
```

```text
Size against estimate is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_sizes\_of\_an\_upper\_unit\_are\_set\_against\_the\_estimates\_of\_the\_items\_the\_size\_chart\_shows

None.

###### Obligations


##### Covers

P1

P3

```text
Ask sizes of a unit one level higher up
```

```text
Child items are counted, not work items
```

```text
Higher levels size items by their children
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

An\_upper\_unit\_one\_level\_higher\_up\_counts\_the\_child\_items\_of\_each\_item

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the risk of a leaf unit with items in progress
```

```text
Risk and counts per started item from the window, unstarted left out
```

```text
SLE risk per item is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

Each\_started\_item\_in\_progress\_gets\_its\_risk\_from\_what\_the\_unit\_finished\_in\_its\_forecast\_window

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the risk with no target
```

```text
No entries (support, already green on empty answers)
```

```text
No target means no risk shown
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

A\_unit\_without\_a\_target\_has\_no\_risks

None.

###### Obligations


##### Covers

P1

P3

```text
Change the target and ask again
```

```text
Risks of the new target
```

```text
A new target takes effect at once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

A\_change\_of\_the\_target\_is\_not\_answered\_from\_what\_was\_remembered

None.

###### Obligations


##### Covers

P1

P3

```text
Change the forecast window and ask again
```

```text
Risks from the new window
```

```text
A new window takes effect at once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

A\_change\_of\_the\_forecast\_window\_is\_answered\_from\_the\_new\_window

None.

###### Obligations


##### Covers

P1

P3

```text
Ask on a later day with fixed window dates
```

```text
Ages and risks of that day
```

```text
Risks advance with the calendar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

The\_next\_day\_is\_not\_answered\_from\_what\_was\_remembered\_even\_when\_the\_window\_stands\_still

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask, drop, ask
```

```text
Same until the drop, then includes the item
```

```text
Risks refresh with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

The\_risks\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask parent references on a past day and today
```

```text
Work in progress on that day, each parent once in order
```

```text
Features worked on follow the day asked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

The\_references\_of\_a\_day\_name\_each\_parent\_of\_the\_work\_in\_progress\_then\_once\_and\_in\_order

None.

###### Obligations


##### Covers

P1

P3

```text
Ask Features of two days
```

```text
First stored per reference, placeholder otherwise
```

```text
Every piece of work is listed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

The\_Features\_of\_a\_day\_are\_the\_first\_stored\_under\_each\_reference\_and\_a\_placeholder\_for\_the\_rest

None.

###### Obligations


##### Covers

P1

P3

```text
Ask twice for one day and once for another
```

```text
One warning per day and unit
```

```text
Operators are told once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

A\_reference\_stored\_twice\_is\_warned\_about\_once\_for\_each\_day

None.

###### Obligations


##### Covers

P1

P3

```text
Add work, ask, drop, ask
```

```text
Same until the drop
```

```text
The list refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

The\_references\_of\_a\_day\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Compare two date ranges
```

```text
Counts of last and first day with direction
```

```text
The widget shows the trend
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

The\_comparison\_sets\_the\_Features\_on\_the\_last\_day\_next\_to\_those\_on\_the\_first

None.

###### Obligations


##### Covers

P1

P3

```text
Ask open Features, add one, ask again
```

```text
Only Features with remaining work of this unit, read anew
```

```text
Open work list is current
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

Features\_with\_open\_work\_are\_those\_the\_unit\_itself\_still\_has\_work\_left\_on

None.

###### Obligations


##### Covers

P1

P3

```text
Ask candidates for two sets of Features
```

```text
Work in progress and backlog of the unit, remaining work per Feature
```

```text
Forecast inputs are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

Forecast\_input\_candidates\_count\_the\_work\_of\_the\_unit\_and\_its\_open\_work\_on\_each\_Feature\_handed\_in

None.

###### Obligations


##### Covers

P1

P3

```text
Ask created items for two type sets and two ranges
```

```text
Types without regard to case, counted on the instance day
```

```text
Created items chart is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItemsTest\.cs

Items\_of\_the\_named\_types\_are\_counted\_on\_the\_day\_of\_the\_instance\_they\_were\_created

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask, drop, ask
```

```text
Same until the drop
```

```text
The chart refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItemsTest\.cs

The\_created\_items\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the score for every mode, filter on and off, two ranges
```

```text
Blackout days left out and the filter applied as the mode says
```

```text
The score follows the filter setting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

The\_predictability\_score\_leaves\_out\_blackout\_days\_and\_filters\_as\_the\_mode\_says

None.

###### Obligations


##### Covers

P1

P3

```text
Ask with the filter respected, then skipped
```

```text
Two different scores
```

```text
Filtered and unfiltered views do not mix
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

A\_unit\_with\_a\_filter\_answers\_a\_score\_for\_each\_mode\_from\_the\_same\_memory

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the chart for two modes and two periods
```

```text
Daily counts of what the mode keeps
```

```text
The throughput chart follows the mode
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

The\_throughput\_chart\_of\_each\_mode\_and\_period\_counts\_what\_that\_mode\_keeps

None.

###### Obligations


##### Covers

P1

P3

```text
Ask the chart today and as of an earlier day
```

```text
Ready today, invalid baseline earlier
```

```text
History judges the baseline on that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

The\_throughput\_chart\_judges\_the\_baseline\_as\_of\_the\_day\_asked\_for

None.

###### Obligations


##### Covers

P1

P3

```text
Ask work in progress on two days
```

```text
Items of that day in their state then
```

```text
The aging chart shows states of the day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

The\_items\_in\_progress\_on\_a\_day\_are\_in\_the\_state\_of\_that\_day

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask, drop, ask
```

```text
Same until the drop
```

```text
The list refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

The\_items\_in\_progress\_on\_a\_day\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask Cycle Time data for two periods
```

```text
Closed items with every named Cycle Time
```

```text
The scatterplot data is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

Cycle\_Time\_data\_lists\_the\_items\_closed\_in\_the\_period\_with\_every\_named\_Cycle\_Time

None.

###### Obligations


##### Covers

P1

P3

```text
Ask with two definitions, an unknown one and two periods
```

```text
Items with that Cycle Time only, unknown gives nothing
```

```text
Named Cycle Times are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

Cycle\_Time\_data\_of\_a\_definition\_lists\_its\_items\_with\_that\_Cycle\_Time\_only

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask both forms, drop, ask
```

```text
Same until the drop
```

```text
Cycle Time data refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

Cycle\_Time\_data\_is\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask work in progress of an upper unit on two days and the states of one
```

```text
Features as stored, states of the day beside them
```

```text
The upper aging chart shows states of the day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

The\_items\_in\_progress\_on\_a\_day\_are\_handed\_out\_as\_stored\_with\_their\_state\_of\_that\_day\_beside\_them

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask, drop, ask
```

```text
Same until the drop
```

```text
The list refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

The\_items\_in\_progress\_on\_a\_day\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P1

P3

```text
Ask Cycle Time data of an upper unit for two periods
```

```text
Closed items with every named Cycle Time
```

```text
The scatterplot data is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

Cycle\_Time\_data\_lists\_the\_items\_closed\_in\_the\_period\_with\_every\_named\_Cycle\_Time

None.

###### Obligations


##### Covers

P1

P3

```text
Ask with two definitions, an unknown one and two periods
```

```text
Items with that Cycle Time only, unknown gives nothing
```

```text
Named Cycle Times are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

Cycle\_Time\_data\_of\_a\_definition\_lists\_its\_items\_with\_that\_Cycle\_Time\_only

None.

###### Obligations


##### Covers

P1

P3

```text
Add an item, ask both forms, drop, ask
```

```text
Same until the drop
```

```text
Cycle Time data refreshes with the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

Cycle\_Time\_data\_is\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations


##### Covers

P3

```text
Run the architecture rules over the compiled product
```

```text
Only the listed classes call the calculators, only the metrics cache touches the process cache, every type is listed; green now and kept green while the lists follow the code
```

```text
Metric rules stay in one place each
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

TheMetricsBaseClass\_DoesNotExist

None.

###### Obligations


### S2

##### Covers

P1

```text
Read every percentile family of a leaf unit and of an upper unit of the same number over one window.
```

```text
Both answer Cycle Time and then Work Item Age, once each, with the values of their own items.
```

```text
The percentile history of every unit is the same as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

A\_unit\_records\_the\_Cycle\_Time\_and\_Work\_Item\_Age\_percentiles\_of\_its\_own\_items

None.

###### Obligations






##### Covers

P1

```text
Read the percentile families of each level with three windows: one starting after some open items started, one with an earlier start and one with an earlier end.
```

```text
Cycle Time follows the start and the end of the window; Work Item Age follows its last day only, and keeps the items that started before the window.
```

```text
A recorded or filled-in day shows the numbers of the window it stands for.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Cycle\_Time\_is\_read\_over\_the\_whole\_window\_and\_Work\_Item\_Age\_as\_of\_its\_last\_day

None.

###### Obligations




##### Covers

P4

```text
Ask which process behaviour families a leaf unit with rolling dates, a leaf unit with fixed dates and an upper unit record.
```

```text
A leaf unit records Throughput, Work Item Age, WIP, Cycle Time and Arrivals over its rolling window minus one day, or 30 days with fixed dates; an upper unit the same five and Feature Size over 90 days.
```

```text
The limits recorded after a refresh cover the same days as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

A\_unit\_records\_the\_process\_behaviour\_families\_of\_its\_level\_over\_its\_own\_lookback

None.

###### Obligations





##### Covers

P1

P4

```text
Read every process behaviour family of each level over one window.
```

```text
Each family answers the points of its own chart, from the items of its own level.
```

```text
No history chart shows the numbers of another metric or of another unit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Each\_process\_behaviour\_family\_reads\_its\_own\_chart

None.

###### Obligations




##### Covers

P4

```text
Read every process behaviour family as of today and as of a day before the baseline ended.
```

```text
Every family is ready today and has an invalid baseline on the earlier day.
```

```text
A day filled in later is judged as of that day.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

The\_day\_asked\_for\_reaches\_every\_process\_behaviour\_family

None.

###### Obligations



##### Covers

P4

P1

```text
Read the closed Cycle Times of each level for one window, with an item closed late in the evening UTC.
```

```text
The days of the items of the unit, counted in the time zone of the instance.
```

```text
The Within SLE share and history of every unit stay as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Within\_SLE\_reads\_the\_days\_each\_item\_of\_the\_unit\_took\_in\_the\_instance\_time\_zone

None.

###### Obligations




##### Covers

P4

P1

```text
Read the closed Cycle Times of each level when one listed item has no Cycle Time.
```

```text
Only the item with a Cycle Time above zero is counted.
```

```text
An item with no Cycle Time never counts towards the share within the Service Level Expectation.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Within\_SLE\_leaves\_out\_an\_item\_with\_a\_Cycle\_Time\_of\_zero

None.

###### Obligations


##### Covers

P1

```text
Read the closed Cycle Times, let one more item close, read again, forget what the unit remembers and read again.
```

```text
A leaf unit shows the new item only after forgetting; an upper unit shows it at once.
```

```text
The widget and the history see new items at the same moments as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Within\_SLE\_of\_a\_leaf\_unit\_reads\_its\_remembered\_items\_and\_of\_an\_upper\_unit\_the\_items\_of\_now

None.

###### Obligations



##### Covers

P4

P1

```text
Ask the reader of each level for its target before and after the unit gets one.
```

```text
No target at first, then the target set on the unit.
```

```text
A recorded day uses the Service Level Expectation in force when it is recorded.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Within\_SLE\_takes\_the\_target\_set\_on\_the\_unit\_at\_the\_time\_of\_asking

None.

###### Obligations


##### Covers

P1

```text
Ask the Within SLE answer of each level for two different periods.
```

```text
Each period answers its own share and compares with the period of the same length right before it; no trend when that one has too few items.
```

```text
The Within SLE widget shows the same numbers and trend as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

The\_Within\_SLE\_answer\_sets\_each\_period\_next\_to\_the\_one\_of\_the\_same\_length\_before\_it

None.

###### Obligations




##### Covers

P1

```text
Ask the Within SLE answer of a unit of each level that has no target.
```

```text
No verdict and no trend, with the number of closed items.
```

```text
A unit without a Service Level Expectation is told so.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

The\_Within\_SLE\_answer\_of\_a\_unit\_without\_a\_target\_has\_no\_verdict\_and\_no\_trend

None.

###### Obligations


##### Covers

P1

```text
Check where each listed type of Flow metrics sits in the compiled product.
```

```text
One type per file and every type listed.
```

```text
No visible change; the structure holds.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

TheFlowMetricsContractFiles\_SitInTheModuleApplicationFolder\_AndNowhereElse

None.

###### Obligations


##### Covers

P4

```text
Refresh a leaf unit, or an upper unit of the same number.
```

```text
Percentiles, process behaviour, Within SLE and the blocked count are recorded for the refreshed unit only, with the families of its level. This holds today and must stay so.
```

```text
A refresh records the history of the refreshed unit and of no other.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

A\_refresh\_records\_the\_history\_of\_the\_refreshed\_unit\_and\_of\_no\_other

None.

###### Obligations




##### Covers

P4

```text
Read a metric of three units, close one more item for each, refresh one unit and read again.
```

```text
A refresh of the leaf unit renews the answer of the leaf unit only; a refresh of the upper unit renews the answers of that unit and of the unit above it. This holds today and must stay so.
```

```text
After a refresh the reader sees new numbers for the units the refresh touched.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

A\_refresh\_drops\_what\_was\_remembered\_of\_the\_refreshed\_unit\_and\_of\_the\_units\_above\_it

None.

###### Obligations


##### Covers

P4

```text
Read a metric of each unit, close one more item for each, change the blackout days and read again.
```

```text
Every unit of both levels answers anew and no history is recorded. This holds today and must stay so.
```

```text
After a change of the blackout days no unit shows an old number.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

A\_change\_of\_the\_blackout\_days\_drops\_what\_was\_remembered\_of\_every\_unit\_and\_records\_nothing

None.

###### Obligations


##### Covers

P4

```text
Refresh a unit of each level that no longer exists.
```

```text
No error, nothing recorded and nothing forgotten. This holds today and must stay so.
```

```text
A refresh that arrives after a unit was deleted changes nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

A\_refresh\_of\_a\_unit\_that\_no\_longer\_exists\_records\_and\_drops\_nothing

None.

###### Obligations


### S3

##### Covers

P1

```text
Ask for the yardstick of a leaf unit that has a whole Service Level Expectation, while every metric question is refused
```

```text
The days and probability of the expectation, with no metric asked. Green before and after the build
```

```text
A leaf unit with a target is measured against that target
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.ALeafUnitWithAWholeServiceLevelExpectationAnswersItsOwnNumbersWithoutAskingForAnyMetric

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for the yardstick of a leaf unit that finished nothing in its window
```

```text
No yardstick. Green before and after the build
```

```text
No number is made up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.ALeafUnitThatFinishedNothingInItsWindowHasNoYardstick

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for the yardstick when the percentiles hold no 85th entry
```

```text
No yardstick. Green before and after the build
```

```text
Another percentile never stands in for the 85th
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.PercentilesWithoutAn85thEntryLeaveNoYardstick

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for the yardstick when the 85th percentile is 0 or below
```

```text
No yardstick. Green before and after the build
```

```text
An empty Cycle Time is not a target
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.AnEmpty85thPercentileLeavesNoYardstick

None.

###### Obligations

None.

##### Covers

P2

```text
Compare what each context publishes with what another context reaches
```

```text
Both sets match over the compiled code after the new contracts are published and reached. Green before the build, which moves the lists
```

```text
A maintainer finds only the contracts that another context uses
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

ContextContractsMembershipArchUnitTest

None.

###### Obligations


##### Covers

P1

P2

```text
Ask for the yardstick of a leaf unit that lacks days or probability and samples the last 45 days
```

```text
The 85th percentile of the default Cycle Time over those 45 days ending on the day of the instance, which is already a day ahead of the UTC day. Red before the build
```

```text
A leaf unit without a target is measured against its own recent Cycle Time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.ALeafUnitWithoutAWholeServiceLevelExpectationTakesThe85thPercentileOfItsDefaultCycleTimeOverItsRollingThroughputWindow

None.

###### Obligations

None.

##### Covers

P1

P2

```text
Ask for the yardstick of a leaf unit without an expectation whose throughput window is two fixed dates
```

```text
The 85th percentile of the default Cycle Time over exactly those dates. Red before the build
```

```text
A fixed window is respected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.ALeafUnitWithAFixedThroughputWindowTakesThePercentileOverThoseDates

None.

###### Obligations

None.

##### Covers

P1

P2

```text
Ask for the yardstick when the 85th percentile is one day
```

```text
A yardstick of one day at 85 percent. Red before the build
```

```text
The smallest real Cycle Time still counts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

SleYardstickResolverTest\.TheSmallestRealCycleTimeIsStillAYardstick

None.

###### Obligations

None.

### S4

##### Covers

P2

```text
Read the types of the compiled production code
```

```text
Neither of the two metrics services per level exists, nor its contract; fails before the deletion, passes after it
```

```text
A maintainer finds one contract per subject that serves a unit of any level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

TheMetricsBaseClassAndTheServicesPerLevel\_DoNotExist

```text
A service per level comes back under another name
```

###### Obligations




##### Covers

P1

```text
Ask a metric of a leaf unit and of an upper unit that have the same number
```

```text
Each gets and keeps its own answer; green before and after the deletion
```

```text
Nobody is shown the numbers of another unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

Units\_on\_two\_levels\_with\_the\_same\_number\_each\_get\_their\_own\_answer

None.

###### Obligations


##### Covers

P1

```text
Ask a metric just before and once the refresh interval of the unit's level is over
```

```text
Remembered just before, calculated again once over, on each level; green before and after
```

```text
A number is as fresh as the level of the unit promises
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

An\_answer\_is\_remembered\_until\_the\_refresh\_interval\_of\_the\_unit\_s\_own\_level\_is\_over

None.

###### Obligations


##### Covers

P1

```text
Ask a metric twice, then drop the metrics of the unit and ask again
```

```text
The second answer is the remembered one and the one after dropping is new; green before and after
```

```text
Asking again shows the same number until the unit is refreshed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

A\_metric\_is\_remembered\_until\_the\_metrics\_of\_its\_unit\_are\_dropped

None.

###### Obligations


##### Covers

P1

```text
Ask a metric for one range of dates and then for a second one
```

```text
The second range gets its own answer; green before and after
```

```text
Changing the dates shows the numbers of the new dates
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

A\_metric\_asked\_for\_other\_dates\_is\_not\_the\_one\_remembered\_for\_the\_first\_dates

None.

###### Obligations


##### Covers

P1

```text
Ask the default Cycle Time and a named one
```

```text
Each is remembered apart from the other and from other dates; green before and after
```

```text
A named Cycle Time never shows the default numbers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs

A\_named\_answer\_is\_remembered\_apart\_from\_the\_default\_answer\_and\_from\_other\_dates

None.

###### Obligations



##### Covers

P1

```text
Ask the sizes of an upper unit, add items, ask again, drop the metrics of the unit and ask again
```

```text
The same answer until dropped, then the new one; green before and after
```

```text
Sizes of an upper unit change when it is refreshed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_sizes\_of\_an\_upper\_unit\_are\_remembered\_until\_the\_unit\_is\_dropped

None.

###### Obligations



##### Covers

P1

```text
Ask the sizes of a leaf unit, add items and ask again
```

```text
The new items are in the second answer; green before and after
```

```text
Sizes of a leaf unit are current on every question
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

The\_sizes\_of\_a\_leaf\_unit\_are\_read\_anew\_on\_every\_question

None.

###### Obligations



##### Covers

P1

```text
Run a forecast backtest of a leaf unit with a filter, without saying whether to apply it
```

```text
The throughput without blackout days is asked for with the filter setting of the unit; green before and after
```

```text
A backtest follows the throughput filter of the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Backtest\_PremiumTenantTeamWithFilterApplyOverrideOmitted\_DefaultsToFilteredViaTeamSetting

```text
Another caller in Forecasting asks without the setting
```

###### Obligations



##### Covers

P1

```text
Ask the throughput of a leaf unit with a filter, skipping, respecting and applying it
```

```text
Each choice counts what it names, with and without blackout days; green before and after
```

```text
The filter setting of a unit decides what is counted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

The\_filter\_setting\_of\_a\_leaf\_unit\_is\_respected\_applied\_or\_skipped\_as\_asked

```text
A caller passes no choice at all, which applies no filter
```

###### Obligations


##### Covers

P1

```text
Ask the predictability score of a leaf unit with and without a filter, respecting the setting of the unit
```

```text
Without a filter every item counts and with one the setting is followed; green before and after
```

```text
A unit without a filter sees all its finished items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

The\_predictability\_score\_leaves\_out\_blackout\_days\_and\_filters\_as\_the\_mode\_says

None.

###### Obligations



##### Covers

P1

```text
Ask which process behaviour charts of a leaf unit and of an upper unit are recorded
```

```text
Five for a leaf unit, the same five and feature size for an upper unit; green before and after
```

```text
The history over time keeps the same charts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

A\_unit\_records\_the\_process\_behaviour\_families\_of\_its\_level\_over\_its\_own\_lookback

None.

###### Obligations


##### Covers

P1

```text
Record the percentiles of a unit of each level
```

```text
Cycle Time and Work Item Age percentiles of its own items; green before and after
```

```text
The history over time shows the percentiles of the unit itself
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

A\_unit\_records\_the\_Cycle\_Time\_and\_Work\_Item\_Age\_percentiles\_of\_its\_own\_items

None.

###### Obligations


##### Covers

P1

```text
Read the days behind within SLE for a unit of each level
```

```text
The days each item of the unit took, in the time zone of the instance; green before and after
```

```text
The share within SLE is counted as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

Within\_SLE\_reads\_the\_days\_each\_item\_of\_the\_unit\_took\_in\_the\_instance\_time\_zone

None.

###### Obligations


##### Covers

P1

```text
Record a day live and fill the same day in later
```

```text
Both hold the same limits; green before and after
```

```text
A day filled in later reads like a watched one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs

ADayFilledInAfterwards\_ReadsTheSameAsWhenItWasWatched

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every Flow metrics API answer for units on every level is identical to the answer at commit d5b62805f.
```

```text
Shows only the endpoints, units, levels and database the probe captured; not unprobed answers, other data sets, or timing.
```

yes

no

None.

#### E2

##### Promises

P1

```text
Every answer of another module built from a Flow metric (forecast answers) is identical to the answer at commit d5b62805f for units on every level.
```

```text
Shows only the forecast answers the probe captured; cannot show forecast inputs or modules not probed.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A maintainer finds one metrics contract for units on any level; the two old team and upper-unit metrics contracts are absent from the code base and nothing asks for them.
```

```text
architecture-rules shows only the rule that names the two contracts; it cannot prove global absence or that no unobserved path uses them.
```

yes

no

None.

#### E4

##### Promises

P3

```text
The sizes of a unit's items and each leaf-only answer stand in a class of their own that a backend test calls directly and that passes.
```

```text
The test names and pass result show only that the selected test calls the class; they do not show every caller or the absence of other paths.
```

yes

no

None.

#### E5

##### Promises

P3

```text
No metric rule stands in a forwarder, and no metric method refuses a unit level.
```

```text
architecture-rules shows only the rules it checks; a forwarder or refusal outside those rules stays unseen.
```

yes

no

None.

#### E6

##### Promises

P4

```text
After a refresh, the remembered metrics of a unit are dropped and its history over time is recorded, for units on every level, with the same stored results as commit d5b62805f.
```

```text
Shows only the refresh answers and reactions the probe captured on the two revisions; not timing, concurrency or other refresh inputs.
```

yes

no

None.

#### E8

##### Promises

P4

```text
After a change of the blackout days, the remembered metrics of a unit are dropped, so its next answer is calculated anew, for units on every level (a named backend test selection).
```

```text
A passing test shows the assertion holds, not that a user sees the same result for every blackout change; it does not show the route that changes the days.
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
metrics-answers-compare base d5b62805f vs candidate 56dfd8089 (probe): IDENTICAL 366 responses and 3 snapshot tables; teams 1,4,5 and portfolios 1,4,5; window 2026-07-20..2026-10-17; 3 rounds settled; same database source hashes both sides.
```

### E2

met

#### Observations

```text
forecast-answers-compare base d5b62805f vs candidate 56dfd8089 (probe): VERDICT IDENTICAL, all 147 forecast answers over 10 scenarios match (backtest 17, deliveries 9, feature-list 26, features 10, item-creation-prediction 17, manual-how-many 17, manual-when-and-how-many 17, manual-when-filtered 17, reality-check 17; 0 different).
```

### E3

met

#### Observations

```text
E3 probe backend-tests MetricsServicesAreComposed (log scratchpad/exam2/E3-services-composed.log, exit=0): Total tests 6, Passed 6, Failed 0. Named passes: TheMetricsBaseClassAndTheServicesPerLevel_DoNotExist; OnlyUnitMetrics_CallsTheStateTimeCalculatorsAndTheForecastScore; OnlyTheMetricsCache_ReadsOrWritesTheProcessWideCacheInFlowMetrics; TheFlowMetricsApplication_IsHandedItsServices_InsteadOfFetchingThemFromTheServiceProvider; two TheRulePattern_KeepsItsDeclaredRole rows.
```

```text
E3/E5 probe architecture-rules (log scratchpad/exam2/E3E5-architecture-rules.log, exit=0): Total tests 3098, Passed 3098. Totals only; no per-rule names printed. Rule rows named in the log include TrackerIntegration_ReachesNoOtherContext and TheRulePattern rows; no failing rule.
```

### E4

met

#### Observations

```text
backend-tests UnitSizeMetricsTest (probe): 17 of 17 passed. Named: leaf unit counts its own share, reads sizes anew each question; leaf never sees upper unit sizes with its number; upper unit sizes remembered until dropped; item-size chart and process behaviour chart cases.
```

```text
backend-tests LeafUnitCreatedItemsTest 4/4, WorkOnFeaturesTest 9/9, LeafUnitThroughputMetricsTest 10/10 (score per filter mode from same memory; blackout days left out), SleRiskTest 8/8 (risk from forecast window; next day not answered from memory; no target gives no risks): all passed.
```

### E5

met

#### Observations

```text
E3 probe backend-tests MetricsServicesAreComposed (log scratchpad/exam2/E3-services-composed.log, exit=0): Total tests 6, Passed 6, Failed 0. Named passes: TheMetricsBaseClassAndTheServicesPerLevel_DoNotExist; OnlyUnitMetrics_CallsTheStateTimeCalculatorsAndTheForecastScore; OnlyTheMetricsCache_ReadsOrWritesTheProcessWideCacheInFlowMetrics; TheFlowMetricsApplication_IsHandedItsServices_InsteadOfFetchingThemFromTheServiceProvider; two TheRulePattern_KeepsItsDeclaredRole rows.
```

```text
E3/E5 probe architecture-rules (log scratchpad/exam2/E3E5-architecture-rules.log, exit=0): Total tests 3098, Passed 3098. Totals only; no per-rule names printed. Rule rows named in the log include TrackerIntegration_ReachesNoOtherContext and TheRulePattern rows; no failing rule.
```

```text
E5 probe backend-tests UnitMetricsTest (log scratchpad/exam2/E5a-unitmetrics.log, exit=0): Total tests 297, Passed 297, Failed 0. Every metric case runs on both levels: 144 case rows name Leaf and 144 name Upper, e.g. Items_with_the_same_dates_and_state_changes_give_the_same_numbers_on_both_levels(work item age percentiles, Leaf) and (..., Upper); A_metric_asked_for_other_dates_is_not_the_one_remembered_for_the_first_dates(throughput process behaviour chart, Leaf|Upper, ...). No case refuses a level.
```

```text
E5 probe backend-tests MetricsControllersHoldOnlyHttpConcerns (log scratchpad/exam2/E5c-controllers.log, exit=0): Total tests 10, Passed 10, Failed 0. Named passes include EveryMetricsControllerGathersFeatureForecastsThroughTheFeatureForecastContext, NeitherMetricsControllerReadsStoredForecastsOrBlackoutDaysItself, TheTeamControllerChoosesNoThroughputFilterModeItself, OnlyTheOverTimeHistoryReadsTheOverTimeSeriesPorts.
```

### E6

met

#### Observations

```text
refresh-answers-compare base d5b62805f vs candidate 56dfd8089 (probe): VERDICT IDENTICAL, all 403 refresh answers over 10 scenarios match (blocked-count-history, in-progress, finished, work-items 211, parent-placement 2600; 0 different).
```

```text
refresh-reactions-compare base vs candidate (probe): IDENTICAL for 3 observable reactions: team refresh runs and is recorded in refresh history; changed download refreshes connection Teams; deleted Team leaves no refresh history. Four blocked-period reactions (Work Item/Feature becomes or stops being blocked) NOT OBSERVABLE on either side.
```

```text
backend-tests ReactionsFollowTheLevelOfTheirUnitTest (probe): 8 of 8 passed. Passed test A_change_of_the_blackout_days_drops_what_was_remembered_of_every_unit_and_records_nothing: after blackout change remembered metrics dropped for every unit and no history recorded. Refresh tests passed for leaf and upper: refresh drops remembered metrics of refreshed unit and units above; refresh records history of refreshed unit only.
```

### E8

met

#### Observations

```text
backend-tests ReactionsFollowTheLevelOfTheirUnitTest (probe): 8 of 8 passed. Passed test A_change_of_the_blackout_days_drops_what_was_remembered_of_every_unit_and_records_nothing: after blackout change remembered metrics dropped for every unit and no history recorded. Refresh tests passed for leaf and upper: refresh drops remembered metrics of refreshed unit and units above; refresh records history of refreshed unit only.
```
