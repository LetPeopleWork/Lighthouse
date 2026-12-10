# Product brief: story\-6787\-access\-aggregates

## Request

```text
Story 6787 S08-F6: the Access rules get a home of their own (role in scope, the last System Admin, the first System Admin, duplicate group rules, and what a user's or a key's rows allow), and removing a user asks the last-System-Admin rule too
```

## Work

M

```text
Each Access rule is one small type without a database that is tested alone, and the last System Admin cannot be removed by removing the user
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build can rely on one small type without a database, RoleInScope, answering every question of which role fits which scope for a Team member, a Portfolio member, a group rule and an API key entry. The four copies of that rule go. Every answer keeps its code and text, for example 400 "Role is invalid for team scope." and 400 "Role is invalid for the provided scope.". Two behaviours stay on purpose: Viewer on all units is still refused for an API key and a member, and an API key entry for System Admin with a unit number is still accepted and stored as sent.
```

#### Amendment

None.

### P2

Outcome

```text
A System Admin cannot remove the last stored System Admin by removing the user: it is refused with 400 "Cannot remove the last System Admin.", as removing the role already is, and the access page keeps its text "Failed to remove user.". A person with two System Admin rows can be demoted instead of getting a 500. The last-System-Admin rule, the first-System-Admin claim rule and the duplicate group rule each live in one small type without a database (LastSystemAdminPolicy, BootstrapPolicy, GroupRuleUniquenessPolicy), tested alone, with the same texts as today.
```

#### Amendment

None.

### P3

Outcome

```text
The maintainer and the CI build can rely on what one user's or one API key's rows allow living in one small type each, without a database (UserWithPermissions, ApiKeyWithPermissions), tested alone: give or take System Admin, set the one role on a unit, leave a unit, and an unnamed key refused. A key with no rows still carries its owner's full access, and a limited key never ends with no rows.
```

#### Amendment

None.

### P4

Outcome

```text
Apart from the two visible differences (removing the last stored System Admin user is refused; a person with two System Admin rows can be demoted), nothing a user or client sees changes: same routes, statuses, texts, tables and columns; no schema change and no migration; no rule or list is loosened; the existing RBAC tests stay unmodified; rows that already break a rule still load, list, grant nothing and can be removed.
```

#### Amendment

None.

## Scope

```text
The design's three slices: RoleInScope (role in scope), the policies (last System Admin, first System Admin, duplicate group rule), and the two aggregates (what a user's and an API key's rows allow); plus removing a user asking the same last-System-Admin rule.
```

```text
The race between two simultaneous removals or demotions of System Admins: ignored, no token on the admins' rows (maintainer decision).
```

```text
Any frontend change: the access page keeps its fixed text "Failed to remove user.".
```

```text
Splitting the RBAC administration service: its interface stays pinned member by member.
```

```text
A schema change, a migration or a model snapshot change.
```

```text
The reading of access (EffectiveAccess) and the listing of rows: they stay on the raw rows.
```

## Decisions

```text
Removing a user asks the same last-System-Admin rule inside this Story, with no separate Bug (maintainer, 2026-12-10; design.md maintainer decisions, M1).
```

#### Status

Confirmed


```text
The simultaneous case is ignored: no concurrency token on the System Admins' rows (maintainer, 2026-12-10).
```

#### Status

Confirmed


```text
The access page keeps its fixed text "Failed to remove user."; no frontend change (maintainer, 2026-12-10).
```

#### Status

Confirmed


```text
Rigor is thorough for all three slices (maintainer, 2026-12-10).
```

#### Status

Confirmed


```text
Kept on purpose, each pinned by a new test first: an API key entry for System Admin with a unit number is still accepted and stored as sent; Viewer on all units is still refused for a key (design.md section 3).
```

#### Status

Confirmed


```text
All units is a third scope in RoleInScope: group rules take all three scopes, members one unit, keys the organisation or one unit (design.md section 3).
```

#### Status

Confirmed


```text
The two aggregates are built from loaded rows and are not EF entities; no navigation is added, so no schema or snapshot change (design.md section 3, EF table; ADR-291 Access rows).
```

#### Status

Confirmed


```text
Rows that already break a rule still load, list, grant nothing and can be removed; RoleInScope is built only when something is written (design.md section 3).
```

#### Status

Confirmed


## Journey

```text
A System Admin removes the only stored System Admin user on Settings, Access, Users; the call is refused with "Cannot remove the last System Admin." and the page shows "Failed to remove user."
```

```text
not supplied
```

```text
The maintainer changes an Access rule in one small type and its test runs alone, without a database or a host
```

```text
not supplied
```

## Slices

### S1

```text
A table over every role, scope and unit number, per caller (Team member, Portfolio member, group rule, API key entry), shows the literal answers of today: Viewer on all units refused for a key and a member, the numbered System Admin key accepted, 403 before 400 on key entries, all texts unchanged. The type RoleInScope exists on the Access Domain list, and neither the RBAC service nor the API key controller decides it itself.
```

#### Promises

P1

P4

#### Depends on

None.

#### Slice work

M

```text
Role in scope has one home
```

##### Rework

None.

### S2

```text
Each policy alone: 0, 1 and 2 admins; emergency admin configured or not; equal, twin and own-role group rule. At the service port the exact texts are returned, removing the user who is the last stored System Admin answers 400 "Cannot remove the last System Admin.", and a person with two System Admin rows can be demoted instead of answering 500.
```

#### Promises

P2

P4

#### Depends on

S1

#### Slice work

M

```text
Last, first and duplicate rules each have one home; the last System Admin user cannot be removed
```

##### Rework

None.

### S3

```text
Which rows come and go for give System Admin, demote, change a unit role, leave a unit and an unnamed key; the check fails if a limited key can end with no rows; a key with no rows still carries its owner's full access.
```

#### Promises

P3

P4

#### Depends on

S2

#### Slice work

M

```text
What a user's and a key's rows allow has one home
```

##### Rework

None.
