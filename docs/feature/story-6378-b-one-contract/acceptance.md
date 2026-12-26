# Acceptance brief: story\-6378\-b\-one\-contract

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every Flow metrics API answer for units on every level is identical to the answer at commit d5b62805f.
```

```text
Shows only the endpoints, units, levels and database the probe captured; not unprobed answers, other data sets, or timing.
```

yes

no

None.

#### E2

##### Promises

P1

```text
Every answer of another module built from a Flow metric (forecast answers) is identical to the answer at commit d5b62805f for units on every level.
```

```text
Shows only the forecast answers the probe captured; cannot show forecast inputs or modules not probed.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A maintainer finds one metrics contract for units on any level; the two old team and upper-unit metrics contracts are absent from the code base and nothing asks for them.
```

```text
architecture-rules shows only the rule that names the two contracts; it cannot prove global absence or that no unobserved path uses them.
```

yes

no

None.

#### E4

##### Promises

P3

```text
The sizes of a unit's items and each leaf-only answer stand in a class of their own that a backend test calls directly and that passes.
```

```text
The test names and pass result show only that the selected test calls the class; they do not show every caller or the absence of other paths.
```

yes

no

None.

#### E5

##### Promises

P3

```text
No metric rule stands in a forwarder, and no metric method refuses a unit level.
```

```text
architecture-rules shows only the rules it checks; a forwarder or refusal outside those rules stays unseen.
```

yes

no

None.

#### E6

##### Promises

P4

```text
After a refresh, the remembered metrics of a unit are dropped and its history over time is recorded, for units on every level, with the same stored results as commit d5b62805f.
```

```text
Shows only the refresh answers and reactions the probe captured on the two revisions; not timing, concurrency or other refresh inputs.
```

yes

no

None.

#### E7

##### Promises

P4

```text
After a change of the blackout days, the remembered metrics of a unit are dropped and its history over time is recorded, for units on every level.
```

```text
A named backend test selection asserts this; a passing test shows the assertion holds, not that a user sees the same result for every blackout change.
```

yes

no

None.

#### E8

##### Promises

P4

```text
After a change of the blackout days, the remembered metrics of a unit are dropped, so its next answer is calculated anew, for units on every level (a named backend test selection).
```

```text
A passing test shows the assertion holds, not that a user sees the same result for every blackout change; it does not show the route that changes the days.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
