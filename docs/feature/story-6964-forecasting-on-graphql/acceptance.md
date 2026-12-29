# Acceptance brief: story\-6964\-forecasting\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
A leaf unit with uneven history, days without work and a filter is asked for a manual forecast by number, by day and by both, with each filter choice
```

```text
The written-out days, counts and likelihood that REST gave before the move, and every member the same as REST gives now
```

```text
A reader sees the same forecast as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_manual\_forecast\_gives\_the\_figures\_REST\_gave

```text
AS_CONFIGURED and ON are exchanged: the calculation treats both alike today
```

###### Obligations


##### Covers

P7

```text
The same question for a unit that finished items on two days, and on none
```

```text
The written-out figures of REST and the word that there is not enough data
```

```text
A reader is told that a figure rests on too little data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_manual\_forecast\_from\_too\_little\_data\_says\_so

None.

###### Obligations


##### Covers

P1

```text
New items asked by days, and through REST by moments: at midnight, start earlier in the day than the end, start later, and end before start by less than a day
```

```text
The written-out counts at 95, 85, 70 and 50 percent, equal to REST for the days REST counted
```

```text
A reader sees the same counts as before for the days picked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_new\_item\_forecast\_counts\_the\_days\_and\_gives\_the\_figures\_REST\_gave

None.

###### Obligations



##### Covers

P3

```text
Both forecasts asked for a unit of the second and of the third level
```

```text
Null for each, without an error
```

```text
An upper unit shows no invented forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

An\_upper\_unit\_has\_neither\_forecast

None.

###### Obligations

None.

##### Covers

P2

```text
Somebody without the right to read asks for a stored unit and for one that does not exist, and asks again with the right
```

```text
The same not-allowed for both without a figure and without a calculation, and a forecast once the right is there
```

```text
Nobody learns figures or existence of a unit they may not read, or keeps the server busy with it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_neither\_a\_figure\_nor\_whether\_the\_unit\_exists

None.

###### Obligations

None.

##### Covers

P2

```text
Somebody with every right asks, on the first, second and third level, for a number that is not stored, and on the second level for the number of a leaf unit
```

```text
Refused as not-found each time, never null
```

```text
A reader is told that the unit is not there, on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_unit\_that\_does\_not\_exist\_on\_its\_level\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P2

```text
New items asked for a history that ends before it starts
```

```text
Refused as invalid-request
```

```text
A wrong range is refused and no figure is shown for it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_history\_that\_ends\_before\_it\_starts\_is\_refused

None.

###### Obligations

None.

##### Covers

P2

```text
One request with four forecasts, and one with five
```

```text
Four answers from four calculations; the five are refused and nothing is calculated
```

```text
One request cannot keep the server busy for everybody else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

One\_request\_may\_ask\_both\_forecasts\_twice\_but\_no\_fifth

None.

###### Obligations

None.

##### Covers

P5

```text
Two numbers typed one after the other, the older answer comes last
```

```text
Only the answer to the newest number, under that number
```

```text
A reader never sees the answer to an older input
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

only the answer to the newest number when an older one comes last

None.

###### Obligations


##### Covers

P5

```text
The number is cleared while the question is out
```

```text
No result
```

```text
A cleared form stays empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing when the answer comes after the number was cleared

None.

###### Obligations


##### Covers

P5

```text
Another unit is opened while the question is out
```

```text
No result of the unit that was left
```

```text
A reader never sees another unit's forecast
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing of the unit the reader has left

None.

###### Obligations


##### Covers

P5

```text
Two choices of types one after the other, the older answer comes last
```

```text
Only the answer to the newest choice, under its types
```

```text
A reader never sees the answer to an older input
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

only the answer to the newest choice when an older one comes last

None.

###### Obligations


##### Covers

P5

```text
A day is cleared while the question is out
```

```text
No result
```

```text
A cleared form stays empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

nothing when the answer comes after a day was cleared

None.

###### Obligations


##### Covers

P5

```text
Another unit is opened while the question is out
```

```text
No result of the unit that was left
```

```text
A reader never sees another unit's forecast
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

nothing of the unit the reader has left

None.

###### Obligations


##### Covers

P5

```text
A reader types a number and corrects it
```

```text
One question, 300 milliseconds after the last key, for the last number
```

```text
The page waits until the reader has finished
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

once the typing has stopped\, and only for the newest number

None.

###### Obligations

None.

##### Covers

P5

```text
A reader chooses two types in a row
```

```text
One question, 300 milliseconds after the last choice, with both types and the days on the form
```

```text
The page waits until the reader has finished
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

once the choosing has stopped\, for thirty days back and thirty ahead until other days are picked

None.

###### Obligations

None.

##### Covers

P6

```text
A newer manual forecast fails, once with a reason and once without
```

```text
The reason, or the usual sentence to try again; the last result stays under its own number and day
```

```text
A reader knows that it failed and what the shown figures belong to
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

and leaves the last result under its own number and day

None.

###### Obligations


##### Covers

P6

```text
A newer forecast of new items fails, once with a reason and once without
```

```text
The reason, or the usual sentence to try again; the last result stays under its own types and day
```

```text
A reader knows that it failed and what the shown figures belong to
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

and leaves the last result under its own types and day

None.

###### Obligations


##### Covers

P6

```text
The target day of new items is only half typed
```

```text
A message, no question, and the last result under its own day
```

```text
A reader keeps the last result while typing a day
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

says so while a day is only half typed\, asks nothing and leaves the last result

```text
The words of the message change: no sentence is promised for this case
```

###### Obligations

None.

##### Covers

P7

```text
The answer says that there is not enough data
```

```text
The usual sentence about too little data in place of the likelihood
```

```text
A reader does not trust a figure that rests on too little data
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

no likelihood when there is too little data to trust one

None.

###### Obligations

None.

##### Covers

P1

```text
A day picked just after midnight in Zurich, and a year that is still being typed
```

```text
That day as year, month and day, the year with four digits
```

```text
The forecast is for the day the reader picked
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

as that day of the calendar

None.

###### Obligations

None.

##### Covers

P1

```text
The three days of a forecast of new items picked just after midnight in Zurich
```

```text
Exactly those three days
```

```text
The forecast is for the days the reader picked
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

for days picked just after midnight as those days of the calendar

None.

###### Obligations

None.

##### Covers

P1

```text
A day picked late in the evening in New York
```

```text
That day is asked for, and the answered day and the heading show no other day
```

```text
A reader west of Greenwich sees the right days
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/pickedDays\.westOfUtc\.test\.ts

a manual forecast asks for the picked day and shows the answered one unchanged

None.

###### Obligations

None.

##### Covers

P1

```text
Three days picked late in the evening in New York
```

```text
Exactly those three days are asked for and the heading names the target
```

```text
A reader west of Greenwich sees the right days
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/pickedDays\.westOfUtc\.test\.ts

a forecast of new items asks for the three picked days and names the target unchanged

None.

###### Obligations

None.

##### Covers

P1

```text
A manual forecast is answered with two chances, each with its own day and count
```

```text
Each day and each count is told with the chance it was answered with
```

```text
A reader knows how sure each day and each count is
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

each day and each count with the chance it was answered with

None.

###### Obligations

None.

##### Covers

P1

```text
A forecast of new items is answered with two chances, each with its own count
```

```text
Each count is told with the chance it was answered with
```

```text
A reader knows how sure each count is
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

each count with the chance it was answered with

None.

###### Obligations

None.

##### Covers

P5

```text
A reader switches between a number and Features while a result is shown
```

```text
The result is gone at once, both ways
```

```text
No figure stands beside an input it does not belong to
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing more as soon as the reader switches between a number and Features

None.

###### Obligations

None.

##### Covers

P5

```text
A reader picks a day and a Feature without work left
```

```text
No question
```

```text
A reader gets no forecast for nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing for Features that have no work left

None.

###### Obligations

None.

##### Covers

P5

```text
The last type is removed while a result is shown, then another type is chosen
```

```text
The result is gone, nothing is asked for the empty list, and the old result does not come back
```

```text
A reader never sees the count of a type that was removed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

nothing more once the last type is removed\, also when a type is chosen again

None.

###### Obligations

None.

##### Covers

P6

```text
An older manual forecast fails after a newer one was asked for
```

```text
No message
```

```text
A reader is not told of a failure that no longer matters
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

says nothing when a newer number has been asked for since

None.

###### Obligations

None.

##### Covers

P6

```text
An older forecast of new items fails after a newer one was asked for
```

```text
No message
```

```text
A reader is not told of a failure that no longer matters
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

says nothing when a newer choice has been asked for since

None.

###### Obligations

None.

### S2

##### Covers

P1

P7

```text
Ask the backtest of a leaf unit over the query interface for fixed periods and fixed draws, with each filter choice and with too little data
```

```text
The written-out figures that the old address gave before the move, and the same as that address gives now
```

```text
The backtest says the same as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_backtest\_gives\_the\_same\_figures\_as\_before

```text
the filter left out and the filter switched on were swapped, because both give the same answer for these settings
```

###### Obligations

None.

##### Covers

P4

```text
Ask a backtest at both sides of every date rule and with several rules broken at once
```

```text
Either the backtest or the first broken rule as a reason, never both, and no simulation when refused; the old address refuses with its sentence
```

```text
A backtest with dates that do not fit says why
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_backtest\_names\_the\_first\_date\_rule\_that\_is\_broken

```text
a reason outside these borders were reported in another order that no row combines
```

###### Obligations

None.

##### Covers

P1

P7

```text
Ask the reality check over the query interface with each filter choice and for histories that produce every reading
```

```text
The written-out figures and readings, the same as the old address gives
```

```text
The reality check says the same as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_reality\_check\_gives\_the\_same\_readings\_as\_before

```text
a reading that only the stand-in simulation produces were mapped wrongly for real draws
```

###### Obligations

None.

##### Covers

P10

```text
Run reality checks over the query interface and over the old address, with each filter choice, and send one that is refused
```

```text
One log line per check that runs, with the same words and filter value as today, and none for a refused one
```

```text
An operator finds each check in the log once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

An\_operator\_finds\_each\_reality\_check\_in\_the\_log\_once

```text
the line were written at another log level that the test logger also takes
```

###### Obligations

None.

##### Covers

P2

P3

```text
Ask both on an upper unit, without the right to read, for a unit that does not exist, and all four calculations in one request
```

```text
Null on an upper unit even with wrong dates, not allowed without the right, not found for a missing unit, four calculations answered and a fifth refused
```

```text
Nobody learns what they may not, and the whole tab can be asked at once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

Somebody\_without\_the\_right\_learns\_nothing\_of\_a\_backtest\_or\_a\_check

```text
an upper unit ran the calculation and then threw the answer away without writing a line
```

###### Obligations

None.

##### Covers

P4

```text
Turn each of the four refusal reasons into words
```

```text
The four sentences the server says today
```

```text
The reader sees the same words as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/backtestRefusalSentence\.test\.ts

A backtest that is refused says

```text
an unknown reason showed an empty message
```

###### Obligations

None.

##### Covers

P1

P5

P6

```text
Type and pick on the backtest form, empty the input while an answer is on its way, let answers arrive out of order, fail or refuse a run, change the unit
```

```text
Nothing asked before a change, only the newest question shown, an emptied input counts at once, a failed or refused run shows its message and keeps the last result, days travel as days
```

```text
The backtest never shows an answer to a question the reader has left
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/useBacktest\.test\.ts

A backtest whose input is empty once

```text
a half typed day were sent, because no row types a day
```

###### Obligations

None.

##### Covers

P1

P5

P6

```text
Press the reality check, press again while it runs, close the dialog or leave the tab before the answer, let it fail, and read each verdict
```

```text
Asked at once and once at a time, every verdict and gap in the words of today, the usage noted once and only for an answer the reader sees
```

```text
The reality check behaves and reads as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/useRealityCheck\.test\.ts

The reality check asks

```text
a level that sometimes, always or never held were mapped to one another, because the screen shows them alike
```

###### Obligations

None.

### S3

##### Covers

P8

```text
Ask for a new forecast of an upper unit, of a unit two levels up, and of leaf units that work for two, one and no units
```

```text
The answer gives the number of forecasts asked for, and exactly those units are queued once each
```

```text
The reader learns how many forecasts were asked for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

Asking\_forgets\_what\_the\_last\_forecast\_was\_made\_from\_and\_then\_queues\_the\_forecast

None.

###### Obligations





##### Covers

P9

```text
Ask twice, with the inputs remembered again in between
```

```text
The units are forgotten and then queued both times
```

```text
Asking again always leads to a new forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

Asking\_again\_with\_nothing\_changed\_leads\_to\_a\_new\_forecast

None.

###### Obligations



##### Covers

P12

```text
Ask without the right to change the unit, as a reader or a stranger, for a stored and a missing unit
```

```text
Not allowed, the same for both, nothing queued and nothing forgotten; the write right is enough
```

```text
Only somebody who may change a unit can ask for its forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

Without\_the\_right\_to\_change\_the\_unit\_nothing\_is\_asked\_for\_and\_nothing\_is\_forgotten

None.

###### Obligations

None.

##### Covers

P12

```text
Ask with the right for a unit that is not on the named level
```

```text
Not found, nothing queued and nothing forgotten
```

```text
A wrong number is reported and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

A\_unit\_that\_does\_not\_exist\_on\_its\_level\_is\_not\_found\_and\_nothing\_is\_forgotten

None.

###### Obligations


##### Covers

P11

P9

```text
Ask over the two old addresses
```

```text
404, 202 and 202 with the number as before; units forgotten and then queued
```

```text
Scripts that use the old addresses keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

The\_old\_addresses\_answer\_and\_ask\_as\_before

```text
the old address repeats the steps in its own code instead of asking the shared class, with the same answers
```

###### Obligations

None.

##### Covers

P11

```text
Read the API description
```

```text
The six forecast addresses are marked deprecated
```

```text
A client learns that the addresses will go
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/ForecastRoutesAreDeprecatedTest\.cs

All\_six\_forecast\_addresses\_are\_marked\_deprecated

```text
another address gains the mark; the existing count in MetricsRoutesAreDeprecatedTest catches that
```

###### Obligations


##### Covers

P8

P12

```text
The web app asks for a new forecast of a leaf unit and of an upper unit, and is refused
```

```text
One change is sent that names the unit, and the refusal reaches the page
```

```text
Asking from the page works and a failure shows as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/changes\/askForForecasts\.test\.ts

Asking for a new forecast

```text
a page still asks over the old address or drops the call; only the browser probe sees that
```

###### Obligations

None.

##### Covers

P1

```text
Ask a manual forecast
```

```text
The figures REST gave
```

```text
The same forecast as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_manual\_forecast\_gives\_the\_figures\_REST\_gave

None.

###### Obligations



##### Covers

P7

```text
Ask a forecast from too little data
```

```text
The forecast says so
```

```text
Too little data is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_manual\_forecast\_from\_too\_little\_data\_says\_so

None.

###### Obligations


##### Covers

P1

```text
Ask a forecast of new items over several times of day
```

```text
As many days and the same figures as REST
```

```text
The same forecast as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_new\_item\_forecast\_counts\_the\_days\_and\_gives\_the\_figures\_REST\_gave

None.

###### Obligations







##### Covers

P1

```text
Run a backtest of an allowed period
```

```text
The same figures as before
```

```text
The same backtest as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_backtest\_gives\_the\_same\_figures\_as\_before

None.

###### Obligations


##### Covers

P1

```text
Run a reality check with each filter choice
```

```text
The same figures as before
```

```text
The same check as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_reality\_check\_gives\_the\_same\_figures\_as\_before

None.

###### Obligations


##### Covers

P4

```text
Ask a backtest with dates on and past each border
```

```text
The first broken rule is named
```

```text
The reader learns why the dates do not fit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_backtest\_names\_the\_first\_date\_rule\_that\_is\_broken

None.

###### Obligations







##### Covers

P5

```text
An older answer comes last
```

```text
Only the newest shows
```

```text
No stale result
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

only the answer to the newest number when an older one comes last

None.

###### Obligations



##### Covers

P5

```text
The input is cleared while a run is out
```

```text
Nothing shows
```

```text
No result under an empty field
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing when the answer comes after the number was cleared

None.

###### Obligations


##### Covers

P6

```text
The newer run fails
```

```text
The last result stays
```

```text
A failure keeps what was shown
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

and leaves the last result under its own number and day

None.

###### Obligations


##### Covers

P5

```text
The unit changes while a run is out
```

```text
Nothing of the left unit shows
```

```text
No result of another unit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

nothing of the unit the reader has left

None.

###### Obligations


##### Covers

P2

```text
Check which types reach the access rule
```

```text
Only the listed ones
```

```text
Every new operation is guarded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P11

```text
Check who reaches the module
```

```text
Only the listed callers, through contracts
```

```text
The module stays separate
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

TheForecastingApplication\_IsReachedFromOutsideOnlyByTheApiTheCompositionRootRefinementAndTheListedTypes

None.

###### Obligations


##### Covers

P10

```text
Check what the reality check reaches
```

```text
No repository
```

```text
A check changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RealityCheckReadOnlyArchUnitTest\.cs

Nothing\_in\_the\_reality\_check\_can\_reach\_a\_repository

None.

###### Obligations


##### Covers

P11

```text
Check which tests start a web host
```

```text
Only the named ones
```

```text
The test run stays fast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

TestHostUseGuardTest

None.

###### Obligations


##### Covers

P8

```text
Build the schema
```

```text
It equals the committed file
```

```text
The web app is built from the true schema
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

None.

###### Obligations


##### Covers

P11

```text
Call the old reality check and backtest addresses
```

```text
They answer as before
```

```text
Scripts keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs

The\_single\_back\_test\_beside\_the\_check\_still\_answers\_as\_it\_did

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
For the same unit and the same input, the manual forecast, new item forecast, backtest and reality check show on their pages the same figures as before, apart from the variation that two runs of the same random forecast already have.
```

```text
The test fixes its own data and randomness, so it does not show whether a person who compares a real page, or the server answer, with the earlier REST answer for the same input sees the same labels and figures in all four forecasts.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A forecast that is asked for up to a picked day counts to exactly that calendar day, for any time of day and any time zone of the browser, both east and west of UTC.
```

```text
The test sets the clock and the time zone itself, so it does not show what a real browser sends for the picked day near midnight or at a change of daylight saving time.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Someone who may not read a unit and asks the server for one of these four forecasts gets the answer 'not allowed' and no forecast numbers, and the answer is the same for a unit number that does not exist.
```

```text
The test uses a prepared identity, so it does not show that no number, name or other hint about the unit appears anywhere in a full answer of the running server, or on the page of a really signed-in user.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Someone who may read and asks for one of these four forecasts with a unit number that does not exist gets the answer 'not found'.
```

```text
The test does not show what a person sees who opens the page of a missing unit in the web app, or whether all four forecasts of the running server use the same answer.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
On a level without its own throughput, each of the four forecasts is answered as 'not available' (null) to someone who may read the unit.
```

```text
The test uses a made level set, so it does not show what the pages of the web app show or send for a unit on such a level in a real installation.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
A backtest whose dates do not fit gives no result and says why, in the same words as before.
```

```text
The test checks the reasons it lists, so it does not show that each way of choosing dates on the page leads to a readable reason with exactly the earlier wording.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
When the input of a forecast on a page changes while an earlier forecast is still on its way, an earlier answer that arrives late does not replace the newer one.
```

```text
The test orders the answers itself, so it does not show the page on a slow connection with quick successive changes, for each of the four forecasts.
```

None.

None.

None.

#### E8

##### Promises

P6

```text
When a forecast fails, the page shows the same failure message as before.
```

```text
The test makes one kind of failure, so it does not show the message for a lost connection, a server error or a refused request on the running application.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
When a forecast fails, the last successful result stays on the page, under headings that describe the input of that result and not the input that failed.
```

```text
The test looks at chosen texts, so it does not show whether every heading, date and number that a person reads near the old result still belongs to it.
```

None.

None.

None.

#### E10

##### Promises

P7

```text
When there is too little data for a forecast, the server answer and the page say so as before, and do not present forecast figures as if they were real.
```

```text
The test builds its own thin data set, so it does not show what each of the four forecasts shows for a real unit with no or very little history.
```

None.

None.

None.

#### E11

##### Promises

P8

```text
Someone with write access to a unit can ask for a new forecast, and the answer says how many forecasts were asked for.
```

```text
The test reads the count from the answer, so it does not show that new forecasts then really appear, or what a person sees in the web app after asking.
```

None.

None.

None.

#### E12

##### Promises

P8

```text
Asking for a new forecast for a leaf unit asks for a new forecast of every unit that the leaf unit works for, and the number in the answer agrees with these.
```

```text
The test counts requests inside its own set-up, so it does not show that the pages of all those units show a newer forecast afterwards.
```

None.

None.

None.

#### E13

##### Promises

P9

```text
Each time someone with write access asks again for a new forecast, a new forecast is made, also when nothing changed since the last one.
```

```text
The test observes that the request is passed on, so it does not show that the running server does not skip a repeated or closely following request before a new forecast is stored.
```

None.

None.

None.

#### E14

##### Promises

P10

```text
Each reality check that is run can be found by an operator in the server log, with the same information as before.
```

```text
The test reads a captured logger, so it does not show that the entry appears in the log output of a running server at its normal log level.
```

None.

None.

None.

#### E15

##### Promises

P11

```text
The REST addresses of the forecasts still answer as before: the same requests give the same status codes and the same answer contents.
```

```text
The test calls chosen requests, so it does not show other inputs that an existing client sends, such as other date formats, times of day or invalid values.
```

None.

None.

None.

#### E16

##### Promises

P11

```text
The API description of the running server marks the REST addresses of the forecasts as deprecated.
```

```text
The test does not show that the published description marks every forecast address, and none that is not a forecast address, as a person who reads it would see.
```

None.

None.

None.

#### E17

##### Promises

P12

```text
Someone without write access who asks for a new forecast of an existing unit gets the answer 'not allowed', no forecast is asked for, and the stored forecasts stay as they were.
```

```text
The test watches its own stand-ins, so it does not show that the forecasts a reader sees on the running server are unchanged after the refused request.
```

None.

None.

None.

#### E18

##### Promises

P12

```text
Asking for a new forecast of a unit number that does not exist, by someone who would otherwise be allowed to, is answered 'not found', no forecast is asked for, and nothing stored is forgotten.
```

```text
The test checks one missing number, so it does not show that the forecasts of other units on the running server are unchanged afterwards.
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
Probe graphql-forecasts-show new-forecast (demo instance, 2026-12-29). GraphQL updateForecasts by writer: level1 no.1 leaf Team Zenith -> requested 2 (Apollo, Orion stored+refresh entries); level2 no.3 upper Apollo -> requested 1; level3 no.5 upper Artemis -> requested 1; two identical concurrent calls on level1 -> requested 2 both; refresh history: 4 entries, Orion second entry skipped=True success=True while stored forecast time for Orion changed (21:11:50 -> 21:12:24) and Apollo second entry skipped=False. REST POST forecast/update-portfolios-for-team/1 -> 202 body 2 with 2 new entries; REST POST forecast/update/3 -> 202 empty, 1 entry. Reader Sam: GraphQL level1 no.1 and level2 no.3 and level3 no.5 -> errors code not-allowed message 'You are not allowed to change this unit.' data null, no refresh entries, stored forecasts unchanged. Sam REST level1 -> 403 empty body, REST upper -> 403 empty. Writer missing units level1/2/3 no.987654 -> code not-found 'No such unit.' no entries. REST missing upper and missing leaf -> 404 RFC9110 problem json.
```

```text
Probe graphql-forecasts-show picked-day (picked day 2027-01-19). Writer/reader Sam may read level1 no.2 only. REST targetDate variants 2027-01-19, 2027-01-19T00:00:00, T23:59:59, T23:30+02:00 (-> 21:30Z), T00:30-08:00 (-> 08:30Z), T12:00Z: all status 200, same day, no-items manual figures 22/19/17/14, with 20 items whenForecasts 2027-01-17/20/23/26 and likelihood 67.17 identical across variants. GraphQL manualForecast targetDate 2027-01-19 (day): itemCounts 22/19/17/14 and with 20 items dates 2027-01-17/20/23/26 likelihood 67.17. GraphQL targetDate with a time-of-day string -> status 200 errors message 'LocalDate cannot coerce the given literal of type StringValue to a runtime value.' code none, path unit.manualForecast, data unit manualForecast null. newItemForecast REST from 2026-11-29 to 2026-12-29 target 2027-01-19 -> 95:29 85:25 70:23 50:20; REST 2026-11-29T23:00 to 2026-12-29T01:00 target 2027-01-19T23:30 -> 95:29 85:26 70:23 50:20; GraphQL newItemForecast -> 95:29 85:25 70:23 50:20. Sam GraphQL unit 1 (not readable) manualForecast and newItemForecast and backtest and realityCheck -> not-allowed 'You are not allowed to read this unit.' code not-allowed, data unit null; same for missing 987654; Alex missing -> not-found 'No such unit.' code not-found. GraphQL without sign-in -> 401 empty. REST Sam -> 404 RFC problem json for both stored and missing units.
```

```text
Probe graphql-forecasts-show same-results, Alex on level1 no.1 (Team Zenith), each question twice. Manual forecast remainingItems 20 targetDate 2027-01-28: REST and GraphQL both 200; REST likelihood 98.04, howManyForecasts 50:31 70:28 85:25 95:22; GraphQL itemCounts 31/28/25/22 likelihood 98.04 hasSufficientData true; whenForecasts 2027-01-17/20/23/26 in both (repeat runs identical). New item forecast (2026-11-29..2026-12-29 target 2027-01-28, types User Story+Bug): REST howManyForecasts 95:39 85:35 70:32 50:29; GraphQL itemCounts identical; likelihood null both. Backtest 2026-10-30..2026-11-29 vs hist 2026-08-01..2026-10-30: REST percentiles 50:31 70:28 85:25 95:22 actualThroughput 33 filterApplied false; GraphQL identical, refusal null. Reality check: REST denominator runsAttempted 16 runsEvaluated 16 levelsPerRun 4 scoresEvaluated 64, soundWindow determination AllWindowsAlike; GraphQL same numbers, determination ALL_WINDOWS_ALIKE; levelCoverage heldCount 14/16/16/16 in both; REST reading SometimesHeld/AlwaysHeld, GraphQL enum SOMETIMES_HELD/ALWAYS_HELD (GraphQL query selected no expectedHeldCount field). All repeats identical.
```

```text
Probe graphql-forecasts-show page-requests (browser on level1 no.1 forecast page, 4 clock/timezone runs). Each run: sent POST /api/graphql ForecastInputCandidates, ManualForecast (remainingItems 20, targetDate 2027-05-28, filter AS_CONFIGURED), NewItemForecast (historyFrom/historyTo local today-30..today, targetDate local today+30, itemTypes User Story), RealityCheck (filter AS_CONFIGURED). UTC: historyFrom 2026-11-29 to 2026-12-29, target 2027-01-28, page shows When 20 items 1/26 1/23 1/20 1/17/2027; 135/143/149/157 by 5/28/2027; NI User Story 26/29/33/36; backtest start 11/28/2026; reality check dialog 16 scenarios 64 forecasts, 50th Risky 88% (14 of 16). America/Los_Angeles: same ManualForecast, same figures; NewItem 2026-11-29..2026-12-29 target 2027-01-28. Pacific/Auckland: NewItem historyFrom 2026-11-30 to 2026-12-30 target 2027-01-29 (local day); NI counts 27/30/33/38; backtest start 11/29/2026. Europe/Zurich clock 2027-03-27T23:30+01:00: NewItem historyFrom 2027-02-25 to 2027-03-27 target 2027-04-26; NI counts 0/0/0/0; backtest start 02/24/2027; manual targetDate 2027-05-28 sent. Messages none in all runs. Browser sent no REST forecast request in these runs. Page clock held runs (LA, 2026-12-29T22:50Z) identical to UTC run. Column ordering labels were not fully captured in the probe text.
```

### E2

met

#### Observations

```text
Probe graphql-forecasts-show picked-day (picked day 2027-01-19). Writer/reader Sam may read level1 no.2 only. REST targetDate variants 2027-01-19, 2027-01-19T00:00:00, T23:59:59, T23:30+02:00 (-> 21:30Z), T00:30-08:00 (-> 08:30Z), T12:00Z: all status 200, same day, no-items manual figures 22/19/17/14, with 20 items whenForecasts 2027-01-17/20/23/26 and likelihood 67.17 identical across variants. GraphQL manualForecast targetDate 2027-01-19 (day): itemCounts 22/19/17/14 and with 20 items dates 2027-01-17/20/23/26 likelihood 67.17. GraphQL targetDate with a time-of-day string -> status 200 errors message 'LocalDate cannot coerce the given literal of type StringValue to a runtime value.' code none, path unit.manualForecast, data unit manualForecast null. newItemForecast REST from 2026-11-29 to 2026-12-29 target 2027-01-19 -> 95:29 85:25 70:23 50:20; REST 2026-11-29T23:00 to 2026-12-29T01:00 target 2027-01-19T23:30 -> 95:29 85:26 70:23 50:20; GraphQL newItemForecast -> 95:29 85:25 70:23 50:20. Sam GraphQL unit 1 (not readable) manualForecast and newItemForecast and backtest and realityCheck -> not-allowed 'You are not allowed to read this unit.' code not-allowed, data unit null; same for missing 987654; Alex missing -> not-found 'No such unit.' code not-found. GraphQL without sign-in -> 401 empty. REST Sam -> 404 RFC problem json for both stored and missing units.
```

```text
Probe graphql-forecasts-show page-requests (browser on level1 no.1 forecast page, 4 clock/timezone runs). Each run: sent POST /api/graphql ForecastInputCandidates, ManualForecast (remainingItems 20, targetDate 2027-05-28, filter AS_CONFIGURED), NewItemForecast (historyFrom/historyTo local today-30..today, targetDate local today+30, itemTypes User Story), RealityCheck (filter AS_CONFIGURED). UTC: historyFrom 2026-11-29 to 2026-12-29, target 2027-01-28, page shows When 20 items 1/26 1/23 1/20 1/17/2027; 135/143/149/157 by 5/28/2027; NI User Story 26/29/33/36; backtest start 11/28/2026; reality check dialog 16 scenarios 64 forecasts, 50th Risky 88% (14 of 16). America/Los_Angeles: same ManualForecast, same figures; NewItem 2026-11-29..2026-12-29 target 2027-01-28. Pacific/Auckland: NewItem historyFrom 2026-11-30 to 2026-12-30 target 2027-01-29 (local day); NI counts 27/30/33/38; backtest start 11/29/2026. Europe/Zurich clock 2027-03-27T23:30+01:00: NewItem historyFrom 2027-02-25 to 2027-03-27 target 2027-04-26; NI counts 0/0/0/0; backtest start 02/24/2027; manual targetDate 2027-05-28 sent. Messages none in all runs. Browser sent no REST forecast request in these runs. Page clock held runs (LA, 2026-12-29T22:50Z) identical to UTC run. Column ordering labels were not fully captured in the probe text.
```

### E3

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (demo instance, 2026-12-29). GraphQL updateForecasts by writer: level1 no.1 leaf Team Zenith -> requested 2 (Apollo, Orion stored+refresh entries); level2 no.3 upper Apollo -> requested 1; level3 no.5 upper Artemis -> requested 1; two identical concurrent calls on level1 -> requested 2 both; refresh history: 4 entries, Orion second entry skipped=True success=True while stored forecast time for Orion changed (21:11:50 -> 21:12:24) and Apollo second entry skipped=False. REST POST forecast/update-portfolios-for-team/1 -> 202 body 2 with 2 new entries; REST POST forecast/update/3 -> 202 empty, 1 entry. Reader Sam: GraphQL level1 no.1 and level2 no.3 and level3 no.5 -> errors code not-allowed message 'You are not allowed to change this unit.' data null, no refresh entries, stored forecasts unchanged. Sam REST level1 -> 403 empty body, REST upper -> 403 empty. Writer missing units level1/2/3 no.987654 -> code not-found 'No such unit.' no entries. REST missing upper and missing leaf -> 404 RFC9110 problem json.
```

```text
Probe graphql-forecasts-show picked-day (picked day 2027-01-19). Writer/reader Sam may read level1 no.2 only. REST targetDate variants 2027-01-19, 2027-01-19T00:00:00, T23:59:59, T23:30+02:00 (-> 21:30Z), T00:30-08:00 (-> 08:30Z), T12:00Z: all status 200, same day, no-items manual figures 22/19/17/14, with 20 items whenForecasts 2027-01-17/20/23/26 and likelihood 67.17 identical across variants. GraphQL manualForecast targetDate 2027-01-19 (day): itemCounts 22/19/17/14 and with 20 items dates 2027-01-17/20/23/26 likelihood 67.17. GraphQL targetDate with a time-of-day string -> status 200 errors message 'LocalDate cannot coerce the given literal of type StringValue to a runtime value.' code none, path unit.manualForecast, data unit manualForecast null. newItemForecast REST from 2026-11-29 to 2026-12-29 target 2027-01-19 -> 95:29 85:25 70:23 50:20; REST 2026-11-29T23:00 to 2026-12-29T01:00 target 2027-01-19T23:30 -> 95:29 85:26 70:23 50:20; GraphQL newItemForecast -> 95:29 85:25 70:23 50:20. Sam GraphQL unit 1 (not readable) manualForecast and newItemForecast and backtest and realityCheck -> not-allowed 'You are not allowed to read this unit.' code not-allowed, data unit null; same for missing 987654; Alex missing -> not-found 'No such unit.' code not-found. GraphQL without sign-in -> 401 empty. REST Sam -> 404 RFC problem json for both stored and missing units.
```

### E4

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (demo instance, 2026-12-29). GraphQL updateForecasts by writer: level1 no.1 leaf Team Zenith -> requested 2 (Apollo, Orion stored+refresh entries); level2 no.3 upper Apollo -> requested 1; level3 no.5 upper Artemis -> requested 1; two identical concurrent calls on level1 -> requested 2 both; refresh history: 4 entries, Orion second entry skipped=True success=True while stored forecast time for Orion changed (21:11:50 -> 21:12:24) and Apollo second entry skipped=False. REST POST forecast/update-portfolios-for-team/1 -> 202 body 2 with 2 new entries; REST POST forecast/update/3 -> 202 empty, 1 entry. Reader Sam: GraphQL level1 no.1 and level2 no.3 and level3 no.5 -> errors code not-allowed message 'You are not allowed to change this unit.' data null, no refresh entries, stored forecasts unchanged. Sam REST level1 -> 403 empty body, REST upper -> 403 empty. Writer missing units level1/2/3 no.987654 -> code not-found 'No such unit.' no entries. REST missing upper and missing leaf -> 404 RFC9110 problem json.
```

```text
Probe graphql-forecasts-show picked-day (picked day 2027-01-19). Writer/reader Sam may read level1 no.2 only. REST targetDate variants 2027-01-19, 2027-01-19T00:00:00, T23:59:59, T23:30+02:00 (-> 21:30Z), T00:30-08:00 (-> 08:30Z), T12:00Z: all status 200, same day, no-items manual figures 22/19/17/14, with 20 items whenForecasts 2027-01-17/20/23/26 and likelihood 67.17 identical across variants. GraphQL manualForecast targetDate 2027-01-19 (day): itemCounts 22/19/17/14 and with 20 items dates 2027-01-17/20/23/26 likelihood 67.17. GraphQL targetDate with a time-of-day string -> status 200 errors message 'LocalDate cannot coerce the given literal of type StringValue to a runtime value.' code none, path unit.manualForecast, data unit manualForecast null. newItemForecast REST from 2026-11-29 to 2026-12-29 target 2027-01-19 -> 95:29 85:25 70:23 50:20; REST 2026-11-29T23:00 to 2026-12-29T01:00 target 2027-01-19T23:30 -> 95:29 85:26 70:23 50:20; GraphQL newItemForecast -> 95:29 85:25 70:23 50:20. Sam GraphQL unit 1 (not readable) manualForecast and newItemForecast and backtest and realityCheck -> not-allowed 'You are not allowed to read this unit.' code not-allowed, data unit null; same for missing 987654; Alex missing -> not-found 'No such unit.' code not-found. GraphQL without sign-in -> 401 empty. REST Sam -> 404 RFC problem json for both stored and missing units.
```

```text
Probe graphql-forecasts-show backtest-reasons (Team Zenith, level1 no.1, today 2026-12-29). Backtest date rules, REST 400 text vs GraphQL refusal reason, each: start 13 days ago -> REST 'StartDate must be at least 14 days in the past.' / GraphQL backtest null, refusal START_TOO_RECENT; start 14 days ago end +14 -> both OK (REST percentiles 14/12/10/8; GraphQL same, actualThroughput 18); end 13 days after start -> REST 'EndDate must be at least 14 days after StartDate.' / PERIOD_TOO_SHORT; history end after start -> REST 'HistoricalEndDate must not be after StartDate.' / HISTORY_ENDS_AFTER_START; history start==end -> REST 'HistoricalStartDate must be before HistoricalEndDate.' / HISTORY_START_NOT_BEFORE_ITS_END; history start after end -> same pair; start in future and everything wrong -> REST 'StartDate must be at least 14 days in the past.' (first rule only) / START_TOO_RECENT. REST returns HTTP 400 text body for each; GraphQL returns HTTP 200 with refusal object. Refusals are server answers: the page sentence was not observed in this probe.
```

### E5

met

#### Observations

```text
Probe graphql-forecasts-show many-at-once (Alex, level1 no.1). Manual forecasts per request: 1 -> 200 389 chars data; 2 -> 200 759 chars; 4 -> 200 1499 chars data; 5 -> 200 errors message 'The maximum allowed field cost was exceeded.' code HC0047 fieldCost 1020 max 1000; 9 -> same error fieldCost 1828; one request with the four kinds -> 200 data with manualForecast and others.
```

```text
Probe graphql-forecasts-show other-levels (Alex). Level1 no.1: GraphQL manualForecast, newItemForecast, backtest, realityCheck return data (figures 1/26 etc. as before in other topics). Level2 no.3 (upper, Apollo) and level3 no.5 (upper, Artemis): GraphQL manualForecast null, newItemForecast null, backtest null, realityCheck null (200). REST level2/level3 forecast addresses 404 RFC problem json, REST level1 answers data. Upper units show null, not 'not available' text.
```

### E6

met

#### Observations

```text
Probe graphql-forecasts-show page-before (earlier pages = commit 03ffa25e8 built beside current pages, same server, same data; 48 outcomes each side, about 6 min).
Connection lost and 500, ManualForecast/Backtest/NewItem/RealityCheck: message THE SAME ('Network Error', 'Internal Server Error').
Refused request (no read), all four forecasts: message DIFFERENT. Earlier: 'Request failed with status code 404' (REST 404). Current: 'You are not allowed to read this unit.' (GraphQL not-allowed). RealityCheck dialog same difference. This is a refusal, not an unexpected server error; the page text changed.
NewItemForecast connection lost / 500 / refused: heading of kept result DIFFERENT. Earlier heading after failure read 'User Story, Bug' (the failed input) over the User Story figures; current heading 'User Story' (input of kept result). Current is the corrected heading.
Backtest dates: 'start 5 days ago', 'end 5 days after start', 'history ends after start' ('HistoricalEndDate must not be after StartDate.'), 'history starts after it ends' ('HistoricalStartDate must be before HistoricalEndDate.'): message THE SAME, result shown THE SAME (no result).
Note: first two date rows show message 'none' and no result in both pages.
No history (level1 unit 990): 20 remaining items, target date, new item, backtest, everything asked: page text THE SAME; message none; 'When will 20 Work Items be done? 12/29/2026' in both. Reality check on no history: 'None of the 16 scenarios could be backtested ... Not tested' THE SAME.

```

```text
Probe graphql-forecasts-show backtest-reasons (server answers, leaf level1 n1, fixed dates).
start 13 days ago (rule: start at least 14 days past): REST 400 'StartDate must be at least 14 days in the past.'; GraphQL 200 backtest null, refusal reason START_TOO_RECENT.
start 14 days ago, end 14 days later (fits): REST 200 percentiles 14/12/10/8, actualThroughput 18; GraphQL 200 percentiles 14/12/10/8, actualThroughput 18, no refusal. Same figures.
end 13 days after start: REST 400 'EndDate must be at least 14 days after StartDate.'; GraphQL refusal PERIOD_TOO_SHORT.
history ends after start: REST 400 'HistoricalEndDate must not be after StartDate.'; GraphQL refusal HISTORY_ENDS_AFTER_START.
history starts on the day it ends: REST 400 'HistoricalStartDate must be before HistoricalEndDate.'; GraphQL refusal HISTORY_START_NOT_BEFORE_ITS_END.
history starts after it ends: REST 400 same sentence as previous; GraphQL refusal HISTORY_START_NOT_BEFORE_ITS_END.
start in future and everything wrong: REST 400 'StartDate must be at least 14 days in the past.'; GraphQL refusal START_TOO_RECENT (first broken rule reported).

```

```text
Commit 192b22101 (product same as 79ac83e44; only Scripts/examine changed). Probe graphql-forecasts-show page-before, new window filled. Earlier pages = 03ffa25e8 beside current, same server, same data.
Four refused backtest dates on the page (start 5 days ago; end 5 days after start; history ends after start; history starts after it ends): message THE SAME (e.g. 'StartDate must be at least 14 days in the past.', 'EndDate must be at least 14 days after StartDate.', 'HistoricalEndDate must not be after StartDate.', 'HistoricalStartDate must be before HistoricalEndDate.'); date fields marked wrong THE SAME (2 fields); earlier fitting-dates result still shown THE SAME (yes).
Refused request (no read) for ManualForecast, NewItem, Backtest, RealityCheck: message DIFFERENT: earlier 'Request failed with status code 404', now 'You are not allowed to read this unit.'.
NewItem failure headings: earlier heading read 'User Story, Bug' over User Story figures; now 'User Story' (DIFFERENT, corrected).
Connection lost / 500 messages THE SAME. No-history rows (unit 990): all THE SAME, 12/29/2026 dates, no message.

```

### E7

met

#### Observations

```text
Probe graphql-forecasts-show page-late (leaf Team Zenith, level1 n1; browser, held answers 8 s).
ManualForecast: input 11 answer held; input changed to 77; 77 answer returned; held 11 answer then let through: page shows '77 Work Items' result (3/29/2027 ...) both while held (77 shown) and after held arrived. Late 11 did not replace 77.
NewItemForecast: first input (itemTypes User Story) held; second input (User Story, Bug, 2027-03-30) returned; after held answer arrived page still shows '88/93/99/106 Work Items until 2027-03-30' (newer).
Backtest: first input (historicalStart 2026-10-19) held; second (2026-09-09) returned; after held arrived page shows the 9/9-11/27 historical range result (newer), 'Actual 31, 50% 32'.
RealityCheck: first run held; after held arrived dialog shows result of the single run; 'messages: none' before and after.
All four: 'messages: none'. No stale input heading observed in these captures.

```

```text
Probe graphql-forecasts-show page-late-check (leaf level1 n1; RealityCheck held 8 s).
Step A: RealityCheck filter ON sent and held; filter switched OFF and RealityCheck filter OFF sent and answered.
While ON held: page dialog shows OFF result (1 week horizon 8 Work Items completed; 50th Risky 88%(14 of 16)).
After held ON answer arrived: page still shows OFF result (8 completed, 88%). Late ON did not replace newer OFF.
Step B (comparison, run alone): filter ON gives different figures (50th 38% (6 of 16); 1 week horizon 5 completed; 14 days cross marks). Shows ON and OFF differ, so the held-then-discarded ON answer was a distinct result.

```

### E8

unmet

#### Observations

```text
Probe graphql-forecasts-show page-failures (leaf level1 n1). Each kind: one success, then input change that fails.
Failure kinds: connection lost -> 'Network Error'; server 500 -> 'Internal Server Error'; refusal (no read) -> 'You are not allowed to read this unit.'
ManualForecast (3 kinds): after failure page keeps 'When will 11 Work Items be done?' result (heading input 11 of the success). messages line shows the failure text.
NewItemForecast (3 kinds): after failure keeps 'How many User Story Work Items will you add until 2027-01-28?' (User Story only, the successful input); messages line shows the failure text.
Backtest (3 kinds): after failure keeps 'Backtest Results Period 11/28 to 12/28 (historical 10/19 to 11/27)' of the success; failure text printed in the Actual Throughput cell and messages line.
RealityCheck (3 kinds): no kept result; the dialog shows only heading and failure text with buttons Run again / Close (the exempt case).
Observed kept headings match the successful input in every case; no heading reads the failed input.

```

```text
Probe graphql-forecasts-show page-before (earlier pages = commit 03ffa25e8 built beside current pages, same server, same data; 48 outcomes each side, about 6 min).
Connection lost and 500, ManualForecast/Backtest/NewItem/RealityCheck: message THE SAME ('Network Error', 'Internal Server Error').
Refused request (no read), all four forecasts: message DIFFERENT. Earlier: 'Request failed with status code 404' (REST 404). Current: 'You are not allowed to read this unit.' (GraphQL not-allowed). RealityCheck dialog same difference. This is a refusal, not an unexpected server error; the page text changed.
NewItemForecast connection lost / 500 / refused: heading of kept result DIFFERENT. Earlier heading after failure read 'User Story, Bug' (the failed input) over the User Story figures; current heading 'User Story' (input of kept result). Current is the corrected heading.
Backtest dates: 'start 5 days ago', 'end 5 days after start', 'history ends after start' ('HistoricalEndDate must not be after StartDate.'), 'history starts after it ends' ('HistoricalStartDate must be before HistoricalEndDate.'): message THE SAME, result shown THE SAME (no result).
Note: first two date rows show message 'none' and no result in both pages.
No history (level1 unit 990): 20 remaining items, target date, new item, backtest, everything asked: page text THE SAME; message none; 'When will 20 Work Items be done? 12/29/2026' in both. Reality check on no history: 'None of the 16 scenarios could be backtested ... Not tested' THE SAME.

```

```text
Commit 192b22101 (product same as 79ac83e44; only Scripts/examine changed). Probe graphql-forecasts-show page-before, new window filled. Earlier pages = 03ffa25e8 beside current, same server, same data.
Four refused backtest dates on the page (start 5 days ago; end 5 days after start; history ends after start; history starts after it ends): message THE SAME (e.g. 'StartDate must be at least 14 days in the past.', 'EndDate must be at least 14 days after StartDate.', 'HistoricalEndDate must not be after StartDate.', 'HistoricalStartDate must be before HistoricalEndDate.'); date fields marked wrong THE SAME (2 fields); earlier fitting-dates result still shown THE SAME (yes).
Refused request (no read) for ManualForecast, NewItem, Backtest, RealityCheck: message DIFFERENT: earlier 'Request failed with status code 404', now 'You are not allowed to read this unit.'.
NewItem failure headings: earlier heading read 'User Story, Bug' over User Story figures; now 'User Story' (DIFFERENT, corrected).
Connection lost / 500 messages THE SAME. No-history rows (unit 990): all THE SAME, 12/29/2026 dates, no message.

```

product_violation

#### Waiver

None.

### E9

met

#### Observations

```text
Probe graphql-forecasts-show page-failures (leaf level1 n1). Each kind: one success, then input change that fails.
Failure kinds: connection lost -> 'Network Error'; server 500 -> 'Internal Server Error'; refusal (no read) -> 'You are not allowed to read this unit.'
ManualForecast (3 kinds): after failure page keeps 'When will 11 Work Items be done?' result (heading input 11 of the success). messages line shows the failure text.
NewItemForecast (3 kinds): after failure keeps 'How many User Story Work Items will you add until 2027-01-28?' (User Story only, the successful input); messages line shows the failure text.
Backtest (3 kinds): after failure keeps 'Backtest Results Period 11/28 to 12/28 (historical 10/19 to 11/27)' of the success; failure text printed in the Actual Throughput cell and messages line.
RealityCheck (3 kinds): no kept result; the dialog shows only heading and failure text with buttons Run again / Close (the exempt case).
Observed kept headings match the successful input in every case; no heading reads the failed input.

```

```text
Probe graphql-forecasts-show page-before (earlier pages = commit 03ffa25e8 built beside current pages, same server, same data; 48 outcomes each side, about 6 min).
Connection lost and 500, ManualForecast/Backtest/NewItem/RealityCheck: message THE SAME ('Network Error', 'Internal Server Error').
Refused request (no read), all four forecasts: message DIFFERENT. Earlier: 'Request failed with status code 404' (REST 404). Current: 'You are not allowed to read this unit.' (GraphQL not-allowed). RealityCheck dialog same difference. This is a refusal, not an unexpected server error; the page text changed.
NewItemForecast connection lost / 500 / refused: heading of kept result DIFFERENT. Earlier heading after failure read 'User Story, Bug' (the failed input) over the User Story figures; current heading 'User Story' (input of kept result). Current is the corrected heading.
Backtest dates: 'start 5 days ago', 'end 5 days after start', 'history ends after start' ('HistoricalEndDate must not be after StartDate.'), 'history starts after it ends' ('HistoricalStartDate must be before HistoricalEndDate.'): message THE SAME, result shown THE SAME (no result).
Note: first two date rows show message 'none' and no result in both pages.
No history (level1 unit 990): 20 remaining items, target date, new item, backtest, everything asked: page text THE SAME; message none; 'When will 20 Work Items be done? 12/29/2026' in both. Reality check on no history: 'None of the 16 scenarios could be backtested ... Not tested' THE SAME.

```

```text
Commit 192b22101 (product same as 79ac83e44; only Scripts/examine changed). Probe graphql-forecasts-show page-before, new window filled. Earlier pages = 03ffa25e8 beside current, same server, same data.
Four refused backtest dates on the page (start 5 days ago; end 5 days after start; history ends after start; history starts after it ends): message THE SAME (e.g. 'StartDate must be at least 14 days in the past.', 'EndDate must be at least 14 days after StartDate.', 'HistoricalEndDate must not be after StartDate.', 'HistoricalStartDate must be before HistoricalEndDate.'); date fields marked wrong THE SAME (2 fields); earlier fitting-dates result still shown THE SAME (yes).
Refused request (no read) for ManualForecast, NewItem, Backtest, RealityCheck: message DIFFERENT: earlier 'Request failed with status code 404', now 'You are not allowed to read this unit.'.
NewItem failure headings: earlier heading read 'User Story, Bug' over User Story figures; now 'User Story' (DIFFERENT, corrected).
Connection lost / 500 messages THE SAME. No-history rows (unit 990): all THE SAME, 12/29/2026 dates, no message.

```

### E10

unmet

#### Observations

```text
Probe graphql-forecasts-show page-before (earlier pages = commit 03ffa25e8 built beside current pages, same server, same data; 48 outcomes each side, about 6 min).
Connection lost and 500, ManualForecast/Backtest/NewItem/RealityCheck: message THE SAME ('Network Error', 'Internal Server Error').
Refused request (no read), all four forecasts: message DIFFERENT. Earlier: 'Request failed with status code 404' (REST 404). Current: 'You are not allowed to read this unit.' (GraphQL not-allowed). RealityCheck dialog same difference. This is a refusal, not an unexpected server error; the page text changed.
NewItemForecast connection lost / 500 / refused: heading of kept result DIFFERENT. Earlier heading after failure read 'User Story, Bug' (the failed input) over the User Story figures; current heading 'User Story' (input of kept result). Current is the corrected heading.
Backtest dates: 'start 5 days ago', 'end 5 days after start', 'history ends after start' ('HistoricalEndDate must not be after StartDate.'), 'history starts after it ends' ('HistoricalStartDate must be before HistoricalEndDate.'): message THE SAME, result shown THE SAME (no result).
Note: first two date rows show message 'none' and no result in both pages.
No history (level1 unit 990): 20 remaining items, target date, new item, backtest, everything asked: page text THE SAME; message none; 'When will 20 Work Items be done? 12/29/2026' in both. Reality check on no history: 'None of the 16 scenarios could be backtested ... Not tested' THE SAME.

```

```text
Probe graphql-forecasts-show too-little-data (level1 n990 'No history' no items; n1 Team Zenith with history). Server answers only, current build.
n990 manual forecast REST: 200, likelihood null, whenForecasts all expectedDate 2026-12-29 (today), itemCounts 0. GraphQL: dates all 2026-12-29, counts 0. No refusal or insufficiency flag in the manual answer.
n990 new item forecast REST: 200, whenForecasts [], howManyForecasts all value 0, hasSufficientData TRUE. GraphQL: counts 0 all.
n990 backtest REST 200 percentiles all 0 actualThroughput 0; GraphQL 200 counts 0, refusal null.
n990 reality check REST: runsEvaluated 0, scoresEvaluated 0, soundWindowDays []; GraphQL runsEvaluated 0, determination NOT_ENOUGH_EVIDENCE, levelCoverage NOT_EVALUATED.
n1 manual REST likelihood 98.04, dates 2027-01-17..26, counts 31; GraphQL same dates; new item REST hasSufficientData TRUE values 39/35/32/29; GraphQL same; backtest REST 31/28/25/22 actual 33, GraphQL same; reality check runsEvaluated 16 ALL_WINDOWS_ALIKE.
Backtest with history before first item (historicalStart 2016-01-16): REST 200 percentiles 0 actualThroughput 33 ; GraphQL refusal null, counts 0.

```

```text
Probe page-readers: Alex no-history unit 990 page: 12/29/2026 dates for 20 items, messages none, same text as page-before (THE SAME). Missing unit 987654 page: unavailable message. Sam unreadable unit: unavailable message; Sam readable unit: manual 1/26..1/17 result, messages none. Last Updated label 10:26:27 PM, unchanged by probe.

```

```text
Commit 192b22101 (product same as 79ac83e44; only Scripts/examine changed). Probe graphql-forecasts-show page-before, new window filled. Earlier pages = 03ffa25e8 beside current, same server, same data.
Four refused backtest dates on the page (start 5 days ago; end 5 days after start; history ends after start; history starts after it ends): message THE SAME (e.g. 'StartDate must be at least 14 days in the past.', 'EndDate must be at least 14 days after StartDate.', 'HistoricalEndDate must not be after StartDate.', 'HistoricalStartDate must be before HistoricalEndDate.'); date fields marked wrong THE SAME (2 fields); earlier fitting-dates result still shown THE SAME (yes).
Refused request (no read) for ManualForecast, NewItem, Backtest, RealityCheck: message DIFFERENT: earlier 'Request failed with status code 404', now 'You are not allowed to read this unit.'.
NewItem failure headings: earlier heading read 'User Story, Bug' over User Story figures; now 'User Story' (DIFFERENT, corrected).
Connection lost / 500 messages THE SAME. No-history rows (unit 990): all THE SAME, 12/29/2026 dates, no message.

```

expectation_defect

#### Waiver

None.

### E11

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (fixed draws, demo data, 2026-12-29), public GraphQL and REST, run once, sequential.
1. Writer (Alex) GraphQL updateForecasts level1 n1 (leaf): status 200, requested 2; refresh history 2 new entries (Apollo, Orion); stored newest for Apollo and Orion changed; Artemis unchanged.
2. Writer GraphQL level2 n3 (Apollo): requested 1; 1 new entry Apollo; Orion unchanged.
3. Writer GraphQL level3 n5 (Artemis): requested 1; 1 new entry Artemis.
4. Writer GraphQL level1 n1 twice at once (7 ms apart), nothing changed: answers requested 2 and requested 2; refresh history 4 entries: Orion skipped=False x1, Orion skipped=True x1, Apollo not skipped x2. Stored newest for Orion and Apollo updated. ONE of the two Orion requests was recorded skipped=True and produced no new forecast entry.
5. Writer GraphQL level1 n1 again after the previous ended: requested 2; 2 new entries, neither skipped.
6. Writer REST POST forecast/update-portfolios-for-team/1 (leaf): 202 body 2; 2 new entries, neither skipped.
7. Writer REST same request twice at once: 202 body 2 both; 4 entries, one Orion entry skipped=True (same pattern as 4).
8. Writer REST POST forecast/update/3 (upper): 202 empty body; 1 new entry Apollo.
9. Reader (Sam) GraphQL updateForecasts level1 n1 and level2 n3 and level3 n5 (not readable): error not-allowed, data null, 0 new entries, stored forecasts unchanged.
10. Reader REST level1 leaf and REST upper unit: 403 empty body, 0 new entries, stored unchanged.
11. Writer GraphQL level1/2/3 number 987654 (missing): error not-found 'No such unit.', 0 entries, stored unchanged.
12. REST missing upper unit and missing leaf unit: 404 problem+json, 0 entries, stored unchanged.

```

```text
Probe graphql-forecasts-show page-update (level1 n1 leaf; level2 pages n3 Apollo and n4 Orion read before and after).
Leaf save (Feature WIP limit quick settings): UpdateForecasts sent, answered 200 requested 2; refresh history new entries Orion and Apollo; stored newest for Apollo and Orion changed to the new time; Artemis/Odyssey unchanged; leaf page after save: messages none.
Level-2 page Apollo (n3): before 9 days shown, first ones 12/29, 10/6 x4, 12/19; after 33 days shown, last first-one 1/4/2027. Changed.
Level-2 page Orion (n4): before 13 days shown; after 105 days shown, last first-one 1/16/2027. Changed.
Both level-2 pages show 'Last Updated on 12/29/2026, 10:21:45 PM' before and after the save, although forecasts were stored at about 22:22; the label did not move with the new forecast.
Apollo (n3) own save: requested 1; refresh 1 entry Apollo; Orion stored time changed as a side effect of the leaf save; Apollo page after 33 days shown; page messages none.

```

### E12

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (fixed draws, demo data, 2026-12-29), public GraphQL and REST, run once, sequential.
1. Writer (Alex) GraphQL updateForecasts level1 n1 (leaf): status 200, requested 2; refresh history 2 new entries (Apollo, Orion); stored newest for Apollo and Orion changed; Artemis unchanged.
2. Writer GraphQL level2 n3 (Apollo): requested 1; 1 new entry Apollo; Orion unchanged.
3. Writer GraphQL level3 n5 (Artemis): requested 1; 1 new entry Artemis.
4. Writer GraphQL level1 n1 twice at once (7 ms apart), nothing changed: answers requested 2 and requested 2; refresh history 4 entries: Orion skipped=False x1, Orion skipped=True x1, Apollo not skipped x2. Stored newest for Orion and Apollo updated. ONE of the two Orion requests was recorded skipped=True and produced no new forecast entry.
5. Writer GraphQL level1 n1 again after the previous ended: requested 2; 2 new entries, neither skipped.
6. Writer REST POST forecast/update-portfolios-for-team/1 (leaf): 202 body 2; 2 new entries, neither skipped.
7. Writer REST same request twice at once: 202 body 2 both; 4 entries, one Orion entry skipped=True (same pattern as 4).
8. Writer REST POST forecast/update/3 (upper): 202 empty body; 1 new entry Apollo.
9. Reader (Sam) GraphQL updateForecasts level1 n1 and level2 n3 and level3 n5 (not readable): error not-allowed, data null, 0 new entries, stored forecasts unchanged.
10. Reader REST level1 leaf and REST upper unit: 403 empty body, 0 new entries, stored unchanged.
11. Writer GraphQL level1/2/3 number 987654 (missing): error not-found 'No such unit.', 0 entries, stored unchanged.
12. REST missing upper unit and missing leaf unit: 404 problem+json, 0 entries, stored unchanged.

```

```text
Probe graphql-forecasts-show page-update (level1 n1 leaf; level2 pages n3 Apollo and n4 Orion read before and after).
Leaf save (Feature WIP limit quick settings): UpdateForecasts sent, answered 200 requested 2; refresh history new entries Orion and Apollo; stored newest for Apollo and Orion changed to the new time; Artemis/Odyssey unchanged; leaf page after save: messages none.
Level-2 page Apollo (n3): before 9 days shown, first ones 12/29, 10/6 x4, 12/19; after 33 days shown, last first-one 1/4/2027. Changed.
Level-2 page Orion (n4): before 13 days shown; after 105 days shown, last first-one 1/16/2027. Changed.
Both level-2 pages show 'Last Updated on 12/29/2026, 10:21:45 PM' before and after the save, although forecasts were stored at about 22:22; the label did not move with the new forecast.
Apollo (n3) own save: requested 1; refresh 1 entry Apollo; Orion stored time changed as a side effect of the leaf save; Apollo page after 33 days shown; page messages none.

```

### E13

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (fixed draws, demo data, 2026-12-29), public GraphQL and REST, run once, sequential.
1. Writer (Alex) GraphQL updateForecasts level1 n1 (leaf): status 200, requested 2; refresh history 2 new entries (Apollo, Orion); stored newest for Apollo and Orion changed; Artemis unchanged.
2. Writer GraphQL level2 n3 (Apollo): requested 1; 1 new entry Apollo; Orion unchanged.
3. Writer GraphQL level3 n5 (Artemis): requested 1; 1 new entry Artemis.
4. Writer GraphQL level1 n1 twice at once (7 ms apart), nothing changed: answers requested 2 and requested 2; refresh history 4 entries: Orion skipped=False x1, Orion skipped=True x1, Apollo not skipped x2. Stored newest for Orion and Apollo updated. ONE of the two Orion requests was recorded skipped=True and produced no new forecast entry.
5. Writer GraphQL level1 n1 again after the previous ended: requested 2; 2 new entries, neither skipped.
6. Writer REST POST forecast/update-portfolios-for-team/1 (leaf): 202 body 2; 2 new entries, neither skipped.
7. Writer REST same request twice at once: 202 body 2 both; 4 entries, one Orion entry skipped=True (same pattern as 4).
8. Writer REST POST forecast/update/3 (upper): 202 empty body; 1 new entry Apollo.
9. Reader (Sam) GraphQL updateForecasts level1 n1 and level2 n3 and level3 n5 (not readable): error not-allowed, data null, 0 new entries, stored forecasts unchanged.
10. Reader REST level1 leaf and REST upper unit: 403 empty body, 0 new entries, stored unchanged.
11. Writer GraphQL level1/2/3 number 987654 (missing): error not-found 'No such unit.', 0 entries, stored unchanged.
12. REST missing upper unit and missing leaf unit: 404 problem+json, 0 entries, stored unchanged.

```

```text
Commit 192b22101 probe graphql-forecasts-show new-forecast (with 'every stored forecast made after last request sent' check).
Single requests (leaf level1 n1, level2 n3, level3 n5), GraphQL and REST: each stored forecast made after its request; requested 2/1/1 as before; Sam refusals not-allowed/403 with no entries; missing units not-found/404 with no entries.
Two closely following requests (GraphQL, 2.5 ms apart, leaf level1 n1): requested 2 and 2. Refresh history: Apollo two computed entries (57.667 and 58.042), Orion one computed entry at 57.885 and one skipped=True entry at 58.056. The computed Orion entry was made after BOTH requests were sent (sent 57.5195 and 57.5245). Stored Orion forecast after both is the 57.885 one; every stored forecast after its request: yes.
REST twice at once: requested 2 and 2; Orion computed at 31.263 (after both sends at 30.892 and 30.898), one skipped=True at 31.422; stored Orion/Apollo at 31.418; every stored forecast after last request: yes.
After-ended repeat: two computed entries after the request (no skip); stored after request: yes.

```

### E14

met

#### Observations

```text
Probe graphql-forecasts-show check-in-the-log (running server log, team 1). Each reality check writes one INFORMATION line 'ForecastRealityCheckService: Reality check run for Team 1 (filter override: none|on|off)' once per run, for REST no-choice, REST filter on, REST filter off, GraphQL no-choice, GraphQL filter on, GraphQL filter off, timestamps 22:24:04 to 22:24:13. Each run exactly one line; no extra lines captured for refused requests (none sent in this topic).
```

### E15

met

#### Observations

```text
Command forecast-answers-compare 03ffa25e8 79ac83e44 (base = before change, candidate = now), run by examiner.
base captured 147 REST forecast answers over 10 scenarios; candidate captured 147 over 10 scenarios. Masked only lastUpdated, creationTime, concurrencyToken.
Per family, compared/different: backtest 17/0; deliveries 9/0; feature-list 26/0; features 10/0; item-creation-prediction 17/0; manual-how-many 17/0; manual-when-and-how-many 17/0; manual-when-filtered 17/0; reality-check 17/0.
VERDICT printed: IDENTICAL, all 147 forecast answers match.
Limit: the 10 scenarios are the command's own; invalid or other-format inputs not shown by this output.

```

### E16

met

#### Observations

```text
Probe graphql-forecasts-show deprecated: running server GET /swagger/v1/swagger.json.
Marked deprecated (6 forecast addresses): POST /api/v1/Forecast/backtest/{teamId}; POST /api/v1/Forecast/itemprediction/{id}; POST /api/v1/Forecast/manual/{id}; POST /api/v1/Forecast/update-portfolios-for-team/{teamId}; POST /api/v1/Forecast/update/{id}; POST /api/v1/forecast/reality-check/{teamId}.
Also marked deprecated (not in the six): GET /api/v1/teams/{teamId}/metrics/forecastInputCandidates; GET /api/v1/portfolios/{portfolioId}/metrics/multiitemforecastpredictabilityscore; GET /api/v1/teams/{teamId}/metrics/multiitemforecastpredictabilityscore.
Not deprecated: GET /api/v1/teams/{teamId}/forecast-filter/schema.
Count: 9 deprecated marks on forecast-related addresses; 6 are the Forecast controller addresses, 3 are metrics addresses.

```

```text
Commit 192b22101 probe graphql-forecasts-show deprecated (running server swagger).
Marked since 03ffa25e8 (before this change): exactly the six Forecast addresses: POST /api/v1/Forecast/backtest/{teamId}, itemprediction/{id}, manual/{id}, update-portfolios-for-team/{teamId}, update/{id}, forecast/reality-check/{teamId}. No longer marked: none.
Also marked deprecated but NOT marked since 03ffa25e8 (already marked before): GET teams/{teamId}/metrics/forecastInputCandidates; GET portfolios/{portfolioId}/metrics/multiitemforecastpredictabilityscore; GET teams/{teamId}/metrics/multiitemforecastpredictabilityscore. Not deprecated: GET teams/{teamId}/forecast-filter/schema.

```

### E17

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (fixed draws, demo data, 2026-12-29), public GraphQL and REST, run once, sequential.
1. Writer (Alex) GraphQL updateForecasts level1 n1 (leaf): status 200, requested 2; refresh history 2 new entries (Apollo, Orion); stored newest for Apollo and Orion changed; Artemis unchanged.
2. Writer GraphQL level2 n3 (Apollo): requested 1; 1 new entry Apollo; Orion unchanged.
3. Writer GraphQL level3 n5 (Artemis): requested 1; 1 new entry Artemis.
4. Writer GraphQL level1 n1 twice at once (7 ms apart), nothing changed: answers requested 2 and requested 2; refresh history 4 entries: Orion skipped=False x1, Orion skipped=True x1, Apollo not skipped x2. Stored newest for Orion and Apollo updated. ONE of the two Orion requests was recorded skipped=True and produced no new forecast entry.
5. Writer GraphQL level1 n1 again after the previous ended: requested 2; 2 new entries, neither skipped.
6. Writer REST POST forecast/update-portfolios-for-team/1 (leaf): 202 body 2; 2 new entries, neither skipped.
7. Writer REST same request twice at once: 202 body 2 both; 4 entries, one Orion entry skipped=True (same pattern as 4).
8. Writer REST POST forecast/update/3 (upper): 202 empty body; 1 new entry Apollo.
9. Reader (Sam) GraphQL updateForecasts level1 n1 and level2 n3 and level3 n5 (not readable): error not-allowed, data null, 0 new entries, stored forecasts unchanged.
10. Reader REST level1 leaf and REST upper unit: 403 empty body, 0 new entries, stored unchanged.
11. Writer GraphQL level1/2/3 number 987654 (missing): error not-found 'No such unit.', 0 entries, stored unchanged.
12. REST missing upper unit and missing leaf unit: 404 problem+json, 0 entries, stored unchanged.

```

```text
Probe graphql-forecasts-show refusals (Sam reads only level1 n2; Alex writes; missing 987654).
Reader Sam GraphQL, stored unit 1 (not readable for Sam) and missing unit 987654: identical body: errors[0] message 'You are not allowed to read this unit.' code not-allowed, data unit null. No difference.
Writer Alex GraphQL missing 987654: 'No such unit.' code not-found, data unit null.
REST Sam stored and missing: 404 problem+json, same status; body differs only by traceId.
REST Alex missing: 404 problem+json.
GraphQL without sign-in: 401 empty body.
Readable case Sam manual forecast, new item, backtest (percentiles 1/1/0/0 actualThroughput 9) and reality check (runsAttempted 16 runsEvaluated 13 ALL_WINDOWS_ALIKE) returned values for readable unit.

```

### E18

met

#### Observations

```text
Probe graphql-forecasts-show new-forecast (fixed draws, demo data, 2026-12-29), public GraphQL and REST, run once, sequential.
1. Writer (Alex) GraphQL updateForecasts level1 n1 (leaf): status 200, requested 2; refresh history 2 new entries (Apollo, Orion); stored newest for Apollo and Orion changed; Artemis unchanged.
2. Writer GraphQL level2 n3 (Apollo): requested 1; 1 new entry Apollo; Orion unchanged.
3. Writer GraphQL level3 n5 (Artemis): requested 1; 1 new entry Artemis.
4. Writer GraphQL level1 n1 twice at once (7 ms apart), nothing changed: answers requested 2 and requested 2; refresh history 4 entries: Orion skipped=False x1, Orion skipped=True x1, Apollo not skipped x2. Stored newest for Orion and Apollo updated. ONE of the two Orion requests was recorded skipped=True and produced no new forecast entry.
5. Writer GraphQL level1 n1 again after the previous ended: requested 2; 2 new entries, neither skipped.
6. Writer REST POST forecast/update-portfolios-for-team/1 (leaf): 202 body 2; 2 new entries, neither skipped.
7. Writer REST same request twice at once: 202 body 2 both; 4 entries, one Orion entry skipped=True (same pattern as 4).
8. Writer REST POST forecast/update/3 (upper): 202 empty body; 1 new entry Apollo.
9. Reader (Sam) GraphQL updateForecasts level1 n1 and level2 n3 and level3 n5 (not readable): error not-allowed, data null, 0 new entries, stored forecasts unchanged.
10. Reader REST level1 leaf and REST upper unit: 403 empty body, 0 new entries, stored unchanged.
11. Writer GraphQL level1/2/3 number 987654 (missing): error not-found 'No such unit.', 0 entries, stored unchanged.
12. REST missing upper unit and missing leaf unit: 404 problem+json, 0 entries, stored unchanged.

```

```text
Probe graphql-forecasts-show refusals (Sam reads only level1 n2; Alex writes; missing 987654).
Reader Sam GraphQL, stored unit 1 (not readable for Sam) and missing unit 987654: identical body: errors[0] message 'You are not allowed to read this unit.' code not-allowed, data unit null. No difference.
Writer Alex GraphQL missing 987654: 'No such unit.' code not-found, data unit null.
REST Sam stored and missing: 404 problem+json, same status; body differs only by traceId.
REST Alex missing: 404 problem+json.
GraphQL without sign-in: 401 empty body.
Readable case Sam manual forecast, new item, backtest (percentiles 1/1/0/0 actualThroughput 9) and reality check (runsAttempted 16 runsEvaluated 13 ALL_WINDOWS_ALIKE) returned values for readable unit.

```
