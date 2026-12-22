# Product brief: story\-6925\-write\-back\-on\-mapping

## Request

```text
Story #6925 (Epic 6349 S3): write-back lives on Connection mapping. Write-back mappings are edited under the Team level and the level right above it, after their Level defaults, and no longer on the connection page; a unit on level 3 or higher writes nothing back. Authority: docs/feature/epic-6349-shared-settings/feature-delta.md (M25, M32, M34, M40, M43) and design/design.md section 4.
```

## Work

S

```text
An admin sets what is written back next to the level it is written for
```

### Rework

None.

## Promises

### P1

Outcome

```text
A System Admin edits write-back mappings on Connection mapping under the level they are written for, the Team level and the level right above it; levels 3 and higher show no write-back block, and the connection page no longer shows write-back.
```

#### Amendment

None.

### P2

Outcome

```text
For the units of those two levels, what is written back after the move is exactly what is written today, and saving the connection page changes no write-back mapping.
```

#### Amendment

None.

### P3

Outcome

```text
Without Premium the block shows the existing Premium notice and offers no way to add or change a mapping, but a mapping that is still there can be deleted; an OAuth connection without write consent shows the existing consent alert under the level.
```

#### Amendment

```text
Maintainer, decision M64 of 2026-12-22
```

```text
Mappings left over from a Premium time could otherwise never be removed, and a field they use could never be deleted
```

### P4

Outcome

```text
The block stays editable while a background refresh runs, and a save then applies from the next write-back; a save made on an outdated copy is refused and loses nothing typed.
```

#### Amendment

```text
Benjamin Huser-Berta (maintainer), 2026-12-22
```

```text
no lock
```

### P5

Outcome

```text
While the mappings are on their way the block shows a lone spinner; when they cannot be loaded it says so and offers Try again, and never looks like an empty list.
```

#### Amendment

None.

### P6

Outcome

```text
A unit on level 3 or higher writes nothing back to the tracker.
```

#### Amendment

None.

## Scope

None.

```text
Write-back per level on level 3 and higher (follow-up Epic #6927); the secret rule (Story #6926); a line about higher levels under the level-2 block (M32).
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
On Connection mapping an admin edits write-back under the Team level and the level right above it, and the connection page no longer shows write-back; what those levels write back is unchanged.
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
Write-back sits beside the level it writes for
```

##### Rework

None.

### S2

```text
A refresh or forecast of a unit on level 3 or higher writes nothing back to the tracker, while a unit on the level right above the Teams still does.
```

#### Promises

P6

#### Depends on

S1

#### Slice work

S

```text
Upper levels never overwrite a tracker field
```

##### Rework

None.
