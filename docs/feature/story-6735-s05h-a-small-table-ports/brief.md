# Product brief: story\-6735\-s05h\-a\-small\-table\-ports

## Request

```text
S05h #6735 feature A: callers of optional features, app settings, blackout periods and recurring blackout rules, OAuth credentials, the licence and the generic Feature repository stop injecting IRepository<X> and depend on named, role-specific ports; behaviour unchanged
```

## Work

M

```text
The small tables that Epic 6474 does not touch are read and written through named ports that filter in the database, so no caller can read a whole table by accident and a ratchet stops new generic-repository callers
```

### Rework

None.

## Promises

### P1

Outcome

```text
Each caller of optional features, app settings, blackout periods, recurring blackout rules, OAuth credentials and the licence depends on a named, role-specific port with only the members it uses, and a rule refuses any new production dependency on IRepository<X> for these tables outside the composition root and the persistence adapters
```

#### Amendment

None.

### P2

Outcome

```text
The three callers that inject the generic IRepository<Feature> use IFeatureRepository instead
```

#### Amendment

None.

### P3

Outcome

```text
Behaviour is unchanged: the same answers, the same rows written and the same API responses, and every lookup that filters sends its condition to the database on SQLite and Postgres
```

#### Amendment

None.

## Scope

```text
OptionalFeature, AppSetting, BlackoutPeriod, RecurringBlackoutRule, OAuthCredential, LicenseInformation and the generic Feature uses; their callers, ports, EF adapters, registrations and tests that name the old repositories
```

```text
UserProfile, ApiKeyPermission, RefreshLog and TerminologyEntry (feature B, after Epic 6474 pushes those files)
```

```text
Team, Portfolio and connection repositories (S05c, S05e); role interfaces that inherit IRepository<T> (S05g); changing GetByPredicate or Exists themselves (S05b)
```

```text
Any behaviour change, including compare-and-set for app settings
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Optional features are read and written through named ports, and a rule refuses new IRepository<OptionalFeature> callers
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
App settings are read and written through a named store, and a rule refuses new IRepository<AppSetting> callers
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S3

```text
Blackout periods and recurring blackout rules are read and written through named stores, and a rule refuses new callers of their generic repositories
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S4

```text
OAuth credentials are read and written through named ports, and the three generic Feature callers use IFeatureRepository
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.

### S5

```text
The licence is read and written through a named store, and a rule refuses new IRepository<LicenseInformation> callers
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.
