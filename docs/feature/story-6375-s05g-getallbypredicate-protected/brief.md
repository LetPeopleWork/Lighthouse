# Product brief: story\-6375\-s05g\-getallbypredicate\-protected

## Request

```text
Story #6375 S05g feature A: the 17 production files that still ask a repository for a condition (GetAllByPredicate, GetByPredicate, Exists(Expression)) read through named members instead, and the three condition members become protected on RepositoryBase<T>, per the DESIGN record docs/feature/story-6375-s05g-getallbypredicate-protected/feature-delta.md.
```

## Work

L

```text
No caller outside a repository can ask the database for an ad-hoc condition; every read is a named, intention-revealing member, so a query can change behind one repository and the generic interface can later become an adapter detail.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Outside the repository classes, no production type calls GetAllByPredicate, GetByPredicate or Exists(Expression) on a repository or a role port; it calls a named member whose public signature takes and returns no IQueryable, Expression or Func.
```

#### Amendment

None.

### P2

Outcome

```text
The three condition members are protected on RepositoryBase<T> and IRepository<T> declares none of them, so calling one outside a repository does not compile.
```

#### Amendment

None.

### P3

Outcome

```text
Every caller gets the same answers as before: same rows, order, loaded includes, single-or-none semantics where a single read was used, existence checks stay in the database, and the work stays in the database where the condition kept it there.
```

#### Amendment

None.

## Scope

```text
The 17 production files that call a condition member, the role ports and repository classes that gain named reads, UnitReader, IRepository<T>, RepositoryBase<T>, Program.cs registrations, the S05a repository-leak ratchet list and source scan, and the tests the compile re-wires, as listed in the DESIGN record
```

```text
Role ports stop extending IRepository<T> and IRepository<T> becomes internal (S05g feature B, story-6375-s05g-b-roles-without-irepository)
```

```text
Any schema, migration, route, response, copy or UI change
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The Work Items module (work item service and the two blocked-transition handlers) reads its work items, features and transitions through named repository members; the shared IL call rule and its fixtures exist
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
Refinement, write-back, connection health and the feature, team metrics and portfolio metrics controllers read through named repository members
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
Flow metrics (blocked count series, over-time fill target and the snapshot recording and writing types) reads snapshots, work items and features through named members, with the between-two-days series ordered in the database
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
The two demo backfill handlers read through named members, and each existence read stays an Any in the database
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S5

```text
The condition members are protected on RepositoryBase<T>, IRepository<T> declares none, the unit reader reads teams and portfolios by name, and the S05a source scan retires
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
