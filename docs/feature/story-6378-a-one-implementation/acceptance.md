# Acceptance brief: story\-6378\-a\-one\-implementation

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For the same database, every Flow metrics answer of the API, for every unit on every level, is identical on the base ed0d4b561 and on the candidate (metrics-answers-compare reports no difference, and shows which answers and units it compared). This includes the accepted answers when nothing is closed in the chosen dates: four zeros for Cycle Time percentiles on a leaf unit, an empty list on an upper unit.
```

```text
Equality covers only the compared database, requests and chosen dates. A unit kind, metric, date range or data shape that is not in them can change unseen, and a wrong answer that the base already gave stays equal.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
When a leaf unit and an upper unit have the same number and different work, each gets only its own numbers for every Flow metric, whichever of the two is asked first, also while earlier answers are still cached (seen in the output of a named test selection, or in a comparison whose database holds such a pair).
```

```text
Base-against-candidate equality cannot show this if the database has no pair with the same number, or if the base already mixed them. A test selection covers only the metrics and request orders it names.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
The structure rules of the code base pass on the candidate and include a rule that refuses a base class for metrics services, so a maintainer meets no such base class.
```

```text
A passing rule shows only what that rule checks. A shared base under another name or shape can escape it, and global absence is for candidate review.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
A maintainer can run the tests of each metric rule on its own: a named test selection for classes named after what they compute runs and passes with no metrics service involved.
```

```text
A test run shows that the selected rules are testable alone, not that every rule is covered or that no second copy of a rule exists elsewhere; finding each rule exactly once is for candidate review.
```

yes

None.

None.

#### E5

##### Promises

P4

```text
For the same work, a leaf unit and an upper unit get the same answer for each metric; every difference that remains is one the design lists with a reason, and no other difference between levels is observed (named test selection and metrics-answers-compare).
```

```text
Matching answers do not prove that one implementation computes them: two copies can agree on the tested data. A difference that shows only for data outside the tests and the compared database stays unseen; the single implementation is for candidate review.
```

yes

None.

None.

#### E6

##### Promises

P5

```text
After a refresh of a leaf unit, its metrics are recomputed and its update time is stored: for the same input, what the refresh stores and what reacts to it match the base ed0d4b561 (refresh-answers-compare and refresh-reactions-compare report no difference apart from the times of the run itself).
```

```text
A comparison covers only the refreshed units and inputs it uses. A stale value that equals the recomputed one looks the same, and an exact update time cannot be compared between two runs.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
When a metrics step fails during the refresh of a leaf unit, the refresh is still reported as successful, as on the base (named test selection that makes a metrics step fail).
```

```text
A test selection shows only the failing step it provokes. A failure of another metrics step, or what is stored after a half-finished recomputation, can go unobserved.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
