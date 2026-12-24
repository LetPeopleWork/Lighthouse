# Product brief: story\-6870\-b\-notes\-and\-connections

## Request

```text
Story 6870, feature B: Promises writes delivery notes from its own code, a connection merges its own settings, and Tracker integration builds the demo connection. Behaviour-free: routes, answers, stored data and the order of checks stay the same.
```

## Work

M

```text
Promises writes the notes of a Delivery and Tracker integration writes its connections, so six writers outside a module remain
```

### Rework

None.

## Promises

### P1

Outcome

```text
Promises adds, edits and deletes the notes of a Delivery from its own code, and no API type holds the database context
```

#### Amendment

None.

### P2

Outcome

```text
Routes, answers, stored data and the order of checks stay the same
```

#### Amendment

None.

### P3

Outcome

```text
A connection merges the settings a save sends into its own, and a stored secret is neither lost nor blanked
```

#### Amendment

None.

### P4

Outcome

```text
Tracker integration builds the demo connection, with the same settings as before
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
Notes of a Delivery are added, edited and deleted as before, and a refused call creates no user profile
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
Saving a connection merges its settings as before, a secret the list leaves out stays stored, and the demo connection has the same settings
```

#### Promises

P3

P4

P2

#### Depends on

None.

#### Slice work

None.
