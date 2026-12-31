# Product brief: bug\-7035\-log\-level\-kept\-in\-the\-database

## Request

```text
Bug 7035: Error when switching Log Level. Switching the level from Info to Warning works, but the log shows 'Error when setting log level to Warning' because Lighthouse cannot write its settings file (Docker: access denied, Linux standalone: read-only file system).
```

## Work

S

```text
An admin changes the log level without an error on every kind of installation, and the choice is still there after a restart
```

### Rework

None.

## Promises

### P1

Outcome

```text
Changing the log level takes effect at once and writes no error, also when Lighthouse cannot write to its program folder
```

#### Amendment

None.

### P2

Outcome

```text
The chosen log level is still in force after a restart
```

#### Amendment

None.

### P3

Outcome

```text
On the first start without a saved level, Lighthouse takes over the level set in appsettings.json or the environment variable; after that the saved level decides
```

#### Amendment

None.

### P4

Outcome

```text
An instance with no level saved or configured runs at Warning
```

#### Amendment

None.

### P5

Outcome

```text
The start-up output, with the address Lighthouse listens on, appears whatever level is saved
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Changing the log level on an installation whose program folder is read-only writes no error, applies at once, and is still in force after a restart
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

None.
