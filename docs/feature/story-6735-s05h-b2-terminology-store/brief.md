# Product brief: story\-6735\-s05h\-b2\-terminology\-store

## Request

```text
S05h #6735 feature B2: the callers of the terminology table (TerminologyService, and LevelTerminologyRows, which Epic 6474 feature C added) stop injecting IRepository<TerminologyEntry> and depend on a named, role-specific port with only the members they use; behaviour unchanged. One slice. Design row B2 of docs/feature/story-6735-s05h-small-table-ports/feature-delta.md, re-checked against Epic 6474 feature C.
```

## Work

S

```text
The terminology table reaches its callers only through a named port, guarded by a rule that refuses a new generic-repository caller, which empties the last small table of Story 6735
```

### Rework

None.

## Promises

### P1

Outcome

```text
P1: The terminology callers (TerminologyService and LevelTerminologyRows) each depend on a named, role-specific port with only the members they use. A rule refuses any new production dependency on the generic repository of TerminologyEntry outside the composition root and the persistence adapters.
```

#### Amendment

None.

### P2

Outcome

```text
P2: Behaviour is unchanged: the same terminology answers in the same order (Id), the same rows are written, the level rows stay in step with a level write, and every lookup that filters sends its condition to the database on SQLite and Postgres.
```

#### Amendment

None.

### P3

Outcome

```text
P3: No user sees any change: no screen, API route, DTO or usage-data event is added or changed.
```

#### Amendment

None.

## Scope

```text
The TerminologyEntry table, its two callers (TerminologyService and LevelTerminologyRows, added by Epic 6474 feature C), the named port, its EF adapter in Organisation set-up, its registration, the rule that refuses a new generic-repository caller, and the tests that name the old repository.
```

```text
Any change to Terminology words, the terminology API or the terminology UI.
```

```text
The other small tables, which features A and B of Story 6735 already moved.
```

```text
The generic GetAllByPredicate protection, which is later work in Epic 6507.
```

## Decisions

```text
One slice only: B2 is the only part of Story 6735 that remains. DISCUSS was settled at Story level (maintainer decisions of 2026-11-29 and 2026-11-30).
```

#### Status

Confirmed


```text
Ports are named after what the caller does: a port that only reads is a Reader, one that also writes is a Store.
```

#### Status

Confirmed


```text
Reads stay tracked and run in the database.
```

#### Status

Confirmed


```text
LevelTerminologyRows is in scope because it is a second caller of the same table.
```

#### Status

Confirmed


## Journey

```text
The maintainer opens the terminology callers and sees each one depend on a named port with only the members it uses; a new production use of the generic repository for this table is refused by a rule.
```

```text
not supplied
```

```text
A user works with terminology and levels exactly as before; nothing on screen, in the API or in usage data differs.
```

```text
not supplied
```

## Slices

### S1

```text
The terminology table is reached by TerminologyService and LevelTerminologyRows only through a named, role-specific port, a rule refuses a new generic-repository caller, and terminology answers, writes, level-row sync and database-side filtering on SQLite and Postgres are unchanged, with no change visible to any user.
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
The terminology table reaches its callers only through a named port, guarded by a rule that refuses a new generic-repository caller, which empties the last small table of Story 6735
```

##### Rework

None.
