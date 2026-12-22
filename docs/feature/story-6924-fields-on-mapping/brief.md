# Product brief: story\-6924\-fields\-on\-mapping

## Request

```text
Story #6924 (Epic 6349 S2): additional fields live on Connection mapping. They are added, edited and removed in one block at the top of a connection's Connection mapping tab, for every level, and no longer on the connection page. Nothing a unit reads changes. Authority: docs/feature/epic-6349-shared-settings/feature-delta.md (M25, M36, M39, M43) and design/design.md section 3.
```

## Work

S

```text
An admin sees the fields and the settings that read them on one page
```

### Rework

None.

## Promises

### P1

Outcome

```text
A System Admin adds, edits and removes a connection's additional fields in one block at the top of that connection's Connection mapping tab, above the levels, and the connection page no longer shows them.
```

#### Amendment

None.

### P2

Outcome

```text
Every additional field behaves as before: it is fetched for every unit on the connection, and saving the connection page changes no field.
```

#### Amendment

None.

### P3

Outcome

```text
A field in use by a level default, a unit or a write-back mapping cannot be removed; the refusal names where it is used and nothing is saved.
```

#### Amendment

None.

### P4

Outcome

```text
A change that changes what units fetch asks first whether to update now, save only or cancel; a save made on an outdated copy is refused and loses nothing typed.
```

#### Amendment

None.

### P5

Outcome

```text
While the fields are on their way the block shows a lone spinner; when they cannot be loaded it says so and offers Try again, and never looks like an empty list.
```

#### Amendment

None.

## Scope

None.

```text
Additional fields per level and any new field capability (follow-up Epic #6927); write-back (Story #6925); the secret rule (Story #6926).
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
On Connection mapping an admin adds, edits and removes additional fields at the top of the connection's tab, is asked before units update, and is told where a field is used when it cannot be removed; the connection page no longer shows the fields.
```

#### Promises

P1

P2

P3

P4

P5

#### Depends on

None.

#### Slice work

S

```text
Fields and the settings that read them on one page
```

##### Rework

None.
