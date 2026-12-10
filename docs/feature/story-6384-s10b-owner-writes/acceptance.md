# Acceptance brief: story\-6384\-s10b\-owner\-writes

## Slices

### S1

##### Covers

P1

```text
Run the write rule over the compiled backend
```

```text
Organisation set-up writes no Feature row
```

```text
The maintainer sees set-up stop writing Feature rows, because Work Items alone writes the manual order
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

OrganisationSetupWritesNoFeatureRow

```text
Set-up keeps writing Feature rows through a type outside its own namespace; the ownership list comparison covers that
```

###### Obligations



##### Covers

P1

P5

```text
Run the retry rule over the compiled backend
```

```text
Every type that opens a transaction on the database context also takes its retry strategy
```

```text
A reorder still works on Postgres, which refuses a transaction opened outside the retry
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

EveryTypeThatOpensATransactionOnTheDatabaseContext\_AlsoTakesTheRetryStrategy

```text
A transaction opened on a bare connection without the strategy (stated ceiling of the rule)
```

###### Obligations

None.

##### Covers

P1

P5

```text
Place the second of four placed Features before the first, through the ranking service
```

```text
Only the two Features whose place changes are written, the places are the new order and one rank-changed announcement follows
```

```text
A reorder changes only the moved places
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

AMoveWritesOnlyTheFeaturesWhosePlaceChanges

```text
A move that writes a different statement kind but the same count of statements
```

###### Obligations


##### Covers

P1

P5

```text
Place the third of three Features before the first while the database refuses the first Feature's new place
```

```text
The move fails, every place stays as it was and nothing is announced
```

```text
A failed reorder leaves the order untouched
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

AWriteRefusedHalfwayThroughAMoveLeavesEveryPlaceAsItWas

```text
A transaction that covers only some of the writes while the refused one is last
```

###### Obligations


##### Covers

P1

P5

```text
Seed three unplaced Features while somebody places the second at seven from a second connection
```

```text
The chosen place stays seven and the others are numbered after it in the tracker's sequence
```

```text
The seeder never overwrites a place somebody chose
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

ASeedKeepsAPlaceSomebodyChoseWhileItWorked

```text
A seed that numbers from the lowest free place instead of after the highest, if no place is chosen meanwhile
```

###### Obligations



##### Covers

P1

P5

```text
Ask to move a Feature that does not exist before an existing one
```

```text
The move is refused as Feature not found, no place changes and nothing is announced
```

```text
A move of a missing Feature changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

AMoveOfAFeatureThatDoesNotExistIsRefusedAndChangesNothing

```text
A refusal reported as Target not found, or one that renumbers places before refusing
```

###### Obligations

None.

##### Covers

P1

P5

```text
Ask to move a Feature before a target that does not exist
```

```text
The move is refused as Target not found, no place changes and nothing is announced
```

```text
A move against a missing target changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

AMoveAgainstATargetThatDoesNotExistIsRefusedAndChangesNothing

```text
A refusal reported as Feature not found, or one that announces a rank change
```

###### Obligations

None.

### S2

##### Covers

P2

```text
Read the compiled backend with the owner-only-write rule
```

```text
Flow metrics writes no blocked spell of a Work Item or a Feature; today the demo blocked-history handler is named for both tables
```

```text
The CI build shows Work Items as the only writer of the demo's blocked history
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest\.cs

FlowMetricsWritesNoBlockedSpell

```text
Flow metrics stops writing only one of the two tables, or the writer moves to another non-owner class
```

###### Obligations


##### Covers

P2

```text
Read the compiled backend with the owner-only-write rule
```

```text
The Team repository writes no Feature work; today it is named for the Feature work table
```

```text
The CI build shows the Team repository no longer deletes Feature work itself
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest\.cs

TheTeamRepositoryWritesNoFeatureWork

```text
The explicit delete moves into another non-owner class
```

###### Obligations


##### Covers

P2

P5

```text
Delete a Team that has Feature work, through the Team repository, in a scope that has not loaded that work, while another Team has work on the same Feature
```

```text
The Team and its Feature work are gone; the other Team and its work on the same Feature stay; the Feature stays
```

```text
Deleting a Team still leaves no Feature work behind and touches nothing of other Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest\.cs

DeletingATeamLeavesNoFeatureWorkOfThatTeamAndKeepsAnotherTeamsWorkOnTheSameFeature

```text
The database cascade is dropped but a delete that loads the work is added; or the delete removes every Team's work on the Feature
```

###### Obligations


### S3

##### Covers

P3

P5

```text
The test assembly is read for every test that sets a Team or Portfolio connection itself
```

```text
No test type other than the one helper sets it; today about 244 types are named with the count, the first five and that the rest follow
```

```text
The maintainer sees which tests still hold a unit's connection themselves and the size of the work
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

NoTestPutsAUnitOnItsConnectionExceptThroughTheHelper

```text
The rule skips nested types, lambdas or async methods, or counts only Team and not Portfolio
```

###### Obligations

None.

##### Covers

P3

```text
The test assembly is read for the helper
```

```text
The helper is found setting the connection, so an empty scan cannot pass
```

```text
A missing helper is reported instead of a silent pass
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

TheHelperDoesPutAUnitOnItsConnection

```text
A scan that finds no setter at all passes
```

###### Obligations

None.

##### Covers

P3

P5

```text
A made-up test type sets the connection on a new Team, on a Portfolio, in a lambda, after an await or through the shared base
```

```text
Each way of setting it is named, so the rule is known to catch one
```

```text
A test that sets the connection again fails the build and is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

ATestTypeThatSetsTheConnectionItselfIsNamed

```text
The rule misses calls made through callvirt, in lambdas or in async state machines
```

###### Obligations

None.

##### Covers

P3

```text
Made-up types read the connection, set its id, or set the same-named member of a write-back mapping
```

```text
None of them is named
```

```text
Tests that do not put a unit on its connection are left alone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

ReadingTheConnection\_ItsId\_AndTheSameNamedMemberOfAMappingAreNotNamed

```text
The rule names every setter of that member name whatever type declares it
```

###### Obligations

None.

##### Covers

P3

```text
The made-up helper sets the connection
```

```text
It is found and not named as an offender
```

```text
The one helper is the only allowed place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

TheHelperItselfIsFoundAndIsNotAnOffender

```text
The helper is named as an offender, or not found
```

###### Obligations

None.

##### Covers

P3

```text
Twelve made-up offenders are reported
```

```text
The message gives the count, the first five names and that seven more follow
```

```text
The failure stays readable with hundreds of offenders
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

ManyOffendersAreReportedWithTheirCountTheFirstHandfulAndThatTheRestFollow

```text
The message lists all names or omits the count
```

###### Obligations

None.

### S4

##### Covers

P4

P5

```text
Read the compiled backend for inner code (module Application or Domain, API helpers) that reads the connection of a Team or a Portfolio
```

```text
Only FetchFingerprint, WorkItemService, RefinementViewQuery and DeliveryForecastPublishingHandler read it; any other reader is named, and a listed type that no longer reads it is named
```

```text
The maintainer sees in the CI result which inner code still walks from a unit to its connection, and the list shrinks only as the code moves
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

OnlyTheListedTypesReadTheConnectionOfAUnit\_AndTheListShrinksWithTheCode

```text
a reader not on the list that reads the connection only in a lambda, async method, null-conditional or property pattern, or through the shared owner interface, stays unnamed
```

###### Obligations


##### Covers

P4

```text
Made-up inner types read the connection in each way of writing (plain, null-conditional, property pattern, lambda, after an await, shared base, owner interface) or only set it, read its id, or read a write-back mapping's same-named member; the list is compared with an unlisted reader and a stale listed type
```

```text
Each way of reading is named, the three non-reads are not, and the comparison names both the unlisted reader and the stale entry
```

```text
The rule cannot pass by seeing nothing, and does not fail the build for what inner code may do
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

ATypeThatReadsTheConnectionOfAUnitIsNamed

```text
a rule that scans no type, or ignores one way of reading, still passes the real list
```

###### Obligations


##### Covers

P4

P5

```text
Read the compiled backend for the nine inner services (write-back, forecast filter, blocked rules, stage healing and matching, delivery rules, sources, sync and publishing) and any use of the connection reader
```

```text
All nine exist and none uses the connection reader, so none can read the connection once per row or item; a made-up type that takes, uses in a lambda or uses after an await the reader is named and one that takes a connection is not
```

```text
No extra connection read per row or item can come back through these services
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

NoInnerServiceAsksTheConnectionReaderItself

```text
a renamed service silently drops out of the ban (guarded by the existence check) or a service uses the reader only in a lambda
```

###### Obligations


##### Covers

P4

P5

```text
Behaviour tests of the changed services and controllers run with the connection handed in
```

```text
Results as before for a unit on a connection and for one without
```

```text
Nothing the user or a client sees changes
```

##### Disposition

NotTested

```text
Pinned by the existing behaviour tests the crafter extends with the extra argument only; a new row would repeat them
```

crafter

##### Covers

P4

P5

```text
A forecast round writes back for one Portfolio
```

```text
The Portfolio's connection is asked for exactly once, and the write-back receives, once, that very connection
```

```text
No extra database read per Portfolio in a forecast round, and the write-back stages from the connection that was read
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Update\_ShouldAskForThePortfoliosConnectionOnceAndHandThatConnectionToTheWriteBack\_WhenTheRoundWritesBack

```text
the round hands the write-back a copy or another connection with the same mappings (the mapping-count row alone would accept it)
```

###### Obligations


##### Covers

P4

P5

```text
A second CSV Team is created without a premium licence while a CSV Team exists
```

```text
Refused with 403; the connections and the Teams are each read exactly once
```

```text
No extra database read per Team on the one-CSV-Team check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

CreateTeam\_RefusedForASecondCsvTeam\_ReadsTheConnectionsAndTheTeamsOnceEach

```text
the check reads the Teams or the connections once per Team
```

###### Obligations


##### Covers

P4

P5

```text
Ask for the filter rule schema of a Team whose connection has the additional fields Sprint and Priority, handing the connection in
```

```text
The schema lists both additional fields under their names
```

```text
The rule editor offers the fields of the connection handed in, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

GetSchema\_IncludesAdditionalFieldsFromTeamConnection

```text
The fields of the connection are left out or read from another connection; write-back mappings are not observed by this test
```

###### Obligations


##### Covers

P4

P5

```text
Ask for the stored filter rules of a Team that has no connection, though a rule names an additional field
```

```text
The rule stays as stored
```

```text
A unit without a connection shows its rules as stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

GetStoredRuleSetJsonForEditing\_TeamWithoutAConnection\_ReturnsTheStoredRulesUntouched

```text
The rule is dropped as if the connection had no such field
```

###### Obligations


### S5

##### Covers

P6

```text
Someone opens a Feature's child items; one item belongs to a Team that inherits its estimation field (value 5, unit Story Points) from the connection
```

```text
That item shows the estimate 5 in Story Points
```

```text
The child item list shows the estimate the Team's own metrics show
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

ShowTheConnectionsEstimateOnAnItemOfATeamThatInheritsIt

```text
The item still shows no estimate, or an estimate in another field or unit
```

###### Obligations

None.

##### Covers

P6

```text
Someone opens a Feature's child items; one item belongs to a Team with its own estimation field (value 8, unit Hours) while the connection offers another field
```

```text
That item shows 8 in Hours, never the connection's 5 in Story Points
```

```text
A Team's own estimation choice still decides what its items show
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

ShowTheTeamsOwnEstimateOnAnItemOfATeamWithItsOwnField

```text
The connection's default wins over the Team's own field
```

###### Obligations

None.

##### Covers

P6

```text
Someone opens a Feature's child items; one item belongs to a Team that chose no estimation field, though the item holds values in both fields
```

```text
That item shows no estimate
```

```text
A Team without an estimation field shows no estimate on its items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

ShowNoEstimateOnAnItemOfATeamWithNoEstimationField

```text
An estimate is invented from the connection's default
```

###### Obligations

None.

##### Covers

P6

```text
Someone opens the child items of a Feature with one item of an inheriting Team, then of a Feature with six items of the same Team, counting statements that read the connection table
```

```text
Both openings read the connection the same number of times, at least once
```

```text
A Feature with many items opens with as many connection reads as one with a single item
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

ReadTheConnectionOnceForSixItemsOfOneTeamAsForOne

```text
The Team is found inside the loop over items, or the connection is never read
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A maintainer reordering Features sees only the moved places change, saved all-or-nothing (retried on a Postgres conflict); the CI seeder fills ranks only where empty and never overwrites an existing order.
```

```text
Oracle does not see the user's data: an existing manual order or a partial failure could still be altered, and the 13-line writer list shrinking says nothing about behaviour.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
The demo's blocked history is still present and dated before the snapshots; deleting a Team still removes that Team's Feature work, with no other data removed.
```

```text
Oracle does not see which other rows a Team delete touches, or demo data ordering beyond samples.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
Test suites that put a Team or Portfolio on a connection keep their meaning and results: same tests, same pass/fail outcomes as before the helper.
```

```text
A pass count cannot show a test still checks what it checked; assertions may have been weakened.
```

no

None.

None.

#### E4

##### Promises

P4

```text
Write-back, delivery sources and rules, forecast filter, blocked and stage rules, connection health and the one-CSV-Team licence check give the same results as before, with no added database read per row or item.
```

```text
Oracle sees results, not the count of database reads or whether the same loaded object is used.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
For S1 to S4, API routes, DTO shapes, responses, database schema (pending-model-changes check green), events, snapshot values, manual Feature order, demo data and Team deletion are unchanged from today; no rule or baseline list is loosened.
```

```text
Unobserved routes or baselines could drift; absence of loosened rules is not visible from sampled responses.
```

None.

None.

None.

#### E6

##### Promises

P5

```text
S5 is the only visible change: Feature child-item estimates for a Team inheriting its estimation field; every other estimate is unchanged.
```

```text
Oracle may not probe other Team estimation setups for unintended change.
```

None.

None.

None.

#### E7

##### Promises

P6

```text
GET /features/{id}/workitems shows each item's estimate when its Team inherits the estimation field from the connection, equal to the estimate the Team's own metrics show; items of Teams with their own field or none show what they showed before.
```

```text
Oracle may cover one inheritance case; mismatch with metrics or other setups could go unseen.
```

None.

None.

None.

### Waivers

#### E3

```text
The maintainer, through the standing permission of 2026-12-05 for observation-gap waivers in this run; recorded by the host
```

```text
2026-12-10T13:01:35Z
```

```text
A probe shows the tests as they are now. None shows the same suite before the helper, so that each test kept its meaning cannot be observed.
```

```text
The rename to the helper was checked line by line: undoing it on the 536 added lines gives exactly the 536 removed lines. The fast tests pass at HEAD, 14720 of 14720.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe architecture-rules Write (120 tests, 0 failed). Passed by name: OrganisationSetupWritesNoFeatureRow, FlowMetricsWritesNoBlockedSpell, TheTeamRepositoryWritesNoFeatureWork, AMoveWritesOnlyTheFeaturesWhosePlaceChanges, AWriteRefusedHalfwayThroughAMoveLeavesEveryPlaceAsItWas, AMoveOfAFeatureThatDoesNotExistIsRefusedAndChangesNothing, DeletingATeamLeavesNoFeatureWorkOfThatTeamAndKeepsAnotherTeamsWorkOnTheSameFeature, EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites. Fragment matched only tests with Write in the name; no seeder-keeps-concurrent-place or retry-strategy row seen in this capture.
```

```text
Probe architecture-rules Connection: 112/112 passed, incl NoInnerServiceAsksTheConnectionReaderItself, TheInnerServicesNamedByTheRuleStillExist, ATypeThatReadsTheConnectionOfAUnitIsNamed (7 made-up offender forms), AnEdgeNamedAtDesign_IsInTheCompiledCode, No_set_up_service_reads_or_writes_a_connection_through_a_repository. Probe backend-tests FeaturesController: 33/33 passed incl GetFeatureWorkItems_FeatureExists_ReturnsChildWorkItems (not seen to assert an inherited estimate). Probe backend-tests FeatureRank: 16/16 passed incl SeedMissingRanks_WhenThisInstanceAlreadyOwnsTheOrder_StillPlacesInTheOrderTheTrackerGave. Probe ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.', exit 0.
```

```text
Probe architecture-rules UnitOnAConnection matched zero tests (no totals line); the S3 helper rule was not run, and no full-suite before/after result comparison is available. Not observed: seeder fills only empty ranks or keeps a place chosen concurrently, the Postgres retry strategy rule, test assertion strength.
```

observation_gap

#### Waiver

None.

### E2

met

#### Observations

```text
Probe architecture-rules Write (120 tests, 0 failed). Passed by name: OrganisationSetupWritesNoFeatureRow, FlowMetricsWritesNoBlockedSpell, TheTeamRepositoryWritesNoFeatureWork, AMoveWritesOnlyTheFeaturesWhosePlaceChanges, AWriteRefusedHalfwayThroughAMoveLeavesEveryPlaceAsItWas, AMoveOfAFeatureThatDoesNotExistIsRefusedAndChangesNothing, DeletingATeamLeavesNoFeatureWorkOfThatTeamAndKeepsAnotherTeamsWorkOnTheSameFeature, EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites. Fragment matched only tests with Write in the name; no seeder-keeps-concurrent-place or retry-strategy row seen in this capture.
```

```text
Probe architecture-rules Connection: 112/112 passed, incl NoInnerServiceAsksTheConnectionReaderItself, TheInnerServicesNamedByTheRuleStillExist, ATypeThatReadsTheConnectionOfAUnitIsNamed (7 made-up offender forms), AnEdgeNamedAtDesign_IsInTheCompiledCode, No_set_up_service_reads_or_writes_a_connection_through_a_repository. Probe backend-tests FeaturesController: 33/33 passed incl GetFeatureWorkItems_FeatureExists_ReturnsChildWorkItems (not seen to assert an inherited estimate). Probe backend-tests FeatureRank: 16/16 passed incl SeedMissingRanks_WhenThisInstanceAlreadyOwnsTheOrder_StillPlacesInTheOrderTheTrackerGave. Probe ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.', exit 0.
```

### E3

unmet

#### Observations

```text
Probe architecture-rules UnitOnAConnection matched zero tests (no totals line); the S3 helper rule was not run, and no full-suite before/after result comparison is available. Not observed: seeder fills only empty ranks or keeps a place chosen concurrently, the Postgres retry strategy rule, test assertion strength.
```

observation_gap

#### Waiver

None.

### E4

met

#### Observations

```text
Probe architecture-rules Connection: 112/112 passed, incl NoInnerServiceAsksTheConnectionReaderItself, TheInnerServicesNamedByTheRuleStillExist, ATypeThatReadsTheConnectionOfAUnitIsNamed (7 made-up offender forms), AnEdgeNamedAtDesign_IsInTheCompiledCode, No_set_up_service_reads_or_writes_a_connection_through_a_repository. Probe backend-tests FeaturesController: 33/33 passed incl GetFeatureWorkItems_FeatureExists_ReturnsChildWorkItems (not seen to assert an inherited estimate). Probe backend-tests FeatureRank: 16/16 passed incl SeedMissingRanks_WhenThisInstanceAlreadyOwnsTheOrder_StillPlacesInTheOrderTheTrackerGave. Probe ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.', exit 0.
```

```text
Probe backend-tests InheritedEstimat: 4/4 passed: ShowTheConnectionsEstimateOnAnItemOfATeamThatInheritsIt, ShowTheTeamsOwnEstimateOnAnItemOfATeamWithItsOwnField, ShowNoEstimateOnAnItemOfATeamWithNoEstimationField, ReadTheConnectionOnceForSixItemsOfOneTeamAsForOne. FeatureWorkItems: 3/3 passed. Not captured: equality with the Team's own metrics figure beyond the test's written-out value.
```

### E5

met

#### Observations

```text
Probe architecture-rules Write (120 tests, 0 failed). Passed by name: OrganisationSetupWritesNoFeatureRow, FlowMetricsWritesNoBlockedSpell, TheTeamRepositoryWritesNoFeatureWork, AMoveWritesOnlyTheFeaturesWhosePlaceChanges, AWriteRefusedHalfwayThroughAMoveLeavesEveryPlaceAsItWas, AMoveOfAFeatureThatDoesNotExistIsRefusedAndChangesNothing, DeletingATeamLeavesNoFeatureWorkOfThatTeamAndKeepsAnotherTeamsWorkOnTheSameFeature, EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites. Fragment matched only tests with Write in the name; no seeder-keeps-concurrent-place or retry-strategy row seen in this capture.
```

```text
Probe architecture-rules Connection: 112/112 passed, incl NoInnerServiceAsksTheConnectionReaderItself, TheInnerServicesNamedByTheRuleStillExist, ATypeThatReadsTheConnectionOfAUnitIsNamed (7 made-up offender forms), AnEdgeNamedAtDesign_IsInTheCompiledCode, No_set_up_service_reads_or_writes_a_connection_through_a_repository. Probe backend-tests FeaturesController: 33/33 passed incl GetFeatureWorkItems_FeatureExists_ReturnsChildWorkItems (not seen to assert an inherited estimate). Probe backend-tests FeatureRank: 16/16 passed incl SeedMissingRanks_WhenThisInstanceAlreadyOwnsTheOrder_StillPlacesInTheOrderTheTrackerGave. Probe ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.', exit 0.
```

### E6

met

#### Observations

```text
Probe backend-tests InheritedEstimat: 4/4 passed: ShowTheConnectionsEstimateOnAnItemOfATeamThatInheritsIt, ShowTheTeamsOwnEstimateOnAnItemOfATeamWithItsOwnField, ShowNoEstimateOnAnItemOfATeamWithNoEstimationField, ReadTheConnectionOnceForSixItemsOfOneTeamAsForOne. FeatureWorkItems: 3/3 passed. Not captured: equality with the Team's own metrics figure beyond the test's written-out value.
```

### E7

met

#### Observations

```text
Probe backend-tests InheritedEstimat: 4/4 passed: ShowTheConnectionsEstimateOnAnItemOfATeamThatInheritsIt, ShowTheTeamsOwnEstimateOnAnItemOfATeamWithItsOwnField, ShowNoEstimateOnAnItemOfATeamWithNoEstimationField, ReadTheConnectionOnceForSixItemsOfOneTeamAsForOne. FeatureWorkItems: 3/3 passed. Not captured: equality with the Team's own metrics figure beyond the test's written-out value.
```
