# Acceptance brief: epic\-6455\-a\-one\-kind\-of\-unit

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every Team and Portfolio that existed before is still listed with the same id, name, settings, links, roles, reports, history and forecasts, on SQLite and on Postgres, and no page or answer looks different.
```

```text
An oracle on one database or on seeded data does not see a real upgraded database, the other provider, or an answer nobody thought to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare, access-answers-compare, platform-answers-compare (base vs candidate revision, SQLite only); ef-model-unchanged. Postgres: none can observe it (backend-tests only if its container tests run).
```

#### E2

##### Promises

P2

```text
After the upgrade, creating a new Team and a new Portfolio gives each an id that no existing unit on any level has, and the two new ids differ from each other.
```

```text
A fresh empty database hides id clashes; only one that already holds Teams and Portfolios with overlapping ids shows them.
```

None.

None.

```text
none declared can create units on an upgraded database; backend-tests with a name fragment shows only the test's own scenario.
```

#### E3

##### Promises

P3

```text
Starting the new release on an old database upgrades it with no manual step, and the published docs say the upgrade has a short outage and that going back a release means restoring a backup.
```

```text
A passing migration test does not show start-up with no command by the user, nor that the docs page a user reads carries both statements.
```

None.

None.

```text
none declared reads docs or starts an upgrade of an old database; examiner Bash can read the docs files. backend-tests with a fragment shows start-up migration tests.
```

#### E4

##### Promises

P4

```text
When two Portfolios read the same Feature, only one owns it: after the upgrade the one with the lowest id, later the one that still gets it from its query; the other Portfolio shows who the owner is.
```

```text
Pairs of Portfolios chosen by the test author miss ties by id order, a later query change, and what the non-owner shows.
```

None.

None.

```text
none declared; backend-tests with a fragment (Feature ownership) shows only its own scenarios.
```

#### E5

##### Promises

P5

```text
After the upgrade a System Admin can see which Features moved to another owner; a moved Feature is no longer in any active Delivery and still is in archived Deliveries.
```

```text
Delivery lists on demo data hide a moved Feature in a mixed active and archived case, and the System Admin view needs real roles.
```

None.

None.

```text
deliveries-answers-compare shows Delivery lists base vs candidate on demo data only; the System Admin view: none can observe it.
```

#### E6

##### Promises

P6

```text
A Work Item that two Teams read is counted for both Teams, and each Team refresh writes one warning in the log, not one per Work Item or none.
```

```text
Counts of one Team do not show the second Team's count, and a test of the warning may not count lines per refresh.
```

None.

None.

```text
refresh-answers-compare and workitems-edge-show show Team Work Item answers; log warning count: none declared can read the log.
```

#### E7

##### Promises

P7

```text
An API client can read and change any unit at /levels/{level id}/units/{unit id}, and /teams and /portfolios answer as before and are marked deprecated.
```

```text
Reading is easier to test than changing; a deprecation mark in the OpenAPI document or in a header is easy to miss, and answers 'as before' need a base revision to compare.
```

None.

None.

```text
metrics-answers-compare, forecast-answers-compare, refresh-answers-compare, deliveries-answers-compare (old routes base vs candidate); new route and deprecation mark: none declared; examiner Bash may call a backend run by itself.
```

#### E8

##### Promises

P8

```text
A unit page opens at /levels/{level}/units/{unit}/..., and an old /teams/... or /portfolios/... link or bookmark, including deep sub-pages, redirects to it.
```

```text
Component tests do not follow a real browser redirect of a deep or bookmarked link, and sub-pages may be missed.
```

None.

None.

```text
frontend-tests (routing tests by name); real browser redirect: none declared.
```

### Waivers

None.

## Charter

None.

## Examination

None.
