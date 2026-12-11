# Product brief: story\-6786\-s08\-f5\-connection\-rules

## Request

```text
Story 6786 S08-F5: the write-back mapping rule moves onto the connection, and the connection-in-use rule becomes a named policy (design/design.md)
```

## Work

S

```text
Each connection rule has one small home that is tested alone and survives the Epics that rework the connection
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build find the rule that a write-back mapping is complete and unique on the connection itself: creating and updating a connection both ask it, and the old helper is gone.
```

#### Amendment

None.

### P2

Outcome

```text
The Lighthouse maintainer and the CI build find the rule that a connection a Team or Portfolio uses cannot be deleted in one named policy of Tracker integration, and deleting a connection asks it.
```

#### Amendment

None.

### P3

Outcome

```text
Everything a user or client sees stays: the status, the text and the order of every refusal when creating, updating or deleting a connection; no route, DTO or schema change.
```

#### Amendment

None.

## Scope

```text
The write-back mapping rule and the connection-in-use rule, as cut in design/design.md section 4.
```

```text
The race between deleting a connection and putting a unit on it (only ADR-291's sentence about it is corrected); a stricter check that a field belongs to the connection; encapsulating the mapping list; any frontend change.
```

## Decisions

```text
Maintainer 2026-12-10: correct ADR-291's sentence about the delete race; no Bug. Rigor standard.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A connection answers itself whether its write-back mappings are complete and unique
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
One policy answers whether a connection in use may be deleted
```

#### Promises

P2

P3

#### Depends on

None.

#### Slice work

None.
