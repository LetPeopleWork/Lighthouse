# Product brief: story\-6923\-level\-defaults

## Request

```text
Epic 6349 Story S1 (ADO #6923): Shared defaults live on Connection mapping, by level. Authorities: docs/feature/epic-6349-shared-settings/feature-delta.md (M1-M44), design/design.md S1, adr-299, models/level_default_rekey.qnt
```

## Work

L

```text
An admin sets the shared defaults once per connection and level on Connection mapping; units follow their level's default; the upgrade changes no unit's effective value
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every connection holds its shared defaults per level (one row per connection and level); a unit that follows reads its level's default, and after the upgrade no unit's effective value or fetch changes.
```

#### Amendment

None.

### P2

Outcome

```text
An admin edits a level's shared defaults on Connection mapping; every refusal is reported at once, a stale edit is refused with the current value kept, the units whose fetch moved are offered a refetch, and a field a level default uses cannot be removed from the connection.
```

#### Amendment

None.

### P3

Outcome

```text
The defaults box is gone from the connection page, and unit settings tabs say 'Level default: ...' (never 'Connection default').
```

#### Amendment

None.

## Scope

```text
S1 of Epic 6349 per design.md section 2 and maintainer decisions M1-M44
```

```text
Additional fields, write-back, credential re-entry, wizard step (Stories S2-S5 of the Epic)
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Walking skeleton: new per-connection-per-level defaults table, start-up seeder re-keying today's defaults, units read their level's default; nothing visible changes
```

#### Promises

P1

#### Depends on

None.

#### Slice work

L

```text
Defaults held per level
```

##### Rework

None.

### S2

```text
An admin edits a level's defaults on Connection mapping with every refusal, the refetch question and the field-in-use check; usage event 25 moves to this save
```

#### Promises

P2

#### Depends on

S1

#### Slice work

L

```text
Admin edits level defaults
```

##### Rework

None.

### S3

```text
The defaults box leaves the connection page and unit Settings tabs say 'Level default: ...'
```

#### Promises

P3

#### Depends on

S2

#### Slice work

M

```text
One place, consistent wording
```

##### Rework

None.
