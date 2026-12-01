# Product brief: story\-6739\-chart\-postgres\-19

## Request

```text
we should convert the chart too and ensure backup restore also works (if not done yet). could we make sure renovate updates docker AND helm together next time? — no ci guard, rather I'd have renovate upgraded so next time they are in ONE pr when both are ready
```

## Work

M

```text
Helm chart users get Postgres 19, the major CI and development already run, carried across from their 18 data with backup and restore still working; and the next Postgres major arrives as one Renovate PR covering every pin.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Helm chart operator who runs helm upgrade to the new chart release gets the bundled PostgreSQL on major 19 (postgres:19-trixie), the same major CI and development already run, with the data they had on 18 still present and the application starting normally.
```

#### Amendment

None.

### P2

Outcome

```text
Operator can take a backup before or after the chart upgrade and restore it: a backup taken on the 18 chart restores into the 19 chart database, and backup and restore keep working on the 19 chart.
```

#### Amendment

None.

### P3

Outcome

```text
Maintainer receives the next PostgreSQL major as ONE Renovate pull request covering every pin (chart, CI, test fixture, development config, examples, perf README), opened once all pins are ready, with no CI guard added.
```

#### Amendment

None.

## Scope

```text
Chart postgres:19-trixie with upgrade source postgres:18-trixie; upgrade harness and acceptance feature moved to 18 to 19; kubernetes docs; Renovate config plus pin alignment to <major>-trixie; Renovate tracking of examples compose and perf README.
```

```text
No CI guard that fails when Postgres pins disagree, because the maintainer chose a Renovate configuration change instead.
```

```text
No change to the in-app backup/restore feature itself beyond observing it works across 18 to 19; no change to chart upgrade mechanism design (ADR-213 one major per release stays).
```

```text
Automatic REINDEX or data migration tooling for compose volumes created on alpine; only a docs note is under discussion (Open question).
```

## Decisions

```text
D1 Chart moves to postgres:19-trixie, upgrade source postgres:18-trixie, via the Story 6131 mechanism (ADR-213).
```

#### Status

Confirmed


```text
D2 No CI guard; Renovate config change so all pins use the <major>-trixie tag and arrive in one PR.
```

#### Status

Confirmed


```text
D3 Renovate also tracks examples/postgres/docker-compose.yml and the perf README (alpine to trixie tag).
```

#### Status

Confirmed


```text
D4 DISCOVER and DIVERGE skipped by the maintainer; Size M; host-led nwdes route; Story 6739, no parent Epic.
```

#### Status

Confirmed


```text
Quint exploration judged not relevant: version bump plus pin alignment, no new operation with repetition, order or reversibility rules; backup/restore is existing behaviour observed, not redesigned.
```

#### Status

Proposed


```text
Slicing: 3 slices, within the limit of 5; S1 is the walking skeleton (chart upgrade 18 to 19), S2 Renovate is independent of the chart, S3 backup/restore extends S1.
```

#### Status

Confirmed


```text
S2 (Renovate) can only be fully observed on the next major; proposed public observation: Renovate config validation plus a check that every pin carries the same <major>-trixie tag and sits in the Postgres group.
```

#### Status

Proposed


```text
Checklist RBAC impact: N/A, because no new action, page or data; backup/restore keeps its existing permission.
```

#### Status

Confirmed


```text
Checklist Lighthouse-Clients CLI/MCP: N/A, because no API route or DTO changes; no client bump.
```

#### Status

Confirmed


```text
Checklist website marketing surface: N/A, because an infrastructure major bump has no marketing line; no hot-linked asset changes.
```

#### Status

Confirmed


```text
Checklist context map (ADR-270/271): touches no bounded context, adds no term, publishes or reacts to no domain event, has no UI surface; ADR-270 and ARCHITECTURE.md section 4 unchanged. Docs touched: docs/Installation/kubernetes.md, configuration.md.
```

#### Status

Confirmed


```text
If a backup from the 18 chart does not restore into 19, the restore fix is done inside this Story; the host stops and tells the maintainer before scope grows.
```

#### Status

Confirmed


```text
No REINDEX or collation note in the example docs: the example is for new setups. The scope-out line about no REINDEX tooling stays.
```

#### Status

Confirmed


```text
ci_chart.yml stays an optional check; the host runs the upgrade harness locally before the push.
```

#### Status

Confirmed


## Journey

```text
Operator reads the chart release, runs helm upgrade; the bundled database is carried from 18 to 19
```

```text
not supplied
```

```text
Operator opens Settings > Database Management, restores or takes a backup on the 19 database
```

```text
not supplied
```

```text
Maintainer reviews the single Renovate Postgres PR when every pin is ready and merges it
```

```text
not supplied
```

## Slices

### S1

```text
Operator runs helm upgrade from the previous chart release (PostgreSQL 18) to the new one: the bundled database runs PostgreSQL 19, existing data is still there, Lighthouse starts; the upgrade harness covers 18 to 19 and the kubernetes install docs name 19.
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.

### S2

```text
Maintainer sees one Renovate Postgres group PR for the next major: every dev, test, CI, chart and example pin shares the same <major>-trixie tag so they ripen together, and examples/postgres/docker-compose.yml and the perf README are tracked by Renovate.
```

#### Promises

P3

#### Depends on

None.

#### Slice work

S

```text
Next Postgres major arrives as one PR instead of a split.
```

##### Rework

None.

### S3

```text
Operator takes a backup on the 18 chart (Settings > Database Management), upgrades the chart to 19, restores that backup into the 19 database and sees their data; a fresh backup and restore also work on the 19 chart. Observed in the upgrade harness, not assumed.
```

#### Promises

P2

#### Depends on

S1

#### Slice work

S

```text
Operators keep a working recovery path across the major upgrade.
```

##### Rework

None.
