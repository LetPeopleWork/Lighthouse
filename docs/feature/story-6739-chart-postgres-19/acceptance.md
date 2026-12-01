# Acceptance brief: story\-6739\-chart\-postgres\-19

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After helm upgrade to the new chart release, the bundled database runs PostgreSQL major 19 (postgres:19-trixie), the rows and settings the operator had on 18 are still there, and the application starts and serves normally.
```

```text
An oracle on a fixture or rendered chart does not show a real 18 volume being carried onto 19, nor the app starting against it; data survival depends on the upgrade mechanism the operator actually runs.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
An operator can take a backup on the 18 chart and restore it into the 19 chart database with the data intact, and backup and restore keep working on a database already running 19.
```

```text
Version-string or manifest checks do not show a dump from 18 actually restoring, nor a fresh backup/restore round trip on 19 with real data.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
When the next PostgreSQL major is released, the maintainer sees one single Renovate pull request that moves every pin together (chart, CI, test fixture, development config, examples, perf README), and no new CI guard check appears.
```

```text
Renovate grouping behaviour and its timing (opened only once all pins are ready) cannot be seen from the current files; a static pin list cannot show a pin missed or a split into several PRs, and absence of a guard is only partly observable.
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
