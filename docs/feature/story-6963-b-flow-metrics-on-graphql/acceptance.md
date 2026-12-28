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

#### E16

##### Promises

P10

```text
The checked-in public API description marks every REST address of the flow metrics as deprecated.
```

```text
Read from the checked-in description only; it shows the mark, not what a running product returns for these addresses.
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

### Waivers

None.

## Charter

None.

## Examination

None.
