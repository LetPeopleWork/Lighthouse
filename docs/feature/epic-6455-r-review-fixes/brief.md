# Product brief: epic\-6455\-r\-review\-fixes

## Request

```text
Three fixes from maintainer review of Epic 6455 feature B: R3 level-aware unit forms, R1 empty portfolio work item types after upgrade, R2 levels table add-on-top only
```

## Work

M

```text
Deeper hierarchies behave correctly on every level
```

### Rework

None.

## Promises

### P1

Outcome

```text
A unit created or edited on any upper level reads that level's mapped Work Item types, words and board mapping, never the level right above the Teams
```

#### Amendment

None.

### P2

Outcome

```text
After the upgrade an upper unit keeps the Work Item types it read before, and the box listing configuration issues is named Configuration issues
```

#### Amendment

None.

### P3

Outcome

```text
A new level is added only on top, from one button above the Levels table, which lists the top level first and the Teams level last
```

#### Amendment

None.

## Scope

```text
R3, R1, R2 of the maintainer review of Epic 6455 feature B
```

```text
Feature B slices S4 and S5; push, ADO states
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Create form on level 3 offers level 3 types
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.

### S2

```text
Upgrade keeps portfolio types; box renamed
```

#### Promises

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
Add level only on top via one button, top first
```

#### Promises

P3

#### Depends on

None.

#### Slice work

None.
