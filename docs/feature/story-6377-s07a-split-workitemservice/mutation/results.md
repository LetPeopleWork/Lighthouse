# Mutation testing — 6377 (split WorkItemService)

## S1

Run 2026-12-12 against `main` @ `66c9a8189`. Gate is 80 % kill rate on the slice's files. Backend only: the slice
changes no frontend file, so the frontend gate is N/A.

| stack | score | tested | killed | survived | no coverage | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET) | **79.75 %** | 79 | 63 | 9 | 7 | 0 | 2 m 52 s |
| Backend, kill round (Stryker.NET) | **100 %** | 79 | 79 | 0 | 0 | 0 | 2 m 45 s |

Configs: `stryker.6377.s1.backend.json` (first run), `stryker.6377.s1.killround.json` (the same plus the three new
test classes). The first run's "will be tested" line said 72 and the score counts 7 no-coverage mutants on top, hence 79.
The kill round re-ran the same three files in full, so its score is the whole slice's score, not a narrowed one.

### Backend

| file | first run killed / survived / no coverage | first run | kill round |
| --- | --- | --- | --- |
| `RemainingWorkRefresh.cs` | 52 / 5 / 0 | 91.2 % | 57 of 57 killed |
| `DefaultFeatureSize.cs` | 11 / 3 / 0 | 78.6 % | 14 of 14 killed |
| `PortfoliosFedByTeam.cs` | 0 / 1 / 7 | 0 % | 8 of 8 killed |

The filter lists unit classes only: `WorkItemServiceTest`, `WorkItemServiceFetchDecisionTest`,
`DefaultSizedWorkReadsThePortfolioOnceTest`, `DefaultFeatureSizingOverrideStatesTest`, `DefaultFeatureSizingTest`,
`ZeroDefaultFeatureSizeTest`, `FeatureHasNoChildWorkItemsYetTest`, `WorkItemDomainEventsGoldTest`. Every acceptance,
integration, host and container suite is out (`check-stryker-config.py` said OK for both configs). The integration
classes that exercise `PortfoliosFedByTeam` through a host stay out, which is why that file showed 0 % at first:
the unit builder hands it a team that feeds no portfolio.

Comparison with the moved code's earlier record: no earlier run scored these methods as a whole. The 5687 run
(`epic-5687-faster-updates`) scored `WorkItemService.cs` at 73.5 % over other lines, and bug 6697 killed 6 of 6
hand-applied mutants on the `remainingWork <= 0` guard, which sits in `RemainingWorkRefresh.AssignExtrapolatedWorkToTeams`
and stays killed here. So the survivors below were already missing tests before the move; the move added none.

### Closed by this pass

New unit tests, no host started, each killing the mutants named (the kill round shows each one now killed):

| mutant (file, line) | test | what it pins |
| --- | --- | --- |
| `DefaultFeatureSize` 23, `Remove` dropped | `DefaultFeatureSizeTest.Loading_the_Portfolio_again_forgets_the_default_size_worked_out_before` | a second pass over the Portfolio sizes from the Features closed since, not from the remembered value |
| `DefaultFeatureSize` 67, `f.Size > 0` to `>= 0` | `DefaultFeatureSizeTest.A_Feature_that_closed_with_no_work_does_not_count_towards_the_percentile` | closed Features of size 0 are left out of the percentile sample |
| `DefaultFeatureSize` 81, `Add` dropped | `DefaultFeatureSizeTest.The_percentile_is_worked_out_once_however_often_the_default_size_is_asked` | the closed Features are read once per pass |
| `RemainingWorkRefresh` 29, `Save()` dropped | `RemainingWorkRefreshTest.A_refresh_saves_the_Features_it_changed` | the refresh saves once |
| `RemainingWorkRefresh` 79, `<` to `<=` | `RemainingWorkRefreshTest.A_Feature_in_an_override_state_whose_real_work_equals_the_default_size_keeps_its_real_work` | real work equal to the default size is kept |
| `RemainingWorkRefresh` 117, `FirstOrDefault` to `First` | `RemainingWorkRefreshTest.Default_work_goes_to_every_Team_when_no_Team_that_holds_work_is_known_any_more` | a Team that worked on a Feature and is gone no longer breaks the pass |
| `RemainingWorkRefresh` 153, warning dropped or emptied | `RemainingWorkRefreshTest.A_default_sized_Feature_with_no_Team_to_give_work_to_is_reported_as_a_warning` | the warning names the Feature and the Portfolio |
| `PortfoliosFedByTeam` 18, 24, 26, 39, 40, 45 (all 8) | the four scenarios of `PortfoliosFedByTeamTest` | Portfolio skipped when gone; refreshed when found; the Team's own connection is not read again; another connection is read once for several Portfolios; a deleted connection gives no default size |

I did not run each mutant by hand against the new tests; the kill round applied all 79 mutants and killed every
one, which is the check each test carries. Before the round the three new classes passed on their own (11 of 11).

### Accepted survivors

None. The kill round has no survivor and no no-coverage mutant in the slice's files. The slice's `// Stryker disable`
lines were moved with the code and stay: 49 mutants are ignored across the three files (35 + 10 + 4), each behind an inline
justification (trace log lines) the code already carried.

### Not mutated

`WorkItemService.cs` itself: the slice only removes code from it, so there is nothing new to score there.

## S2 and S3

Run 2026-12-12 against `main` @ `34331246e` (first runs), kill round @ `64a93df7c`. The maintainer chose one gate for
both slices. Gate is 80 % kill rate per run. Backend only: the slices change no frontend file, so the frontend gate
is N/A.

| run | score | tested | killed | survived | no coverage | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Feature half, first run | **66.67 %** | 201 | 134 | 50 | 17 | 0 | 4 m 00 s |
| Feature half, after the kill round | **85.57 %** | 201 | 172 | 22 | 7 | 0 | 3 m 22 s (narrowed) |
| Team half and shared, first run | **76.27 %** | 118 | 90 | 22 | 6 | 0 | 3 m 28 s |
| Team half and shared, after the kill round | **83.05 %** | 118 | 98 | 17 | 3 | 0 | 3 m 00 s (narrowed) |

Configs: `stryker.6377.s2s3.feature.backend.json` and `stryker.6377.s2s3.team.backend.json` (first runs),
`stryker.6377.s2s3.feature.killround.json` and `stryker.6377.s2s3.team.killround.json` (kill rounds). The "will be
tested" lines said 184 and 112; the scores count the no-coverage mutants on top. The kill rounds mutated only the files
that still had survivors (168 and 80 mutants) and added the six new test classes to the filter. The "after" scores are
the whole scope: the kill round's figures for the re-run files plus the first run's figures for the files it did not
re-run, which had no survivor (`FetchShapeStore` 7 of 7, `ParentPlacementPolicy` 19 of 19, `StateTransitionRules` 6 of
6, `WorkItemTransitionWriter` 29 of 29; `WorkItemService.cs` has no mutant left).

The filter lists unit classes only: the eight of S1 plus `IncrementalSourceCapabilityTest`, and for the kill round the
six new classes. Every acceptance, integration, host and container suite is out (`check-stryker-config.py` said OK for
all four configs). The moved classes are reached in the unit classes only through `WorkItemServiceTestBuilder`; the
`WorkItemService*IntegrationTest` classes that cover the Feature edges stay out, which is why `FeatureBlockedEvents`
showed 0 % at first.

### Backend

| file | first run killed / survived / no coverage | first run | after the kill round |
| --- | --- | --- | --- |
| `FeatureBlockedEvents.cs` | 0 / 10 / 7 | 0 % | 17 of 17 killed |
| `FeatureDownload.cs` | 13 / 7 / 7 | 48.1 % | not re-tested by a new test, 13 of 27 |
| `FeatureSync.cs` | 7 / 12 / 0 | 36.8 % | 18 of 19 killed |
| `FeatureTransitionWriter.cs` | 14 / 1 / 0 | 93.3 % | 14 of 15 |
| `FetchShapeStore.cs` | 7 / 0 / 0 | 100 % | not re-run |
| `ParentFeatureRefresh.cs` | 9 / 4 / 0 | 69.2 % | 9 of 13 |
| `ParentPlacementPolicy.cs` | 19 / 0 / 0 | 100 % | not re-run |
| `PortfolioFeatureRefresh.cs` | 4 / 3 / 3 | 40.0 % | 7 of 10 killed |
| `RefreshFindingsReporter.cs` | 58 / 8 / 0 | 87.9 % | 65 of 66 killed |
| `StoredFeatureUpdate.cs` | 3 / 5 / 0 | 37.5 % | 3 of 8 |
| `Models/SyncOutcome.cs` | 0 / 1 / 0 | 0 % | 1 of 1 killed |
| `IncrementalSync.cs` | 3 / 1 / 0 | 75.0 % | 3 of 4 |
| `StateTransitionRules.cs` | 6 / 0 / 0 | 100 % | not re-run |
| `TeamItemDownload.cs` | 8 / 1 / 3 | 66.7 % | 8 of 12 |
| `TeamItemSync.cs` | 15 / 9 / 0 | 62.5 % | 15 of 24 |
| `TeamWorkItemRefresh.cs` | 2 / 4 / 3 | 22.2 % | 5 of 9 killed |
| `WorkItemRefreshEvents.cs` | 27 / 6 / 0 | 81.8 % | 31 of 33 killed |
| `WorkItemTransitionWriter.cs` | 29 / 0 / 0 | 100 % | not re-run |
| `WorkItemService.cs` | 0 mutants | - | - |

The survivors were already untested before the move: the methods moved unchanged out of `WorkItemService.cs`, which the
5687 run scored at 73.5 %. The split made them visible per class.

### Closed by this pass

New unit tests, no host started (20 rows, all passed alone before the kill round; the kill round shows each mutant
named here killed):

| mutants (file, line) | test | what it pins |
| --- | --- | --- |
| `FeatureBlockedEvents` 26, 27, 33, 35, 37, 39 | `FeatureBlockedEventsTest`, four edge rows | a Feature seen for the first time raises nothing; the rising and the falling edge each raise one event; an unchanged verdict raises nothing |
| `FeatureBlockedEvents` 50, 52, 59, 63 | `FeatureBlockedEventsTest.A_Feature_that_left_the_query_...`, `A_refresh_that_returned_no_Feature_closes_no_spell` | a departed Feature's spell is closed, one still returned keeps it, an empty answer closes nothing |
| `FeatureBlockedEvents` 70, 79, 82 | `FeatureBlockedEventsTest.Both_kinds_of_event_are_published` | both event kinds reach the dispatcher |
| `FeatureSync` 40, 41, 50, 52, 63, 72, 75, 76, 78, 80 | `FeatureSyncTest` (four scenarios) | the blocked verdict is read before the stored Feature changes; the edge is published; the refresh saves Features twice and transitions once; a departed Feature's spell is closed |
| `RefreshFindingsReporter` 51, 53, 55, 56, 57 (2), 59 | `RefreshFindingsReporterTest` | one warning with the count of dropped copies and the affected ids, none without duplicates |
| `PortfolioFeatureRefresh` 17 (2), 26; `TeamWorkItemRefresh` 16 (2), 25; `SyncOutcome` 49 | `PortfolioFeatureRefreshTest`, `TeamWorkItemRefreshTest` | a unit that reads no item types is kept, the outcome says why, the operator gets one Information line |
| `WorkItemRefreshEvents` 27, 32, 97, 98 | `WorkItemRefreshEventsTest` | an unchanged blocked verdict raises nothing; an item not in progress, or in progress with no known start, is never judged blocked for staleness |

### Accepted survivors

Equivalent mutants, which no test can kill:

| file, line | mutant | why it is equivalent |
| --- | --- | --- |
| `FeatureSync` 18 | `false` to `true` | `infersDefaultFeatureSize` is read only by `ToExtrapolate`, which the refresh never calls on this object |
| `RefreshFindingsReporter` 62 | `First` to `FirstOrDefault` | a group from `GroupBy` is never empty |
| `IncrementalSync` 20 | `Succeeded: false` to `true` | `NotScannable` has no source, and `SyncModeResolver` answers Full on that before it reads `Succeeded` |
| `FeatureDownload` 192 | `Succeeded: false` to `true` | after a failed parent sweep the delta path finds no stamp, so it downloads every parent key, the same call the full path makes |
| `WorkItemRefreshEvents` 74 | `return` dropped | the next branch runs only when the item is not stale, so falling through changes nothing |
| `WorkItemRefreshEvents` 108 | blocked-since always set | `BlockedSince` is read only when the item is blocked |

Debug trace lines, like the `// Stryker disable` lines S1 kept: an operator reads the summary line, not these.
`ParentFeatureRefresh` 29 (2), `StoredFeatureUpdate` 31 (2) and 36 (2), `TeamItemSync` 83 (2), 115 (2) and 121 (2).

Not killed, real missing tests, left open by this pass (the gate is met without them, the command asks for no further
round):

| file, line | mutant | test that would kill it |
| --- | --- | --- |
| `FeatureDownload` 100, 102, 187, 189 | scan-failure warnings dropped or emptied | a sweep that throws, read back from a `RecordingLogger` |
| `FeatureDownload` 105 | failed Feature sweep read as succeeded | a sweep that throws must still download every Feature |
| `FeatureDownload` 152 (3), 171, 208, 217, 219 | parent delta or full decision | stored parents, one moved and one not, on a scannable connector: only the moved one is downloaded, and nothing is asked for when none moved |
| `FeatureDownload` 226 | exception text emptied | a connector that reads no Features, message named |
| `ParentFeatureRefresh` 43, 56 | parent save dropped; stored parents not handed on | the parent delta scenario above, through `ParentFeatureRefresh` |
| `StoredFeatureUpdate` 21 | dependency reconcile dropped | a new Feature with tracker links reaches the reconciler |
| `FeatureTransitionWriter` 49 | `Max` to `Min` | two moves into the current state: the later one dates it |
| `PortfolioFeatureRefresh` 30 (2), 40; `TeamWorkItemRefresh` 29 (2), 38, 42 | "Updating ..." Information line, dependency report, remaining-work refresh, unit save | a refresh through each class with recording collaborators |
| `TeamItemDownload` 85, 87, 90, 113 | Team scan failure and empty keyed download | as for `FeatureDownload` |
| `TeamItemSync` 43, 44, 96 | the two saves; staleness over the items the Team still holds | a delta refresh of a stored in-progress item past its threshold raises `WorkItemBecameStale` |

### Not mutated

`ServiceNowReadException.cs`, `ServiceNowWorkTrackingConnector.cs`: the change is to comments only.
`WorkItemsModule.cs`: registrations only. `IPortfolioFeatureRefresh.cs`, `ITeamWorkItemRefresh.cs`: interfaces with no
code to mutate.

## S4 and S5 — no run (2026-12-12)

S4 (`25a518615..b7a7a2d3b`) changed four production lines and deleted two files:

- `TeamDataService` now injects `ITeamWorkItemRefresh` in place of `IWorkItemService` and calls the same method on it.
- `PortfolioUpdater` resolves `IPortfolioFeatureRefresh` in place of `IWorkItemService` and calls the same method on it.
- `WorkItemsModule` lost the registration of the deleted service.
- `WorkItemService.cs` and `IWorkItemService.cs` were deleted.

None of these adds an operator, a literal, a condition or a statement. The statements on the two call lines are the ones the
previous runs already covered: only the receiver's type changed. A run over those two whole files would mutate code
this Story did not touch, so none was made. The whole suite stayed green at every slice (18656 passed at S5).

S5 changed no production code. It moved two test classes, renamed them after their files, and changed the docs and the
EXAMINE command script.
