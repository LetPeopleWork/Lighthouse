# Acceptance brief: story\-6384\-s10b\-owner\-writes

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A maintainer reordering Features sees only the moved places change, saved all-or-nothing (retried on a Postgres conflict); the CI seeder fills ranks only where empty and never overwrites an existing order.
```

```text
Oracle does not see the user's data: an existing manual order or a partial failure could still be altered, and the 13-line writer list shrinking says nothing about behaviour.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
The demo's blocked history is still present and dated before the snapshots; deleting a Team still removes that Team's Feature work, with no other data removed.
```

```text
Oracle does not see which other rows a Team delete touches, or demo data ordering beyond samples.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
Test suites that put a Team or Portfolio on a connection keep their meaning and results: same tests, same pass/fail outcomes as before the helper.
```

```text
A pass count cannot show a test still checks what it checked; assertions may have been weakened.
```

no

None.

None.

#### E4

##### Promises

P4

```text
Write-back, delivery sources and rules, forecast filter, blocked and stage rules, connection health and the one-CSV-Team licence check give the same results as before, with no added database read per row or item.
```

```text
Oracle sees results, not the count of database reads or whether the same loaded object is used.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
For S1 to S4, API routes, DTO shapes, responses, database schema (pending-model-changes check green), events, snapshot values, manual Feature order, demo data and Team deletion are unchanged from today; no rule or baseline list is loosened.
```

```text
Unobserved routes or baselines could drift; absence of loosened rules is not visible from sampled responses.
```

None.

None.

None.

#### E6

##### Promises

P5

```text
S5 is the only visible change: Feature child-item estimates for a Team inheriting its estimation field; every other estimate is unchanged.
```

```text
Oracle may not probe other Team estimation setups for unintended change.
```

None.

None.

None.

#### E7

##### Promises

P6

```text
GET /features/{id}/workitems shows each item's estimate when its Team inherits the estimation field from the connection, equal to the estimate the Team's own metrics show; items of Teams with their own field or none show what they showed before.
```

```text
Oracle may cover one inheritance case; mismatch with metrics or other setups could go unseen.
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
