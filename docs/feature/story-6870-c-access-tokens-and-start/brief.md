# Product brief: story\-6870\-c\-access\-tokens\-and\-start

## Request

```text
Story 6870, feature C: the embed session token repository and the seeder of the everyone-signed-in setting move into Access. Behaviour-free: single use of a token, stored data and the start-up order of the seeders stay the same.
```

## Work

M

```text
Access keeps its embed tokens and its start-up setting in its own code, so only the four writers that stay on purpose remain outside a module
```

### Rework

None.

## Promises

### P1

Outcome

```text
Access writes embed session tokens and the everyone-signed-in setting from its own code, and only the four writers that stay on purpose are left outside a module
```

#### Amendment

None.

### P2

Outcome

```text
An embed session token can still be redeemed once only, and the everyone-signed-in setting is still stored as off on a first start and never overwritten
```

#### Amendment

None.

### P3

Outcome

```text
The seeders run in the same order at start-up, and the stored data keeps its shape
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
Embed session tokens and the everyone-signed-in setting behave as before, and the list of writers outside a module holds only the four that stay on purpose
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
