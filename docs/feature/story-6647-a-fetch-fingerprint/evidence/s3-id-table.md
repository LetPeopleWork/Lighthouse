# S3 id table: host rows that leave and the rows that now prove their rules

Breaks: `s3_breaks.py` (ids M1, R1, C1, N1, X1 to X14, I1, I2, K8, R2 to R7, L1 to L3); observed output in `s3-break-evidence.txt`. Each break edits one production line, runs the rows named below it, and puts the line back. Row numbers are those of section 5 of the screen (`docs/feature/story-6537-t10-backend-rules-at-unit-level/evidence/step2/screen.md`).

Unit rows added by this slice (all in `FetchFingerprintTest`): Move = `For_AStateMovedFromTheDoingToTheDoneColumn_ProducesADifferentFingerprintThoughTheUnionOfStatesIsUnchanged`; TeamSettings = `For_ATeamSettingThatChangesNothingAboutWhatIsFetchedChanges_ProducesTheSameFingerprint` (10 cases); PortfolioSettings = `For_APortfolioSettingThatChangesNothingAboutWhatIsFetchedChanges_ProducesTheSameFingerprint` (3 cases); TeamEdit = `For_ATeamQueryEdit_LeavesThePortfolioOnTheSameConnectionWithTheSameFingerprint`; PortfolioEdit = `For_APortfolioQueryEdit_LeavesTheTeamOnTheSameConnectionWithTheSameFingerprint`. Rows that already existed: StateMappings = case `StateMappings` of `For_ARegisteredPropertyChanges_ProducesADifferentFingerprint`; Reordered = `For_EveryCollectionReversed_ProducesTheSameFingerprint`; Connection = `For_AFieldDefinitionAddedToTheConnection_ProducesADifferentFingerprintWithoutTouchingTheOwner`; Excluded = `For_AnExcludedPropertyChanges_ProducesTheSameFingerprint`. The decision half (a moved fingerprint downloads the whole query with its reason and stores the new fingerprint; an unmoved one downloads only what moved, names no reason and keeps the fingerprint) is `WorkItemServiceFetchDecisionTest` (TeamEdited, PortfolioEdited, TeamUnchanged, PortfolioUnchanged) with the breaks A1 to A4, T1 to T4, P1 to P4 of `s1-break-evidence.txt`. The kept host rows are `A_team_whose_query_changed_keeps_the_history_it_already_recorded` (history) and the refresh skeleton `A_query_edit_makes_the_next_refresh_download_everything_again` (stored record, summary line), with the breaks K1 to K3, H1 to H3 of `s2-break-evidence.txt` and `s1-break-evidence.txt`.

The assertions every removed row made, and where each now lives:

| Assertion of a removed row | Now proven by |
|---|---|
| The fingerprint moved (rows 5, 6, 7) or stayed (rows 8, 9, 10, 12, 13) | the digest rows named in the tables below |
| Mode: the whole query was downloaded (5, 6, 7) or only what moved, nothing downloaded by reference (8, 9, 10, 12, 13) | TeamEdited / PortfolioEdited and TeamUnchanged / PortfolioUnchanged (S1 breaks A1, T1 to T2, P1 to P2) |
| The new fingerprint is stored (5, 6, 7) or kept (8, 9, 10, 12, 13) | the same decision rows (S1 breaks T4, P4 for stored; A1 for kept) |
| The stored refresh record says mode, scanned and fetched | for a full download the kept skeleton row (H1 to H3, K2, K3); for a cheaper refresh the two rows of `RefreshLogKeepsTheSyncModeTest` (`ARefreshOfATeamThatDownloadedNothingNewStoresADeltaRecordWithItsCounts`, `ARefreshOfAPortfolioThatDownloadedNothingNewStoresADeltaRecordWithItsCounts`), breaks R2 and R3 (mode kept as full), R4 and R5 (fetched count of one), R6 and R7 (scanned count dropped). The delta outcome itself (mode delta, scanned 3, fetched 0) is in TeamUnchanged / PortfolioUnchanged |
| The summary line names mode, scanned and fetched | for a full download the kept skeleton row (H1); for a cheaper refresh the whole-line rows `A_Team_round_whose_forecast_was_skipped_ends_with_the_skip_and_its_time` and `A_computed_forecast_still_reads_as_its_time_alone` of `RefreshRoundSummaryLineSkippedForecastTest` (they compare `mode=Delta \| scanned=71 \| fetched=0`; not rows this slice owns), breaks L1 (mode printed as full), L2 (fetched count), L3 (scanned count) |
| The history is kept when the settings are saved (5, 6) | kept row `A_team_whose_query_changed_keeps_the_history_it_already_recorded`, break K8 (every fetch-shaping edit purges) |
| The request the tracker is asked for is unchanged (5, 6, 7) | not carried over: it was a guard on the Given of those rows, and the new rows compare the fingerprints of one owner directly |

| Row | Removed host case | Row that proves it | Break | Red row |
|---|---|---|---|---|
| 5 | Reading_a_tracker_state_as_a_different_state_... | StateMappings | N1 (the state mappings leave the digest) | StateMappings |
| 6 | Moving_a_state_to_a_different_column_... | Move | M1 (the columns are digested as one set) | Move |
| 7 | Adding_a_field_to_the_connection_... | Connection | C1 (the connection fields leave the digest) | Connection |
| 8 | Re_saving_the_same_states_in_a_different_order_... | Reordered | R1 (work item types keep their stored order) | Reordered |
| 9 | An_edit_that_changes_nothing_..._no_download(a wait state) | TeamSettings (a wait state), Excluded (WaitStates) | X1 | TeamSettings, Excluded |
| 9 | (a blocked rule) | TeamSettings | X2 | TeamSettings |
| 9 | (the staleness threshold) | TeamSettings, Excluded (StalenessThresholdDays) | X3 | TeamSettings, Excluded |
| 9 | (the blocked staleness threshold) | TeamSettings | X4 | TeamSettings |
| 9 | (a named cycle time) | TeamSettings | X5 | TeamSettings |
| 9 | (the service level expectation) | TeamSettings | X6 | TeamSettings |
| 9 | (the system WIP limit) | TeamSettings | X7 | TeamSettings |
| 9 | (the throughput window) | TeamSettings | X8 | TeamSettings |
| 9 | (how many features the team works on at once) | TeamSettings | X9 | TeamSettings |
| 9 | (how estimates are read) | TeamSettings, Excluded (EstimationAdditionalFieldDefinitionId) | X10 | TeamSettings, Excluded |
| 10 | A_portfolio_edit_that_changes_nothing_..._no_download(a wait state) | Excluded (WaitStates, on a Portfolio) | X1 | Excluded |
| 10 | (the staleness threshold) | Excluded (StalenessThresholdDays) | X3 | Excluded |
| 10 | (how big an unbroken-down feature is assumed to be) | Excluded (DefaultAmountOfWorkItemsPerFeature) | X11 | Excluded |
| 10 | (which states are sized by that assumption anyway) | PortfolioSettings | X12 | PortfolioSettings |
| 10 | (whether that assumption comes from a percentile) | PortfolioSettings (sets the switch and the percentile) | X13, X14 | PortfolioSettings |
| 10 | (the service level expectation) | PortfolioSettings | X6 | PortfolioSettings |
| 12 | A_team_edit_does_not_cost_its_portfolio_a_full_download | TeamEdit (digests of both owners on one connection) | I1 (a portfolio digests its connection's team query) | TeamEdit |
| 13 | A_portfolio_edit_does_not_cost_its_team_a_full_download | PortfolioEdit | I2 (a team digests its connection's portfolio query) | PortfolioEdit |

Rows 12 and 13 also asserted the delta decision for the untouched owner: TeamUnchanged / PortfolioUnchanged. Every unit row holds a positive control (the edited owner's own fingerprint moves, or the union of states is unchanged), so a digest that moves for nothing and one that never moves cannot both pass.

Why the host rows leave and not only their cases: each removed case built a host, one real save, one queue run and a second refresh to read one fingerprint comparison; the comparison is now a pure unit row of a few milliseconds.
