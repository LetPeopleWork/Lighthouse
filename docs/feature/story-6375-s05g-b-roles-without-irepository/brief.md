# Product brief: story\-6375\-s05g\-b\-roles\-without\-irepository

## Request

```text
Story #6375 S05g feature B: the role ports stop extending IRepository<T> and declare only the members their production consumers use; the generic users (UpdateServiceBase and its three updaters, LicenseGuardAttribute, ApiHelpers) move onto IUnitReader; IRepository<T> becomes internal, reachable only by the composition root, the repository classes and the persistence adapters; per the DESIGN record docs/feature/story-6375-s05g-getallbypredicate-protected/feature-delta.md (feature B, decisions D-4, D-5, D-8, D-9, D-11).
```

## Work

L

```text
A read-only caller cannot write and no caller can remove what it never removes: each role port names exactly what its consumers use, and the generic repository interface is a persistence detail no code outside the persistence layer can depend on.
```

### Rework

None.

## Promises

### P1

Outcome

```text
No role port is assignable to any IRepository<T>, directly, through another interface or through several bases; each declares only the members its production consumers call, by the same signature.
```

#### Amendment

None.

### P2

Outcome

```text
IRepository<T> is internal: outside the composition root, the repository classes and the persistence adapters no production type references it, and no public type has a public member whose signature names it.
```

#### Amendment

None.

### P3

Outcome

```text
Every consumer keeps its behaviour: the updaters update the same units, the licence guard counts the same teams and portfolios (in the database), and the role ports still take and return no IQueryable, Expression or Func.
```

#### Amendment

None.

## Scope

```text
The 14 role ports in Services/Interfaces/Repositories and Modules/FlowMetrics, IRepository<T>, UpdateServiceBase and its three updaters, LicenseGuardAttribute, IUnitReader and UnitReader, UnitStore, ConnectionReader, ConnectionStore, ApiHelpers, Program.cs and module registrations, the csproj InternalsVisibleTo line, the architecture boundary lists, and the tests the compile re-wires, as listed in the DESIGN record
```

```text
The condition members (feature A, already delivered); controllers depending on role ports (ApiTypesThatDependOnARepository stays); a Forecasting-owned portfolio read port (follow-up improvement item)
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
The four Flow metrics snapshot ports no longer inherit the generic repository interface and declare what they use; the shared role-port rule and its fixtures exist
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
The Work Items family of ports (work items, the two state-transition and the two blocked-transition ports) declares only what its consumers use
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
The Feature and Portfolio ports declare only what their consumers use; the four Forecasting readers of the portfolio port are unchanged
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
The Delivery, delivery-metric-snapshot and API-key ports declare only what their consumers use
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
IRepository<T> is internal; the updaters and the licence guard read through the unit reader, the persistence adapters are the only holders outside the repositories, and the assembly-wide guard is the end state
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
