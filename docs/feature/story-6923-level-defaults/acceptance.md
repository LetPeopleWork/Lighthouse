# Acceptance brief: story\-6923\-level\-defaults

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every unit shows and fetches exactly the same values and items as before; a unit that follows its level's defaults shows the level's shared value, and each connection keeps one set of defaults per level.
```

```text
The oracle sees stored rows and values, not what a user sees on unit pages or in fetched items across several levels and connections.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
An admin edits a level's shared defaults on Connection mapping: all invalid fields are reported together in one refusal, and a stale edit is refused while the current saved value stays visible and unchanged.
```

```text
The oracle does not see whether the admin gets every error at once or sees the current value after a conflict.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
After a level default change that moves what a unit fetches, the admin is offered a refetch for exactly the affected units, and a field in use by a level default cannot be removed from the connection (the admin is told why).
```

```text
The oracle does not see which units are offered or whether removal is blocked in the real UI.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
The connection page no longer shows a defaults box, and unit settings tabs read 'Level default: ...' and never 'Connection default'.
```

```text
The oracle does not see all visible screens and wording in the running app, including units at every level.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
