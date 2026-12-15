# Acceptance brief: story\-6386\-s12a\-metrics\-query\-ports

## Slices

### S6

##### Covers

P1

```text
A maintainer opens the Team and Portfolio metrics controllers
```

```text
Neither declares its own chart blackout helper, and each marks chart blackout days through the blackout capability
```

```text
The controllers read as HTTP-only and one capability owns blackout marking
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

NeitherMetricsControllerMarksChartBlackoutDaysItself

```text
A controller keeping a renamed private copy of the helper while also calling the capability passes the dependency check but fails the declaration check; the controller list check fails if a controller is dropped from the rule
```

###### Obligations


##### Covers

P2

```text
A reader asks for the blackout days of 2026-12-01 to 2026-12-31 with a break 2026-12-24 to 2026-12-26 (run chart)
```

```text
Days 23, 24 and 25 are marked, in ascending order
```

```text
The run chart shows the same blackout days as before the change, for a leaf unit and an upper unit alike
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ChartBlackoutDaysTest\.cs

MarkDecember24To26AsBlackoutDays\_WhenAReaderAsksForAllOfDecemberWithAChristmasBreak

```text
Indices counted from day 1 instead of day 0 would show 24, 25, 26 and fail; a capability that ignores the asked range gets no days from the calendar and fails
```

###### Obligations


##### Covers

P2

```text
A reader opens the process behaviour chart for 2026-12-01 to 2026-12-31 with a break 2026-12-24 to 2026-12-26
```

```text
Exactly the data points of 24, 25 and 26 December are marked as blackout; average and number of points are unchanged
```

```text
The process behaviour chart marks the same blackout days as the run chart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ChartBlackoutDaysTest\.cs

MarkTheSameDaysOnAProcessBehaviourChart\_WhenAReaderAsksForAllOfDecemberWithAChristmasBreak

```text
A mark shifted by one day fails; leaving the chart unannotated fails
```

###### Obligations


##### Covers

P2

```text
A reader asks for both charts of a range that no blackout period touches
```

```text
No day is marked on either chart
```

```text
A range without blackout periods shows no blackout days
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ChartBlackoutDaysTest\.cs

MarkNoDayOnAnyChart\_WhenNoBlackoutPeriodTouchesTheRange

```text
Marking a day when the calendar is empty fails
```

###### Obligations


##### Covers

P2

```text
Generated ranges of 1 to 400 days with 0 to 5 periods, including periods straddling the start, straddling the end, none, and outside the range
```

```text
Marked days equal the days a period covers (checked day by day), ascending, and the process behaviour chart marks the same days
```

```text
Every chart of every unit shows the same blackout days whatever the range and the periods
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ChartBlackoutDaysTest\.cs

MarkExactlyTheDaysACoveringPeriodReaches\_WhenAnyRangeMeetsAnySetOfPeriods

```text
An off-by-one on the start index, a clipped end, or a period outside the range leaking in fails with a replayable seed
```

###### Obligations




### S7

##### Covers

P3

```text
A reader asks a leaf unit's throughput chart for 2026-12-01 to 2026-12-14 with view filtered, Filtered and FILTERED
```

```text
The filtered throughput is shown for every letter case
```

```text
Reader sees the filtered throughput
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ShowTheFilteredThroughput\_WhenTheViewIsFilteredInAnyLetterCase

```text
A case-sensitive comparison fails on Filtered and FILTERED
```

###### Obligations



##### Covers

P3

```text
A reader asks the throughput chart with no view, an empty view, unfiltered, 'filtered ' with a trailing space and xfilteredx
```

```text
The unfiltered throughput is shown (the leaf unit's own setting)
```

```text
Reader sees the unfiltered throughput
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ShowTheUnfilteredThroughput\_WhenTheViewIsMissingOrAnythingElse

```text
A trimmed or contains comparison fails on the trailing-space and embedded rows; routing unfiltered to SkipFilter returns no answer and fails
```

###### Obligations



##### Covers

P3

```text
A reader asks the process behaviour chart with view filtered or Filtered
```

```text
The filtered chart is shown
```

```text
Reader sees the filtered process behaviour chart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ShowTheFilteredProcessBehaviourChart\_WhenTheViewIsFilteredInAnyLetterCase

```text
Ignoring the view and always using the leaf unit's setting fails
```

###### Obligations

None.

##### Covers

P3

```text
A reader asks the process behaviour chart with no view or another view
```

```text
The unfiltered chart is shown
```

```text
Reader sees the unfiltered process behaviour chart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ShowTheUnfilteredProcessBehaviourChart\_WhenTheViewIsMissingOrAnythingElse

```text
Always applying the filter fails
```

###### Obligations

None.

##### Covers

P3

```text
A reader asks the predictability score with view filtered or Filtered
```

```text
The score over the filtered throughput is shown
```

```text
Reader sees the filtered predictability score
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ShowTheFilteredPredictabilityScore\_WhenTheViewIsFilteredInAnyLetterCase

```text
Skipping the filter for every view fails
```

###### Obligations

None.

##### Covers

P3

```text
A reader asks the predictability score with no view or another view
```

```text
The score skips the filter
```

```text
Reader sees the unfiltered predictability score, not the leaf unit's own setting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

SkipTheFilterForThePredictabilityScore\_WhenTheViewIsMissingOrAnythingElse

```text
Routing the unfiltered score to the no-mode overload fails
```

###### Obligations

None.

##### Covers

P3

```text
Generated view names of 0 to 12 characters, case variants of filtered, and names that only contain filtered, asked of the throughput chart
```

```text
The filtered throughput is shown exactly when the name equals filtered ignoring letter case
```

```text
Only filtered in any case selects the filtered view
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

ChooseTheFilteredView\_ExactlyWhenTheNameIsFilteredIgnoringLetterCase

```text
A culture-sensitive, trimmed or prefix comparison fails with a replayable seed
```

###### Obligations


##### Covers

P1

```text
A maintainer opens the Team metrics controller
```

```text
It asks the metrics service with no filter mode of its own
```

```text
The controller reads as HTTP-only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

TheTeamControllerChoosesNoThroughputFilterModeItself

```text
A controller that keeps one mode-passing call among many fails
```

###### Obligations


##### Covers

P1

```text
A maintainer checks how the Team controller reads throughput views
```

```text
It depends on the throughput view capability
```

```text
One capability owns the view choice, which the later unit controller can call
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

TheTeamControllerReadsThroughputViewsThroughTheViewCapability

```text
A controller that stops calling the capability fails
```

###### Obligations

None.

### S8

##### Covers

P4

```text
A reader asks percentiles, process behavior and within-SLE over time of a leaf unit and of an upper unit for 2026-12-01 09:30 to 2026-12-14 17:45
```

```text
The stored days are returned, read for the recorded days 2026-12-01 to 2026-12-14
```

```text
A valid window shows the same recorded days as before, whatever the time of day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

ReturnTheRecordedDaysOfTheWindow\_WhenTheWindowIsValidWhateverTheTimeOfDay

```text
Passing the time of day on to the read, or reading the wrong unit kind, fails the read check
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks for the percentiles with only a start, only an end, or no bound
```

```text
The request is accepted and the other bound is open
```

```text
A lone bound stays a legal open window
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

TreatALoneBoundOrNoBoundAsAnOpenWindow

```text
Refusing a lone bound or reading a default day for the missing bound fails
```

###### Obligations



##### Covers

P4

```text
A reader asks each of the three series, for a leaf unit and an upper unit, with an end before the start
```

```text
The request is refused and no recorded day is read
```

```text
An inverted window gets the unchanged 400, never an empty chart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

RefuseTheRequestWithoutReadingAnyDay\_WhenTheWindowEndsBeforeItStarts

```text
Comparing with the time of day, or refusing after the read, fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks the process behavior series with an unsupported type
```

```text
The request is refused and no recorded day is read
```

```text
An unsupported type gets the unchanged 400
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

RefuseTheRequestWithoutReadingAnyDay\_WhenTheProcessBehaviorTypeIsNotSupported

```text
Answering an empty series fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks within-SLE over time with a horizon of 45, 0 or 120
```

```text
The request is refused and no recorded day is read
```

```text
A horizon the record does not keep gets the unchanged 400
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

RefuseTheRequestWithoutReadingAnyDay\_WhenTheHorizonIsNotKept

```text
Accepting any positive horizon fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks within-SLE over time with a horizon of 30, 60 or 90
```

```text
The request is answered with the series, read for exactly the asked horizon
```

```text
The kept horizons keep working and each reads its own record
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

AnswerTheKeptHorizons\_WhenTheHorizonIs30\_60\_Or90

```text
Refusing a kept horizon, or reading a fixed horizon for all three, fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader makes an inverted-window, an unsupported-type and a not-kept-horizon request on a leaf unit and an upper unit
```

```text
Each cause has its own reason, the same on both kinds of unit
```

```text
The reader is told which input to fix, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

GiveEachCauseOfRefusalItsOwnReasonWhateverTheUnit

```text
One shared reason for every refusal fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader sends an unsupported type or a not-kept horizon together with an inverted window
```

```text
The reason is the type or the horizon, as before
```

```text
The same 400 message as before for a request with two faults
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

CheckTheTypeAndTheHorizonBeforeTheWindow\_WhenBothAreBad

```text
Checking the window first changes the reason and fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks a valid request for a leaf unit or an upper unit that does not exist
```

```text
The answer is no such unit, the same for any missing unit, and the lookup uses the unit's own level only
```

```text
A missing unit still answers 404
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

AnswerThatNoSuchUnitExists\_WhenAValidRequestNamesAUnitThatIsNotThere

```text
Looking a leaf unit up as an upper unit, or answering a series for a missing unit, fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader sends an inverted window, an unsupported type or a not-kept horizon for a unit that does not exist
```

```text
The answer is the refusal, as for an existing unit, with no unit lookup and no read
```

```text
A bad request for a missing unit answers 400, not 404
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

RefuseBeforeLookingForTheUnit\_WhenTheRequestIsBadAndTheUnitIsMissing

```text
Checking unit existence before the window fails
```

###### Obligations




##### Covers

P4

```text
Generated pairs of nullable dates from 2020 to 2030, including equal days at different times, asked of each of the three series
```

```text
A window is refused exactly when both bounds are given and the start day is later than the end day, the same for every series
```

```text
Only a truly inverted window is refused, on every over-time chart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

RefuseAWindowExactlyWhenBothBoundsAreGivenAndTheStartDayIsLater

```text
Comparing with the time of day on any one series refuses a same-day window and fails with a replayable seed
```

###### Obligations



##### Covers

P1

```text
A maintainer opens the Team and Portfolio metrics controllers
```

```text
Neither depends on the three over-time series ports; each depends on the over-time history; only the history reads the ports
```

```text
The controllers read as HTTP-only for over-time series
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

NeitherMetricsControllerReadsAnOverTimeSeriesPortItself

```text
A controller keeping one series port fails
```

###### Obligations


##### Covers

P1

```text
A maintainer lists the classes that read the three over-time series ports
```

```text
Exactly OverTimeHistory reads them
```

```text
One class owns the over-time reads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

OnlyTheOverTimeHistoryReadsTheOverTimeSeriesPorts

```text
A second reader class, or a history that skips a port, fails
```

###### Obligations

None.

##### Covers

P1

```text
A maintainer checks how the controllers read the over-time series
```

```text
Both depend on the over-time history
```

```text
The later unit controller can call the same capability
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

EveryMetricsControllerReadsOverTimeSeriesThroughTheOverTimeHistory

```text
A controller that stops calling the history fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader's request is refused for each of the three causes
```

```text
HTTP 400 with Start date must be before end date., Horizon must be one of 30, 60 or 90 days., or Unsupported process behavior metric type., through the one shared mapping
```

```text
Clients and the frontend read the same sentences as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OverTimeRefusalResponseTest\.cs

AnswerHttp400WithTheSameSentenceAsBefore\_WhenARequestIsRefused

```text
A reworded sentence or a status other than 400 fails
```

###### Obligations


##### Covers

P4

```text
A reader asks the percentiles over time with a horizon of 45 or 0
```

```text
The request is answered and the horizon is passed on unchecked
```

```text
Percentiles keep ignoring a horizon where the family has none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

PassAnyHorizonOnToThePercentilesUnchecked\_WhenAHorizonIsSent

```text
Refusing a horizon on the percentiles route fails
```

###### Obligations

None.

##### Covers

P4

```text
A maintainer lists the variants of an over-time answer
```

```text
Exactly Refused, NoSuchUnit and Series
```

```text
Every request ends in one of three known outcomes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

KnowExactlyThreeAnswerVariants\_RefusedNoSuchUnitAndSeries

```text
A fourth variant that no controller maps fails
```

###### Obligations

None.

##### Covers

P4

```text
A maintainer lists the causes of refusal
```

```text
Exactly WindowIsInverted, HorizonIsNotKept and MetricTypeIsUnsupported
```

```text
Every cause of refusal has its unchanged sentence
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OverTimeRefusalResponseTest\.cs

KnowExactlyThreeCausesOfRefusal

```text
A cause without a mapped sentence fails
```

###### Obligations

None.

##### Covers

P4

```text
A reader asks the Team within-SLE route with a horizon of 45, and with 30
```

```text
HTTP 400 with the horizon sentence for 45, and 200 for 30
```

```text
The route answers as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

A\_horizon\_other\_than\_30\_60\_or\_90\_days\_is\_refused

```text
Dropping the horizon refusal from the route fails
```

###### Obligations

None.

### S9

##### Covers

P5

P7

```text
A leaf unit and an upper unit have blocked spells and a captured count of 3 for 2026-12-10 against 2 rebuilt; a reader asks the blocked items at that day
```

```text
The two rebuilt items come back with their blocked flags and blocked-since values; exactly one warning is logged; none when the counts agree or none was captured
```

```text
The reader sees the same items and the operator sees the same single warning as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

LogNoWarning\_WhenTheCapturedCountAgreesOrNoCountWasCaptured

```text
A list shaped by the captured count, or a warning logged twice, would fail; a warning for an agreeing count would fail
```

###### Obligations



##### Covers

P5

```text
A reader asks blocked items for today or later, and the in-progress list for a past day and for today or later
```

```text
Today and later follow the rule now with no warning; a past day follows the spells of that day, falling back to the rule only for items with no history; leaf and upper units keep their own blocked-since
```

```text
Lists, flags and dates read as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

LeaveOutTheFeaturesThatLeftTheUpperUnit\_EvenWhenTheyHadASpellThatDay

```text
Using the rule now for a past day, or the leaf unit's blocked-since for an upper unit, would fail
```

###### Obligations


##### Covers

P5

```text
Spells open on the day, across it, entered in its last minute, left at its first instant, ended the day before or begin the day after, with captured counts missing, equal, different or on other days, kinds or units; and captured counts with gaps
```

```text
Exactly the items with a spell open that day in the unit's own place, one warning exactly on a differing count; one count per day from the first capture carrying the latest count of that unit
```

```text
Blocked lists, warnings and the blocked trend are unchanged for any history
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

ServeTheLatestCapturedCountForEveryDayFromTheFirstCapture

```text
Reading an upper unit through the work item place, an off-by-one overlap, or the other kind's counts would fail
```

###### Obligations




##### Covers

P1

P7

```text
A maintainer opens the two metrics controllers; the architecture rule lists the API types that depend on a repository; the capability exposes its operations and readings
```

```text
Neither metrics controller depends on a repository (list 9 to 7, compared both ways); the capability offers exactly the declared operations, readings and construction
```

```text
The controllers hold only HTTP concerns and C1 can call one capability
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

TheApi\_DependsOnARepositoryOnlyInTheTypesOnTheList

```text
A controller keeping one repository would fail the ratchet
```

###### Obligations


##### Covers

P1

```text
C1's unit controller asks the blocked history capability
```

```text
One capability with exactly three operations, two reading shapes and the declared construction
```

```text
One capability per kind of need that any unit controller can call
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

KnowExactlyTheDeclaredOperationsReadingsAndConstruction

```text
An extra operation or a missing reading field would fail
```

###### Obligations

None.

### S10

##### Covers

P6

P1

```text
An upper unit has three Features in progress, with forecasts ending on working days 10, 25 and 40 and a Christmas break inside the window, and a reader opens its Feature list late in the evening UTC on a day that is already tomorrow in the instance zone
```

```text
Each of the three Features has its stored forecast, the blackout days read once from today at UTC midnight through the 94th day, and the names of exactly the leaf units that hold the work
```

```text
Each Feature row shows the same forecast dates, blocked flag, blocked-since, estimate and unit names as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

GatherTheForecastsBlackoutDaysAndUnitNames\_ForThreeFeaturesInProgressOfAnUpperUnit

```text
The blackout window starts at the current instant or at the UTC day instead of the instance day, or ends at the latest forecast day without the doubling and headroom, or names a leaf unit that holds no asked work
```

###### Obligations


##### Covers

P7

```text
A list asks for its Features' forecasts in each of the four ways the caller can name the stored rows
```

```text
The stored forecasts are read once, for exactly the asked Feature ids, in the rows the caller named
```

```text
A Feature list loads only the forecast rows it needs, in one read
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

ReadTheStoredForecastsOnceForEveryAskedFeature\_InTheRowsTheCallerNames

```text
The forecast reader is asked once per Feature, or always for the same rows whatever the caller names
```

###### Obligations


##### Covers

P7

P1

```text
A maintainer opens the two metrics controllers
```

```text
Neither depends on the stored forecast reader or the blackout period service, and both gather Feature forecasts through the Feature forecast context port
```

```text
The controllers stay HTTP-only, and the forecasts of a Feature list come from one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

NeitherMetricsControllerReadsStoredForecastsOrBlackoutDaysItself

```text
A controller keeps one gathering copy while the port exists beside it
```

###### Obligations


##### Covers

P7

```text
A maintainer opens the two metrics controllers to add the unit metrics controller
```

```text
Both gather Feature forecasts through the Feature forecast context port
```

```text
The forecasts of a Feature list come from one place the new controller can call
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

EveryMetricsControllerGathersFeatureForecastsThroughTheFeatureForecastContext

```text
A controller drops its own gathering but never calls the port, so a Feature list loses its forecasts
```

###### Obligations


##### Covers

P6

```text
A reader opens the Features in progress of a leaf unit, one of which has no stored forecast rows
```

```text
All three Features hold a forecast, including the one with nothing stored, and only that leaf unit is named
```

```text
The leaf unit's Feature rows show the same forecast dates and unit name as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

GatherTheForecastsBlackoutDaysAndUnitNames\_ForTheFeaturesInProgressOfALeafUnit

```text
A Feature without stored rows is dropped from the forecasts, or every leaf unit of the instance is named
```

###### Obligations



##### Covers

P1

P7

```text
Any of the four lists asks for none, some or up to thirty Features, some or all without stored rows, with forecasts ending up to 400 days ahead, on seeds 1 to 60 each
```

```text
Forecasts keyed by exactly the asked Feature ids, the effective blackout days for today at UTC midnight through the latest forecast end read once, and the names of the leaf units holding the asked work read once
```

```text
Whichever Features a Feature list shows, every row carries its forecast, blackout days and unit names as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

HoldAForecastForEveryAskedFeature\_AndTheBlackoutDaysFromTodayThroughTheLatestForecastEnd\_ForEveryList

```text
A Feature without stored rows or the empty list is handled differently, or the window start is the instant instead of UTC midnight
```

###### Obligations




## Expectations

### Rows

#### E1

##### Promises

P1

```text
A maintainer reading the two metrics controllers finds only HTTP handling there, and the blackout annotation, blocked count reconciliation, blocked and in-progress history reads, over-time series reads and feature list assembly are answered by read-side query ports that the unit metrics controller can call.
```

```text
Public probes see responses, not code layout. Controller contents and port existence are architectural and go to candidate review. The term C1 in the promise is not defined in the supplied text.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
On the throughput run chart and the throughput process behaviour chart, both for a leaf unit and for an upper unit, days 23, 24 and 25 of the range (2026-12-24 to 2026-12-26) are marked as blackout days, the same as before this change.
```

```text
Covers one blackout period (a Proposal value), two named charts and two unit levels only. The before-change marking is not in the packet, so the as-before comparison cannot be checked from this promise alone. Other charts are not covered.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
A range with no blackout period marks no blackout days, and for the same range the blackout days are shown identically on every chart.
```

```text
One no-blackout range. Every chart is limited to the two named charts. Responses are captured, not rendered pixels, so visual marking is not shown.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
For a leaf unit with a throughput filter rule and range 2026-12-01 to 2026-12-14, asking the throughput chart, its process behaviour chart and the predictability score with view=filtered, with view=Filtered, and with no view gives the filtered throughput only for view=filtered in any letter case; any other or missing view gives the unfiltered throughput.
```

```text
One filter rule and one range. The unfiltered and filtered baseline values are not supplied, so as-before equality is not checkable. Only the three named view forms are covered.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
With no view parameter, the predictability score is the unfiltered answer even when the leaf unit has a throughput filter rule.
```

```text
Baseline score not supplied. The promise does not say whether the predictability score with view=filtered uses the filter; that ambiguity is left open and not judged here.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
For a leaf unit and for an upper unit with recorded snapshots, percentiles, process behaviour and within-SLE over time each refuse an inverted window (end before start), an unsupported process behaviour type, and a horizon other than 30, 60 or 90 with a 400 response carrying the same message as before.
```

```text
The prior 400 message wording is not supplied, so only status and presence of an error message are observable, not the wording as before.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A window with only a start bound or only an end bound is accepted as an open window, and a valid window returns the same recorded days as before.
```

```text
Expected recorded days are not supplied, so the day set cannot be compared with the baseline. Only acceptance and non-error status are observable.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
Asking which items were blocked on 2026-12-10, for today or later, returns the same items with the same blocked flags and blocked-since dates as before, for a leaf unit and for an upper unit.
```

```text
Baseline items are not supplied. The today-or-later boundary depends on the reader's current date, not a fixed day.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
The in-progress list as of a past day and the daily blocked count history return the same answers as before, for a leaf unit and an upper unit.
```

```text
Baseline answers are not supplied, so equality with the before-change answer is not checkable from the packet.
```

None.

None.

None.

#### E10

##### Promises

P5

```text
When the captured blocked count for 2026-12-10 is 3 and the list rebuilt from the blocked spells has 2 items, the rebuilt list for 2026-12-10 is still served.
```

```text
The count mismatch is the input scenario, not an observed output. The one-warning log line is a maintainer-side check (see the P7 row on the warning), not visible to the reader.
```

None.

None.

None.

#### E11

##### Promises

P6

```text
For an upper unit with three Features in progress that have forecasts and a blackout period inside the forecast window, the in-progress, cycle time data and size chart Feature lists each show, for every Feature, the same forecast dates, blocked flag, blocked-since date, estimate and unit names as before.
```

```text
Baseline values are not supplied. The effect of the blackout period on forecast dates is not separately observable from the row values.
```

None.

None.

None.

#### E12

##### Promises

P6

```text
The Features in progress of a leaf unit show the same forecast dates, blocked flag, blocked-since date, estimate and unit names as before.
```

```text
Baseline values are not supplied and no leaf-unit fixture with the blackout period is named, so equality is not checkable from the packet.
```

None.

None.

None.

#### E13

##### Promises

P7

```text
Every metrics route, DTO shape, serialized response and access guard is unchanged, so a reader sees no difference in any endpoint's paths, answers or access decisions.
```

```text
Public probes observe responses and status codes, not route tables or guard attributes. Absence of guard change needs a captured baseline or candidate review; no baseline is in the packet.
```

None.

None.

None.

#### E14

##### Promises

P7

```text
The moved logic sits in a read-side query port per capability, and its behaviour cases run without a host, at the port or unit level.
```

```text
Implementation constraint: public observations cannot show port existence or the absence of a host. Refer to candidate review and acceptance evidence.
```

no

None.

None.

#### E15

##### Promises

P7

```text
Each metrics endpoint keeps exactly one HTTP-level test covering routing, authorisation and response shape.
```

```text
Test inventory is not public, so an examiner cannot observe it. Owned by acceptance evidence and candidate review.
```

no

None.

None.

#### E16

##### Promises

P7

```text
The Team and Portfolio copies of the moved logic are removed, leaving one read layer described in the architecture document section 6.
```

```text
Global absence of duplicate logic cannot be proven by finite public observations. Refer to candidate review.
```

no

None.

None.

#### E17

##### Promises

P7

```text
When the reconstructed blocked count disagrees with the captured count, the service logs exactly one warning and the served answer is unchanged.
```

```text
The log is not a public surface. A maintainer-side log check is the only observer; public responses cannot show the warning.
```

None.

None.

None.

#### E18

##### Promises

P7

```text
The two controller class names TeamMetricsController and PortfolioMetricsController are unchanged, and every other touched name uses leaf unit or upper unit.
```

```text
Names are code-internal and not user-visible. The dated exception is a repository convention; refer to candidate review.
```

no

None.

None.

#### E19

##### Promises

P7

```text
The mutation score of the touched code is 80 percent or more, and architecture rules are not loosened.
```

```text
The mutation run and the architecture-rule diff are not in the public packet; owned by tooling evidence and candidate review.
```

no

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:31Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

#### E2

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:31Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ChartBlackoutDaysTest (oracle S6, with the seeded enumeration); compare 366 responses identical; mutation S6 100 percent
```

#### E3

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ChartBlackoutDaysTest and the upper-unit pins in MetricsControllersHoldOnlyHttpConcernsArchUnitTest; compare identical; mutation S6 100 percent
```

#### E4

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ThroughputViewQueryTest (oracle S7, 17 tests); compare identical; mutation S7 90.91 percent
```

#### E5

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ThroughputViewQueryTest rows for view=filtered and no view on the predictability score; compare identical; mutation S7 90.91 percent
```

#### E6

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
OverTimeHistoryTest and OverTimeRefusalResponseTest (oracle S8); candidate review finding on the E6 wording is open with owner oracle; mutation S8 96.30 percent
```

#### E7

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
OverTimeHistoryTest (horizon and kind checks, within-SLE only refuses a bad horizon); mutation S8 96.30 percent
```

#### E8

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest (oracle S9, 23 tests); compare identical; mutation S9 93.55 percent
```

#### E9

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest and BlockedHistoryReadingEdgesTest (past, today and in-progress reads); mutation S9 93.55 percent
```

#### E10

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest (blocked spells per unit kind, reconciliation against a captured count); mutation S9 93.55 percent
```

#### E11

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
FeatureForecastContextReaderTest (oracle S10, 7 tests); mutation S10 100 percent
```

#### E12

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
FeatureForecastContextReaderTest (a Feature without a forecast is still listed; blackout window); mutation S10 100 percent
```

#### E13

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review diff check: no route, DTO, answer or RbacGuard change; compare identical on 366 responses; TeamMetricsControllerTest and PortfolioMetricsControllerTests green in the full filtered run (19196 passed, 0 failed)
```

#### E14

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

#### E15

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

#### E16

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest; the blackout seam rule (RecurringBlackoutEventsSeamArchUnitTest) names the two readers; its population finding is open with owner design
```

#### E17

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest pins the reconciliation warning exactly when a snapshot exists and its count differs
```

#### E18

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:35Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest; candidate review quotes the new names (leaf unit, upper unit; the two controller class names kept by host ruling 2)
```

#### E19

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:35Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
mutation/results.md: S6 100, S7 90.91, S8 96.30, S9 93.55 (after a kill round), S10 100 percent; every slice at or above the 80 percent gate
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:31Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

### E2

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:31Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ChartBlackoutDaysTest (oracle S6, with the seeded enumeration); compare 366 responses identical; mutation S6 100 percent
```

### E3

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ChartBlackoutDaysTest and the upper-unit pins in MetricsControllersHoldOnlyHttpConcernsArchUnitTest; compare identical; mutation S6 100 percent
```

### E4

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ThroughputViewQueryTest (oracle S7, 17 tests); compare identical; mutation S7 90.91 percent
```

### E5

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
ThroughputViewQueryTest rows for view=filtered and no view on the predictability score; compare identical; mutation S7 90.91 percent
```

### E6

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
OverTimeHistoryTest and OverTimeRefusalResponseTest (oracle S8); candidate review finding on the E6 wording is open with owner oracle; mutation S8 96.30 percent
```

### E7

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:32Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
OverTimeHistoryTest (horizon and kind checks, within-SLE only refuses a bad horizon); mutation S8 96.30 percent
```

### E8

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest (oracle S9, 23 tests); compare identical; mutation S9 93.55 percent
```

### E9

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest and BlockedHistoryReadingEdgesTest (past, today and in-progress reads); mutation S9 93.55 percent
```

### E10

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest (blocked spells per unit kind, reconciliation against a captured count); mutation S9 93.55 percent
```

### E11

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
FeatureForecastContextReaderTest (oracle S10, 7 tests); mutation S10 100 percent
```

### E12

unmet

#### Observations

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:33Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
FeatureForecastContextReaderTest (a Feature without a forecast is still listed; blackout window); mutation S10 100 percent
```

### E13

unmet

#### Observations

```text
DIFFERENT: see the diff above
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: not in the cache for today; capturing it and caching it
base: captured and cached (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T19:44:59Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 5
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T19:44:59Z
diff -r -u /home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71/requests/team-1/refinement.json /tmp/nwdes-examine-ucivp_vt/scratch/tmp.d1JrjkwpkA/candidate/requests/team-1/refinement.json
--- /home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71/requests/team-1/refinement.json	2026-12-15 20:41:56.053575832 +0100
+++ /tmp/nwdes-examine-ucivp_vt/scratch/tmp.d1JrjkwpkA/candidate/requests/team-1/refinement.json	2026-12-15 20:44:59.755687314 +0100
@@ -5,7 +5,7 @@
     "need": {
       "cycleEnd": "2026-12-25",
       "cycleStart": "2026-12-18",
-      "high": 19,
+      "high": 20,
       "highPercentile": 85,
       "horizonWorkingDays": 7,
       "low": 13,
exit=1

```

```text
comparing base 4a6f5dc47 with candidate 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
base: from the cache (/home/benjamin/.cache/lighthouse-examine/metrics/4a6f5dc470c2f0f8179eace0f939b41c4f419600/2026-12-15-3bbe062e011cff71)
base manifest:
revision: 4a6f5dc470c2f0f8179eace0f939b41c4f419600
captured_at_utc: 2026-12-15T19:41:56Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 9
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
candidate manifest:
revision: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7
captured_at_utc: 2026-12-15T20:02:30Z
today_utc: 2026-12-15
window: 2026-07-20..2026-10-17
requests_per_round: 366
rounds_until_settled: 7
teams: 1 4 5
portfolios: 1 4 5
database_source:
  67a9dc5933e2cf84b9de4bcc45f31654ff37723f1016429ef08bab11eb0bbc3a  LighthouseAppContext.db
base:      4a6f5dc470c2f0f8179eace0f939b41c4f419600 captured 2026-12-15T19:41:56Z
candidate: 6e8459d9b444b0bbaaad7d9718770f51b8b063f7 captured 2026-12-15T20:02:30Z
IDENTICAL: 366 responses and 3 snapshot tables
exit=0

```

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review diff check: no route, DTO, answer or RbacGuard change; compare identical on 366 responses; TeamMetricsControllerTest and PortfolioMetricsControllerTests green in the full filtered run (19196 passed, 0 failed)
```

### E14

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

### E15

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

### E16

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest; the blackout seam rule (RecurringBlackoutEventsSeamArchUnitTest) names the two readers; its population finding is open with owner design
```

### E17

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:34Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
BlockedHistoryQueryTest pins the reconciliation warning exactly when a snapshot exists and its count differs
```

### E18

unmet

#### Observations

```text
Public workspace projection is empty: nwdes examine read lists no files under public, and a read of docs is refused ReadRefused as outside the public projection. No public document is available to the examiner, so layout, route table, guard attributes, test inventory and architecture text cannot be read.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:35Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
Candidate review accepted (runs/review.candidate.json); architecture-rules probe: 3032 passed, 0 failed; MetricsControllersHoldOnlyHttpConcernsArchUnitTest; candidate review quotes the new names (leaf unit, upper unit; the two controller class names kept by host ruling 2)
```

### E19

unmet

#### Observations

```text
architecture-rules probe finished with exit=0 (log s6386w-ex2-arch.log): Debug test run filtered to Lighthouse.Backend.Tests.Architecture plus four TrackerIntegration capability tests; Total tests 3032, Passed 3032, zero Failed or Skipped lines. A pass shows the listed rules hold on the candidate; it does not show the rules were not loosened (no base rule text is captured), and it does not cover mutation score, the controllers' contents or port existence.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, standing word of 2026-12-15; recorded by the host)
```

```text
2026-12-15T20:04:35Z
```

```text
No admitted public examine probe shows this; the maintainer waived minor or unobservable examine findings in his name on 2026-12-15. The two runs of metrics-answers-compare found every answer identical on 366 responses and 3 snapshot tables (first run: one sampled refinement figure differed, it did not repeat).
```

```text
mutation/results.md: S6 100, S7 90.91, S8 96.30, S9 93.55 (after a kill round), S10 100 percent; every slice at or above the 80 percent gate
```
