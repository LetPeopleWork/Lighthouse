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

P1

```text
A reader asks a unit for work in progress, total Work Item Age, predictability and the items in progress on a past day
```

```text
The same values in the same order as the REST addresses, forecast dates as the same moments and staleness included; a unit the reader may not know is counted and never named; a stranger is refused and a reader with the right is told a missing unit is not found; a Work Item has no forecasts; the Features of a list are read at once
```

```text
The moved charts show the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_nothing\_about\_a\_day\_of\_a\_unit

None.

###### Obligations

None.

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
The range changes while an answer is still on its way
```

```text
The older chart is dimmed under a spinner and a late answer is not shown
```

```text
An old answer never looks current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

dims the older chart while a new range is on its way and never shows a late answer

None.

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

P9

```text
The same range and day are asked over REST and over GraphQL
```

```text
Both give equal answers; the REST side is the reference
```

```text
REST addresses answer as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Items\_in\_progress\_on\_a\_past\_day\_are\_what\_REST\_answers

None.

###### Obligations

None.

##### Covers

P1

```text
The Metrics tab of a leaf unit is opened and its range changed
```

```text
Each answer is asked once, for the unit, the days of the range and its last day, and not over REST; a range with the same last day does not ask about that day again
```

```text
The charts show the days the reader chose
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

does not ask about the last day again for a new range that ends on it\, and dims the older chart meanwhile

None.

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

None.
