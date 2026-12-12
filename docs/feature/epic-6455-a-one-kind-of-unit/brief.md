# Product brief: epic\-6455\-a\-one\-kind\-of\-unit

## Request

```text
Epic 6455, feature A (one kind of unit), Stories 6850, 6838, 6839 and 6840: Teams and Portfolios become units in one table keyed by level and id, with no id, link, role or history entry changed; a Feature belongs to one Portfolio and the other says which; an API client reads and changes any unit through one set of routes, the old ones still answering, marked deprecated; a unit opens at one kind of page address and old links redirect.
```

## Work

L

```text
Every unit, on any level, is one kind of thing to store, ask for and open
```

### Rework

None.

## Promises

### P1

Outcome

```text
After the upgrade every Team and Portfolio is still there with the same id, name, settings, links, roles, reports, history and forecasts, on SQLite and Postgres; nothing anyone sees changes
```

#### Amendment

None.

### P2

Outcome

```text
A new Team or Portfolio gets an id that no unit on any level already has
```

#### Amendment

None.

### P3

Outcome

```text
The upgrade runs by itself at start-up, and the docs say it has a short outage and that going back a release means restoring a backup
```

#### Amendment

None.

### P4

Outcome

```text
When two Portfolios read the same Feature, it belongs to one of them: after the upgrade the one with the lowest id, later the one that holds it for as long as its query returns it; the other Portfolio names the owner
```

#### Amendment

None.

### P5

Outcome

```text
After the upgrade, System Admins see which Features moved; a Feature that moves leaves active Deliveries, and archived Deliveries keep it
```

#### Amendment

None.

### P6

Outcome

```text
A Work Item that two Teams read still counts for both, with one warning in the log per Team refresh
```

#### Amendment

None.

### P7

Outcome

```text
An API client reads and changes any unit at /levels/{level id}/units/{unit id}; /teams and /portfolios still answer as before, marked deprecated
```

#### Amendment

None.

### P8

Outcome

```text
Every unit page opens at /levels/{level}/units/{unit}/..., and old /teams/... and /portfolios/... links and bookmarks redirect there
```

#### Amendment

None.

## Scope

None.

```text
No third level and no new page: those start with feature B
```

```text
No write-back above level 2 and no shared defaults per connection and level: Epic 6349
```

```text
The removal of the deprecated /teams and /portfolios routes: a later major version
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Teams and Portfolios live in one Units table keyed by level and id, and new units get their ids from one counter, with nothing visible changed
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
A Feature that two Portfolios read belongs to one, the other names it, and System Admins see which Features moved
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
Any unit is read and changed through /levels/{level id}/units/{unit id}, with the old routes marked deprecated
```

#### Promises

P7

#### Depends on

S1

#### Slice work

None.

### S4

```text
Every unit page has one kind of address and old links redirect
```

#### Promises

P8

#### Depends on

S3

#### Slice work

None.
