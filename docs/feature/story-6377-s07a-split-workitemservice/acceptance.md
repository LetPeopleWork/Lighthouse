# Acceptance brief: story\-6377\-s07a\-split\-workitemservice

## Slices

### S1

##### Covers

P3

```text
The compiled Work Items code is read for which of its types reach the Flow metrics portfolio service and the percentile calculation
```

```text
Only the default-size class reaches each of the two; today the refresh service does
```

```text
A refresh sizes Features without a guess as before, and the architecture rules name the one type that reads Flow metrics
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

TheDefaultFeatureSizeAlone\_HoldsEachFlowMetricsEdgeOfWorkItems

```text
Both classes read Flow metrics, or the old service keeps one of the two edges beside the new class, so a second Work Items type still reaches Flow metrics
```

###### Obligations


##### Covers

P1

```text
The compiled Work Items code is read for which classes call the remaining-work class and the class that finds the Portfolios fed by a Team
```

```text
Each is called by at least one refresh entry class, and by no other class; today neither exists
```

```text
A Team refresh still refreshes the remaining work and the Portfolios it feeds
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

TheRefresh\_CallsTheClassThatTookOverItsWorkFromTheClassThatOwnsTheRefreshEntry

```text
A call from a refresh entry class that runs the step outside the right refresh is accepted; and a class that is registered but never reached is only caught here, the lost saves are caught by the existing refresh tests
```

###### Obligations


##### Covers

P1

P3

```text
Every Work Items Application class is read for the percentile and guess caches it holds
```

```text
Only the default-size class holds them, both of them; today the refresh service holds them
```

```text
Default sizes are found once per refresh as before, never shown stale
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

TheDefaultSizeCaches\_LiveInTheDefaultFeatureSizeAndInNoOtherApplicationClass

```text
One cache moves and the other stays in the default-size class beside a copy kept elsewhere is refused; a cache held as a different collection type than a dictionary keyed by Feature id would be accepted
```

###### Obligations


##### Covers

P1

```text
The Work Items registrations are read for the three new remaining-work classes
```

```text
Each is registered exactly once with a per-scope lifetime; today none is registered
```

```text
Each refresh sees its own default-size guesses and none outlives the refresh
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

EachClassOfTheRemainingWorkPass\_IsRegisteredOncePerScope

```text
A singleton or transient registration is accepted if only the first of two registrations is looked at; the rule requires exactly one registration and that it is scoped
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Running a Team refresh and a Portfolio refresh over the same fixture before and after the split yields identical sync outcomes, saved Work Items and Features, state transitions, remaining work, default sizes, and the same published domain events in the same order (refresh-answers-compare and refresh-reactions-compare show no difference).
```

```text
Comparison covers only the fixtures the probes replay; refresh paths or tracker shapes outside them are unseen, and event order under concurrency is not shown.
```

yes

None.

None.

#### E2

##### Promises

P1

```text
The existing refresh-related backend tests (probe backend-tests with a refresh/work item class fragment) pass, and their only differences from before are construction sites and file moves, not changed assertions.
```

```text
A green test run does not show that no assertion was weakened; that needs a diff the user-view probe may not reveal.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
WorkItemService and IWorkItemService are gone, the Team refresh is reachable through ITeamWorkItemRefresh and the Portfolio refresh through IPortfolioFeatureRefresh, and each use-case class takes at most six constructor parameters (architecture-rules and backend-tests on the relevant fragment show this).
```

```text
Architecture rules see type names and constructor arity only; a renamed shim that keeps the old role would not be seen.
```

yes

None.

None.

#### E4

##### Promises

P2

```text
The Work Items area carries no S107 suppression, and the inline list of production files with an S107 suppression has 18 entries instead of 19.
```

```text
The count is visible only if a rule or test pins the list; suppressions in other forms (editorconfig, pragma variants) are not seen.
```

yes

None.

None.

#### E5

##### Promises

P3

```text
The architecture rules (architecture-rules probe) pass and express one sole writer of Work Item transitions, one sole writer of Feature transitions, and an acyclic graph of successor classes from the two ports down, with no rule weakened or removed relative to before.
```

```text
Passing rules do not show they were not loosened; that needs comparison with the earlier rule set.
```

yes

None.

None.

#### E6

##### Promises

P3

```text
Every architecture rule list that once named WorkItemService names its successor, and no list keeps the old WorkItemService key.
```

```text
A stale key in a list that no probe prints would not be seen.
```

yes

None.

None.

#### E7

##### Promises

P4

```text
The three connector-capability oracle files sit together in the Tracker integration test folder, their assertions unchanged, and they still run green (backend-tests with a connector capability fragment).
```

```text
File location and unchanged assertions are not observable through a pass count alone.
```

yes

None.

None.

#### E8

##### Promises

P4

```text
ADR-270 and ARCHITECTURE.md describe the split shape (the two ports and their use-case classes) and no longer describe WorkItemService as existing.
```

```text
Prose accuracy is not machine-checked; the probes do not read documents.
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
