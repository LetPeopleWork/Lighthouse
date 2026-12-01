# Acceptance brief: story\-6370\-s05b\-verify\-func\-predicate\-filtering

## Slices

### S1

##### Covers

P1

```text
Look up one snapshot by owner on SQLite and Postgres
```

```text
One statement carries a WHERE and only the matching snapshot is tracked
```

```text
A lookup reads one row, not the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_snapshot\_looked\_up\_by\_a\_condition\_is\_the\_only\_snapshot\_read\_and\_tracked

```text
A lookup that filters in memory after reading every row, returning the right row
```

###### Obligations





##### Covers

P1

```text
Look up one Feature by its reference on both providers
```

```text
Statement filters by reference; one Feature with only its Portfolios and forecasts tracked
```

```text
Looking up a Feature reads that Feature's graph only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_Feature\_looked\_up\_by\_a\_condition\_reads\_and\_tracks\_only\_its\_own\_graph

```text
Filtering the Feature root but still loading and tracking every Feature graph
```

###### Obligations




##### Covers

P1

```text
Ask whether a blocked transition exists for a work item on both providers
```

```text
Answer true; WHERE sent; only the matching row tracked
```

```text
The existence question reads one row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Asking\_whether\_a\_blocked\_transition\_exists\_reads\_and\_tracks\_only\_the\_match

```text
Exists answering true after reading and tracking the whole table
```

###### Obligations




##### Covers

P2

```text
Ask for a work item that was never blocked
```

```text
Answer false
```

```text
Same answer as before: none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_blocked\_transition\_is\_reported\_missing\_when\_no\_row\_matches

```text
Answering true for any non-empty table
```

###### Obligations


##### Covers

P2

```text
Look up a snapshot owner nobody has
```

```text
No row (null)
```

```text
Same answer as before: none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_snapshot\_looked\_up\_by\_a\_condition\_nobody\_meets\_gives\_nothing

```text
Returning the first row when nothing matches
```

###### Obligations


##### Covers

P2

```text
Look up an owner that has a Team and a Portfolio snapshot
```

```text
InvalidOperationException
```

```text
Same error as before when two rows match
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_condition\_that\_two\_snapshots\_meet\_is\_refused

```text
Taking the first of two matches
```

###### Obligations


##### Covers

P2

```text
Ask about a work item with two blocked transitions
```

```text
InvalidOperationException
```

```text
Same error as before when two rows match
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Asking\_about\_a\_condition\_that\_two\_blocked\_transitions\_meet\_is\_refused

```text
Answering true without refusing
```

###### Obligations


##### Covers

P1

```text
Read snapshots as a filtered query
```

```text
WHERE sent, one row tracked (control)
```

```text
Filtered queries still reach the database filtered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Snapshots\_read\_as\_a\_query\_still\_send\_their\_condition\_to\_the\_database

```text
A recording that never shows a WHERE, making the other checks vacuous
```

###### Obligations


##### Covers

P3

```text
Scan the repository contract and its implementers
```

```text
No public member takes a Func
```

```text
A delegate condition cannot return unnoticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

NoPublicMemberOfARepositoryTakesADelegateCondition

```text
Only checking the two known members by name
```

###### Obligations


##### Covers

P3

```text
Run the rule over a made-up member taking a Func
```

```text
Member is reported
```

```text
The guard can fail
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

ARepositoryMemberTakingAFuncIsFound

```text
A rule that scans nothing
```

###### Obligations

None.

##### Covers

P3

```text
Run the rule over a made-up member taking an Expression
```

```text
Nothing reported
```

```text
Expression conditions are allowed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

ARepositoryMemberTakingAnExpressionIsNotFlagged

```text
A rule that flags every condition parameter
```

###### Obligations

None.

##### Covers

P1

```text
Look up a snapshot with a condition that calls a method the database cannot run (declared failure B1)
```

```text
InvalidOperationException on both providers, no silent whole-table read
```

```text
An untranslatable condition is refused instead of silently reading everything
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_condition\_the\_database\_cannot\_translate\_is\_refused\_instead\_of\_read\_from\_the\_whole\_table

```text
Evaluating the condition in memory over the whole table and returning the matching row
```

###### Obligations


##### Covers

P2

```text
Edit the open flag of a tracked blocked transition without saving, then look the open transition up again
```

```text
The same row is returned, answered from the stored value, on both providers
```

```text
A lookup answers from what is stored, not from an unsaved edit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_lookup\_answers\_from\_the\_stored\_value\_after\_an\_unsaved\_edit\_of\_the\_condition\_column

```text
Evaluating the condition in memory over tracked rows, which finds no open transition after the edit
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Looking up one row by a condition on SQLite and on Postgres brings only the matching row back into the application.
```

```text
Returned rows cannot show whether non-matching rows were read and tracked internally; the oracle sees results, not the query or tracked set.
```

yes

no

None.

#### E2

##### Promises

P1

```text
A Feature lookup loads only the matching Feature's graph, not the graphs of other Features.
```

```text
Returned Feature data cannot show whether other Features' graph rows were loaded or tracked when the lookup ran.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A lookup by condition returns the same single row, or none, as it did before the change.
```

```text
Checks the returned value only; does not show the query shape or whether the no-match case is pinned on both providers.
```

yes

no

None.

#### E4

##### Promises

P2

```text
An exists check by condition returns the same yes or no answer as before the change.
```

```text
Checks the boolean answer only; cannot show the database work used to reach it.
```

yes

no

None.

#### E5

##### Promises

P2

```text
When two rows match a lookup by condition, the caller gets the same error as before the change.
```

```text
Does not show whether the exact error type and message are preserved, only that an error occurs.
```

yes

no

None.

#### E6

##### Promises

P3

```text
Adding a shared repository member that takes a Func condition makes an architecture test fail.
```

```text
The architecture test covers only the members it names; it cannot prove no unnamed member takes a Func condition, and no user can observe it.
```

yes

no

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
RepositoryConditionLookupOnBothProvidersTests asserts exactly one statement with a WHERE and one tracked row for snapshot and blocked-transition lookups on SQLite and Postgres; the deliberate break (in-memory evaluation) turns them red; whole-candidate review accepted.
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
The Feature case asserts every split statement filters by the reference and only that Feature's Portfolio, FeatureWork, Team and forecasts are tracked, on both providers; putting AsEnumerable() back fails it on both.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Parity cases on both providers: the matching row is returned, no match gives nothing, and an unsaved edit of the condition column answers from the stored row; all GREEN on the candidate.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:54Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Exists cases on both providers: true for a match with one statement and one tracked row, false when nothing matches; GREEN on the candidate.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:54Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Two matching rows are refused with InvalidOperationException on both providers, as before the change; GREEN on the candidate.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
backend-tests Predicate (narrowed): 10 total, 10 Passed, 0 Failed. Passed names: GetByPredicate_ExistingItem_RetunrsCorrectEntity; GetByPredicate_NotExistingItem_RetunrsNull; GetByPredicate_NoFeatureMatches_ReturnsNull; GetByPredicate_ReturnsTheSingleMatchingFeature; Exists_UsingPredicate_DoesExist_ReturnsTrueAsync; Exists_UsingPredicate_DoesNotExist_ReturnsFalseAsync; GetAllByPredicate_AppliesTheSameOrderingToTheFilteredSet; GetAllByPredicate_IsCalledOnlyFromTheFilesOnTheList; GetUnassignedUserCount_LogicalNotPredicate_OnlyCountsZeroPermissionUsers; TeamDataRefreshed_OnlyMatchesCorrectOwnerInPredicate. Names show no-match and existing-row cases on one provider (not stated); no name for two-match InvalidOperationException, no SQLite-vs-Postgres split, no statement-count or tracked-entity assertion, no unsaved-edit scenario. Names are not evidence of body assertions.
```

```text
backend-tests Lookup (narrowed): 59 total, 59 Passed, 0 Failed. Passed names of S1-shaped scenarios: A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing (Sqlite, Postgres); A_blocked_transition_is_reported_missing_when_no_row_matches (Sqlite, Postgres); A_condition_that_two_snapshots_meet_is_refused (Sqlite, Postgres); Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused (Sqlite, Postgres); Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match (Sqlite, Postgres); A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table (Sqlite, Postgres); A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column (Sqlite, Postgres); Snapshots_read_as_a_query_still_send_their_condition_to_the_database (Sqlite, Postgres). Probe returns pass/fail and names only: no SQL text, statement count, tracked-entity set, exception type or message, or returned-row values were captured. Names are not evidence of assertion bodies.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
RepositoryConditionLookupOnBothProvidersTests asserts exactly one statement with a WHERE and one tracked row for snapshot and blocked-transition lookups on SQLite and Postgres; the deliberate break (in-memory evaluation) turns them red; whole-candidate review accepted.
```

### E2

unmet

#### Observations

```text
backend-tests Lookup (narrowed): 59 total, 59 Passed, 0 Failed. Passed names of S1-shaped scenarios: A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing (Sqlite, Postgres); A_blocked_transition_is_reported_missing_when_no_row_matches (Sqlite, Postgres); A_condition_that_two_snapshots_meet_is_refused (Sqlite, Postgres); Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused (Sqlite, Postgres); Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match (Sqlite, Postgres); A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table (Sqlite, Postgres); A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column (Sqlite, Postgres); Snapshots_read_as_a_query_still_send_their_condition_to_the_database (Sqlite, Postgres). Probe returns pass/fail and names only: no SQL text, statement count, tracked-entity set, exception type or message, or returned-row values were captured. Names are not evidence of assertion bodies.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
The Feature case asserts every split statement filters by the reference and only that Feature's Portfolio, FeatureWork, Team and forecasts are tracked, on both providers; putting AsEnumerable() back fails it on both.
```

### E3

unmet

#### Observations

```text
backend-tests Predicate (narrowed): 10 total, 10 Passed, 0 Failed. Passed names: GetByPredicate_ExistingItem_RetunrsCorrectEntity; GetByPredicate_NotExistingItem_RetunrsNull; GetByPredicate_NoFeatureMatches_ReturnsNull; GetByPredicate_ReturnsTheSingleMatchingFeature; Exists_UsingPredicate_DoesExist_ReturnsTrueAsync; Exists_UsingPredicate_DoesNotExist_ReturnsFalseAsync; GetAllByPredicate_AppliesTheSameOrderingToTheFilteredSet; GetAllByPredicate_IsCalledOnlyFromTheFilesOnTheList; GetUnassignedUserCount_LogicalNotPredicate_OnlyCountsZeroPermissionUsers; TeamDataRefreshed_OnlyMatchesCorrectOwnerInPredicate. Names show no-match and existing-row cases on one provider (not stated); no name for two-match InvalidOperationException, no SQLite-vs-Postgres split, no statement-count or tracked-entity assertion, no unsaved-edit scenario. Names are not evidence of body assertions.
```

```text
backend-tests Lookup (narrowed): 59 total, 59 Passed, 0 Failed. Passed names of S1-shaped scenarios: A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing (Sqlite, Postgres); A_blocked_transition_is_reported_missing_when_no_row_matches (Sqlite, Postgres); A_condition_that_two_snapshots_meet_is_refused (Sqlite, Postgres); Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused (Sqlite, Postgres); Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match (Sqlite, Postgres); A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table (Sqlite, Postgres); A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column (Sqlite, Postgres); Snapshots_read_as_a_query_still_send_their_condition_to_the_database (Sqlite, Postgres). Probe returns pass/fail and names only: no SQL text, statement count, tracked-entity set, exception type or message, or returned-row values were captured. Names are not evidence of assertion bodies.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:53Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Parity cases on both providers: the matching row is returned, no match gives nothing, and an unsaved edit of the condition column answers from the stored row; all GREEN on the candidate.
```

### E4

unmet

#### Observations

```text
backend-tests Predicate (narrowed): 10 total, 10 Passed, 0 Failed. Passed names: GetByPredicate_ExistingItem_RetunrsCorrectEntity; GetByPredicate_NotExistingItem_RetunrsNull; GetByPredicate_NoFeatureMatches_ReturnsNull; GetByPredicate_ReturnsTheSingleMatchingFeature; Exists_UsingPredicate_DoesExist_ReturnsTrueAsync; Exists_UsingPredicate_DoesNotExist_ReturnsFalseAsync; GetAllByPredicate_AppliesTheSameOrderingToTheFilteredSet; GetAllByPredicate_IsCalledOnlyFromTheFilesOnTheList; GetUnassignedUserCount_LogicalNotPredicate_OnlyCountsZeroPermissionUsers; TeamDataRefreshed_OnlyMatchesCorrectOwnerInPredicate. Names show no-match and existing-row cases on one provider (not stated); no name for two-match InvalidOperationException, no SQLite-vs-Postgres split, no statement-count or tracked-entity assertion, no unsaved-edit scenario. Names are not evidence of body assertions.
```

```text
backend-tests Lookup (narrowed): 59 total, 59 Passed, 0 Failed. Passed names of S1-shaped scenarios: A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing (Sqlite, Postgres); A_blocked_transition_is_reported_missing_when_no_row_matches (Sqlite, Postgres); A_condition_that_two_snapshots_meet_is_refused (Sqlite, Postgres); Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused (Sqlite, Postgres); Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match (Sqlite, Postgres); A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table (Sqlite, Postgres); A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column (Sqlite, Postgres); Snapshots_read_as_a_query_still_send_their_condition_to_the_database (Sqlite, Postgres). Probe returns pass/fail and names only: no SQL text, statement count, tracked-entity set, exception type or message, or returned-row values were captured. Names are not evidence of assertion bodies.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:54Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Exists cases on both providers: true for a match with one statement and one tracked row, false when nothing matches; GREEN on the candidate.
```

### E5

unmet

#### Observations

```text
backend-tests Lookup (narrowed): 59 total, 59 Passed, 0 Failed. Passed names of S1-shaped scenarios: A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_is_the_only_snapshot_read_and_tracked (Sqlite, Postgres); A_snapshot_looked_up_by_a_condition_nobody_meets_gives_nothing (Sqlite, Postgres); A_blocked_transition_is_reported_missing_when_no_row_matches (Sqlite, Postgres); A_condition_that_two_snapshots_meet_is_refused (Sqlite, Postgres); Asking_about_a_condition_that_two_blocked_transitions_meet_is_refused (Sqlite, Postgres); Asking_whether_a_blocked_transition_exists_reads_and_tracks_only_the_match (Sqlite, Postgres); A_condition_the_database_cannot_translate_is_refused_instead_of_read_from_the_whole_table (Sqlite, Postgres); A_lookup_answers_from_the_stored_value_after_an_unsaved_edit_of_the_condition_column (Sqlite, Postgres); Snapshots_read_as_a_query_still_send_their_condition_to_the_database (Sqlite, Postgres). Probe returns pass/fail and names only: no SQL text, statement count, tracked-entity set, exception type or message, or returned-row values were captured. Names are not evidence of assertion bodies.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T08:05:54Z
```

```text
No declared examine command exposes the SQL statement, the tracked rows or the exception of a repository lookup; the examiner saw the scenarios pass by name on both providers (O2, O3) but cannot see what they assert. The gap is the probe surface, not the behaviour.
```

```text
Two matching rows are refused with InvalidOperationException on both providers, as before the change; GREEN on the candidate.
```

### E6

met

#### Observations

```text
architecture-rules Repository (narrowed, Debug default): 109 total, 109 Passed, 0 Failed. Includes NoPublicMemberOfARepositoryTakesADelegateCondition [Passed 10 ms]; ARepositoryMemberTakingAFuncIsFound [Passed 22 ms, planted-type self-check]; ARepositoryMemberTakingAnExpressionIsNotFlagged [Passed]. Shows the Func guard rule exists and passes on current code; does not show it fails on an added Func member (no failing-plant run observed); rule names only its own checked surface.
```
