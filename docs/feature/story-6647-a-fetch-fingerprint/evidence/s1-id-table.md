# S1 id table: host rows that leave and the unit rows that prove their rules

Breaks: `s1_breaks.py` (ids A1 to A4, T1 to T4, P1 to P4); observed output in `s1-break-evidence.txt`. Each break edits one production line, runs the six rows of `WorkItemServiceFetchDecisionTest`, and puts the line back.
Row numbers are those of section 5 of the screen (`docs/feature/story-6537-t10-backend-rules-at-unit-level/evidence/step2/screen.md`).
Unit rows (all in `WorkItemServiceFetchDecisionTest`): TeamEdited = `UpdateWorkItemsForTeam_TheQueryWasEditedSinceTheLastRefresh_...`, TeamMissing = `UpdateWorkItemsForTeam_NoFingerprintWasEverStored_...`, TeamUnchanged = `UpdateWorkItemsForTeam_NothingWasEditedSinceTheLastRefresh_...`, and the same three for `UpdateFeaturesForPortfolio_` (PortfolioEdited, PortfolioMissing, PortfolioUnchanged).

The oracle (`s1_compare_ids.py`) holds the six unit rows and reports the two host rows below as EXTRA until the craft removes them. Other host rows are owned by later slices or stay on the host.

| Row | Removed host row | Rule it proved | Now proven by | Breaks | Red rows |
|---|---|---|---|---|---|
| 2 | The_operator_is_told_that_a_configuration_change_is_why_everything_was_downloaded | An edited query downloads the whole query, names configuration-changed as the reason, and the new fingerprint is stored (Team; the Portfolio twin is the same rule through the shared decision) | TeamEdited, PortfolioEdited | A1 (decision inverted), A3 (reason to the wrong case), A4 (reason word), T2 / P2 (never downloads everything), T3 / P3 (reason dropped), T4 / P4 (fingerprint not stored) | TeamEdited: A1, A3, A4, T2, T3, T4; PortfolioEdited: A1, A3, A4, P2, P3, P4 |
| 11 | An_instance_that_upgraded_into_this_release_downloads_everything_on_its_first_refresh | No stored fingerprint downloads the whole query, names no reason, and stores the fingerprint (Team) | TeamMissing, PortfolioMissing | A1, A2 (missing blamed on configuration), A3, T2 / P2, T4 / P4 | TeamMissing: A1, A2, A3, T2, T4; PortfolioMissing: A1, A2, A3, P2, P4 |
| 2, 11 (the other half of the decision) | none: the host rows never observed an unchanged fingerprint choosing a delta | An unchanged fingerprint downloads only what moved, names no reason and keeps its fingerprint | TeamUnchanged, PortfolioUnchanged | A1, T1 / P1 (always full) | TeamUnchanged: A1, T1; PortfolioUnchanged: A1, P1 |
