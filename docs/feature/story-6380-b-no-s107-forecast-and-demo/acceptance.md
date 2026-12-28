# Acceptance brief: story\-6380\-b\-no\-s107\-forecast\-and\-demo

## Slices

### S1

##### Covers

P5

```text
The write-back service is taken off the list of files that silence the parameter count rule, and the production files are read.
```

```text
Before the split the list test fails and names the write-back service file. After the split it passes. This slice covers one of the five types of the promise.
```

```text
No service of this slice silences the rule, and no file joins the list.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
The eight parameters are bundled into one object, so the suppression goes without a split by job. Review judges this.
```

###### Obligations


##### Covers

P1

```text
The forecast write-back of an upper unit is resolved with a mapping whose date format cannot be used, placed between two good mappings.
```

```text
Both good mappings give their updates with their values, and the broken one is logged as an error that names it. The existing write-back and blackout shift tests keep their assertions on the other fields and values.
```

```text
The same fields get the same values, one broken mapping does not stop the others, and the log says which mapping was skipped.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

ResolveForecastWriteBack\_BrokenMappingBetweenTwoGoodOnes\_WritesBothAndLogsTheSkippedOne

None.

###### Obligations


### S2

##### Covers

P5

```text
The forecast service is taken off the list of files that silence the rule about too many constructor parameters, and the production files are read.
```

```text
Exactly the listed files silence the rule. Before the split the check fails and names the forecast service; after it no forecast class silences the rule.
```

```text
The code of a forecast is split by job, and no class of it hides that it needs too much.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
Constructor parameters are bundled into an object to get under the limit; the slice review checks the designed constructors for that.
```

###### Obligations


##### Covers

P2

```text
A round for an upper unit whose items are worked on by three leaf units is started on the forecast threads, over a database that answers its reads later; once with one forecast thread and once with four.
```

```text
The round computes and stores a forecast for each of the three leaf units, and every draw ran on a forecast thread, with each allowed thread used and no other.
```

```text
A long forecast in the background gives its forecasts and never takes the threads that answer pages.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundStaysOnTheForecastThreadsTest\.cs

A\_round\_over\_several\_leaf\_units\_started\_on\_the\_forecast\_threads\_draws\_every\_run\_on\_them

```text
The round draws on the forecast threads but saves its forecasts from another thread; an existing host test of the background round watches the save.
```

###### Obligations


##### Covers

P2

```text
One round computes new forecasts over a relational database while the marking, the save and the announcements are watched on one timeline.
```

```text
The run is marked first, then all forecasts are saved in one save, then the new forecasts and the end of the round are announced.
```

```text
An unfinished forecast never counts as current, so it is worked out again when it has to be.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

A\_computed\_round\_writes\_the\_forecasts\_through\_the\_forecast\_store\_in\_one\_save\_announced\_after\_it\_commits

None.

###### Obligations


##### Covers

P2

```text
The numbers of every unit are read from the seeded installations with the same data, day and draws as when they were recorded.
```

```text
Every number equals the recorded one, and two recordings agree.
```

```text
The same data gives the same dates, numbers and probabilities as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree

None.

###### Obligations


##### Covers

P2

```text
A forecast is drawn while the place in the stream of every draw is noted.
```

```text
No two draws of a forecast are asked for at the same place.
```

```text
The same data gives the same dates, numbers and probabilities as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

NoTwoDrawsInAForecast\_AreAskedForAtTheSamePlace

None.

###### Obligations


### S3

##### Covers

P5

```text
The demo blocked history is no longer on the list of places allowed to silence the rule about too many constructor parameters, and the production files are read
```

```text
Before the split the check fails and names exactly the demo blocked history backfill; after the split it passes
```

```text
The demo blocked history no longer silences the rule about too many constructor parameters
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
The parameters are bundled into one object to get under the limit; the reviewer judges that
```

###### Obligations


##### Covers

P3

```text
A demo upper unit with blocked-count snapshots from before and no blocked spells is refreshed
```

```text
Each blocked item gains its made-up spell, fourteen and seven days back, and the snapshots from before stay as they were
```

```text
Loading demo data gives the same blocked history as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoHistoryOverOldSnapshotsTest\.cs

A\_demo\_upper\_unit\_with\_snapshots\_from\_before\_and\_no\_blocked\_spells\_still\_gains\_its\_spells

None.

###### Obligations


### S4

##### Covers

P3

```text
Demo data is loaded over an instance that already holds demo data with units on three levels, deliveries and sizing votes, and the writes to the stores are written down in order.
```

```text
Upper units are removed, then leaf units, then the emptied levels, then the connections; only then come the new connection, the leaf units, the upper units from the bottom up, the two deliveries and the sizing votes.
```

```text
Loading a demo scenario replaces the earlier one and gives the same demo data as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataLoadsInItsOrderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataLoadsInItsOrderTest\.cs

```text
The stores are written in the same order with other field values; the existing demo data, stored connection and three level tests hold the contents.
```

###### Obligations


##### Covers

P5

```text
The demo data loading service is taken off the list of files that silence the rule about too many constructor parameters, and the production files are read.
```

```text
No file outside the list silences the rule; before the split the check fails and names the demo data loading service.
```

```text
Maintainers find each step of loading demo data in a part of its own, with no silenced rule.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

```text
The parameters are bundled into one object to get under the limit; review checks the declared constructors.
```

###### Obligations


### S5

##### Covers

P5

```text
The file of the refinement view is taken off the list of files allowed to silence the rule on too many constructor parameters, and the production files are read.
```

```text
No file outside the list silences the rule, and the list is never longer than before.
```

```text
The refinement view and the log of one item are each built from a short list of parts.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
the parameters are bundled into one object to get under the limit
```

###### Obligations


##### Covers

P4

```text
A voter opens the log of an item of the unit that is in another state and so is not on the refinement list, after the log of a listed item has opened.
```

```text
The log of the listed item opens; the log of the other item is not found.
```

```text
The log still answers nothing for an item that is not on the unit's list.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.Log\.cs

The\_log\_of\_a\_Work\_Item\_that\_is\_not\_in\_refinement\_is\_not\_found

```text
a unit that does not refine gets an empty log; the existing test AnUnknownTeamOrOneThatDoesNotRefineHasNoLog is the evidence that refuses it
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Writing values back to the tracker writes the same fields with the same values as before, and writes nothing that was not written before.
```

```text
No real tracker is contacted: what a tracker accepts or stores is not seen, and only the configurations and data that are exercised are covered.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
When one write-back mapping fails, the other mappings are still written.
```

```text
Only the failures that are provoked are seen; a failure inside a real tracker's answer, or another kind of failure, is not.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
A forecast for the same data gives the same dates, numbers and probabilities as before.
```

```text
Seen only on the data compared and with the random draws held fixed; speed, threading and data shapes not in the compared set are not seen.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A forecast is worked out again in the same cases as before, and only in those.
```

```text
Only the triggering and skipping cases that are exercised are seen; concurrent or interrupted runs may not be among them.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Loading demo data gives the same demo units, deliveries, votes and blocked history as before.
```

```text
Values that depend on the current day or on generated ids can only be compared relative to these; a scenario that is not loaded is not seen.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
Loading demo data removes the same things first as before.
```

```text
Only what existed before the load in the exercised starting state can be seen to be removed or kept; the order of removal is not seen from outside.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
The refinement view of a unit shows the same as before.
```

```text
Only the units, settings and users exercised are seen; other combinations of votes, stages and rights are not.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
The log of one item shows the same as before, and still answers nothing for an item that is not on the unit's list.
```

```text
Only the listed and unlisted items tried are seen; the screen's rendering is not judged.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
None of the five types of this part, and no class that takes over their work, silences the rule about too many constructor parameters.
```

```text
Not observable by a user: it rests on the structure rules and a clean build, which do not show which classes took over the work.
```

None.

None.

None.

#### E10

##### Promises

P5

```text
No constructor parameters were bundled into an object to get under the limit.
```

```text
Cannot be observed from outside; a clean rule run or an unchanged answer says nothing about it. It belongs to candidate review.
```

no

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:15Z
```

```text
Decided on 2026-12-28: no public command shows the written values of both revisions, so the gap is accepted for this behaviour-free split.
```

```text
The older write-back tests pass with unchanged assertions; only their set-up was adapted to the split. Added rows pin the day of each percentile that is written. No comparison of written values between the two revisions exists.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:15Z
```

```text
Decided on 2026-12-28: the compare runs do not start with data of a user, so the removal cannot be compared from outside, and the gap is accepted.
```

```text
The three tests that a load removes the existing upper units, leaf units and connections pass with unchanged assertions, and DemoDataLoadsInItsOrderTest pins the order of the writes.
```

#### E9

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:16Z
```

```text
Decided on 2026-12-28: a user cannot see which classes silence a rule, so the gap is accepted.
```

```text
The test over all production files that silence the rule on constructor parameters passes, and the whole-candidate review confirmed which classes took the work over.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Candidate-only test run (my own dotnet vstest on the built test assembly; filter WriteBackTriggerService, DemoData, DemoBlockedHistory, ForecastUpdater, live-tracker categories excluded): 278 of 278 passed. Includes ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers, ResolveForecastWriteBack_BrokenMappingBetweenTwoGoodOnes_WritesBothAndLogsTheSkippedOne, write-back value and not-written cases, LoadScenario_RemovesExistingTeams/Projects/WorkTrackingSystemConnections, ForecastUpdater Update_ShouldForecast_* and confirmed-unchanged cases. No tracker contacted; nothing run at base.
```

```text
No admitted command compares or shows values written back to a tracker, and none compares the state left by loading demo data over own user data between base and candidate. The admitted backend-tests probe printed only 'Test Run Failed.' (exit 0) twice for my filters, and nothing with --filter.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:15Z
```

```text
Decided on 2026-12-28: no public command shows the written values of both revisions, so the gap is accepted for this behaviour-free split.
```

```text
The older write-back tests pass with unchanged assertions; only their set-up was adapted to the split. Added rows pin the day of each percentile that is written. No comparison of written values between the two revisions exists.
```

### E2

met

#### Observations

```text
Candidate-only test run (my own dotnet vstest on the built test assembly; filter WriteBackTriggerService, DemoData, DemoBlockedHistory, ForecastUpdater, live-tracker categories excluded): 278 of 278 passed. Includes ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers, ResolveForecastWriteBack_BrokenMappingBetweenTwoGoodOnes_WritesBothAndLogsTheSkippedOne, write-back value and not-written cases, LoadScenario_RemovesExistingTeams/Projects/WorkTrackingSystemConnections, ForecastUpdater Update_ShouldForecast_* and confirmed-unchanged cases. No tracker contacted; nothing run at base.
```

### E3

met

#### Observations

```text
forecast-answers-compare a1c42a9cc vs 93015fcb3: 147 answers over 10 demo scenarios, IDENTICAL (manual how-many, when-and-how-many, when-filtered, backtest, reality-check, item-creation, features, feature-list, deliveries). Masked: lastUpdated, creationTime, concurrencyToken.
```

### E4

met

#### Observations

```text
forecast-triggers-show on candidate only: Team refresh was followed by a Forecast row for the served Portfolio; a round on unchanged data was Skipped=true; after a host restart the first Forecast row was Skipped=false. No base-revision comparison; no other trigger or skip case shown.
```

```text
Candidate-only test run (my own dotnet vstest on the built test assembly; filter WriteBackTriggerService, DemoData, DemoBlockedHistory, ForecastUpdater, live-tracker categories excluded): 278 of 278 passed. Includes ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers, ResolveForecastWriteBack_BrokenMappingBetweenTwoGoodOnes_WritesBothAndLogsTheSkippedOne, write-back value and not-written cases, LoadScenario_RemovesExistingTeams/Projects/WorkTrackingSystemConnections, ForecastUpdater Update_ShouldForecast_* and confirmed-unchanged cases. No tracker contacted; nothing run at base.
```

### E5

met

#### Observations

```text
forecast-answers-compare a1c42a9cc vs 93015fcb3: 147 answers over 10 demo scenarios, IDENTICAL (manual how-many, when-and-how-many, when-filtered, backtest, reality-check, item-creation, features, feature-list, deliveries). Masked: lastUpdated, creationTime, concurrencyToken.
```

```text
refinement-answers-compare a1c42a9cc vs 93015fcb3: 327 answers over 10 scenarios IDENTICAL: view 17 and view-with-voter-key 17, log 138 and log-with-voter-key 138, off-list-log 17 (item not on the list), traceId masked.
```

```text
refresh-answers-compare a1c42a9cc vs 93015fcb3: 403 answers over 10 loaded demo scenarios IDENTICAL: work items 211, feature list 26, blocked today/week ago/count history 26 each, in-progress, finished, dependencies, parent placement 2600.
```

```text
deliveries-answers-compare a1c42a9cc vs 93015fcb3: 48 answers over 10 demo scenarios IDENTICAL (deliveries 9, rules schema, sources, metrics history, delivery notes add/list/edit/delete).
```

### E6

unmet

#### Observations

```text
Candidate-only test run (my own dotnet vstest on the built test assembly; filter WriteBackTriggerService, DemoData, DemoBlockedHistory, ForecastUpdater, live-tracker categories excluded): 278 of 278 passed. Includes ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers, ResolveForecastWriteBack_BrokenMappingBetweenTwoGoodOnes_WritesBothAndLogsTheSkippedOne, write-back value and not-written cases, LoadScenario_RemovesExistingTeams/Projects/WorkTrackingSystemConnections, ForecastUpdater Update_ShouldForecast_* and confirmed-unchanged cases. No tracker contacted; nothing run at base.
```

```text
No admitted command compares or shows values written back to a tracker, and none compares the state left by loading demo data over own user data between base and candidate. The admitted backend-tests probe printed only 'Test Run Failed.' (exit 0) twice for my filters, and nothing with --filter.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:15Z
```

```text
Decided on 2026-12-28: the compare runs do not start with data of a user, so the removal cannot be compared from outside, and the gap is accepted.
```

```text
The three tests that a load removes the existing upper units, leaf units and connections pass with unchanged assertions, and DemoDataLoadsInItsOrderTest pins the order of the writes.
```

### E7

met

#### Observations

```text
refinement-answers-compare a1c42a9cc vs 93015fcb3: 327 answers over 10 scenarios IDENTICAL: view 17 and view-with-voter-key 17, log 138 and log-with-voter-key 138, off-list-log 17 (item not on the list), traceId masked.
```

### E8

met

#### Observations

```text
refinement-answers-compare a1c42a9cc vs 93015fcb3: 327 answers over 10 scenarios IDENTICAL: view 17 and view-with-voter-key 17, log 138 and log-with-voter-key 138, off-list-log 17 (item not on the list), traceId masked.
```

### E9

unmet

#### Observations

```text
architecture-rules on the candidate: 3109 of 3109 passed, including EveryApplicationClass_TakesAtMostSixConstructorParameters and TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile. The output does not print the list, so it does not show which files are on it or which classes took over the work.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-28T16:17:16Z
```

```text
Decided on 2026-12-28: a user cannot see which classes silence a rule, so the gap is accepted.
```

```text
The test over all production files that silence the rule on constructor parameters passes, and the whole-candidate review confirmed which classes took the work over.
```

### E10

unmet

#### Observations

```text
architecture-rules on the candidate: 3109 of 3109 passed, including EveryApplicationClass_TakesAtMostSixConstructorParameters and TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile. The output does not print the list, so it does not show which files are on it or which classes took over the work.
```

observation_gap

#### Waiver

None.
