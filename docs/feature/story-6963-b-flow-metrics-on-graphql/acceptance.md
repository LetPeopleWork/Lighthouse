# Acceptance brief: story\-6963\-b\-flow\-metrics\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
Ask a leaf and an upper unit for time per state (all, chosen items, a named Cycle Time), time in a state, candidates, flow efficiency and blocked counts, for a full and an empty range
```

```text
The same numbers, states and items as REST
```

```text
Charts show the numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

Time\_per\_state\_flow\_efficiency\_and\_blocked\_counts\_are\_what\_REST\_answers

None.

###### Obligations

None.

##### Covers

P1

```text
Ask time per state for a Cycle Time the unit does not have
```

```text
Every state is measured, as with no choice
```

```text
The chart shows all states as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

A\_Cycle\_Time\_the\_unit\_does\_not\_have\_measures\_every\_state\_as\_no\_choice\_does

None.

###### Obligations

None.

##### Covers

P1

```text
Ask flow efficiency of a unit with no waiting states
```

```text
Not set up, as REST says
```

```text
The tile asks to be set up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

A\_unit\_without\_waiting\_states\_says\_that\_flow\_efficiency\_is\_not\_set\_up

None.

###### Obligations

None.

##### Covers

P1

```text
Ask the blocked items of today and of a past day on a leaf and an upper unit
```

```text
The items blocked then or now, blocked since as REST says, ages as of today
```

```text
The blocked tile and the list behind a bar are as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

The\_blocked\_items\_of\_a\_day\_are\_what\_REST\_answers\_with\_ages\_as\_of\_today

None.

###### Obligations

None.

##### Covers

P1

```text
Ask the blocked items of a day before anything was blocked
```

```text
No item
```

```text
Today's blocked items never show under an earlier day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

A\_day\_before\_anything\_was\_blocked\_lists\_no\_item\_although\_one\_is\_blocked\_now

None.

###### Obligations

None.

##### Covers

P1

```text
Ask everything as a reader
```

```text
The committed sample
```

```text
A reader gets the answers the charts are tested with
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_charts\_are\_tested\_with

None.

###### Obligations

None.

##### Covers

P2

```text
Ask a unit one may not read
```

```text
Not allowed and no item or number
```

```text
No numbers without the right
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_no\_time\_and\_no\_blocked\_item

None.

###### Obligations

None.

##### Covers

P3

```text
Ask time in a blank state
```

```text
Invalid request
```

```text
No numbers for no state
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

The\_time\_in\_a\_state\_without\_a\_name\_is\_an\_invalid\_request

None.

###### Obligations

None.

##### Covers

P3

```text
Ask with a start after the end
```

```text
Invalid request
```

```text
No numbers for an inverted range
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

A\_range\_that\_starts\_after\_its\_end\_is\_an\_invalid\_request\_for\_time\_and\_blocked\_counts

None.

###### Obligations

None.

##### Covers

P6

```text
Draw the four charts of a leaf and an upper unit from a unit and a range
```

```text
Each shows its numbers, each answer asked once, no list and no REST metrics request
```

```text
A page shows the charts without the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

shows the four of \%s from a unit and a range alone\, asking each answer once and no list yet

```text
a chart borrows a setting the tab hands it and only the default look is checked
```

###### Obligations

None.

##### Covers

P1

```text
Click a past blocked day outside the tab
```

```text
Its items are asked on the click and listed; a short list says what is missing
```

```text
The list behind a bar is as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

asks for the blocked items of a clicked day of \%s only on the click

```text
the age column of the list shows another age
```

###### Obligations

None.

##### Covers

P1

```text
Open the bar of a state outside the tab
```

```text
The items are asked for that state and range only then, with their days
```

```text
The list of a state is as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

lists the items of a state of \%s with their days only once its bar is opened

```text
a column other than name and days is left empty
```

###### Obligations

None.

##### Covers

P4

```text
Fail the read of each chart alone outside the tab, then change the range
```

```text
Spinner, then could not be loaded; a neighbour shows; a new range loads
```

```text
One failed chart never takes the others with it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

\%s shows a spinner\, then says it could not be loaded\, while the other charts show

None.

###### Obligations

None.

##### Covers

P1

```text
Open the Metrics tab of a leaf and an upper unit
```

```text
Numbers come over GraphQL, each answer once, for the chosen range and today; no list before opening; nothing over REST
```

```text
Same numbers as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

asks a unit on level \%i once for each answer\, no list before it is opened\, and nothing over REST

```text
a footer or trend beside a number is computed from another answer
```

###### Obligations

None.

##### Covers

P1

```text
Open the picker, pick an item, open a state bar
```

```text
Candidates asked on opening; chart and list are of the chosen item
```

```text
Choosing items works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

asks for the candidates when the picker is opened\, and the list of a state for the chosen items only

None.

###### Obligations

None.

##### Covers

P4

```text
Fail the list of a state
```

```text
The dialog says the items could not be loaded
```

```text
No empty list that looks like no items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

says in the list of a state that its items could not be loaded

None.

###### Obligations

None.

##### Covers

P4

```text
Fail the read of each widget of the tab alone
```

```text
That widget says it could not be loaded and a neighbour shows
```

```text
One failed chart never takes the others with it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

when \%s cannot be loaded on \%s\, \%s says so and \%s still shows

None.

###### Obligations

None.

##### Covers

P5

```text
Choose a named Cycle Time while the answer is held
```

```text
The old picture stays under loading and is never ready; the chosen answer replaces it
```

```text
The earlier choice is never shown as current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

never shows an earlier choice of Cycle Time as ready while the chosen one is on its way

```text
an answer to a first choice arrives after a second choice was made and is drawn
```

###### Obligations

None.

##### Covers

P5

```text
Change the range twice and answer the earlier one late
```

```text
The widget stays loading and never shows the late number
```

```text
An earlier range never appears under the current one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

never shows an answer of an earlier range under the current one

```text
the trend beside the blocked count is of the earlier range
```

###### Obligations

None.

##### Covers

P10

```text
Read the API description
```

```text
The metrics addresses are marked deprecated
```

```text
Readers of the API see the addresses are on their way out
```

##### Disposition

NotTested

```text
The marks come with the last slice of part B; in this slice the unchanged REST answers are compared with GraphQL by the parity rows
```

architect

##### Covers

P2

```text
Ask time and blocked counts of a unit number only the other level has
```

```text
Not found and no number
```

```text
No numbers of another unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

A\_unit\_number\_that\_is\_not\_on\_the\_named\_level\_is\_not\_found\_without\_a\_number

None.

###### Obligations

None.

##### Covers

P1

```text
Draw time per state of a unit with a waiting state outside the tab
```

```text
The waiting state is drawn in the waiting colour
```

```text
Waiting time still stands out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

colours the time of a waiting state apart

None.

###### Obligations

None.

##### Covers

P1

```text
Open the tab of a unit whose oldest blocked item passed the limit
```

```text
The blocked history chart says Act
```

```text
The age rating of the blocked history chart is as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

rates the blocked history chart by how long the oldest item has been blocked

```text
the age is off by some days but still past the limit
```

###### Obligations

None.

##### Covers

P5

```text
Change the range and hold the counts of the new one
```

```text
The blocked number stays, the trend is away until the counts of the current range arrive, then compares them
```

```text
A trend of an earlier range never stands beside a current number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

keeps the trend of the blocked items away until the counts of the current range are there

None.

###### Obligations

None.

### S2

##### Covers

P1

```text
Ask a leaf and an upper unit over GraphQL for Feature sizes and both estimate comparisons, for a range with work and an earlier one
```

```text
Items, size, hidden count, percentiles, comparison and both comparisons equal what REST answers; sizes against estimates are null on the leaf unit without an error
```

```text
The size and estimate charts show the same numbers and items as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Feature\_sizes\_and\_both\_estimate\_comparisons\_are\_what\_REST\_answers

```text
The percentiles of the comparison and of the list are swapped: both come from the same data here
```

###### Obligations



##### Covers

P8

```text
A reader who may not open two of five Features of a leaf unit asks for sizes and estimates
```

```text
Three Features are listed, two are counted as left out, no hidden Feature or unit is named, and the estimate points and their items are only the closed Work Items of the leaf unit
```

```text
Hidden Features stay hidden and the chart still says how many were left out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Features\_the\_reader\_may\_not\_open\_are\_left\_out\_counted\_and\_not\_named

None.

###### Obligations

None.

##### Covers

P7

```text
Ask a unit with no items on each level for sizes and estimates
```

```text
Empty lists and a hidden count of zero; only sizes against estimates on the leaf unit are null
```

```text
Nothing to show reads differently from a metric the level does not have
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

A\_unit\_with\_nothing\_in\_it\_answers\_empty\_lists

None.

###### Obligations


##### Covers

P1

```text
A reader without the right asks a unit on each level for sizes and estimates
```

```text
The question is refused as not allowed and no item is named
```

```text
Only readers of a unit learn about its Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_no\_size\_and\_no\_estimate

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for sizes of a unit number that only the other level has
```

```text
The answer is not found and names no item
```

```text
No chart shows another unit's Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

A\_unit\_number\_that\_is\_not\_on\_the\_named\_level\_has\_no\_size\_and\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P1

```text
Ask for sizes and estimates of a range that starts after its end
```

```text
The request is refused as invalid and no flow metrics are answered
```

```text
A wrong range never reads as nothing to show
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

A\_range\_that\_starts\_after\_its\_end\_is\_an\_invalid\_request\_for\_sizes\_and\_estimates

None.

###### Obligations

None.

##### Covers

P1

P7

```text
Ask a unit without estimates for both estimate comparisons
```

```text
Both answer as REST does, saying none are configured; sizes against estimates are null on the leaf unit
```

```text
The charts ask to be set up as they do today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

A\_unit\_without\_estimates\_says\_that\_none\_are\_configured

None.

###### Obligations


##### Covers

P1

P7

```text
A reader asks both units for everything the size, estimate and work distribution charts read
```

```text
The answers equal the committed sample, including the closed items and the items in progress on the last day
```

```text
The charts are tested with answers the server really gives
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_size\_and\_estimate\_charts\_are\_tested\_with

None.

###### Obligations

None.

##### Covers

P6

```text
Show the four charts of a leaf and an upper unit given only the unit and nine days
```

```text
Each shows its sizes, left-out number, percentile lines, estimates, points and parents; each answer is asked once and nothing over the old addresses
```

```text
The charts show outside the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

shows the four of \%s from a unit and a range alone\, asking each answer once

```text
Both estimate answers are asked in one request
```

###### Obligations

None.

##### Covers

P1

```text
Click the parent with most items in the work distribution outside the tab
```

```text
The list holds the four items of that parent and not the item without a parent
```

```text
The list behind a slice holds the right items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

lists the items of the clicked parent of the work distribution of \%s

None.

###### Obligations

None.

##### Covers

P7

```text
Show the four charts for a range with no Feature and no Work Item
```

```text
Each shows its empty look, none a failure or a spinner; no estimate comparison is asked for a leaf unit
```

```text
Nothing in this range reads as empty, not as broken
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

shows each chart of \%s as empty when the range holds nothing

```text
The size chart shows its empty look because it was handed no data at all
```

###### Obligations

None.

##### Covers

P4

```text
One read of a chart outside the tab fails
```

```text
The chart shows a spinner and then the could-not-load message; another chart shows
```

```text
One failed chart does not take the others down
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

\%s shows a spinner\, then says \%s could not be loaded\, while another chart shows

```text
A chart other than the named neighbour also fails
```

###### Obligations

None.

##### Covers

P5

```text
Change the range of the size chart outside the tab while the answer is slow
```

```text
The earlier chart is dimmed under a spinner until the new answer arrives, then the new answer replaces it
```

```text
An earlier range never passes for the chosen one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

dims the earlier chart under a spinner while a new range is on its way\, then shows its answer

None.

###### Obligations

None.

##### Covers

P1

```text
Open the Metrics tab of a leaf and an upper unit, visit the overview and then size and estimates
```

```text
The same sizes, numbers and lists; the size tile and chart share one request; no moved read goes to the old addresses
```

```text
Nothing changes for the user on the tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

asks a unit on level \%i once for each answer\, shares one for the size tile and chart\, and asks nothing over REST

```text
Work distribution asks its lists a second time under another name
```

###### Obligations

None.

##### Covers

P8

```text
Open the size chart of a leaf unit with two Features the reader may not open
```

```text
The chart is handed three Features and the number two
```

```text
The reader still sees how many were left out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

asks a unit on level \%i once for each answer\, shares one for the size tile and chart\, and asks nothing over REST

None.

###### Obligations

None.

##### Covers

P5

```text
Change the range twice and let the middle answer arrive late
```

```text
The charts load, never show the earlier left-out number, and show the last range's answer
```

```text
An earlier answer is never shown as current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

never shows an answer of an earlier range under the current one

```text
The percentile tile or the estimate chart keeps its earlier answer while loading
```

###### Obligations

None.

##### Covers

P4

```text
One read of a widget on the tab fails
```

```text
That widget says it could not be loaded and, where the view has one, a neighbour shows
```

```text
The other charts still show
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

when \%s cannot be loaded on \%s\, \%s says so

None.

###### Obligations

None.

##### Covers

P5

```text
Leave the size chart's category, choose another range there and come back while the answer is slow
```

```text
The chart is loading with the earlier picture dimmed until the new answer arrives, then shows the new sizes
```

```text
An earlier range never passes for the chosen one after coming back
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

dims the earlier sizes for a reader who comes back after the range has changed

None.

###### Obligations

None.

##### Covers

P1

```text
Open the list behind the size chart of an upper unit and turn on Forecasted Completion
```

```text
The row of a Feature shows its forecast
```

```text
The column the list offers stays filled
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

offers the forecast of a Feature of an upper unit in the list behind the size chart

None.

###### Obligations

None.

##### Covers

P1

```text
Open the list behind a point of the Feature size behaviour chart of an upper unit and turn on Forecasted Completion
```

```text
The row of a Feature shows its forecast
```

```text
The column the list offers stays filled
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

offers the forecast of a Feature of an upper unit in the list behind a point

None.

###### Obligations

None.

##### Covers

P1

```text
A reader opens the list of blocked items of an upper unit
```

```text
The column Blocked since is shown and no size column
```

```text
The reader sees how long each item has been blocked
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedItemsRead\.test\.tsx

are listed with since when they are blocked\, and without a size

None.

###### Obligations

None.

### S3

##### Covers

P7

```text
Ask a leaf unit with no work for all four
```

```text
Empty lists and zeros, not null
```

```text
Nothing in the range reads differently from not available on this level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

A\_leaf\_unit\_with\_nothing\_in\_it\_answers\_empty\_lists\_and\_zeros

None.

###### Obligations

None.

##### Covers

P7

```text
Ask an upper unit for all four
```

```text
Each is null and no error stands beside it
```

```text
A metric the level does not have is answered as not available
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

An\_upper\_unit\_answers\_null\_for\_what\_only\_a\_leaf\_unit\_has

None.

###### Obligations

None.

##### Covers

P1

```text
Somebody who may not read the unit asks its SLE risk or its forecast inputs alone
```

```text
Refused as not allowed, with no number and no name
```

```text
Only readers of a unit see its numbers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_nothing\_the\_unit\_field\_holds

None.

###### Obligations

None.

##### Covers

P1

```text
Ask SLE risk and forecast inputs of a unit that does not exist
```

```text
Not found
```

```text
A missing unit does not read as a unit with no work
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

A\_unit\_that\_does\_not\_exist\_has\_no\_risk\_and\_no\_forecast\_input

```text
An answer that is not-found only because the unit lookup refuses before the new fields are read
```

###### Obligations

None.

##### Covers

P1

P9

```text
Ask a leaf unit for the Features it works on, their count against the start of the range, SLE risk and forecast inputs
```

```text
Every row, number and date equals what REST answers from the same data
```

```text
The charts and the forecast view show the same numbers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

What\_only\_a\_leaf\_unit\_has\_is\_what\_REST\_answers

None.

###### Obligations

None.

##### Covers

P8

P1

```text
A reader who may not open some Features asks for the same
```

```text
Hidden Features are left out and counted, neither they nor units she may not read are named
```

```text
A shortened list says how many were left out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Features\_the\_reader\_may\_not\_open\_are\_left\_out\_counted\_and\_not\_named

None.

###### Obligations

None.

##### Covers

P1

P7

```text
Ask SLE risk of a leaf unit without a published target
```

```text
An empty list
```

```text
No item is shown at risk of a target nobody set
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

A\_unit\_that\_published\_no\_target\_has\_no\_item\_at\_risk

None.

###### Obligations

None.

##### Covers

P1

P6

```text
A reader with read rights asks a leaf and an upper unit
```

```text
The answers are the sample the web app tests read
```

```text
The web app is tested against answers the server really gives
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Somebody\_who\_may\_only\_read\_is\_answered\_the\_sample\_the\_leaf\_unit\_charts\_are\_tested\_with

None.

###### Obligations

None.

##### Covers

P1

```text
Open the Metrics tab of a leaf unit
```

```text
Items at risk and Features worked on with limit and comparison, over GraphQL, no REST request
```

```text
Same numbers as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

shows a leaf unit its items at risk and its Features\, with limit and comparison\, and asks nothing over REST

None.

###### Obligations

None.

##### Covers

P1

```text
Open the lists behind the SLE risk, Features, WIP and aging widgets
```

```text
Items with their SLE risk, rows without a Feature, number left out
```

```text
Lists as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

lists behind \%s the items with their SLE risk\, or every Feature with the number left out

None.

###### Obligations

None.

##### Covers

P8

```text
Open the list of the Features tile alone
```

```text
All columns it offers today, both rows without a Feature and the hidden count
```

```text
The list is complete and says what it leaves out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

lists every Feature behind the tile with its columns\, the rows without a Feature and the number left out

None.

###### Obligations

None.

##### Covers

P1

```text
Somebody without the read right asks a unit for SLE risk or forecast inputs over GraphQL
```

```text
Nothing the field holds is answered
```

```text
The two new unit fields are guarded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_nothing\_the\_unit\_field\_holds

```text
the field is guarded but not added to the listed guarded fields the architecture test reads
```

###### Obligations


##### Covers

P6

```text
Give the two tiles and their lists only a leaf unit and a range
```

```text
Count at risk, Features of today, comparison of the range, lists, no REST request
```

```text
The tiles work on any page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows a leaf unit its items at risk and its Features from a unit and a range alone

None.

###### Obligations

None.

##### Covers

P6

```text
Give the two tiles and their lists only a leaf unit and a range
```

```text
Count at risk, Features of today, comparison of the range, lists, no REST request
```

```text
The tiles work on any page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

lists every Work Item in progress with its risk behind the SLE risk tile

None.

###### Obligations

None.

##### Covers

P6

```text
Give the aging chart and WIP tile a unit of either level and a range
```

```text
Items shown; risk on a leaf unit asked once, none on an upper unit, never left loading
```

```text
Both stand alone
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

weighs the items of a leaf unit against their SLE risk\, asked once for both

None.

###### Obligations

None.

##### Covers

P6

```text
Give the aging chart and WIP tile a unit of either level and a range
```

```text
Items shown; risk on a leaf unit asked once, none on an upper unit, never left loading
```

```text
Both stand alone
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows the items of an upper unit without a risk\, never left loading

None.

###### Obligations

None.

##### Covers

P4

```text
SLE risk late or failed; items in progress failed, for charts alone
```

```text
Items without risk; or spinner then could not be loaded
```

```text
A failure is said and no chart hangs
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows its items without a risk when the SLE risk \%s

None.

###### Obligations

None.

##### Covers

P4

```text
SLE risk late or failed; items in progress failed, for charts alone
```

```text
Items without risk; or spinner then could not be loaded
```

```text
A failure is said and no chart hangs
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

\%s shows a spinner\, then says its items could not be loaded

None.

###### Obligations

None.

##### Covers

P4

```text
One tile's read fails outside the tab, or nothing is in progress
```

```text
That tile says could not be loaded; empty shows a dash and a zero
```

```text
Failed differs from empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

\%s shows a spinner\, then says \%s could not be loaded\, while the other tile shows

None.

###### Obligations

None.

##### Covers

P4

```text
One tile's read fails outside the tab, or nothing is in progress
```

```text
That tile says could not be loaded; empty shows a dash and a zero
```

```text
Failed differs from empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows a dash for no risk and a zero for no Feature when there is nothing

None.

###### Obligations

None.

##### Covers

P4

```text
A read of a leaf unit fails on the tab
```

```text
That widget says so, neighbours show; WIP and aging keep their items without the risk
```

```text
Other widgets still show
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

when \%s cannot be loaded\, \%s says so and its neighbour shows

None.

###### Obligations

None.

##### Covers

P4

```text
A read of a leaf unit fails on the tab
```

```text
That widget says so, neighbours show; WIP and aging keep their items without the risk
```

```text
Other widgets still show
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

\%s shows its items when the SLE risk cannot be loaded

None.

###### Obligations

None.

##### Covers

P5

```text
Choose another range or another unit on the tab
```

```text
Earlier comparison, Features and risk not shown as current
```

```text
No earlier value beside a current number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

asks the Features of today only\, and hides the comparison of the earlier range until that of the new one is there

None.

###### Obligations

None.

##### Covers

P5

```text
Choose another range or another unit on the tab
```

```text
Earlier comparison, Features and risk not shown as current
```

```text
No earlier value beside a current number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

never shows the Features or the risk of an earlier unit as those of the current one

None.

###### Obligations

None.

##### Covers

P7

```text
Upper unit on the tab, and the two tiles alone
```

```text
No tile and no question on the tab; alone no risk, no count, not loading
```

```text
Nothing is claimed for a level without the metric
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

has neither tile on an upper unit and asks nothing about them

None.

###### Obligations

None.

##### Covers

P7

```text
Upper unit on the tab, and the two tiles alone
```

```text
No tile and no question on the tab; alone no risk, no count, not loading
```

```text
Nothing is claimed for a level without the metric
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

claims no risk and no Feature count for an upper unit

None.

###### Obligations

None.

##### Covers

P9

```text
Open the forecast view of a leaf unit, with candidates answered or failing
```

```text
Form gets WIP, backlog and Features over GraphQL; on failure no quick picks and no message
```

```text
The forecast view works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

hands the forecast form the Work Items in progress\, the backlog and the Features\, asked over GraphQL

None.

###### Obligations

None.

##### Covers

P9

```text
Open the forecast view of a leaf unit, with candidates answered or failing
```

```text
Form gets WIP, backlog and Features over GraphQL; on failure no quick picks and no message
```

```text
The forecast view works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

offers no quick picks and says nothing when the candidates cannot be loaded

None.

###### Obligations

None.

##### Covers

P9

```text
Show a backtest result, answered, slow or failing
```

```text
Throughput of both periods over GraphQL, filtered when chosen; spinner, then the reason
```

```text
The backtest is as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows the Throughput of both periods of the backtest\, over GraphQL\, counting \%s

None.

###### Obligations

None.

##### Covers

P9

```text
Show a backtest result, answered, slow or failing
```

```text
Throughput of both periods over GraphQL, filtered when chosen; spinner, then the reason
```

```text
The backtest is as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

shows a spinner while the Throughput of the backtest is on its way\, then says why it could not be loaded

None.

###### Obligations

None.

##### Covers

P5

```text
A reader goes from the forecast view of one leaf unit to that of another while the forecast inputs of the second are on their way
```

```text
The form is offered no quick picks until those of the second unit are there
```

```text
The quick picks of one unit never appear under another
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

never offers the quick picks of an earlier unit while those of the next one are on their way

None.

###### Obligations

None.

### S4

##### Covers

P10

```text
Read the API description the product publishes and look at every metrics address of a unit on any level.
```

```text
All 79 metrics operations are marked deprecated, and the number of other deprecated operations stays as it is.
```

```text
A client that reads the API description learns to move from the metrics addresses; the addresses still answer.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/MetricsRoutesAreDeprecatedTest\.cs

Every\_metrics\_operation\_is\_marked\_deprecated\_and\_no\_other\_operation\_gains\_the\_mark

```text
One other operation loses its mark while another one newly gets it; or a metrics address is renamed and the committed description is regenerated with it, which only the contract check of the build pipeline and the diff show.
```

###### Obligations

None.

##### Covers

P11

```text
Open the Metrics tab of a unit on either kind of level and let every answer arrive.
```

```text
No metric is asked over REST, and the web app type-checks only once the Metrics tab takes no metrics service.
```

```text
The reader sees the same charts, and each number comes from one way of reading.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

asks a unit on level \%s once for each answer its charts need\, and nothing over REST

```text
An old service file that nothing imports is left in place; the build and review check the deletion, not a source scan.
```

###### Obligations

None.

##### Covers

P1

```text
Open the Metrics tab and make one answer fail while the others arrive.
```

```text
The chart that needs it says it could not be loaded, the others show their numbers, and nothing is asked over REST.
```

```text
Every chart shows the same numbers as before.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

when \%s cannot be loaded on \%s\, \%s says so and \%s still shows

None.

###### Obligations

None.

##### Covers

P9

```text
Open the forecast view of a leaf unit and let the server answer.
```

```text
The forecast form receives the Work Items in progress, the backlog and the Features, and no metric is asked over REST.
```

```text
The forecast view and the backtest work as before.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

hands the forecast form the Work Items in progress\, the backlog and the Features\, asked over GraphQL

None.

###### Obligations

None.

##### Covers

P1

```text
Ask an upper unit for what only a leaf unit has.
```

```text
Each such field answers null and nothing fails.
```

```text
A level shows only the charts it has.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

An\_upper\_unit\_answers\_null\_for\_what\_only\_a\_leaf\_unit\_has

None.

###### Obligations


##### Covers

P1

```text
Compare the committed schema with the one the server builds.
```

```text
They are the same.
```

```text
The web app reads the answers the server really gives.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

None.

###### Obligations


##### Covers

P1

```text
Check the layout of the flow metrics module.
```

```text
The module keeps its allowed edges and layout.
```

```text
Nothing changes for the reader.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

TheFlowMetricsContract\_LivesInTheModuleApplication\_AndNoneOfItIsLeftUnderServices

None.

###### Obligations


##### Covers

P1

```text
Ask for a unit's metrics over GraphQL where the range holds nothing.
```

```text
The leaf unit and the upper unit are answered, with empty lists.
```

```text
Every chart shows the same numbers as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

A\_unit\_with\_nothing\_in\_it\_answers\_empty\_lists

None.

###### Obligations





## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a unit on a level that has them, the time per state with its drill-down and the flow efficiency answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only, not every unit and level. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E2

##### Promises

P1

```text
For a unit on a level that has them, the blocked items and their history answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E3

##### Promises

P1

```text
For a unit on a level that has them, the Feature sizes, the estimates and the work distribution answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E4

##### Promises

P1

```text
For a unit on a level that has them, the Features in progress and worked on, the SLE risk and the forecast inputs answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E5

##### Promises

P1

```text
Each moved chart draws the same words and the same look as before the change for a unit and range, on the Metrics tab.
```

```text
Not seen by any capture of answers; only the project's own tests can show the drawn picture, and a person at the screen has not been observed. The decided difference in the View Data list of the Feature size process behaviour chart is a new requirement and is not part of this claim.
```

no

no

None.

#### E6

##### Promises

P2

```text
Over GraphQL, a reader who may not read a unit gets a 'not allowed' answer with no number for each of these metrics, the same answer whether the unit exists or not.
```

```text
Seen for one or two readers only, with the demo data. The time an answer takes is not seen here, and the project's own tests are the only check of that.
```

yes

no

None.

#### E7

##### Promises

P2

```text
Over GraphQL, a reader who may read a unit gets a 'not found' answer for a unit number that does not exist on the named level, and no number.
```

```text
Covers only the missing-number case for a reader with the right; a unit that exists on another level answered with numbers is not seen here.
```

yes

no

None.

#### E8

##### Promises

P3

```text
Over GraphQL, a range whose start is after its end, and a question for the time in one state that names no state, each return an error with the code invalid-request and no number.
```

```text
Only the tried metric fields and levels are seen, not every one; the refusal reason text is not part of this row.
```

yes

no

None.

#### E9

##### Promises

P4

```text
When the data of one moved chart cannot be loaded, that chart says so as it does today and the other moved charts still show their data.
```

```text
A failure has to be provoked; only the project's own tests can provoke it, a person at the screen has not been observed, and each chart is not failed in turn.
```

yes

yes

None.

#### E10

##### Promises

P5

```text
When the unit, the range or a choice on a moved chart changes, that chart never shows the answer for the earlier unit, range or choice as if it were current.
```

```text
Nobody changes the unit, range or choice in a browser here; the moment between change and answer on a slow connection is visible only to a person at the screen, and late answers are hard to provoke. Only the project's own tests can do this.
```

yes

yes

None.

#### E11

##### Promises

P6

```text
Every moved chart, the aging chart and the WIP tile of part A included, shows its data outside the Metrics tab when it is given only a unit and a range.
```

```text
There may be no screen outside the Metrics tab where an observer can place a chart; then only the project's own tests can show this, and not necessarily for every moved chart.
```

yes

no

None.

#### E12

##### Promises

P7

```text
A request for a metric that the unit's level does not have is answered with a null value, which differs from the empty list given for nothing in the range.
```

```text
Only the tried metrics and levels are seen; how a chart on screen presents the two answers is not part of this row.
```

yes

no

None.

#### E13

##### Promises

P8

```text
Over GraphQL, a list of flow items that leaves out items the reader may not open also states how many items were left out.
```

```text
Needs a reader without the right to some items; the demo data is answered for readers who may read everything. Only the project's own tests can set that up, and a person at the screen has not been observed.
```

yes

no

None.

#### E14

##### Promises

P9

```text
The forecast view and the backtest of a leaf unit give the same answers as before the change for the same unit and range, in the demo scenarios.
```

```text
Compares answers in the demo scenarios only, with the forecast's random numbers pinned; the look of the forecast view and units outside the demo data are not seen.
```

yes

no

None.

#### E15

##### Promises

P10

```text
The REST addresses of the flow metrics return the same answers as before the change for the same unit and range.
```

```text
Compares answers of valid requests in the demo scenarios; refused requests on these addresses and unusual units are not seen.
```

yes

no

None.

#### E17

##### Promises

P11

```text
The web app sends no request for a flow metric over the REST addresses when a page shows a flow chart or tile.
```

```text
Only the project's own tests can show which requests a page sends, and a person at the screen has not been observed. Whether old code is gone is not a user-observable claim and is left to candidate review; public observations cannot prove its absence.
```

yes

no

None.

#### E18

##### Promises

P10

```text
Every REST address of the flow metrics of a unit, on every level, answers the same numbers as before the change for the same unit and range, and is marked deprecated in the checked-in public API description. The metrics history of a Delivery is left out of this row by name.
```

```text
Marks are read from the checked-in description only, not from a running product. The history of a Delivery is not checked by this row and may stay unmarked; refused requests and unusual units on these addresses are not seen.
```

yes

no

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
probe graphql-flow-metrics-show more-numbers exit 0: REST and GraphQL side by side on three levels for timePerState, flowEfficiency, featureSizes, featuresInProgress, sleRisk, forecastInputCandidates. Sampled GraphQL values equal REST, e.g. Next totalDays 22.727272727254633 in both, flowEfficiency totalDoingDays 258 in both. Upper-level REST answers 404 and GraphQL null for metrics the level lacks.
```

```text
probe metrics-answers-compare 132de0040 (rerun after host restored DB; first attempt rc=1 no database): base 132de0040 vs candidate 61ba64a6b. IDENTICAL: 366 responses and 3 snapshot tables. Rounds settled 3.
```

### E2

met

#### Observations

```text
probe graphql-flow-metrics-show more-numbers exit 0: REST and GraphQL side by side on three levels for timePerState, flowEfficiency, featureSizes, featuresInProgress, sleRisk, forecastInputCandidates. Sampled GraphQL values equal REST, e.g. Next totalDays 22.727272727254633 in both, flowEfficiency totalDoingDays 258 in both. Upper-level REST answers 404 and GraphQL null for metrics the level lacks.
```

```text
probe metrics-answers-compare 132de0040 (rerun after host restored DB; first attempt rc=1 no database): base 132de0040 vs candidate 61ba64a6b. IDENTICAL: 366 responses and 3 snapshot tables. Rounds settled 3.
```

### E3

met

#### Observations

```text
probe graphql-flow-metrics-show more-numbers exit 0: REST and GraphQL side by side on three levels for timePerState, flowEfficiency, featureSizes, featuresInProgress, sleRisk, forecastInputCandidates. Sampled GraphQL values equal REST, e.g. Next totalDays 22.727272727254633 in both, flowEfficiency totalDoingDays 258 in both. Upper-level REST answers 404 and GraphQL null for metrics the level lacks.
```

```text
probe metrics-answers-compare 132de0040 (rerun after host restored DB; first attempt rc=1 no database): base 132de0040 vs candidate 61ba64a6b. IDENTICAL: 366 responses and 3 snapshot tables. Rounds settled 3.
```

### E4

met

#### Observations

```text
probe graphql-flow-metrics-show more-numbers exit 0: REST and GraphQL side by side on three levels for timePerState, flowEfficiency, featureSizes, featuresInProgress, sleRisk, forecastInputCandidates. Sampled GraphQL values equal REST, e.g. Next totalDays 22.727272727254633 in both, flowEfficiency totalDoingDays 258 in both. Upper-level REST answers 404 and GraphQL null for metrics the level lacks.
```

```text
probe metrics-answers-compare 132de0040 (rerun after host restored DB; first attempt rc=1 no database): base 132de0040 vs candidate 61ba64a6b. IDENTICAL: 366 responses and 3 snapshot tables. Rounds settled 3.
```

### E5

unmet

#### Observations

```text
probe graphql-flow-metrics-show page-requests on commit 9771268cc, exit 0: Alex opens one unit per level in a browser (levels 1, 2, 3), every tab, every Metrics category, a backtest where offered. Requests to the API in all: 281; to /api/graphql: 129; to an address with /metrics in it: 0. Control: the command sends one REST metrics request itself and counts it: 1. Metrics tab, all categories (Flow Overview, Flow Metrics, Predictability, Features, Objectives) load GraphQL questions only (e.g. TimePerState, FlowEfficiency, FeatureSizes, SleRisk, FeaturesInProgress, WithinSle, ProcessBehaviourPoints); forecasts tab asks ForecastInputCandidates over GraphQL; backtest Throughput over GraphQL. Charts and tiles in sight and ready: Metrics tab 14/14 (level 1), 12/12 (level 3); Flow Overview 14/14; Flow Metrics 10/10; Predictability 9/9 and 10/10; Features 2/2. Ready counts show loaded, not the words or look; no before/after look comparison exists in this command.
```

observation_gap

#### Waiver

None.

### E6

met

#### Observations

```text
probe graphql-flow-metrics-show refusals: Sam (reads only level1 n1) gets not-allowed with identical body for stored unit level1 n2 and for missing level1 n987654. Alex gets not-found for missing units level1 n987654 and level2 n987654. Start after end gives invalid-request Start date must be before end date (level1 n1, level2 n3). Blank state gives invalid-request State must not be empty (level3 n5). No numbers in error cases.
```

### E7

met

#### Observations

```text
probe graphql-flow-metrics-show refusals: Sam (reads only level1 n1) gets not-allowed with identical body for stored unit level1 n2 and for missing level1 n987654. Alex gets not-found for missing units level1 n987654 and level2 n987654. Start after end gives invalid-request Start date must be before end date (level1 n1, level2 n3). Blank state gives invalid-request State must not be empty (level3 n5). No numbers in error cases.
```

### E8

met

#### Observations

```text
probe graphql-flow-metrics-show refusals: Sam (reads only level1 n1) gets not-allowed with identical body for stored unit level1 n2 and for missing level1 n987654. Alex gets not-found for missing units level1 n987654 and level2 n987654. Start after end gives invalid-request Start date must be before end date (level1 n1, level2 n3). Blank state gives invalid-request State must not be empty (level3 n5). No numbers in error cases.
```

### E9

met

#### Observations

```text
probe frontend-tests MetricsTab,OutsideTheTab alone on candidate bad1a9275: 149 of 149 tests passed, 0 failed (names read individually). Failure rows, named: outside tab, 'says that it could not be loaded' for throughput, cycle times, WIP chart, blocked tile and blocked over time, time per state chart, size chart, size percentiles tile, estimate against cycle time, work distribution charts, SLE risk tile, features tile, aging chart, WIP tile (LeafUnitMetricsOutsideTheTab), process behaviour, backtest throughput; Metrics tab names 'says that the Throughput chart could not be loaded while the Arrivals chart still shows' and similar. Stale-answer rows named, e.g. 'never shows an answer of an earlier range under the current one', 'never shows an earlier choice of Cycle Time as ready while the chosen one is on its way', 'never shows an answer that arrives for a unit the reader has left'. Outside-tab named 'shows the four of a leaf unit from a unit and a range alone, asking each answer once' (size, time-and-blocked), 'draws the closed items, the percentiles, the Service Level Expectation and the blackout days from a unit and a range alone' (cycle times), 'shows the items of an upper unit without a risk' (leaf unit). No test name states that a chart's words or look equal those before the change; names describe drawing and loading states only.
```

### E10

met

#### Observations

```text
probe frontend-tests MetricsTab,OutsideTheTab alone on candidate bad1a9275: 149 of 149 tests passed, 0 failed (names read individually). Failure rows, named: outside tab, 'says that it could not be loaded' for throughput, cycle times, WIP chart, blocked tile and blocked over time, time per state chart, size chart, size percentiles tile, estimate against cycle time, work distribution charts, SLE risk tile, features tile, aging chart, WIP tile (LeafUnitMetricsOutsideTheTab), process behaviour, backtest throughput; Metrics tab names 'says that the Throughput chart could not be loaded while the Arrivals chart still shows' and similar. Stale-answer rows named, e.g. 'never shows an answer of an earlier range under the current one', 'never shows an earlier choice of Cycle Time as ready while the chosen one is on its way', 'never shows an answer that arrives for a unit the reader has left'. Outside-tab named 'shows the four of a leaf unit from a unit and a range alone, asking each answer once' (size, time-and-blocked), 'draws the closed items, the percentiles, the Service Level Expectation and the blackout days from a unit and a range alone' (cycle times), 'shows the items of an upper unit without a risk' (leaf unit). No test name states that a chart's words or look equal those before the change; names describe drawing and loading states only.
```

### E11

met

#### Observations

```text
probe frontend-tests MetricsTab,OutsideTheTab alone on candidate bad1a9275: 149 of 149 tests passed, 0 failed (names read individually). Failure rows, named: outside tab, 'says that it could not be loaded' for throughput, cycle times, WIP chart, blocked tile and blocked over time, time per state chart, size chart, size percentiles tile, estimate against cycle time, work distribution charts, SLE risk tile, features tile, aging chart, WIP tile (LeafUnitMetricsOutsideTheTab), process behaviour, backtest throughput; Metrics tab names 'says that the Throughput chart could not be loaded while the Arrivals chart still shows' and similar. Stale-answer rows named, e.g. 'never shows an answer of an earlier range under the current one', 'never shows an earlier choice of Cycle Time as ready while the chosen one is on its way', 'never shows an answer that arrives for a unit the reader has left'. Outside-tab named 'shows the four of a leaf unit from a unit and a range alone, asking each answer once' (size, time-and-blocked), 'draws the closed items, the percentiles, the Service Level Expectation and the blackout days from a unit and a range alone' (cycle times), 'shows the items of an upper unit without a risk' (leaf unit). No test name states that a chart's words or look equal those before the change; names describe drawing and loading states only.
```

### E12

met

#### Observations

```text
probe graphql-flow-metrics-show other-levels: upper-level GraphQL answers are null (processBehaviour, sizeAgainstEstimate, featuresWorkedOnComparison, sleRisk, forecastInputCandidates) while leaf answers carry data. Empty items list appears 5 times in answers for a range with nothing. REST answers 404 on upper level for the same metrics.
```

### E13

met

#### Observations

```text
probe graphql-flow-metrics-show hidden: Sam featureSizes hiddenCount 7 with 4 items listed; Alex same field hiddenCount 0 with more items listed. featuresInProgress hiddenCount 0 for both. Alex vs Sam item-count arithmetic not checked.
```

### E14

met

#### Observations

```text
probe forecast-answers-compare 132de0040: reality-check 17 compared 0 different; VERDICT IDENTICAL; all 147 forecast answers match base 132de0040.
```

### E15

met

#### Observations

```text
probe metrics-answers-compare 132de0040 (rerun after host restored DB; first attempt rc=1 no database): base 132de0040 vs candidate 61ba64a6b. IDENTICAL: 366 responses and 3 snapshot tables. Rounds settled 3.
```

### E17

met

#### Observations

```text
probe graphql-flow-metrics-show page-requests on commit 9771268cc, exit 0: Alex opens one unit per level in a browser (levels 1, 2, 3), every tab, every Metrics category, a backtest where offered. Requests to the API in all: 281; to /api/graphql: 129; to an address with /metrics in it: 0. Control: the command sends one REST metrics request itself and counts it: 1. Metrics tab, all categories (Flow Overview, Flow Metrics, Predictability, Features, Objectives) load GraphQL questions only (e.g. TimePerState, FlowEfficiency, FeatureSizes, SleRisk, FeaturesInProgress, WithinSle, ProcessBehaviourPoints); forecasts tab asks ForecastInputCandidates over GraphQL; backtest Throughput over GraphQL. Charts and tiles in sight and ready: Metrics tab 14/14 (level 1), 12/12 (level 3); Flow Overview 14/14; Flow Metrics 10/10; Predictability 9/9 and 10/10; Features 2/2. Ready counts show loaded, not the words or look; no before/after look comparison exists in this command.
```

```text
Read: probe page-requests reports 0 REST requests to any /metrics address across all tabs and categories of three levels, and the control request is counted, so the counter can see a REST metrics request. Forecast and backtest pages ask over GraphQL only. Not seen: outside-the-Metrics-tab placements were not separately named by this command; its tab walk is the observed set.
```

### E18

met

#### Observations

```text
probe graphql-flow-metrics-show deprecated on candidate bad1a9275: 79 of 80 REST metrics operations marked deprecated, including every /portfolios/{id}/metrics/... unit address. Unmarked: GET /api/v1/Deliveries/{deliveryId}/metrics-history, the Delivery history excluded by name in the row. probe metrics-answers-compare 132de0040 on candidate bad1a9275: base 132de0040 vs candidate bad1a9275, IDENTICAL 366 responses and 3 snapshot tables.
```
