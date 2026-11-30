# Product brief: story\-6735\-s05h\-b\-small\-table\-ports

## Request

```text
S05h #6735 feature B, first part: callers of the refresh log (RefreshLogService), the user profiles and the API-key permissions (ApiKeyService, ApiKeyOwnerReconciliationSeeder) stop injecting IRepository<X> and depend on named, role-specific ports; behaviour unchanged. The terminology store (B2) is a later feature, after Epic 6474 feature C.
```

## Work

M

```text
Two more small tables reach their callers only through named ports, each guarded by a rule that refuses a new generic-repository caller, so the ratchet towards a protected GetAllByPredicate moves on without waiting for 6474
```

### Rework

None.

## Promises

### P1

Outcome

```text
The refresh-log caller (RefreshLogService), the user-profile callers (ApiKeyService, ApiKeyOwnerReconciliationSeeder) and the API-key-permission caller (ApiKeyService) each depend on a named, role-specific port with only the members they use, and a rule refuses any new production dependency on IRepository<X> for these tables outside the composition root and the persistence adapters
```

#### Amendment

None.

### P2

Outcome

```text
Behaviour is unchanged: the same answers, the same rows written, the same refresh-log order and the same API responses, and every lookup that filters sends its condition to the database on SQLite and Postgres
```

#### Amendment

None.

### P3

Outcome

```text
No user sees any change: no screen, no API route or DTO, and no usage-data event is added or changed
```

#### Amendment

None.

## Scope

```text
RefreshLog, UserProfile and ApiKeyPermission; their callers RefreshLogService, ApiKeyService and ApiKeyOwnerReconciliationSeeder, the ports, EF adapters, registrations, the rule that refuses new generic-repository callers, and the tests that name the old repositories
```

```text
The terminology store (design slice B2, TerminologyService): it waits for Epic 6474 feature C and becomes its own later feature
```

```text
Everything feature A already moved (optional features, app settings, blackout periods, recurring blackout rules, OAuth credentials, the licence, the generic Feature uses)
```

```text
Team, Portfolio and connection repositories (S05c, S05e), role interfaces that inherit IRepository<T> (S05g), changing GetByPredicate or Exists themselves (S05b)
```

```text
Any behaviour change, any UI, API route or DTO change, and any usage-data event (usage data: N/A because the work is behaviour-free)
```

## Decisions

```text
Two slices only, by maintainer decision on 2026-11-30: S1 is the design's B1 (refresh log, Work items context), S2 is the design's B3 (user-profile reader and API-key-permission store, Access context)
```

#### Status

Confirmed


```text
Ports are named after what the caller does; a port that only reads is a Reader, one that also writes is a Store. Reads stay tracked and run in the database
```

#### Status

Confirmed


```text
Context map: Work items (RefreshLog) and Access (UserProfile, ApiKeyPermission); no new term, concept, edge or domain event; no UI surface; ADR-270 unchanged, ARCHITECTURE.md section 4 and 8 change at finalize
```

#### Status

Confirmed


```text
DEVOPS: no material platform risk; usage-data event N/A because behaviour-free; rollback is a revert of the slice commits
```

#### Status

Confirmed


## Journey

```text
The maintainer reads a caller of the refresh log, user profiles or API-key permissions and sees a named port with only the members it uses
```

```text
not supplied
```

```text
A developer adds a new IRepository<X> caller for one of these tables and the architecture rule refuses it, naming the port to use
```

```text
not supplied
```

## Slices

### S1

```text
The refresh log is read and written through a named store, RefreshLogService no longer injects IRepository<RefreshLog>, history keeps its order (ExecutedAt descending, then Id descending) on both providers, and a rule refuses new IRepository<RefreshLog> callers
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

S

```text
Refresh-log callers reach the table only through a named port, and the ratchet shrinks by one
```

##### Rework

None.

### S2

```text
User profiles are read and API-key permissions are read and written through named ports, ApiKeyService and ApiKeyOwnerReconciliationSeeder no longer inject IRepository<UserProfile> or IRepository<ApiKeyPermission>, creating a key with its permissions stays all-or-nothing, and the ratchet list is empty
```

#### Promises

P1

P2

P3

#### Depends on

S1

#### Slice work

M

```text
Access callers reach their tables only through named ports and the ratchet reaches empty
```

##### Rework

None.
