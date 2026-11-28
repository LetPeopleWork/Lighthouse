# Acceptance brief: story\-6647\-a\-fetch\-fingerprint

## Slices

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
