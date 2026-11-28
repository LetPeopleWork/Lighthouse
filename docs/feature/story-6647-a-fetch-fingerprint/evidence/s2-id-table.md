# S2 id table: host cases that leave and the rows that now prove their rules

Breaks: `s2_breaks.py` (ids S1 to S18, D1 to D11, K1 to K7); observed output in `s2-break-evidence.txt`. Each break edits one production line, runs the rows named below it, and puts the line back. S breaks run the seam rows (`Every_fetch_shaping_team_setting_the_operator_saves_reaches_the_team`, `Every_fetch_shaping_portfolio_setting_the_operator_saves_reaches_the_portfolio`, both in `Slice05FetchFingerprintTest`) and the failure names the field that did not arrive. D breaks run the registered-property rows of `FetchFingerprintTest` (`For_ARegisteredPropertyChanges_ProducesADifferentFingerprint`, one case per property). K breaks run the kept host rows named in each break. The decision half is proven by the six rows of `WorkItemServiceFetchDecisionTest` and the two of `RefreshRoundSummaryLineReasonTest` with the breaks A1 to A4, T1 to T4, P1 to P4 and L1 to L3 recorded in `s1-break-evidence.txt`.
Row numbers are those of section 5 of the screen (`docs/feature/story-6537-t10-backend-rules-at-unit-level/evidence/step2/screen.md`).

Decision half of every case below (an edited query downloads the whole query, names configuration-changed, stores the new fingerprint): TeamEdited / PortfolioEdited of `WorkItemServiceFetchDecisionTest` (S1 breaks A1, A3, A4, T2 to T4, P2 to P4).

The three assertions every removed case made, and where each now lives:

| Assertion of the removed case | Team cases | Portfolio cases |
|---|---|---|
| The whole query (every Feature) was downloaded once, with no by-id fetch on top | TeamEdited (S1 T2, A1); kept row `A_query_edit_makes_the_next_refresh_download_everything_again` (K1) | PortfolioEdited (S1 P2, A1) |
| The summary line names `reason=configuration-changed` | LineWithReason (S1 L1, L3) and TeamEdited reason (S1 A3, A4, T3) | LineWithReason (S1 L1, L3) and PortfolioEdited reason (S1 A3, A4, P3) |
| The stored refresh record holds mode full, scanned 3, fetched 3, success | kept row `A_query_edit_makes_the_next_refresh_download_everything_again` (K2 mode, K3 fetched, S1 H2 scanned, S1 H3 success) | kept rows `A_portfolio_whose_query_changed_keeps_the_features_it_already_stored` and `A_portfolio_that_moves_to_a_different_connection_starts_from_nothing` (K4 mode, K5 scanned, K6 fetched, K7 success) |

The digest half and the seam half differ per case:

| Row | Removed case | Digest row (`FetchFingerprintTest.For_ARegisteredPropertyChanges_ProducesADifferentFingerprint`) | Digest break | Seam row | Seam break |
|---|---|---|---|---|---|
| 3 | An_edit_to_a_fetch_shaping_team_setting_makes_the_next_refresh_download_everything(the query itself) | case DataRetrievalValue | D1 | team seam row | S1 |
| 3 | ...(which kinds of work count) | case WorkItemTypes | D2 | team seam row | S2 |
| 3 | ...(which states mean not started) | case ToDoStates | D4 | team seam row | S4 |
| 3 | ...(which states mean in progress) | case DoingStates | D5 | team seam row | S5 |
| 3 | ...(which states mean finished) | case DoneStates | D6 | team seam row | S6 |
| 3 | ...(how far back finished work still counts) | case DoneItemsCutoffDays | D3 | team seam row | S3 |
| 3 | ...(which field names the parent) | case ParentSources | D8 | team seam row | S18 |
| 3 | ...(how one tracker state is read) | case StateMappings | D7 | team seam row | S7 |
| 4 | An_edit_to_a_fetch_shaping_portfolio_setting_makes_the_next_refresh_download_every_feature(the query itself) | case DataRetrievalValue | D1 | portfolio seam row | S8 |
| 4 | ...(which kinds of work count) | case WorkItemTypes | D2 | portfolio seam row | S9 |
| 4 | ...(which states mean not started) | case ToDoStates | D4 | portfolio seam row | S11 |
| 4 | ...(which states mean in progress) | case DoingStates | D5 | portfolio seam row | S12 |
| 4 | ...(which states mean finished) | case DoneStates | D6 | portfolio seam row | S13 |
| 4 | ...(how far back finished work still counts) | case DoneItemsCutoffDays | D3 | portfolio seam row | S10 |
| 4 | ...(which field names the parent) | case ParentSources | D8 | portfolio seam row | S18 |
| 4 | ...(which field names the owning team) | case FeatureOwnerAdditionalFieldDefinitionId | D9 | portfolio seam row | S15 |
| 4 | ...(which field carries the size estimate) | case SizeEstimateAdditionalFieldDefinitionId | D10 | portfolio seam row | S16 |
| 4 | ...(how one tracker state is read) | case StateMappings | D7 | portfolio seam row | S14 |

The portfolio seam row also sends the dependency field (D11 on the digest case DependencyOverrideAdditionalFieldDefinitionId, S17 on the seam): the host table of row 4 never sent it, and it is a registered property.

Why the seam rows are not repeated in a unit row: the seam rows are the only place where a settings field travels from the save request into the stored owner. The digest rows start from an owner already holding the new value, and the decision rows start from a stored fingerprint, so a field the save never copies is seen by neither. S1 to S18 each turn a seam row red and the failure names the field.
