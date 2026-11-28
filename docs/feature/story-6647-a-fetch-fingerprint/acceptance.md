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

None.

## Charter

None.

## Examination

None.
