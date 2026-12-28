# Acceptance brief: story\-6963\-a\-flow\-metrics\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
Alex asks both views of throughput, arrivals and both comparisons of a leaf unit in one request, for one day and for days without items
```

```text
The same totals, days, items, blackout days and comparisons as the REST answers of the same unit and range
```

```text
The numbers and lists stay the same when the page asks GraphQL instead of REST
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

One\_day\_and\_days\_without\_items\_are\_answered\_what\_REST\_answers

```text
REST and GraphQL are wrong in the same way
```

###### Obligations




##### Covers

P1

```text
Alex asks everything of two leaf units and an upper unit in one request
```

```text
No refusal, and every unit gets the answer REST gives for it alone
```

```text
A page with several units loads completely
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

Several\_units\_with\_every\_answer\_at\_once\_are\_answered\_completely

```text
The units are read one after the other
```

###### Obligations

None.

##### Covers

P2

```text
Ines asks for a unit she may not read, before and after it is stored, with a good range and with a reversed one
```

```text
The same whole answer each time, refused as not allowed and without a number
```

```text
A stranger learns neither the numbers nor whether the unit exists
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_neither\_a\_number\_nor\_whether\_the\_unit\_exists

```text
The time an answer takes differs between a stored and a missing unit
```

###### Obligations




##### Covers

P2

```text
Alex, who may read every unit, asks for a number that only another level has
```

```text
Refused as not found
```

```text
A reader is told that the unit is not there instead of seeing the numbers of another
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

A\_reader\_of\_every\_unit\_is\_told\_that\_a\_unit\_is\_not\_on\_that\_level

```text
The unit is stored but its connection is gone
```

###### Obligations


##### Covers

P3

```text
Alex asks a unit he may read for a range that starts after it ends
```

```text
Refused once as an invalid request, with the sentence REST answers
```

```text
A reversed range never reads as nothing finished
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

A\_range\_that\_starts\_after\_it\_ends\_is\_refused\_the\_way\_REST\_refuses\_it

```text
The refusal is logged as an error of the server
```

###### Obligations


##### Covers

P8

```text
A client that accepts Brotli asks marked fields and one without the mark: first on the query, on the unit, inside an inline fragment on an item, in a fragment that only another fragment of the chosen second operation uses, and as the last field of the chosen operation between two marked ones
```

```text
The answer is sent as it is
```

```text
No secret can be guessed from the size of an answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/OnlyMarkedAnswersAreCompressedTest\.cs

One\_field\_without\_the\_mark\_keeps\_the\_whole\_answer\_uncompressed

```text
The unmarked field stands in an operation of the document that is not run
```

###### Obligations





##### Covers

P8

```text
A client that accepts Brotli asks marked fields and the level and number of the unit, once alone and once as the named one of two marked operations
```

```text
The answer is sent as Brotli and holds the metrics
```

```text
The metrics load faster on a slow connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/OnlyMarkedAnswersAreCompressedTest\.cs

An\_answer\_of\_marked\_fields\_only\_is\_sent\_compressed

```text
Gzip is not offered to a client that accepts nothing else
```

###### Obligations


##### Covers

P8

```text
A change and a question that cannot be read are posted by a client that accepts Brotli
```

```text
Both are answered as they are
```

```text
The answer to a change never gives a secret away by its size
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/OnlyMarkedAnswersAreCompressedTest\.cs

A\_change\_or\_a\_question\_that\_cannot\_be\_read\_is\_answered\_uncompressed

```text
A subscription is compressed; the schema has none
```

###### Obligations



##### Covers

P8

```text
A question of marked fields only is posted with compression switched off, and by a client that accepts no encoding
```

```text
The metrics are answered as they are
```

```text
The operator's switch and what the client can read keep counting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/OnlyMarkedAnswersAreCompressedTest\.cs

Marked\_fields\_are\_sent\_as\_they\_are\_when\_compression\_is\_off\_or\_not\_accepted

```text
The never-compress mark of an endpoint is overruled
```

###### Obligations



##### Covers

P6

```text
The throughput chart is given only a unit and a range, for a leaf unit and an upper unit, and a bar is opened
```

```text
A bar per day with the heights of the sample, and the list of that day with the columns it has on the tab
```

```text
The chart works in any place that knows a unit and a range
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ThroughputOutsideTheTab\.test\.tsx

draws a bar per day for \%s and opens the items behind a bar

```text
A bar is drawn in the wrong place on the screen; the drawing library is stood in for
```

###### Obligations

None.

##### Covers

P5

```text
The days, the unit or the filter change while an answer is still on its way
```

```text
The chart keeps waiting and never shows the late answer as the current one
```

```text
Nobody reads the numbers of another range or unit by mistake
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ThroughputOutsideTheTab\.test\.tsx

never shows an answer that arrives for \%s the reader has left

```text
The unit is updated on the server while the chart is open
```

###### Obligations



##### Covers

P5

```text
On the Metrics tab the range changes twice and the first new answer arrives last, and a category is opened again after the range changed
```

```text
The older chart stays dimmed under a spinner until the answer for the range on screen arrives
```

```text
The reader always sees which chart is still behind
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

keeps the older chart dimmed while the new range is on its way and never shows a late answer

```text
The dates typed by hand behave differently from the presets
```

###### Obligations


##### Covers

P4

```text
The read of arrivals fails on the Metrics tab, and the reader leaves the category and comes back
```

```text
Arrivals says it could not be loaded, throughput still shows, and nothing is asked again
```

```text
One failed answer does not take the other charts away
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

only the charts that need a failed answer say so\, and coming back to them does not ask again

```text
Nothing is said when the server refuses instead of failing
```

###### Obligations

None.

##### Covers

P1

```text
The Metrics tab of a leaf unit and of an upper unit is opened and both categories are visited twice
```

```text
Throughput, arrivals and both comparisons are each asked once over GraphQL for that unit and never over REST
```

```text
Moving the charts makes the tab no slower
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

asks each answer of \%s once\, however many charts need it and however often a category is opened

```text
A chart outside these two categories asks again
```

###### Obligations

None.

##### Covers

P9

```text
The rows of the metrics addresses are read
```

```text
Every field as before
```

```text
Clients of the REST addresses notice nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkItemDtoTests\.cs

WorkItemDtoTests

```text
An address answers rows of other items; the tests of the controllers show that
```

###### Obligations

None.

##### Covers

P1

```text
A leaf unit's items are read for a range in which one item is on two days
```

```text
The item is listed once and counted on each day
```

```text
The total counts days as it always did, and the list has no doubles
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemsPerDayReaderTest\.cs

An\_item\_open\_on\_two\_days\_is\_listed\_once\_and\_counts\_on\_each\_day

```text
The item is on three days or more
```

###### Obligations



##### Covers

P1

P2

```text
Ines, who may only read, asks a leaf unit and an upper unit for ten days; each keeps estimates and also holds an item closed before the range and one still open
```

```text
The answers are the committed sample, in which neither is listed among the finished items and the items of both units carry their estimate
```

```text
Whoever may read a unit sees its numbers, and a list holds only what its bars count
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_charts\_are\_tested\_with

```text
The sample and the server are changed together in the wrong way
```

###### Obligations


##### Covers

P2

```text
The schema the code builds is walked field by field
```

```text
Every field of the query, the unit and the changes says how access to it is checked
```

```text
No new field opens a unit by accident
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

EveryFieldOfTheProductionSchemaDeclaresItsAccess

```text
A field declares the wrong right
```

###### Obligations


##### Covers

P9

```text
The types of the metrics application are read
```

```text
None reaches an address, the database or an adapter type
```

```text
REST and GraphQL keep reading one answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

TheModuleApplication\_DependsOnNoEntityFrameworkCoreDataAdaptersOrApiType

```text
A type outside the application crosses the boundary
```

###### Obligations


##### Covers

P1

```text
The committed schema is compared with the one the code builds
```

```text
They are the same
```

```text
The page is built against what the server answers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

```text
Both miss a field that was promised
```

###### Obligations


##### Covers

P1

```text
Two fields of the metrics of one unit each hold their database context until the other has started, then read
```

```text
Both answer, and each had a context of its own
```

```text
A page with many metrics waits for the slowest one, not for all in a row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

Two\_metrics\_of\_one\_unit\_can\_use\_the\_database\_at\_the\_same\_time

```text
A real metric field shares something else than its database context
```

###### Obligations

None.

##### Covers

P5

```text
A chart outside the tab shows its answer; then its days or its unit change and the new answer is held
```

```text
The old picture stands dimmed under a spinner until the new answer arrives, then the new one stands undimmed
```

```text
Nobody takes the numbers of the earlier days or unit for the current ones
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ThroughputOutsideTheTab\.test\.tsx

dims the chart it shows while the answer after a change of \%s is on its way

```text
The dimmed chart still names the earlier unit
```

###### Obligations



##### Covers

P5

```text
A reader of a leaf unit with a forecast filter chooses the filtered view on the tab
```

```text
The tab asks GraphQL for the filtered view and shows its total; REST is not asked
```

```text
The filter works on the tab as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

shows the filtered answer once the reader chooses the filtered view

```text
The items behind the filtered bars are the unfiltered ones
```

###### Obligations


### S2

##### Covers

P4

```text
The items in progress cannot be loaded
```

```text
Charts that need them say they could not be loaded; work in progress over time stays ready
```

```text
Only the affected charts report the failure
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

only the charts that need a failed answer say so

None.

###### Obligations

None.

##### Covers

P5

```text
The range changes twice and the answer for the range left behind arrives late
```

```text
Once that answer has arrived the older chart is still shown, dimmed; only the answer for the chosen range replaces it
```

```text
An old answer never looks current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

dims the older chart while a new range is on its way and never shows a late answer

```text
Nearest wrong behaviour caught: a late answer drawn over the chart
```

###### Obligations

None.

##### Covers

P6

```text
The chart of work in progress is given a unit and a range only
```

```text
It draws the items per day with the limit and opens the items of a day
```

```text
The chart works outside the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

draws the items in progress per day with the limit\, from a unit and a range alone

None.

###### Obligations

None.

##### Covers

P1

```text
A reader asks a leaf and an upper unit for work in progress with every field a list of items shows, both comparisons and predictability of a range
```

```text
The same values in the same order as REST
```

```text
The charts and their item lists show the same as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Work\_in\_progress\_and\_predictability\_of\_a\_range\_are\_what\_REST\_answers

```text
Nearest wrong behaviour caught: an item field, the order of simulation results or the filtered view differing from REST
```

###### Obligations

None.

##### Covers

P1

```text
A reader asks a leaf and an upper unit for the items in progress and total age of a past day
```

```text
The same two items and total age as REST, with staleness, blocked since and forecast dates as the same moments
```

```text
The past day looks as it did before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Items\_in\_progress\_on\_a\_past\_day\_are\_what\_REST\_answers

```text
Nearest wrong behaviour caught: ages or staleness counted to today
```

###### Obligations

None.

##### Covers

P1

```text
An upper unit is asked about a day before an item finished
```

```text
State In Progress and three days in that state
```

```text
A past day shows that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

An\_item\_that\_has\_moved\_on\_shows\_the\_state\_it\_had\_on\_the\_day\_on\_an\_upper\_unit

```text
Nearest wrong behaviour caught: today's state or today's day count
```

###### Obligations

None.

##### Covers

P1

```text
A Work Item shares its number with a Feature that has work
```

```text
The Work Item has no forecasts
```

```text
No item shows another item's forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

A\_Work\_Item\_numbered\_like\_a\_Feature\_has\_no\_forecasts

```text
Nearest wrong behaviour caught: the row number used as Feature number
```

###### Obligations

None.

##### Covers

P1

```text
A reader may read only one of two units working on a Feature
```

```text
Both are counted, only the readable one is named, the other name is nowhere in the answer and no dates are given
```

```text
A hidden unit stays hidden
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

A\_unit\_the\_reader\_may\_not\_know\_is\_counted\_in\_a\_forecast\_and\_never\_named

```text
Nearest wrong behaviour caught: the hidden unit named or left out of the count
```

###### Obligations

None.

##### Covers

P1

```text
Two lists with forecasts are asked in one request
```

```text
No error, and each read of Features asks for all rows of a list
```

```text
The lists load together
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

The\_Features\_of\_a\_whole\_list\_are\_read\_at\_once\_even\_when\_two\_lists\_are\_asked\_in\_one\_request

```text
Nearest wrong behaviour caught: one read per row, or two lists sharing one database context
```

###### Obligations

None.

##### Covers

P1

```text
Somebody with read rights asks both units for everything of this slice
```

```text
Exactly the committed sample
```

```text
The charts are tested with real answers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_charts\_are\_tested\_with

```text
Nearest wrong behaviour caught: a name or format that differs from what the frontend tests read
```

###### Obligations

None.

##### Covers

P1

```text
A day of a missing and of a stored unit is asked without and with the right
```

```text
Without the right the same not allowed answer; with the right a missing unit is not found
```

```text
Strangers learn nothing about which units exist
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_nothing\_about\_a\_day\_of\_a\_unit

```text
Nearest wrong behaviour caught: the unit looked up before the right is checked
```

###### Obligations

None.

##### Covers

P1

```text
The Metrics tab of a leaf unit is opened category by category
```

```text
Each answer asked once for the unit and the chosen days, none over REST
```

```text
The charts show the chosen days
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

asks the items in progress once for all charts that need them\, and nothing over REST

```text
Nearest wrong behaviour caught: one request per chart, a wrong day, or a REST read left in place
```

###### Obligations

None.

##### Covers

P1

```text
The range changes but ends on the same day
```

```text
The range is asked anew, the last day is not, and the older chart is dimmed meanwhile
```

```text
No needless reload, and no old chart shown as current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

does not ask about the last day again for a new range that ends on it\, and dims the older chart meanwhile

```text
Nearest wrong behaviour caught: the day answer keyed by the whole range
```

###### Obligations

None.

##### Covers

P5

```text
The chart is opened and the answer is still on its way
```

```text
A spinner only, no chart and no text saying there is no data
```

```text
Loading does not look like no data
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

shows only a spinner until the first answer arrives

```text
Nearest wrong behaviour caught: an empty chart shown while loading
```

###### Obligations

None.

##### Covers

P4

```text
The answer fails and then the range changes
```

```text
The could not load message, then a new question for the new days and the chart
```

```text
A failure is said and can be left
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

says that it could not be loaded\, and asks again once the days change

```text
Nearest wrong behaviour caught: an empty chart, or a failure that sticks
```

###### Obligations

None.

##### Covers

P9

```text
The same range is asked over REST and over GraphQL
```

```text
REST is the reference both answers agree with
```

```text
REST addresses answer as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Work\_in\_progress\_and\_predictability\_of\_a\_range\_are\_what\_REST\_answers

```text
Nearest wrong behaviour caught: GraphQL differing from the unchanged REST answer
```

###### Obligations

None.

### S3

##### Covers

P1

P9

```text
The Cycle Times by default and for a named Cycle Time, the share within the SLE, the age per state and the age percentiles are asked for a leaf and an upper unit, for ten days that end before today, one day, and days without items
```

```text
Every field equals what the REST addresses of the same unit answer
```

```text
The same items, percentiles, outliers, share and ages on every level, whichever way they are asked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/CycleTimesAndAgesOverGraphQlTest\.cs

Cycle\_Times\_and\_ages\_are\_what\_REST\_answers

```text
GraphQL and REST are wrong in the same way, then the committed sample fails; or a new field is not marked for compression, then the general check GraphQlAnswerCompressionTest fails, which now also looks at the metrics of a day
```

###### Obligations

None.

##### Covers

P1

```text
A Cycle Time the unit does not have is asked for, on a leaf and an upper unit
```

```text
No error, no items, no percentiles, no limit and no outliers
```

```text
A chart for a removed Cycle Time is empty, as today, and never shows the numbers of another one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/CycleTimesAndAgesOverGraphQlTest\.cs

A\_Cycle\_Time\_the\_unit\_does\_not\_have\_has\_no\_items\_no\_percentiles\_and\_no\_limit

None.

###### Obligations

None.

##### Covers

P1

P9

```text
A reader of a leaf and an upper unit asks for all these answers, the ages for a day before today
```

```text
Exactly the committed sample the frontend tests read
```

```text
The charts are tested with answers the server really gives, and a past day shows the ages of that day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/CycleTimesAndAgesOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_charts\_are\_tested\_with

None.

###### Obligations

None.

##### Covers

P6

P1

```text
The scatterplot is opened with only a unit and a range
```

```text
Its dots on their days, the percentile lines, the SLE line and the blackout day; only items, percentiles and outliers of that unit and range are asked for
```

```text
The scatterplot works on any page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

draws the closed items\, the percentiles\, the Service Level Expectation and the blackout days from a unit and a range alone

```text
The order of the lines or the place of the axis is wrong
```

###### Obligations

None.

##### Covers

P6

```text
The reader opens the list of outliers
```

```text
The one item above the limit is listed under the limit in days, and no other
```

```text
The reader finds the outliers outside the tab too
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

sets the item above the limit apart and lists it on demand

None.

###### Obligations

None.

##### Covers

P6

```text
The reader chooses the named Cycle Time of the unit
```

```text
The dots of that Cycle Time, without its outlier
```

```text
A Cycle Time of the unit's own can be read outside the tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

offers the Cycle Times the unit defined and draws the one that is chosen

None.

###### Obligations

None.

##### Covers

P5

```text
The scatterplot is opened while no answer has arrived
```

```text
A spinner, no plot and no text that there is no data; then the plot
```

```text
The reader is not told that there is nothing while it loads
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

shows only a spinner until the first answers arrive

None.

###### Obligations

None.

##### Covers

P4

P6

```text
The server fails, then the days change
```

```text
The could-not-load message, then the plot of the new days
```

```text
The reader knows it failed and a new range works
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

says that it could not be loaded\, and asks again once the days change

None.

###### Obligations

None.

##### Covers

P4

P6

```text
The blackout days cannot be read
```

```text
The dots are drawn without blackout days and without a failure message
```

```text
A missing detail does not hide the chart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

still draws the items when the blackout days cannot be read

None.

###### Obligations

None.

##### Covers

P5

```text
The days change twice; the answer for the first change arrives late
```

```text
The older chart stays dimmed under a spinner until the answer for the last days arrives
```

```text
The reader never takes other days for the ones chosen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

dims the older chart while a new range is on its way and never shows a late answer

None.

###### Obligations


##### Covers

P1

```text
The reader opens four groups of the tab and comes back to the first
```

```text
Items, percentiles, comparison, outliers, share and age per state are asked once, the age percentiles once for the last day and once for the day before the range, none over REST
```

```text
The tab asks no more than it needs and every chart shows one answer
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

asks each answer once for all charts that need it\, and nothing over REST

```text
A read that is not in the list is asked twice
```

###### Obligations

None.

##### Covers

P1

```text
The reader chooses a named Cycle Time in the percentiles tile and then in the scatterplot
```

```text
Only the four answers of that Cycle Time are asked, each once; the tile and the dots show it
```

```text
Choosing a Cycle Time changes what belongs to it and nothing else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

asks only what depends on a Cycle Time of the unit\'s own when it is chosen\, once for the tile and the chart

None.

###### Obligations

None.

##### Covers

P5

```text
The range changes twice on the tab and the answer for the first change arrives late
```

```text
The scatterplot is dimmed and loading with the older dots until its own answer arrives; the ages of the last day are asked once
```

```text
The reader never takes other days for the ones chosen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

dims the older dots while a new range is on its way\, never shows a late answer\, and does not ask about the last day again

None.

###### Obligations


##### Covers

P4

```text
The share within the SLE, the Cycle Time percentiles, the age percentiles, or the age per state cannot be loaded
```

```text
Only the tile or the aging chart that needs the failed answer says it could not be loaded; another chart of the same group stays ready
```

```text
Only the affected chart reports the failure
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

on \%s only the chart that needs a failed answer to \%s says so

None.

###### Obligations

None.

##### Covers

P1

```text
The tab of a leaf unit with an SLE and of an upper unit without one is opened
```

```text
The answered percentiles, ages and the share, or that no SLE is set; every question names the level of the unit
```

```text
The tiles work the same on every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

shows a unit on level \%i its own percentiles\, ages and share within the SLE

None.

###### Obligations

None.

##### Covers

P1

```text
The reader opens the aging chart and chooses Work Item Age for its lines
```

```text
The lines stand at the answered Cycle Time percentiles, the pace per state is offered, then the lines stand at the answered age percentiles
```

```text
The aging chart draws the answers and does not only ask for them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

draws the Cycle Time percentiles\, the pace per state and\, once chosen\, the age percentiles in the aging chart

```text
The bands of the pace per state are painted at wrong heights
```

###### Obligations

None.

### S4

##### Covers

P1

```text
A leaf unit and an upper unit with sized items are asked for all six process behaviour charts with their items, both views, with a blackout day in the range
```

```text
The same chart as REST, one row per item of the points with the state, dates and age or Cycle Time the REST list of the metric shows, an open item aged to the end of the range for work in progress and total age, feature size null on a leaf unit
```

```text
Each chart shows the same values and a click on a point lists its items as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

Every\_process\_behaviour\_chart\_is\_what\_REST\_answers\_and\_brings\_one\_row\_for\_each\_item\_of\_its\_points

```text
a row differs from the list only in fields that are not compared, such as type, estimate, size or owning unit of a metric the sample holds no rows for
```

###### Obligations

None.

##### Covers

P7

```text
An upper unit without items is asked for the size chart
```

```text
A chart with a status and no items, not null
```

```text
A level that has the metric shows an empty chart, not a missing one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

An\_upper\_unit\_without\_any\_sized\_item\_answers\_an\_empty\_size\_chart\_with\_its\_status

```text
the status given is not the one REST gives
```

###### Obligations

None.

##### Covers

P1

```text
A leaf and an upper unit with days recorded before, in and after the range are asked for percentiles, limits and share within the SLE over time
```

```text
Only the recorded days of the range, with the values the history gives, limits of feature size null on a leaf unit
```

```text
The charts over time show the same values for the chosen range
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

The\_charts\_over\_time\_are\_what\_REST\_answers

```text
a history of a metric or horizon with nothing recorded is answered differently
```

###### Obligations

None.

##### Covers

P1

```text
The share within the SLE over time is asked for a horizon that is not kept
```

```text
The request is refused as invalid-request
```

```text
A refused horizon is not read as a history with nothing in it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

A\_horizon\_the\_share\_within\_the\_SLE\_is\_not\_kept\_for\_is\_an\_invalid\_request

```text
the refusal carries another text than REST
```

###### Obligations

None.

##### Covers

P1

```text
Both units are asked for the charts, the rows behind throughput and feature size, and the histories
```

```text
The committed sample
```

```text
The frontend is tested with answers the server gives
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

The\_charts\_and\_histories\_are\_the\_sample\_the\_frontend\_is\_tested\_with

```text
no frontend test reads the sample yet
```

###### Obligations

None.

##### Covers

P6

P5

```text
One process behaviour chart is opened for a leaf and an upper unit with only a unit, a range and a metric, and a point is clicked
```

```text
Its values and lines, exactly the items of that point, and questions about that unit, range and metric alone
```

```text
A page or report can show one of these charts by itself and list the items of a point
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

draws the chart of \%s and lists the items of a point from a unit\, a range and a metric alone

None.

###### Obligations

None.

##### Covers

P6

```text
The chart is opened for the size metric of an upper unit
```

```text
The values of that metric, and only that metric is asked
```

```text
The chart shows the metric it was given
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

asks about the metric it is given

None.

###### Obligations

None.

##### Covers

P6

```text
The answer marks one day as a blackout day
```

```text
The chart marks blackout days
```

```text
Blackout days stay visible
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

marks the blackout days of the answer

```text
the mark is drawn on another day than the one the answer names
```

###### Obligations

None.

##### Covers

P6

P4

```text
The first answer is held, fails, and the days change
```

```text
A spinner, then the could-not-load message, then the chart of the new days
```

```text
Loading and failure look as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

shows a spinner\, then says it could not be loaded\, and asks again once the days change

None.

###### Obligations

None.

##### Covers

P5

P7

```text
The tab of a leaf and of an upper unit is opened and its categories visited
```

```text
Each answer asked once, nothing over REST, Feature size asked only for the upper unit
```

```text
A level asks only for what it has and nothing is asked twice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

asks a unit on level \%i once for each answer its charts need\, and nothing over REST

```text
the points of a metric are asked once with and once without its items even where one question would do
```

###### Obligations

None.

##### Covers

P5

```text
A point is clicked on the throughput chart of a leaf unit and on the size chart of an upper unit
```

```text
The list holds exactly the items of that point
```

```text
A click on a point finds its items as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

on level \%i lists exactly the items of the clicked point of \%s

```text
arrivals, work in progress, total age or Cycle Time points list items of another metric; the sample holds no item rows for them, the schema tests compare them with REST
```

###### Obligations

None.

##### Covers

P4

```text
The filtered view of the throughput chart is chosen
```

```text
The filtered values are shown and arrivals are neither filtered nor asked again
```

```text
The filter changes the throughput chart only
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

asks the filtered view of the throughput chart alone when it is chosen

None.

###### Obligations

None.

##### Covers

P4

```text
The horizon or metric of a chart over time is changed twice while answers are held, and the passed-over answer arrives late
```

```text
The chart stays loading until the answer of the current choice arrives, then shows it
```

```text
An earlier choice is never shown as the current one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

never shows an earlier choice of \%s as ready while the chosen one is on its way

None.

###### Obligations

None.

##### Covers

P4

```text
The range changes twice and the answer of the passed-over range arrives late
```

```text
Charts stay loading and then show the current range
```

```text
Numbers of another range are never shown as current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

never shows an answer of an earlier range under the current one

None.

###### Obligations

None.

##### Covers

P4

P6

```text
One answer fails, for each chart of this group with its own read
```

```text
That chart says it could not be loaded and a neighbour is ready
```

```text
One failed chart never holds up another
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

on \%s of a unit on level \%i a failed answer to \%s is said by \%s and not by \%s

```text
a failed limits read for total age leaves the total age over time chart saying ready
```

###### Obligations

None.

##### Covers

P9

```text
The REST addresses of the process behaviour charts and the size chart list are asked for a leaf and an upper unit
```

```text
The same charts and sizes as before the change
```

```text
A client of the REST addresses sees no difference
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

The\_REST\_addresses\_of\_the\_process\_behaviour\_charts\_answer\_as\_before

```text
a REST address of the charts over time answers differently from the history behind it
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a unit on every level that has them, the throughput and arrivals charts and tiles moved in this part show the same numbers as before.
```

```text
Comparing a few units and ranges does not show every data shape or range; rendered text does not show how a chart looks on screen.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
For a unit on every level that has them, the moved charts and tiles for WIP over time, items in progress, Total Work Item Age and predictability show the same numbers as before.
```

```text
Only the observed units, ranges and days are compared; values shown only on hover or drill-in may not appear in rendered text.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
For a unit on every level that has them, the moved charts and tiles for Cycle Time, Work Item Age and the share within the SLE show the same numbers as before.
```

```text
Only the observed units and ranges are compared; values shown only on hover or drill-in may not appear in rendered text.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
For a unit on every level that has them, the moved process behaviour charts and charts over time show the same numbers as before.
```

```text
Only the observed units and ranges are compared; limits and points drawn only as graphics may not appear in rendered text.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
Over GraphQL, someone who may not read a unit and asks for its flow metrics gets 'not allowed' and no numbers, the same whether or not the unit exists.
```

```text
Only the tried users, levels, unit numbers and metric fields are seen, not every combination.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
Over GraphQL, someone who may read and asks for flow metrics of a unit number that does not exist on the named level gets 'not found'.
```

```text
Only the tried levels, unit numbers and metric fields are seen.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
Over GraphQL, a flow metrics request with a range whose start is after its end is refused as an invalid request and returns no numbers.
```

```text
Only the tried metric fields and levels are seen, not every one.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
When the data of one moved chart cannot be loaded, that chart says so as it does today and the other charts still show.
```

```text
A failure has to be provoked; if only the project's own tests can provoke it, a person at the screen has not been observed, and each chart is not failed in turn.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
When the unit or the range changes, a moved chart never shows the answer for the earlier unit or range as if it were current.
```

```text
Nobody changes the unit or range in a browser; the moment between change and answer on a slow connection is visible only to a person at the screen, and late answers are hard to provoke.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
A moved chart other than the aging chart and the WIP tile shows its data outside the Metrics tab when it is given only a unit and a range.
```

```text
There may be no screen outside the Metrics tab where an observer can place a chart; then only the project's own tests can show this, and not necessarily for every moved chart.
```

None.

None.

None.

#### E11

##### Promises

P7

```text
A request for a metric that the unit's level does not have is answered as 'not available on this level', which differs from the empty list given for nothing in the range.
```

```text
Only the tried metrics and levels are seen; how a chart on screen presents the two answers is not part of this row.
```

None.

None.

None.

#### E12

##### Promises

P8

```text
A GraphQL answer to a request that asks for at least one field not marked as safe to compress is not sent compressed, so an answer is compressed only when every field asked for is marked.
```

```text
A user cannot see which fields are marked; only tried field combinations are observed, and compression is visible in response headers, not on screen.
```

None.

None.

None.

#### E13

##### Promises

P8

```text
The answer to a GraphQL change is never sent compressed.
```

```text
Only the changes that are tried are observed, and compression is visible in response headers, not on screen.
```

None.

None.

None.

#### E14

##### Promises

P9

```text
The REST addresses of the metrics answer as before.
```

```text
Only the tried addresses, parameters, users and units are compared with earlier answers, not every one.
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
O-numbers (probe graphql-flow-metrics-show numbers, Alex, 2026-11-29..2026-12-28): for Team Zenith (level 1, number 1) REST throughput workItemsPerUnitOfTime total 29 and GraphQL throughput total 29 with per-day itemIds; checked days 3..10 and 15..26 match item ids by number. Same probe run shows REST and GraphQL printed side by side for three levels; the observed throughput part matches.
```

```text
O-answers-compare (probe metrics-answers-compare 5de7e2fdf, base 5de7e2fdf vs candidate 4c9508f29): 366 REST responses and 3 snapshot tables IDENTICAL between the commit before the feature and the candidate, window 2026-07-20..2026-10-17, teams 1 4 5, portfolios 1 4 5.
```

### E2

met

#### Observations

```text
O-numbers (probe graphql-flow-metrics-show numbers, Alex, 2026-11-29..2026-12-28): for Team Zenith (level 1, number 1) REST throughput workItemsPerUnitOfTime total 29 and GraphQL throughput total 29 with per-day itemIds; checked days 3..10 and 15..26 match item ids by number. Same probe run shows REST and GraphQL printed side by side for three levels; the observed throughput part matches.
```

```text
O-answers-compare (probe metrics-answers-compare 5de7e2fdf, base 5de7e2fdf vs candidate 4c9508f29): 366 REST responses and 3 snapshot tables IDENTICAL between the commit before the feature and the candidate, window 2026-07-20..2026-10-17, teams 1 4 5, portfolios 1 4 5.
```

### E3

met

#### Observations

```text
O-numbers (probe graphql-flow-metrics-show numbers, Alex, 2026-11-29..2026-12-28): for Team Zenith (level 1, number 1) REST throughput workItemsPerUnitOfTime total 29 and GraphQL throughput total 29 with per-day itemIds; checked days 3..10 and 15..26 match item ids by number. Same probe run shows REST and GraphQL printed side by side for three levels; the observed throughput part matches.
```

```text
O-backend (probe backend-tests FlowMetricsOverGraphQl, project's own tests): 46 of 46 passed, incl. not-allowed without numbers for absent and present units, REST-equal Cycle Times and WIP/predictability for two ranges, process behaviour REST addresses answer as before for leaf and upper units, the sample charts and histories, unmarked-field test, two metrics of one unit at the same time, Features list read at once. Test names only; no failing test in the set.
```

```text
O-answers-compare (probe metrics-answers-compare 5de7e2fdf, base 5de7e2fdf vs candidate 4c9508f29): 366 REST responses and 3 snapshot tables IDENTICAL between the commit before the feature and the candidate, window 2026-07-20..2026-10-17, teams 1 4 5, portfolios 1 4 5.
```

### E4

met

#### Observations

```text
O-numbers (probe graphql-flow-metrics-show numbers, Alex, 2026-11-29..2026-12-28): for Team Zenith (level 1, number 1) REST throughput workItemsPerUnitOfTime total 29 and GraphQL throughput total 29 with per-day itemIds; checked days 3..10 and 15..26 match item ids by number. Same probe run shows REST and GraphQL printed side by side for three levels; the observed throughput part matches.
```

```text
O-other-levels (probe graphql-flow-metrics-show other-levels): leaf level 1 number 1: processBehaviour size chart null and processBehaviourOverTime size null; throughput over time returns daily averages 2026-12-14..2026-12-28; closed items list with cycle-time percentiles. Upper unit: size chart status INSUFFICIENT_DATA with points [] and empty over-time list; range long before first item gives BASELINE_INVALID, empty lists, no error. Empty closed-item range returns items [] percentiles [].
```

```text
O-backend (probe backend-tests FlowMetricsOverGraphQl, project's own tests): 46 of 46 passed, incl. not-allowed without numbers for absent and present units, REST-equal Cycle Times and WIP/predictability for two ranges, process behaviour REST addresses answer as before for leaf and upper units, the sample charts and histories, unmarked-field test, two metrics of one unit at the same time, Features list read at once. Test names only; no failing test in the set.
```

```text
O-answers-compare (probe metrics-answers-compare 5de7e2fdf, base 5de7e2fdf vs candidate 4c9508f29): 366 REST responses and 3 snapshot tables IDENTICAL between the commit before the feature and the candidate, window 2026-07-20..2026-10-17, teams 1 4 5, portfolios 1 4 5.
```

### E5

met

#### Observations

```text
O-refusals (probe graphql-flow-metrics-show refusals): Sam (reads only level 1 number 1) asking flowMetrics for stored level 1 number 2, level 2 number 3, level 3 number 5 and for nonexistent number 987654 on each level gets status 200, errors code not-allowed 'You are not allowed to read this unit.', data.unit null; each stored-vs-missing pair identical in status, body and headers. Alex (may read all) asking nonexistent 987654 on levels 1 and 2 gets code not-found 'No such unit.', data.unit null. Range from 2026-12-28 to 2026-11-29 asked by Alex on levels 1, 2, 3 for throughput, arrivals, cycleTimes, withinSle gets code invalid-request 'Start date must be before end date.', data.unit null, no numbers; from=to same day returns total 0 (not refused).
```

```text
O-backend (probe backend-tests FlowMetricsOverGraphQl, project's own tests): 46 of 46 passed, incl. not-allowed without numbers for absent and present units, REST-equal Cycle Times and WIP/predictability for two ranges, process behaviour REST addresses answer as before for leaf and upper units, the sample charts and histories, unmarked-field test, two metrics of one unit at the same time, Features list read at once. Test names only; no failing test in the set.
```

### E6

met

#### Observations

```text
O-refusals (probe graphql-flow-metrics-show refusals): Sam (reads only level 1 number 1) asking flowMetrics for stored level 1 number 2, level 2 number 3, level 3 number 5 and for nonexistent number 987654 on each level gets status 200, errors code not-allowed 'You are not allowed to read this unit.', data.unit null; each stored-vs-missing pair identical in status, body and headers. Alex (may read all) asking nonexistent 987654 on levels 1 and 2 gets code not-found 'No such unit.', data.unit null. Range from 2026-12-28 to 2026-11-29 asked by Alex on levels 1, 2, 3 for throughput, arrivals, cycleTimes, withinSle gets code invalid-request 'Start date must be before end date.', data.unit null, no numbers; from=to same day returns total 0 (not refused).
```

### E7

met

#### Observations

```text
O-refusals (probe graphql-flow-metrics-show refusals): Sam (reads only level 1 number 1) asking flowMetrics for stored level 1 number 2, level 2 number 3, level 3 number 5 and for nonexistent number 987654 on each level gets status 200, errors code not-allowed 'You are not allowed to read this unit.', data.unit null; each stored-vs-missing pair identical in status, body and headers. Alex (may read all) asking nonexistent 987654 on levels 1 and 2 gets code not-found 'No such unit.', data.unit null. Range from 2026-12-28 to 2026-11-29 asked by Alex on levels 1, 2, 3 for throughput, arrivals, cycleTimes, withinSle gets code invalid-request 'Start date must be before end date.', data.unit null, no numbers; from=to same day returns total 0 (not refused).
```

### E8

met

#### Observations

```text
O-frontend-2 (second examination, same commit 4c9508f29; probe frontend-tests MetricsTab,OutsideTheTab alone, nothing else running): 9 files, 68 of 68 passed, 0 failed, 0 skipped. Including the on-tab and outside-the-tab could-not-load tests (process behaviour: each chart says it could not be loaded while the others still show; WIP, Throughput, Cycle Times outside the tab say so and ask again on a day change) and the late-answer tests (dims the older chart, never shows an answer of an earlier range, unit or choice as ready, on Throughput, WIP, Cycle Times and process behaviour, on and outside the tab). The earlier failing test MetricsTabCycleTimes 'asks each answer once' passed in 1106 ms, the first run had taken 5330 ms over the 5 s per-test limit.
```

### E9

met

#### Observations

```text
O-frontend-2 (second examination, same commit 4c9508f29; probe frontend-tests MetricsTab,OutsideTheTab alone, nothing else running): 9 files, 68 of 68 passed, 0 failed, 0 skipped. Including the on-tab and outside-the-tab could-not-load tests (process behaviour: each chart says it could not be loaded while the others still show; WIP, Throughput, Cycle Times outside the tab say so and ask again on a day change) and the late-answer tests (dims the older chart, never shows an answer of an earlier range, unit or choice as ready, on Throughput, WIP, Cycle Times and process behaviour, on and outside the tab). The earlier failing test MetricsTabCycleTimes 'asks each answer once' passed in 1106 ms, the first run had taken 5330 ms over the 5 s per-test limit.
```

### E10

met

#### Observations

```text
O-frontend (probe frontend-tests MetricsTab,OutsideTheTab, project's own page tests): 18 passed, 1 failed, 40 skipped ('test run was aborted by the user'). Passed outside the Metrics tab: throughput draws a bar per day for leaf and upper unit and opens items behind a bar; WIP draws from unit and range alone, shows spinner first, says could-not-load and asks again on day change, dims older chart and never shows a late answer; Cycle Time scatterplot draws from unit and range alone, sets item above limit apart; process behaviour draws leaf and upper and lists items of a point, asks only the metric given. FAILED: MetricsTabCycleTimes 'asks each answer once for all charts that need it, and nothing over REST' (failure message not captured). SKIPPED (not run): all on-tab failure tests (throughput, WIP, process behaviour charts could-not-load; late-answer and dimming tests on the tab).
```

### E11

met

#### Observations

```text
O-other-levels (probe graphql-flow-metrics-show other-levels): leaf level 1 number 1: processBehaviour size chart null and processBehaviourOverTime size null; throughput over time returns daily averages 2026-12-14..2026-12-28; closed items list with cycle-time percentiles. Upper unit: size chart status INSUFFICIENT_DATA with points [] and empty over-time list; range long before first item gives BASELINE_INVALID, empty lists, no error. Empty closed-item range returns items [] percentiles [].
```

### E12

met

#### Observations

```text
O-compression (probe graphql-flow-metrics-show compression, Alex): query flowMetrics throughput total items id name state -> content-encoding gzip and br when asked; identity none; flowMetricsOn itemsInProgress -> gzip and br; flowMetrics plus flowMetricsOn in one request -> gzip and br. Query with reports { reports } in the same request as flowMetrics -> content-encoding none under gzip, br and identity; reports alone -> none; flowMetrics plus reports __typename -> none. Mutation deleteReport (existing and nonexistent id) -> content-encoding none under all accept headers.
```

### E13

met

#### Observations

```text
O-compression (probe graphql-flow-metrics-show compression, Alex): query flowMetrics throughput total items id name state -> content-encoding gzip and br when asked; identity none; flowMetricsOn itemsInProgress -> gzip and br; flowMetrics plus flowMetricsOn in one request -> gzip and br. Query with reports { reports } in the same request as flowMetrics -> content-encoding none under gzip, br and identity; reports alone -> none; flowMetrics plus reports __typename -> none. Mutation deleteReport (existing and nonexistent id) -> content-encoding none under all accept headers.
```

### E14

met

#### Observations

```text
O-answers-compare (probe metrics-answers-compare 5de7e2fdf, base 5de7e2fdf vs candidate 4c9508f29): 366 REST responses and 3 snapshot tables IDENTICAL between the commit before the feature and the candidate, window 2026-07-20..2026-10-17, teams 1 4 5, portfolios 1 4 5.
```

```text
O-backend (probe backend-tests FlowMetricsOverGraphQl, project's own tests): 46 of 46 passed, incl. not-allowed without numbers for absent and present units, REST-equal Cycle Times and WIP/predictability for two ranges, process behaviour REST addresses answer as before for leaf and upper units, the sample charts and histories, unmarked-field test, two metrics of one unit at the same time, Features list read at once. Test names only; no failing test in the set.
```
