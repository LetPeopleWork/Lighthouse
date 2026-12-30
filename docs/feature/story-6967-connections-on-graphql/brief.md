# Product brief: story\-6967\-connections\-on\-graphql

## Request

```text
Tracker connections move to GraphQL. Connections to the work tracking systems. Sign-in and OAuth callbacks stay plain HTTP. Also: connection health, the board wizards, additional fields and write-back mappings. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated.
```

## Work

L

```text
Tracker connections are read and changed over GraphQL by the app, and a refused deletion or a failed load is shown instead of hidden
```

### Rework

None.

## Promises

### P1

Outcome

```text
A System Admin sees the same connections as before, with who uses them, their sign-in state and unreadable secrets
```

#### Amendment

None.

### P2

Outcome

```text
Someone without the right gets "not allowed", whether or not the connection exists. A System Admin gets "not found" for a number that does not exist
```

#### Amendment

None.

### P3

Outcome

```text
A secret is never in an answer. An answer about a connection says only that one is stored, or that it cannot be read
```

#### Amendment

None.

### P4

Outcome

```text
Deleting a connection that a unit uses is refused, the dialog says why, and the connection stays
```

#### Amendment

None.

### P5

Outcome

```text
A connection can be created, checked and edited for every tracker, with the tracker's own words when the check fails
```

#### Amendment

None.

### P6

Outcome

```text
A new address asks for the secrets again and signs out, as today
```

#### Amendment

None.

### P7

Outcome

```text
An edit made on an outdated connection is refused and nothing of the other person's is lost. This holds for the connection, its additional fields and its write-back mappings
```

#### Amendment

None.

### P8

Outcome

```text
Additional fields and write-back mappings keep their rules: Premium, a field in use cannot be removed, a field the tracker does not know is named
```

#### Amendment

None.

### P9

Outcome

```text
The board picker offers the same boards and fills in the same settings. A tracker's refusal keeps its reason
```

#### Amendment

None.

### P10

Outcome

```text
The admin of a unit sees the connections to choose from, without options, sign-in or usage
```

#### Amendment

None.

### P11

Outcome

```text
Signing in at a tracker, signing out, and the health of the connections work as before
```

#### Amendment

None.

### P12

Outcome

```text
Both connection forms say when they could not load, and Retry asks again. A connection that does not exist is named as such
```

#### Amendment

None.

### P13

Outcome

```text
A check, a board list or a health test may take as long as the time limit of the connection allows, as today
```

#### Amendment

None.

### P14

Outcome

```text
The REST addresses answer as before and are marked deprecated
```

#### Amendment

None.

## Scope

None.

```text
Item types per level and level defaults, unit settings and creating units (#6966); the git connector and a hidden tracker (#6980); more methods to sign in; removing REST (#7007)
```

## Decisions

```text
K1: Nothing changes for the user, except K2 and K3 (Confirmed (G5 of the Epic))
```

#### Status

Confirmed


```text
K2: The refusal to delete a connection in use is shown, in the first slice. No separate bug fix on REST (Confirmed (maintainer, 2026-12-30))
```

#### Status

Confirmed


```text
K3: Screens that move show a could-not-load message with Retry where they hide a failed load today (Confirmed (maintainer, 2026-12-30))
```

#### Status

Confirmed


```text
K4: The mapping of item types to levels and the level defaults belong to #6966. Additional fields and write-back mappings belong here (Confirmed (maintainer, 2026-12-30, with the joint plan))
```

#### Status

Confirmed


```text
K5: Starting and ending the sign-in at a tracker move to GraphQL. The callback stays plain HTTP, because the provider's redirect goes there (Confirmed (maintainer, 2026-12-30). The Story says "Sign-in and OAuth callbacks stay plain HTTP"; it is read as signing in to Lighthouse, and the callbacks)
```

#### Status

Confirmed


```text
K6: One nwdes feature with five slices. Each can be released (Confirmed (maintainer, 2026-12-30))
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A System Admin sees the connections in Settings over GraphQL, and deleting one that is in use is refused with the reason in the dialog
```

#### Promises

P1

P2

P3

P4

#### Depends on

None.

#### Slice work

None.

### S2

```text
A System Admin creates, checks and edits a connection over GraphQL, and both forms say when they could not load
```

#### Promises

P5

P6

P7

P12

P13

#### Depends on

S1

#### Slice work

None.

### S3

```text
A System Admin edits additional fields and write-back mappings of a connection over GraphQL
```

#### Promises

P7

P8

#### Depends on

S1

#### Slice work

None.

### S4

```text
The board picker, and the places where a unit chooses its connection, read over GraphQL
```

#### Promises

P9

P10

#### Depends on

S1

#### Slice work

None.

### S5

```text
Signing in at a tracker, signing out and connection health work over GraphQL, and the REST addresses are marked deprecated
```

#### Promises

P11

P14

#### Depends on

S2

S3

S4

#### Slice work

None.
