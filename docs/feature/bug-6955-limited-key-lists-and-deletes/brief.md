# Product brief: bug\-6955\-limited\-key\-lists\-and\-deletes

## Request

```text
Bug 6955: a limited API key can list every API key of its owner and delete any of them, also a key with more rights than its own. Expected: the limits of a key also apply when it lists and deletes API keys.
```

## Work

S

```text
A limited API key lists and deletes only keys within its own rights
```

### Rework

None.

## Promises

### P1

Outcome

```text
A request signed in with a limited API key lists and deletes only those of its owner's keys that it could itself have created, and any other key answers as if it did not exist
```

#### Amendment

None.

### P2

Outcome

```text
A person's own sign-in and a key without limits still list and delete every key of the owner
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
A limited API key lists and deletes only those of its owner's keys that are within its own rights
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.
