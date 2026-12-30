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

#### E19

##### Promises

P7

```text
When there is too little data for a forecast, the forecast says so, in the same way as it did before the Story for the same data.
```

```text
The test builds its own thin data set, so it does not show what each of the four forecasts says, on the page and in the server answer, for a real unit with no or very little history, compared with what it said before the Story.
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
forecast-answers-compare 03ffa25e8 (before the Story) vs candidate e57588b3c: 147 forecast REST answers over 10 scenarios, all IDENTICAL (manual 17x3 kinds, item creation 17, backtest 17, reality check 17, features, deliveries). exit 0.
```

```text
graphql-forecasts-show same-results (level 1 unit 1): each of the four forecasts asked twice over REST and GraphQL gave identical figures, dates, likelihood and readings.
```

### E2

met

#### Observations

```text
picked-day: REST sent 2027-01-20 with five times/offsets and a day to GraphQL all gave the same counts 22/19/17/14 and dates 01-18/21/23/27; new item forecast likewise; GraphQL refuses a day with a time. page-requests: UTC, Los_Angeles, Auckland, LA with clock held, Zurich at DST eve: typed target 05/29/2027 was sent as targetDate 2027-05-29, heading 'till 5/29/2027', same counts 135/143/149/157 everywhere; default new item dates follow the browser local day.
```

### E3

met

#### Observations

```text
refusals: Sam without read gets for all four kinds 'not-allowed' with data.unit null, identical body and headers for stored unit 1 and missing 987654; Alex gets not-found 'No such unit.' for missing number in all four; unauthenticated 401. page-readers: page of unreadable or missing unit shows 'This team is unavailable or you no longer have access...' and sends no forecast request.
```

### E4

met

#### Observations

```text
refusals: Sam without read gets for all four kinds 'not-allowed' with data.unit null, identical body and headers for stored unit 1 and missing 987654; Alex gets not-found 'No such unit.' for missing number in all four; unauthenticated 401. page-readers: page of unreadable or missing unit shows 'This team is unavailable or you no longer have access...' and sends no forecast request.
```

### E5

met

#### Observations

```text
other-levels: on level 2 (Project Apollo) and level 3 (Program Artemis) each of the four forecasts is null in GraphQL; level 1 answers figures. page of level 2 unit has no Forecasts tab.
```

### E6

met

#### Observations

```text
backtest-reasons: at each date border GraphQL answers no result plus a reason (start 13 days ago refused, 14 accepted; end 13 days after start; history ends after start; history start not before end; all wrong). page-before: the four wrong-date sentences and marked date fields are THE SAME as on the pages from before the Story.
```

### E7

met

#### Observations

```text
page-late: first answer held 8s for manual, new item and backtest; page kept the newer result after the older arrived. Reality check: no second run can be started while one is on its way; result shows when it arrives.
```

### E8

met

#### Observations

```text
page-failures and page-before (52 outcomes, earlier vs current pages): lost connection 'Network Error' and 500 'Internal Server Error' THE SAME; refusal now 'You are not allowed to read this unit.' instead of 'Request failed with status code 404'; manual and backtest keep the last result with its own heading; new item forecast keeps heading of the successful result (earlier pages took the failed input); reality check dialog shows only the message and Run again, as before.
```

### E9

met

#### Observations

```text
page-failures and page-before (52 outcomes, earlier vs current pages): lost connection 'Network Error' and 500 'Internal Server Error' THE SAME; refusal now 'You are not allowed to read this unit.' instead of 'Request failed with status code 404'; manual and backtest keep the last result with its own heading; new item forecast keeps heading of the successful result (earlier pages took the failed input); reality check dialog shows only the message and Run again, as before.
```

### E11

met

#### Observations

```text
new-forecast: Alex updateForecasts level 1 unit 1 requested 2 (history entries and new forecast dates for Orion and Apollo), upper units requested 1 with history entry. Repeat after completion: requested 2, both re-run. Two at once: both requested 2, four history entries, one Orion entry skipped=True, stored forecasts still newer than the last request; REST behaves alike. page-update: saving a quick setting sent UpdateForecasts, requested 2 / 1, stored forecasts and level 2 pages changed.
```

### E12

met

#### Observations

```text
new-forecast: Alex updateForecasts level 1 unit 1 requested 2 (history entries and new forecast dates for Orion and Apollo), upper units requested 1 with history entry. Repeat after completion: requested 2, both re-run. Two at once: both requested 2, four history entries, one Orion entry skipped=True, stored forecasts still newer than the last request; REST behaves alike. page-update: saving a quick setting sent UpdateForecasts, requested 2 / 1, stored forecasts and level 2 pages changed.
```

### E13

met

#### Observations

```text
new-forecast: Alex updateForecasts level 1 unit 1 requested 2 (history entries and new forecast dates for Orion and Apollo), upper units requested 1 with history entry. Repeat after completion: requested 2, both re-run. Two at once: both requested 2, four history entries, one Orion entry skipped=True, stored forecasts still newer than the last request; REST behaves alike. page-update: saving a quick setting sent UpdateForecasts, requested 2 / 1, stored forecasts and level 2 pages changed.
```

### E14

met

#### Observations

```text
check-in-the-log: each run over REST and GraphQL, filter none/on/off, added one INFORMATION line 'Reality check run for Team 1 (filter override: ...)' to the server log; REST and GraphQL lines identical in form.
```

### E15

met

#### Observations

```text
forecast-answers-compare 03ffa25e8 (before the Story) vs candidate e57588b3c: 147 forecast REST answers over 10 scenarios, all IDENTICAL (manual 17x3 kinds, item creation 17, backtest 17, reality check 17, features, deliveries). exit 0.
```

### E16

met

#### Observations

```text
deprecated: /swagger/v1/swagger.json newly marks since 03ffa25e8 exactly the six forecast POST addresses (backtest, itemprediction, manual, update-portfolios-for-team, update, reality-check); none lost the mark.
```

### E17

met

#### Observations

```text
new-forecast refused and missing: Sam (read only) gets not-allowed 'You are not allowed to change this unit.' on levels 1, 2 and 3, Alex gets not-found for 987654 on three levels; every time 0 new refresh history entries and stored forecast dates unchanged.
```

### E18

met

#### Observations

```text
new-forecast refused and missing: Sam (read only) gets not-allowed 'You are not allowed to change this unit.' on levels 1, 2 and 3, Alex gets not-found for 987654 on three levels; every time 0 new refresh history entries and stored forecast dates unchanged.
```

### E19

met

#### Observations

```text
too-little-data: unit with no history: REST and GraphQL give the same zeros, hasSufficientData false for manual, NOT_ENOUGH_EVIDENCE for reality check. page-before: the pages for no history (20 items, target date, new item, backtest, reality check) are THE SAME as before the Story.
```
