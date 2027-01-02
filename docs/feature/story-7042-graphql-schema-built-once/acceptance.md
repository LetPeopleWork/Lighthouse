# Acceptance brief: story\-7042\-graphql\-schema\-built\-once

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Running the GraphQL test cases that add nothing to the schema builds the schema once for the whole run, not once per case.
```

```text
Shows only test names and outcomes, not how many times the schema was built or how long building took.
```

yes

no

None.

#### E2

##### Promises

P2

```text
Each test case starts with an empty database, its own services and its own log; results do not change with case order or with classes run in parallel.
```

```text
Covers only the orders and parallel runs actually executed; timing-dependent interleavings and leftovers in unexecuted cases are not seen.
```

yes

no

None.

#### E3

##### Promises

P3

```text
A test case that replaces a service with a stand-in gets that stand-in, and no other case gets it.
```

```text
Sees only the cases that were run and the stand-ins they reported; a stand-in leaking into a case not named in the run stays invisible.
```

yes

no

None.

#### E4

##### Promises

P4

```text
A test case that adds to the schema sees its addition, and no other case sees it.
```

```text
Sees only the additions exercised by the run; an addition that leaks into a case outside the selected fragment is not visible.
```

yes

no

None.

#### E5

##### Promises

P5

```text
Before and after the change, the same tests exist under the same names, none is removed or weakened, and no product code changes.
```

```text
Name comparison shows presence, not whether an assertion inside a test body was weakened, and it does not show source diffs.
```

yes

no

None.

#### E6

##### Promises

P6

```text
The schema is given no service of a test case except its log, and a check fails when that changes.
```

```text
Shows only whether the check passes or fails in the runs made; it cannot show that the check covers every service or that no unrun path breaks it.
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
