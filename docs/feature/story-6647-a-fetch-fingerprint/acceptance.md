# Acceptance brief: story\-6647\-a\-fetch\-fingerprint

## Slices

### S1

##### Covers

P1

P2

```text
A Team or a Portfolio whose stored records have not moved is refreshed after its query was edited
```

```text
The whole query is downloaded, the reason given is a configuration change, and the new fingerprint is remembered
```

```text
The operator is told that their edit is why everything was downloaded, and the next refresh is cheap again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

WorkItemServiceFetchDecisionTest\: UpdateWorkItemsForTeam\_TheQueryWasEditedSinceTheLastRefresh\_\* and UpdateFeaturesForPortfolio\_TheQueryWasEditedSinceTheLastRefresh\_\*

```text
A refresh that downloads everything but names no reason, or names a reason but forgets the new fingerprint, would pass a row that checked only the mode; every one of mode, reason, remembered fingerprint and the whole-query call is asserted
```

###### Obligations

None.

##### Covers

P1

P2

```text
A Team or a Portfolio that never stored a fingerprint is refreshed
```

```text
The whole query is downloaded, no reason is given, and the fingerprint is remembered
```

```text
An instance upgrading into this release downloads everything once and is not told that a configuration change caused it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

WorkItemServiceFetchDecisionTest\: UpdateWorkItemsForTeam\_NoFingerprintWasEverStored\_\* and UpdateFeaturesForPortfolio\_NoFingerprintWasEverStored\_\*

```text
Blaming a configuration change for a missing fingerprint would pass a row that did not assert the reason is empty; the reason is asserted null beside the full download
```

###### Obligations

None.

##### Covers

P1

P2

```text
A Team or a Portfolio whose query was not edited is refreshed with no record moved
```

```text
Only what moved is downloaded (nothing), no reason is given, and the stored fingerprint is unchanged
```

```text
A refresh after no edit stays the cheap one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

WorkItemServiceFetchDecisionTest\: UpdateWorkItemsForTeam\_NothingWasEditedSinceTheLastRefresh\_\* and UpdateFeaturesForPortfolio\_NothingWasEditedSinceTheLastRefresh\_\*

```text
A service that always downloads everything would pass the two rows above; this row asserts delta mode, zero records fetched and no whole-query call
```

###### Obligations

None.

##### Covers

P2

```text
Each of the twelve deliberate breaks of the full-or-delta decision, its reason or the stored fingerprint is applied to its production line and the unit rows run
```

```text
Each break turns its named unit rows red for a Team and for a Portfolio, and the production files are restored
```

```text
No rule loses its test when the two host rows leave
```

##### Disposition

Tested

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\_breaks\.py

s1\_breaks\.py breaks A1\-A4\, T1\-T4\, P1\-P4 with s1\-id\-table\.md and s1\-break\-evidence\.txt

```text
A mapping to a row that stays green under the break would pass a table that only named rows; the evidence file lists the red rows of every break
```

###### Obligations

None.

##### Covers

P1

P3

```text
The oracle runs the host class and the unit class and compares ids with the expected list, and the diff against the merge base with origin/main is read
```

```text
The two host rows are gone, all six unit ids pass, and no production file, budget file or guard-list line changed
```

```text
The backend Integration tier does less work and nothing a user sees changes
```

##### Disposition

Tested

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\_compare\_ids\.py

s1\_compare\_ids\.py EXTRA\, MISSING\, OUTCOME\, CHANGED and GUARD lines

```text
A host row removed together with a production edit would pass a count-only check; the production tree, budget file and guard list are diffed
```

###### Obligations

None.

##### Covers

P1

P2

```text
A refresh that downloaded everything because the query was edited is written to the operator's log as its one summary line
```

```text
The line ends with reason=configuration-changed after the success flag
```

```text
The operator reads in the log that their edit is why everything was downloaded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/RefreshRoundSummaryLineReasonTest\.cs

RefreshRoundSummaryLineReasonTest\: A\_full\_download\_caused\_by\_a\_configuration\_change\_ends\_the\_line\_with\_that\_reason

```text
A line that never prints the reason, or prints it under another key, would pass a row that read only the refresh outcome; the whole line is compared
```

###### Obligations

None.

##### Covers

P1

P2

```text
A refresh that downloaded everything with no reason to name is written to the operator's log as its one summary line
```

```text
The line ends after the success flag with no reason= at all
```

```text
The operator is not told a configuration change caused a download that it did not cause
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/RefreshRoundSummaryLineReasonTest\.cs

RefreshRoundSummaryLineReasonTest\: A\_full\_download\_with\_no\_reason\_to\_name\_leaves\_the\_reason\_off\_the\_line

```text
A line that always prints an empty reason= would pass a row that checked only that the reason text is absent; the whole line is compared
```

###### Obligations

None.

### S2

##### Covers

P1

```text
Run the fetch fingerprint host tests and compare the ids this slice owns with the expected list
```

```text
The 18 cases of the team and portfolio fetch-shaping edit rows are gone; the two seam rows are present and pass
```

```text
The backend Integration tier runs 18 fewer host cases, with the rules proven below the host
```

##### Disposition

Tested

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\_compare\_ids\.py

s2\_compare\_ids\.py

```text
Some of the 18 cases stay, or a seam row is missing
```

###### Obligations

None.

##### Covers

P2

```text
Break the digest, the save mapping or the refresh record line of each removed case's rule, one at a time, and run the rows named in the id table
```

```text
Each break turns its named row red (seam rows name the field); every removed case maps to a digest row, a decision row and a seam row
```

```text
No rule loses its test
```

##### Disposition

Tested

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\_breaks\.py

s2\_breaks\.py breaks S1\-S18\, D1\-D11\, K1\-K7

```text
A removed case maps to a row that stays green under the break of its production line
```

###### Obligations

None.

##### Covers

P3

```text
Send each fetch-shaping field of a Team (8) and of a Portfolio (11) through the real PUT, one owner per field, no refresh
```

```text
The reloaded owner's fingerprint differs from before for every field; a failure names the field
```

```text
Every fetch-shaping setting still reaches the model through the real save route
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs

Every\_fetch\_shaping\_team\_setting\_the\_operator\_saves\_reaches\_the\_team and Every\_fetch\_shaping\_portfolio\_setting\_the\_operator\_saves\_reaches\_the\_portfolio

```text
A field is saved but a different field's edit moves the fingerprint, or the dependency field is not sent
```

###### Obligations

None.

### S3

##### Covers

P1

P2

```text
A state is moved from the in-progress column to the finished column, so the set of all states is unchanged
```

```text
The fingerprint of the work source differs from before, so the next refresh downloads everything
```

```text
Re-sorting a state between columns re-reads every record in it, and no record keeps its old meaning
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_AStateMovedFromTheDoingToTheDoneColumn\_ProducesADifferentFingerprintThoughTheUnionOfStatesIsUnchanged

```text
A digest over the union of states, or over the in-progress column only
```

###### Obligations

None.

##### Covers

P1

P2

```text
Each of ten team settings that change nothing about the fetch is edited: wait state, blocked rule, staleness, blocked staleness, cycle time, service level expectation, system WIP limit, throughput window, feature WIP, estimates
```

```text
The team's fingerprint is the same as before
```

```text
Saving such a setting costs no full download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_ATeamSettingThatChangesNothingAboutWhatIsFetchedChanges\_ProducesTheSameFingerprint

```text
A digest that adds one of the ten, or only some of the ten
```

###### Obligations

None.

##### Covers

P1

P2

```text
Each of three portfolio settings that change nothing about the fetch is edited: states sized by the default amount, the percentile choice, the service level expectation
```

```text
The portfolio's fingerprint is the same as before
```

```text
Saving such a setting costs no full download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_APortfolioSettingThatChangesNothingAboutWhatIsFetchedChanges\_ProducesTheSameFingerprint

```text
A digest that adds one of the three
```

###### Obligations

None.

##### Covers

P1

P2

```text
A team and a portfolio share one connection and the team's query is edited
```

```text
The team's fingerprint moves and the portfolio's stays the same
```

```text
A team edit does not cost its portfolio a full download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_ATeamQueryEdit\_LeavesThePortfolioOnTheSameConnectionWithTheSameFingerprint

```text
A fingerprint that never moves, or one that moves only for the team
```

###### Obligations

None.

##### Covers

P1

P2

```text
A team and a portfolio share one connection and the portfolio's query is edited
```

```text
The portfolio's fingerprint moves and the team's stays the same
```

```text
A portfolio edit does not cost its team a full download
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_APortfolioQueryEdit\_LeavesTheTeamOnTheSameConnectionWithTheSameFingerprint

```text
A fingerprint that never moves, or one that moves only for the portfolio
```

###### Obligations

None.

##### Covers

P2

```text
A state mapping changes, a field is added to the connection, or the same states are saved in another order
```

```text
The mapping and the connection field move the fingerprint; the other order leaves it the same
```

```text
Reading a state differently or adding a connection field re-reads everything; re-saving in another order does not
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

For\_ARegisteredPropertyChanges\_ProducesADifferentFingerprint

```text
A digest that ignores the connection fields or keeps the saved order
```

###### Obligations

None.

##### Covers

P1

P2

P3

```text
Run the host class and the digest class, compare the ids this slice owns, and apply each deliberate break
```

```text
The 22 host rows are gone, the 16 digest ids are present and pass, no production file, budget file or guard-list line changed, and each break turns its named row red
```

```text
The suite does the same checks in less time and no rule loses its test
```

##### Disposition

Tested

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\_compare\_ids\.py

s3\_compare\_ids\.py

```text
A host row removed with no digest row behind it, or a production edit slipped in
```

###### Obligations

None.

##### Covers

P2

```text
A team refresh finishes as a cheaper refresh that scanned 3 records and downloaded none
```

```text
It stores a refresh record with mode delta, 3 scanned, 0 fetched and success
```

```text
The operator reads in the refresh history that the refresh was cheaper and what it scanned
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

ARefreshOfATeamThatDownloadedNothingNewStoresADeltaRecordWithItsCounts

```text
A record that always says full, or drops the scanned or fetched count of a cheaper refresh
```

###### Obligations

None.

##### Covers

P2

```text
A portfolio refresh finishes as a cheaper refresh that scanned 3 records and downloaded none
```

```text
It stores a refresh record with mode delta, 3 scanned, 0 fetched and success
```

```text
The operator reads in the refresh history that the refresh was cheaper and what it scanned
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

ARefreshOfAPortfolioThatDownloadedNothingNewStoresADeltaRecordWithItsCounts

```text
A record that always says full, or drops the scanned or fetched count of a cheaper refresh
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Running feature-proof summary shows that the Slice05 host-level test rows are gone and that each rule they proved is now proved by a passing test at unit layer (WorkItemService with doubles or FetchFingerprint).
```

```text
Does not see the backend Integration tier wall-clock time; it shows test presence and pass state only, and the run is one slice sample, not every removed row.
```

yes

no

None.

#### E2

##### Promises

P1

```text
The Integration tier takes less time: the CI seconds saved by moving the rules down are observable later from CI runs, not at EXAMINE.
```

```text
No CI timing is observable at EXAMINE; a local run cannot show the CI tier duration.
```

no

no

None.

#### E3

##### Promises

P2

```text
Every removed host row appears in the feature-proof table for its slice, naming the test that now proves its rule.
```

```text
Shows the table content only; does not show that each named test really exercises the rule without running it.
```

yes

no

None.

#### E4

##### Promises

P2

```text
A deliberate break of a rule's production line, run through feature-proof break, turns the named proving test red and then restores the line.
```

```text
Only the breaks the tool exposes are sampled; a rule without a sampled break is not shown to turn red.
```

yes

yes

None.

#### E5

##### Promises

P3

```text
feature-proof diff against base shows no production file changed, the host-user guard list is not longer, and no new host fixture was added.
```

```text
The diff shows changes since base only; it cannot show behaviour of production code that did not change in the diff.
```

yes

no

None.

#### E6

##### Promises

P3

```text
Fetch-shaping settings fields of a Team and of a Portfolio are still proven to reach the model through the real save route, visible in the backend-tests run of the relevant classes.
```

```text
Shows the named test classes pass, not that every fetch-shaping field is covered; a class fragment run cannot show the full suite.
```

yes

no

None.

### Waivers

#### E1

```text
the maintainer (2026-11-28, in chat)
```

```text
2026-11-28T20:58:19Z
```

```text
EXAMINE recorded E1 as an observation gap, not a contradiction: feature-proof oracles prints only differences and the exit code, not each expected id's pass state. The maintainer waived it; Story #6723 makes the tool print each id's outcome.
```

```text
The examiner observed every slice oracle exit 0 with observed ids equal to expected (S1 8/8, S2 2/2, S3 18/18). The full backend suite on the rebased candidate passed 15,921 with 0 failed, and the candidate review ran each slice's oracle tests green (runs/review.candidate.json).
```

#### E3

```text
the maintainer (2026-11-28 21:2x, in chat)
```

```text
2026-11-28T20:20:51Z
```

```text
EXAMINE recorded E3 as an observation gap, not a contradiction: its probe budget ran out before it read the S2 and S3 id tables and breaks. The maintainer waived it.
```

```text
Every removed host row is mapped in evidence/s1-, s2- and s3-id-table.md. The 18, 36 and 30 breaks were each run in full by an independent oracle reviewer, and the S1 slice review and the candidate review re-ran or read them (runs/review.oracle.S1-S3.json, review.slice.S1-S3.json, review.candidate.json).
```

#### E5

```text
the maintainer (2026-11-28 21:2x, in chat)
```

```text
2026-11-28T20:20:51Z
```

```text
EXAMINE recorded E5 as an observation gap, not a contradiction: its diff against main ran on the stale worktree base, 143 commits behind, so it listed other merged work. The maintainer waived it.
```

```text
Every slice oracle checks against git merge-base origin/main HEAD that no production file and no test-time-budget.json changed and that the HostUsersStillToMove guard list gained no line, and prints CHANGED or GUARD otherwise. All three oracles ran green in the candidate review (runs/review.candidate.json), and no review found a new host fixture.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
feature-proof oracles (via summary, probe exit 0): s1_compare_ids.py exit 0 observed=8 expected=8 differences=0; s2_compare_ids.py exit 0 observed=2 expected=2 differences=0; s3_compare_ids.py exit 0 observed=18 expected=18 differences=0. Oracle exit 0 means the observed test ids equal the expected ids and no guarded file changed (feature-proof help text). Pass state of each id is not printed by the oracle line.
```

```text
feature-proof table 1, 2 and 3 (probe exit 0, static tables) map every removed host row to a named proving row: slice 1 rows 2 and 11 to WorkItemServiceFetchDecisionTest TeamEdited/PortfolioEdited, TeamMissing/PortfolioMissing, TeamUnchanged/PortfolioUnchanged and RefreshRoundSummaryLineReasonTest, with break ids and red rows; slice 2 cases of rows 3 and 4 to FetchFingerprintTest digest rows and seam rows; slice 3 rows 5 to 10, 12, 13 to FetchFingerprintTest rows (StateMappings, Move, Connection, Reordered, TeamSettings, PortfolioSettings, Excluded, TeamEdit, PortfolioEdit) with breaks. Tables state the mapping; this observation does not re-run the named rows.
```

```text
feature-proof summary main, slice 1 break A1 ('a changed fingerprint is read as unchanged and an unchanged one as changed'): 6 of 6 WorkItemServiceFetchDecisionTest rows went red (UpdateFeaturesForPortfolio and UpdateWorkItemsForTeam: NoFingerprintWasEverStored, NothingWasEditedSinceTheLastRefresh, TheQueryWasEditedSinceTheLastRefresh). Summary reported 'production files after the breaks: git diff is clean'.
```

observation_gap

#### Waiver

```text
the maintainer (2026-11-28, in chat)
```

```text
2026-11-28T20:58:19Z
```

```text
EXAMINE recorded E1 as an observation gap, not a contradiction: feature-proof oracles prints only differences and the exit code, not each expected id's pass state. The maintainer waived it; Story #6723 makes the tool print each id's outcome.
```

```text
The examiner observed every slice oracle exit 0 with observed ids equal to expected (S1 8/8, S2 2/2, S3 18/18). The full backend suite on the rebased candidate passed 15,921 with 0 failed, and the candidate review ran each slice's oracle tests green (runs/review.candidate.json).
```

### E2

not_examined

```text
CI tier wall-clock time is not observable at EXAMINE; no CI timing was captured.
```

### E3

met

#### Observations

```text
feature-proof table 1, 2 and 3 (probe exit 0, static tables) map every removed host row to a named proving row: slice 1 rows 2 and 11 to WorkItemServiceFetchDecisionTest TeamEdited/PortfolioEdited, TeamMissing/PortfolioMissing, TeamUnchanged/PortfolioUnchanged and RefreshRoundSummaryLineReasonTest, with break ids and red rows; slice 2 cases of rows 3 and 4 to FetchFingerprintTest digest rows and seam rows; slice 3 rows 5 to 10, 12, 13 to FetchFingerprintTest rows (StateMappings, Move, Connection, Reordered, TeamSettings, PortfolioSettings, Excluded, TeamEdit, PortfolioEdit) with breaks. Tables state the mapping; this observation does not re-run the named rows.
```

```text
feature-proof oracles (via summary, probe exit 0): s1_compare_ids.py exit 0 observed=8 expected=8 differences=0; s2_compare_ids.py exit 0 observed=2 expected=2 differences=0; s3_compare_ids.py exit 0 observed=18 expected=18 differences=0. Oracle exit 0 means the observed test ids equal the expected ids and no guarded file changed (feature-proof help text). Pass state of each id is not printed by the oracle line.
```

### E4

met

#### Observations

```text
feature-proof summary main, slice 1 break A1 ('a changed fingerprint is read as unchanged and an unchanged one as changed'): 6 of 6 WorkItemServiceFetchDecisionTest rows went red (UpdateFeaturesForPortfolio and UpdateWorkItemsForTeam: NoFingerprintWasEverStored, NothingWasEditedSinceTheLastRefresh, TheQueryWasEditedSinceTheLastRefresh). Summary reported 'production files after the breaks: git diff is clean'.
```

```text
feature-proof break (probe, exit 0 each, one break per slice): slice 2 S1 (saved team query not copied to model): 'Every_fetch_shaping_team_setting_the_operator_saves_reaches_the_team' failed, 1 of 1 red; slice 3 M1 (state columns digested as one set): 'For_AStateMovedFromTheDoingToTheDoneColumn...' failed, 1 of 1 red; slice 2 D1 (query leaves digest): 'For_ARegisteredPropertyChanges_ProducesADifferentFingerprint(DataRetrievalValue)' failed, 1 failed and 13 passed. Each run printed 'production files after the breaks: git diff is clean'. Sampled breaks only; backend-tests run of the seam classes was not run.
```

### E5

unmet

#### Observations

```text
feature-proof summary main (probe, about 3 minutes) printed: 'diff since main (includes other work merged meanwhile)': production files changed 30, including Lighthouse.Backend modules OrganisationSetup and Program.cs; time budget files changed 0; host-user guard list lines added and removed: none. Feature-proof cannot separate this feature's own commits from other work in that diff, and scope reports no scope check. Summary then printed slice 1 break A1 and stopped (exit 1).
```

```text
feature-proof scope for story-6647-a-fetch-fingerprint (probe exit 0) printed: no scope check for story-6647-a-fetch-fingerprint. No scope check ran, so no production, budget or guard-list diff was checked by it.
```

observation_gap

#### Waiver

```text
the maintainer (2026-11-28 21:2x, in chat)
```

```text
2026-11-28T20:20:51Z
```

```text
EXAMINE recorded E5 as an observation gap, not a contradiction: its diff against main ran on the stale worktree base, 143 commits behind, so it listed other merged work. The maintainer waived it.
```

```text
Every slice oracle checks against git merge-base origin/main HEAD that no production file and no test-time-budget.json changed and that the HostUsersStillToMove guard list gained no line, and prints CHANGED or GUARD otherwise. All three oracles ran green in the candidate review (runs/review.candidate.json), and no review found a new host fixture.
```

### E6

not_examined

```text
backend-tests of the seam classes was not run in this invocation; no field-to-model save-route result was observed.
```
