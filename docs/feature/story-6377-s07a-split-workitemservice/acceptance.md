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

### S3

##### Covers

P3

```text
The compiled production code is read for every type that depends on the store of Work Item state transitions
```

```text
Apart from the store's own adapter, the Flow metrics reader and the start-up registration, only the Work Item transition writer depends on it; today the refresh service does
```

```text
A Work Item's state moves and the moment it entered its current state are recorded once, by one rule, so its cycle time and time in each state stay as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

TheWorkItemTransitionWriter\_IsTheOnlyTypeThatWritesWorkItemStateTransitions

```text
The Flow metrics reader, which the rule names as a sanctioned reader, starts to write transitions; or the one writer records the wrong moves, which the transition-sync, fallback and seam tests catch, not this rule
```

###### Obligations


##### Covers

P1

```text
A Team's first and next refresh run through the Team refresh entry over a scenario database of its own and an uploaded CSV connection
```

```text
The same outcome line, the same stored Work Items, the same stored state moves and blocked periods, what left the upload dropped, and the same announcements in the same order as before the split
```

```text
A Team refresh stores and announces exactly what it did before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

RefreshesStayTheSameTest

```text
Remaining work or the fetch shape recorded differently; those are read by the Work Item refresh unit tests
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh syncs Work Items whose tracker reports their state history
```

```text
The stored transitions are added, corrected and removed by the same diff rule, and the moment each Work Item entered its current state is the same, as before the split
```

```text
State moves and current-state times of a Team's Work Items read the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

WorkItemServiceTransitionSyncIntegrationTest

```text
A transition written by a second class with the same content; the sole-writer rule catches that
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh syncs Work Items from a tracker that reports no state history
```

```text
A state that moved between two downloads sets the current-state time from that move, an unchanged state invents no transition, and a tracker with history keeps its real transitions, as before the split
```

```text
A Team on a tracker without history still gets its state moves and cycle times
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

WorkItemServiceTransitionFallbackIntegrationTest

```text
The move between two downloads stamped a little later than the sync time; the scenarios read the current-state time, not every field of the move
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh reads Work Items from an uploaded CSV with state-entered dates
```

```text
Each Work Item's current-state time and transitions come from the uploaded dates, as before the split
```

```text
A CSV Team's time in state reads the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

WorkItemServiceCsvStateEnteredSeamIntegrationTest

```text
A CSV without state-entered dates handled differently; the fallback tests read that
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh reads the demo data's Work Items
```

```text
Each Work Item's current-state time and transitions come from the demo data's dates, as before the split
```

```text
The demo Teams show the same time in state
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

DemoDataStateEnteredSeamIntegrationTest

```text
A demo Work Item without dates handled differently; the fallback tests read that
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh syncs a state change while one handler of the announcement fails
```

```text
The Work Item transitioned announcement is published and its other handler runs, the item and its current-state time stay saved, a republish drives the reaction again, and the transition table holds no rows for the announcements, as before the split
```

```text
A failing reaction never loses a Team's synced state change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

WorkItemDomainEventsGoldTest

```text
The blocked and stale announcements published in another order; the Team refresh scenarios read that order
```

###### Obligations

None.

##### Covers

P1

```text
A ServiceNow Team refreshes its Work Items from a local ServiceNow instance, with and without the instance's state metrics
```

```text
Its work arrives as Work Items on the right days, and its time in state comes from the instance's history or from the changes the refresh observed, as before the split
```

```text
A ServiceNow Team refresh reads the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs

ServiceNowTeamSync

```text
A change only another tracker's download would show; the CSV and demo scenarios read those
```

###### Obligations

None.

##### Covers

P1

```text
A Team refresh runs over many fixtures: parents placed, items removed, blocked and stale Work Items, scan, delta and full fetches, remaining work
```

```text
The same saved Work Items, transitions, outcomes, logs and announcements as before the split
```

```text
Every Team refresh case the unit tests know behaves as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

WorkItemServiceTest

```text
A behaviour only the stored database shows, which the integration and port scenarios read
```

###### Obligations

None.

##### Covers

P1

P3

```text
The compiled production code is read for which classes call the Team refresh, directly or through its port
```

```text
It exists and at least one production class other than the module that registers it calls it; today it does not exist
```

```text
A Team refresh runs from its own class
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

TheTeamRefresh\_IsCalledFromOutsideTheTeamHalf

```text
The Team refresh is called for a trivial member while the old service still runs the Team half itself; the sync and step rules below and the sole-writer rule narrow this
```

###### Obligations

None.

##### Covers

P1

P3

```text
The compiled production code is read for which classes run the Team Work Item sync
```

```text
Exactly one class runs it, the Team refresh (the module that registers it does not count); today the sync does not exist
```

```text
A Team's Work Items are synced only as a step of the Team refresh, after the fetch shape is decided and before the remaining work is updated
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

TheTeamItemSync\_IsRunOnlyByTheTeamRefresh

```text
The Team refresh runs the sync but in a different place in its sequence; the refresh and fetch decision tests read that order, not this rule
```

###### Obligations

None.

##### Covers

P1

P3

```text
The compiled production code is read for which classes run the Team download, the Work Item transition writer and the Work Item refresh events
```

```text
Each exists and the Team Work Item sync is among the classes that run it (another class may share it; the module that registers it does not count); today none exists
```

```text
A Team refresh downloads, records state moves and announces its events from their own classes, run by the sync in the order they ran before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

EachStepOfTheTeamHalf\_IsRunByTheStepBeforeIt

```text
A step is also run from another class with a copy of the old code; the sole-writer rule closes that for the transition writer, and the unchanged refresh tests for the outcomes
```

###### Obligations

None.

### S4

##### Covers

P2

```text
The production assembly is searched for a type named WorkItemService or IWorkItemService
```

```text
Neither type exists
```

```text
The refresh has no single facade beside the two ports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

NoSingleServiceRunsBothRefreshes

```text
A renamed facade or one left in another namespace of another name
```

###### Obligations


##### Covers

P2

```text
The Team data service and the Portfolio updater are read for what they depend on
```

```text
Team data service depends on ITeamWorkItemRefresh, Portfolio updater on IPortfolioFeatureRefresh
```

```text
Each refresh is reached through its own port
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

EachRefreshIsAskedThroughItsPort

```text
A caller that reaches the refresh by another route while the port is registered but unused
```

###### Obligations


##### Covers

P2

```text
Every Work Items Application class has its constructors counted
```

```text
None takes more than six parameters
```

```text
No Work Items class needs a suppression for too many parameters
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

EveryApplicationClass\_TakesAtMostSixConstructorParameters

```text
A seven-parameter class with a parameter object hiding collaborators
```

###### Obligations


##### Covers

P3

```text
The classes behind the ports are read for their dependencies
```

```text
No step depends on a port; no download, writer, event, policy or store class depends on a step or a port
```

```text
The refresh keeps its shape: ports run steps, steps use lower classes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

NoStepDependsOnAPort\_AndNoLowerClassDependsOnAStepOrAPort

```text
A dependency that runs upward through an interface not named in the lists
```

###### Obligations


##### Covers

P3

```text
The dependency graph among the ports and their classes is walked
```

```text
No cycle and every named class exists
```

```text
The container can always build the refresh classes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheClassesBehindThePorts\_FormNoCycle

```text
A cycle through a class outside the named set; a renamed class removes its edges (existence is pinned by EveryNamedClassOfTheShape_Exists)
```

###### Obligations


##### Covers

P3

```text
The names used by the layer rules are looked up in the production assembly
```

```text
Every named class and port exists
```

```text
A renamed class cannot silently leave a rule empty
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

EveryNamedClassOfTheShape\_Exists

```text
A new class added behind the ports that no list names
```

###### Obligations


##### Covers

P2

```text
Production source files are scanned for a pragma disabling the too-many-parameters rule
```

```text
Exactly the 18 listed files carry it and none is in Work Items
```

```text
The Work Items file left the list, 18 remain; the design's grep counted 19 only because it also matched a different rule, S1075, in StubOAuthProvider
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
A pragma that lists several rule codes in one line is caught; a SuppressMessage attribute instead of a pragma is not
```

###### Obligations


##### Covers

P3

```text
The architecture rule files are scanned for quoted WorkItemService or IWorkItemService keys
```

```text
None remains except the one named allowed-callers line of the earlier split rule
```

```text
No rule list keeps an old key for the removed services
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

NoArchitectureRuleKeepsAKeyForTheRemovedServices

```text
A key written without quotes or in a file outside the Architecture folder
```

###### Obligations


### S5

##### Covers

P4

```text
Run the placement test and the three capability tests
```

```text
The placement list names the Feature source and Write-back target capability test files under the Tracker integration Application test folder beside the incremental source capability test, each with its class named after the file in that folder's namespace; all three capability tests pass with no assertion changed
```

```text
The three connector-capability tests sit together in one Tracker integration test folder and still pass
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationUnitTestPlacementTest\.cs

ATrackerIntegrationUnitTestFile\_SitsOnlyInItsModuleFolder\_AndKeepsItsClassInThatFolder

```text
Only the files are copied and the old Architecture copies are left behind (the rule reports a file still held in another folder), or the class keeps its old ArchUnit name so no class named after the file exists
```

###### Obligations












##### Covers

P4

```text
Read the Flow metrics edge row, refresh glossary and role-name example of the bounded-context ADR, and the module map of the architecture overview
```

```text
They name the split refresh classes and the two capability ports, and no longer name the removed service
```

```text
A reader of the architecture documents finds the split shape
```

##### Disposition

NotTested

```text
Documentation prose is reviewed, not tested; pinning wording would be a prose gate
```

craft\-and\-reviewer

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

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T07:30:17Z
```

```text
Examiner miscount: git grep 'disable S107' also matches the one 'disable S1075' file (StubOAuthProvider.cs). Counted on the rule alone (git grep -lE 'disable S107\b') the list is 19 at base 012dab620 and 18 at HEAD, none under Work Items, exactly as E4 says.
```

```text
S07a S4 oracle and the BannedSymbols/S107 placement list pin the count; the examiner's own observation shows WorkItems carries no S107 suppression.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe refresh-answers-compare base 012dab620 vs candidate 37457f656: 343 answers over 9 scenarios plus parent-placement 2136 compared, 0 different; VERDICT IDENTICAL. Probe refresh-reactions-compare: 3 observable reactions identical; 4 blocked-period reactions NOT OBSERVABLE on either side (limit).
```

### E2

met

#### Observations

```text
Probe backend-tests fragments: RefreshesStayTheSame 4/4, WorkItemRefresh 70/70, TeamDataService 5/5, CapabilityTest 16/16 passed. Own diff base..HEAD of tests: 83 files, removed assert-like lines 202 vs added 278, test attribute count 16301->16368; not a per-assertion proof.
```

```text
Probe refresh-answers-compare base 012dab620 vs candidate 37457f656: 343 answers over 9 scenarios plus parent-placement 2136 compared, 0 different; VERDICT IDENTICAL. Probe refresh-reactions-compare: 3 observable reactions identical; 4 blocked-period reactions NOT OBSERVABLE on either side (limit).
```

### E3

met

#### Observations

```text
Probe architecture-rules: 2990/2990 passed (includes the Architecture namespace and the three capability test classes). Probe workitems-edge-show: 103/103 passed. Git grep: WorkItemService.cs absent from Modules/WorkItems/Application; production code has no WorkItemService/IWorkItemService references; remaining mentions are the shape rule's own negative cases (WorkItemRefreshShapeArchUnitTest pins both names as forbidden keys, with a regex guard) and one placement-test string; ITeamWorkItemRefresh and IPortfolioFeatureRefresh exist in Application. Per-class ctor arity not directly read; enforced by the passing shape rule per the packet.
```

### E4

unmet

#### Observations

```text
Own git grep of 'disable S107' in production Lighthouse.Backend/*.cs: base 012dab620 had 20 files incl Modules/WorkItems/Application/WorkItemService.cs; HEAD has 19 files, 0 under Modules/WorkItems. This matches P2 (20 to 19). Expectation E4 text says '18 entries instead of 19', which contradicts P2.
```

expectation_defect

#### Waiver

None.

### E5

met

#### Observations

```text
Probe architecture-rules: 2990/2990 passed (includes the Architecture namespace and the three capability test classes). Probe workitems-edge-show: 103/103 passed. Git grep: WorkItemService.cs absent from Modules/WorkItems/Application; production code has no WorkItemService/IWorkItemService references; remaining mentions are the shape rule's own negative cases (WorkItemRefreshShapeArchUnitTest pins both names as forbidden keys, with a regex guard) and one placement-test string; ITeamWorkItemRefresh and IPortfolioFeatureRefresh exist in Application. Per-class ctor arity not directly read; enforced by the passing shape rule per the packet.
```

### E6

met

#### Observations

```text
Probe architecture-rules: 2990/2990 passed (includes the Architecture namespace and the three capability test classes). Probe workitems-edge-show: 103/103 passed. Git grep: WorkItemService.cs absent from Modules/WorkItems/Application; production code has no WorkItemService/IWorkItemService references; remaining mentions are the shape rule's own negative cases (WorkItemRefreshShapeArchUnitTest pins both names as forbidden keys, with a regex guard) and one placement-test string; ITeamWorkItemRefresh and IPortfolioFeatureRefresh exist in Application. Per-class ctor arity not directly read; enforced by the passing shape rule per the packet.
```

### E7

met

#### Observations

```text
Moved capability oracles: FeatureSourceCapabilityTest.cs, WriteBackTargetCapabilityTest.cs and IncrementalSourceCapabilityTest.cs all in Lighthouse.Backend.Tests/Modules/TrackerIntegration/Application. Diff of old Architecture/*CapabilityArchUnitTest.cs vs new: only namespace, class name and test-builder construction lines (WorkItemServiceTestBuilder.Build -> WorkItemRefreshTestBuilder.BuildPortfolioRefresh) differ; no assertion changed. CapabilityTest run 16/16 passed.
```

```text
Probe backend-tests fragments: RefreshesStayTheSame 4/4, WorkItemRefresh 70/70, TeamDataService 5/5, CapabilityTest 16/16 passed. Own diff base..HEAD of tests: 83 files, removed assert-like lines 202 vs added 278, test attribute count 16301->16368; not a per-assertion proof.
```

### E8

met

#### Observations

```text
Docs read via git grep: ARCHITECTURE.md row 2 names ITeamWorkItemRefresh/IPortfolioFeatureRefresh, TeamWorkItemRefresh/PortfolioFeatureRefresh and the use-case classes, says Story 6377 split the former WorkItemService. ADR-270 has section 'Edges after splitting WorkItemService (Story 6377, 2026-12-12)' and older table rows annotated 'since Story 6377' with DefaultFeatureSize/ParentPlacementPolicy replacing WorkItemService; remaining WorkItemService mentions are historical, marked former/split.
```
