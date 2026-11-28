# Architecture brief: story\-6647\-a\-fetch\-fingerprint

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs

Extend

None.

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\_compare\_ids\.py

#### Verification

```text
python3 docs/feature/story-6647-a-fetch-fingerprint/evidence/s1_compare_ids.py
```

#### Supports

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\-expected\-ids\.txt

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\_breaks\.py

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\-id\-table\.md

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s1\-break\-evidence\.txt

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/RefreshRoundSummaryLineReasonTest\.cs

None.

None.

#### Public oracle

```text
Run Slice05FetchFingerprintTest and WorkItemServiceFetchDecisionTest (Debug, tokens removed), compare the ids this slice owns with s1-expected-ids.txt, then apply one deliberate break per moved rule in WorkItemService and run the named unit rows
```

```text
The host rows The_operator_is_told_that_a_configuration_change_is_why_everything_was_downloaded and An_instance_that_upgraded_into_this_release_downloads_everything_on_its_first_refresh are gone; every id in s1-expected-ids.txt is present and passes; each removed host row maps in the id table to a named WorkItemServiceFetchDecisionTest row; each deliberate break of the full-or-delta decision, its reason or the stored fingerprint, for a Team and for a Portfolio, turns its named row red
```

```text
A removed host row with no lower-layer row that turns red for its rule's production line; an id this slice owns missing, extra or failing; a production file, the budget file or a new guard-list line in the diff
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs

Extend

None.

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\_compare\_ids\.py

#### Verification

```text
python3 docs/feature/story-6647-a-fetch-fingerprint/evidence/s2_compare_ids.py
```

#### Supports

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\-expected\-ids\.txt

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\_breaks\.py

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\-id\-table\.md

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s2\-break\-evidence\.txt

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs

None.

None.

#### Public oracle

```text
Run Slice05FetchFingerprintTest (Debug, tokens removed), compare the ids this slice owns with s2-expected-ids.txt, then break the settings-to-model mapping of one fetch-shaping field at a time for a Team and for a Portfolio and run the two seam rows
```

```text
The 18 cases of An_edit_to_a_fetch_shaping_team_setting_makes_the_next_refresh_download_everything and An_edit_to_a_fetch_shaping_portfolio_setting_makes_the_next_refresh_download_every_feature are gone; two seam rows in the same fixture send each fetch-shaping field through the real PUT and pass; each removed case maps in the id table to its FetchFingerprintTest digest row and its S1 decision row; each mapping break turns a seam row red and names the field
```

```text
A removed host row with no lower-layer row that turns red for its rule's production line; an id this slice owns missing, extra or failing; a production file, the budget file or a new guard-list line in the diff
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs

Extend

None.

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\_compare\_ids\.py

#### Verification

```text
python3 docs/feature/story-6647-a-fetch-fingerprint/evidence/s3_compare_ids.py
```

#### Supports

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\-expected\-ids\.txt

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\_breaks\.py

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\-id\-table\.md

docs\/feature\/story\-6647\-a\-fetch\-fingerprint\/evidence\/s3\-break\-evidence\.txt

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

None.

None.

#### Public oracle

```text
Run Slice05FetchFingerprintTest and FetchFingerprintTest (Debug, tokens removed), compare the ids this slice owns with s3-expected-ids.txt, then apply one deliberate break per moved rule in FetchFingerprint and run the named unit rows
```

```text
Host rows 5 to 10, 12 and 13 of the screen (22 rows) are gone; every id in s3-expected-ids.txt is present and passes; each removed row maps in the id table to a named FetchFingerprintTest row; each deliberate break (a registered property dropped from the digest, an excluded one added, collection order kept, the connection fields left out, one owner digesting the other) turns its named row red
```

```text
A removed host row with no lower-layer row that turns red for its rule's production line; an id this slice owns missing, extra or failing; a production file, the budget file or a new guard-list line in the diff
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
