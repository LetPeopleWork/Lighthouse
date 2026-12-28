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
The forecast write-back of an upper unit is resolved with a mapping whose date format cannot be used, followed by a good mapping.
```

```text
The bad mapping is skipped and the good mapping still gives its update with the same value. The existing write-back and blackout shift tests keep their assertions on the other fields and values.
```

```text
The same fields get the same values, and one broken mapping does not stop the others.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

ResolveForecastWriteBackForPortfolio\_OneMappingCannotBeResolved\_StillWritesTheOthers

```text
A failing mapping drops the updates already collected before it: the test puts the bad mapping first, with no good one ahead of it.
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

None.

## Charter

None.

## Examination

None.
