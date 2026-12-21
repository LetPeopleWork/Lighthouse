# Product brief: story\-6540\-connection\-read\-only

## Request

```text
ADO Story #6540: Reading one connection no longer writes. GET on a single connection (WorkTrackingSystemConnectionController) also registers predefined additional fields that have drifted, so a read changes stored data. Move that write out of the read, to where a connection is saved or refreshed, so the GET only reads. Behaviour-free for callers: the fields a System Admin sees stay the same.
```

## Work

M

```text
A System Admin reading a connection never changes stored data, and sees exactly the same fields as before
```

### Rework

None.

## Promises

### P1

Outcome

```text
Reading one connection (GET) stores nothing: no row is added or changed by the read
```

#### Amendment

None.

### P2

Scenario

```text
Predefined fields shown stay the same
```

```text
a Jira connection whose predefined Flagged field is missing or carries a drifted Reference
```

```text
the System Admin reads the connection, after it was created, saved or refreshed
```

```text
the connection shows its predefined Flagged field once, with a stable id and the Reference the connector resolves
```

#### Amendment

None.

## Scope

```text
Move the predefined-field write out of GET; reconcile it where a connection is created, saved or refreshed
```

```text
Frontend, DTO shapes, routes and the Bug 6534 System Admin guard: unchanged
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A connection read leaves stored data untouched while the predefined fields it shows stay the same
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.
