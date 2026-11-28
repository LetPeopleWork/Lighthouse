# Product brief: story\-6647\-a\-fetch\-fingerprint

## Request

```text
Story 6647, item A: FasterUpdates.Slice05FetchFingerprintTest. Move each rule its host tests prove to the lowest layer that can prove it (WorkItemService with doubles for the full-or-delta decision and its reason; FetchFingerprint for what the digest covers), keep the host only for the one refresh skeleton, the four purge-or-keep rows of the controller's save path, and two new rows that prove every fetch-shaping settings field reaches the model through the real PUT. 47 host rows become 7. Plan: docs/feature/story-6647-a-fetch-fingerprint/feature-delta.md (DESIGN, slices S1 to S3) and the T10 screen, docs/feature/story-6537-t10-backend-rules-at-unit-level/evidence/step2/screen.md section 5. No production change.
```

## Work

M

```text
The backend Integration tier spends less time re-proving which settings edits make the next refresh download everything, and every such rule still has a test that goes red when its production line breaks
```

### Rework

None.

## Promises

### P1

Outcome

```text
Each rule a Slice05FetchFingerprint host test proves is proven by a test at the lowest layer that can prove it (a unit test of WorkItemService with doubles, or of FetchFingerprint), so the backend Integration tier takes less time
```

#### Amendment

None.

### P2

Outcome

```text
No rule loses its test: every removed host row has an id-table row naming the test that now proves its rule, and one deliberate break of that rule's production line turns that test red
```

#### Amendment

None.

### P3

Outcome

```text
No production file changes, the test-host guard list does not grow, no new host fixture is added, and every fetch-shaping settings field of a Team and a Portfolio is still proven to reach the model through the real save route
```

#### Amendment

None.

### P4

Outcome

```text
P1
```

#### Amendment

None.

### P5

Outcome

```text
P2
```

#### Amendment

None.

### P6

Outcome

```text
P3
```

#### Amendment

None.

## Scope

None.

```text
The refresh skeleton row (a query edit makes the next refresh download everything, logged and recorded) and the four purge-or-keep rows of the controller's save path stay on the host; live connector tests; any production change; the 91 s allowlist entry, which changes only after five plain CI runs
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
WorkItemService's full-or-delta decision for a Team and a Portfolio (a changed stored fingerprint means a full download with reason configuration-changed, a missing one a full download with no reason, an unchanged one a delta, and the new fingerprint is stored after the refresh) is proven by WorkItemServiceTest rows; host rows 2 and 11 of Slice05FetchFingerprintScenarios leave
```

#### Promises

P4

P5

P6

#### Depends on

None.

#### Slice work

None.

### S2

```text
Every fetch-shaping settings field of a Team and of a Portfolio is proven to reach the model by two host rows, one PUT per field and no refresh; the 18 host cases of rows 3 and 4 (each such edit makes the next refresh full) leave, their digest half resting on FetchFingerprintTest and their decision half on S1
```

#### Promises

P4

P5

P6

#### Depends on

S1

#### Slice work

None.

### S3

```text
What the fingerprint digests (state mapping, a state moved between columns, a connection field added, collections reordered, the 16 settings that change nothing about the fetch, and each owner's fingerprint independent of the other's) is proven by FetchFingerprintTest rows; host rows 5 to 10, 12 and 13 (22 rows) leave
```

#### Promises

P4

P5

P6

#### Depends on

S1

#### Slice work

None.
