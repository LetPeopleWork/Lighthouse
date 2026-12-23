# Product brief: bug\-6951\-emergency\-admin\-key\-limits

## Request

```text
An API key can be limited to certain units and roles. If the person who created the key is listed as an emergency System Admin in the server configuration, the limits are ignored: the key has full System Admin rights. Expected: the limits of a key always apply. The emergency admin's own sign-in keeps full rights.
```

## Work

S

```text
The limits of an API key always apply, also when its owner is a configured Emergency Admin
```

### Rework

None.

## Promises

### P1

Outcome

```text
A limited API key whose owner is a configured Emergency Admin has the rights its limits name and no others
```

#### Amendment

None.

### P2

Outcome

```text
The Emergency Admin's own sign-in, and a key of theirs without limits or with a System limit, keep full System Admin rights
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
A limited API key of an Emergency Admin may do only what its limits name; the Emergency Admin's own sign-in and an unlimited key keep full rights
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.
