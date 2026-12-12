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
Each is called by at least one refresh entry class (the module that registers it does not count), and by no other class; today neither exists
```

```text
A Team refresh still refreshes the remaining work and the Portfolios it feeds
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

TheRefresh\_CallsTheClassThatTookOverItsWorkFromTheClassThatOwnsTheRefreshEntry

```text
A call from a refresh entry class that runs the step outside the right refresh is accepted; a lost save is caught by the existing refresh tests, not here
```

###### Obligations


##### Covers

P1

P3

```text
Every Work Items Application class is read, instance and static fields, for the percentile and guess caches it holds
```

```text
Only the default-size class holds them, both of them, as any dictionary kind keyed by unit id; today the refresh service holds them
```

```text
Default sizes are found once per refresh as before, never shown stale
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

TheDefaultSizeCaches\_LiveInTheDefaultFeatureSizeAndInNoOtherApplicationClass

```text
A cache kept in a collection that is not a dictionary keyed by unit id, or in a property computed on demand, is accepted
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



### S2

##### Covers

P3

```text
The compiled production code is read for every type that depends on the store of Feature state transitions
```

```text
Apart from the store's own adapter, the Flow metrics reader and the start-up registration, only the Feature transition writer depends on it; today the refresh service does
```

```text
A Feature's state moves are recorded once, by one rule, so its cycle time and time in each state stay as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

TheFeatureTransitionWriter\_IsTheOnlyTypeThatWritesFeatureStateTransitions

```text
The Flow metrics reader, which the rule names as a sanctioned reader, starts to write transitions; or the one writer records the wrong moves, which the existing Feature transition tests catch, not this rule
```

###### Obligations


##### Covers

P3

```text
The compiled Work Items code is read for which of its types reach the Feature ordering of Organisation set-up and the parent choice of Tracker integration
```

```text
Only the Feature sync reaches the Feature ordering and only the parent placement policy reaches the parent choice (the module that registers them does not count); today the refresh service reaches both
```

```text
Features keep their order and their parents as before, and the architecture rules name the one class that holds each edge into another context
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

EachEdgeOfTheFeatureHalfIntoAnotherContext\_IsHeldByTheOneClassThatUsesIt

```text
A type outside Work Items starts to reach the Feature ordering or the parent choice; the rule looks at Work Items only
```

###### Obligations

None.

##### Covers

P1

P3

```text
The compiled production code is read for which classes call each class of the Portfolio Feature half: the Portfolio refresh (directly or through its port), the Feature sync, the Feature download, the transition writer, the blocked events, the stored Feature update, the parent Feature refresh, the fetch shape store, the parent placement policy and the findings reporter
```

```text
Each exists and is called by at least one other production class, the parent placement policy and the findings reporter by at least two because both halves use them; the module that registers them and the class itself do not count; today none exists
```

```text
A Portfolio refresh runs each step of the Feature half from its own class, and the Team and Portfolio refreshes place parents and report unread settings by one shared rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

EachClassOfTheFeatureHalf\_IsCalledByTheRefresh

```text
A class is called for a trivial member while a copy of its step still runs in the old service; the sole-writer and edge rules and the unchanged refresh tests narrow this, the rule alone does not
```

###### Obligations

None.

##### Covers

P1

```text
A Portfolio's first and next refresh run through the Portfolio refresh entry over a scenario database of its own and an uploaded CSV connection
```

```text
The same outcome line, the same stored Features under the same parents with the same sizes, the same stored state moves and blocked periods, and the same announcements in the same order as before the split
```

```text
A Portfolio refresh stores and announces exactly what it did before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

A\_Portfolios\_next\_refresh\_stores\_the\_new\_states\_without\_moves\_and\_opens\_the\_blocked\_period\_of\_the\_waiting\_Feature

```text
A change only to remaining work or default sizes, which these scenarios do not read; those are pinned by the remaining-work tests
```

###### Obligations

None.

##### Covers

P1

```text
A Portfolio refresh syncs Features whose state moved, whose history was corrected, or that are new
```

```text
The Feature state transitions saved and the time each Feature entered its current state are the same as before the split
```

```text
Feature cycle times and time in each state are unchanged after a refresh
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

WorkItemServiceFeatureTransitionIntegrationTest

```text
A transition written by a second class with the same content; the sole-writer rule catches that
```

###### Obligations

None.

##### Covers

P1

```text
A Portfolio refresh runs with an unchanged, a changed and a never-recorded fetch shape
```

```text
The same choice between a full and a delta fetch, the same reason on the outcome, and the fetch shape recorded only after the fetch completed, as before the split
```

```text
A Portfolio refresh fetches as much from the tracker as it did before, and says why
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

WorkItemServiceFetchDecisionTest

```text
The update time recorded after instead of before the fingerprint; the order of those two writes is not read here
```

###### Obligations

None.

##### Covers

P1

```text
A Feature that is blocked, unblocked and leaves its Portfolio over several refreshes
```

```text
Its blocked periods open and close and a departed Feature's open period is swept, as before the split
```

```text
The blocked history of a Portfolio's Features reads the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

PortfolioBlockedHistoryAcceptanceTest

```text
The blocked and unblocked announcements published in another order; the order is read by the Portfolio refresh scenarios
```

###### Obligations

None.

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
