# Product brief: story\-6757\-find\-api\-keys\-by\-id

## Request

```text
Find API keys by key ID instead of hashing against every stored key. Today a request with X-Api-Key is checked against every stored key, with a PBKDF2 hash (100,000 iterations) per key. A wrong key always costs all keys. Anyone can send wrong keys without signing in, so this is a cheap denial-of-service lever, and every valid MCP/CLI call also pays for it. New key format with a public ID part (for example lh_<id>_<secret>). Look up the one key by ID, then compare one hash. The secret part is long and random, so one fast hash (SHA-256) is enough. Existing keys keep working through the old path. The API-key list marks them as old format and asks to regenerate them. Docs: describe the key format.
```

## Work

M

```text
A wrong API key costs Lighthouse almost nothing, and a valid one is checked at once
```

### Rework

None.

## Promises

### P1

Outcome

```text
A new API key has the form lh_<id>_<secret> and signs its owner in with one lookup and one fast hash, however many keys are stored
```

#### Amendment

None.

### P2

Scenario

```text
A wrong key in the new form is cheap
```

```text
any number of stored API keys
```

```text
a request sends a key in the new form with an unknown ID, a wrong secret or a broken form
```

```text
it is refused without any slow hash, and the answer does not tell which of these was wrong
```

#### Amendment

None.

### P3

Outcome

```text
The API key list has a Key column after Name that shows how each new key starts (lh_ab12cd34...); a key in the old form shows a dash, and the secret is never shown again
```

#### Amendment

None.

### P4

Outcome

```text
An existing key keeps working unchanged, and after its first successful use it is checked with one lookup and one fast hash
```

#### Amendment

None.

### P5

Scenario

```text
Two first uses at the same moment
```

```text
an old key that has not been used since the upgrade
```

```text
two requests send it at the same moment
```

```text
both are signed in, and the key is checked fast from then on
```

#### Amendment

None.

### P6

Scenario

```text
Too many slow checks
```

```text
at least one old key that has not been used since the upgrade
```

```text
more keys in the old form that need the slow check arrive within a minute than the limit allows
```

```text
the requests beyond the limit are answered with too many attempts and cost no slow hash
```

#### Amendment

None.

### P7

Scenario

```text
The limit never touches the other keys
```

```text
the limit on slow checks is used up
```

```text
a request sends a valid key in the new form or an old key that was already used after the upgrade
```

```text
it is signed in as usual
```

#### Amendment

None.

### P8

Outcome

```text
The documentation describes the form of a key, the Key column, what happens to existing keys, and the limit
```

#### Amendment

None.

## Scope

```text
The form of new keys, finding a key by its ID, the switch of old keys on first use, the limit on slow checks, the Key column, the documentation
```

```text
An end date for old keys
```

```text
Rotating a key in place, and an expiry date for keys
```

```text
A limit on wrong keys in the new form
```

## Decisions

```text
The list does not mark old keys and does not ask to regenerate them; only the documentation explains them. This replaces that sentence of the Story.
```

#### Status

Confirmed


```text
Old keys stay valid without an end date; slow checks of old-form keys are limited to a small number per minute.
```

#### Status

Confirmed


```text
The start of a key is shown in its own Key column after Name; an old key shows a dash.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A new key has the form lh_<id>_<secret>, signs in through its ID, and is recognisable in the Key column of the list
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.

### S2

```text
An existing key keeps working and is checked fast after its first use
```

#### Promises

P4

P5

#### Depends on

S1

#### Slice work

None.

### S3

```text
Wrong keys in the old form are limited to a few slow checks per minute, and the documentation describes keys, the switch and the limit
```

#### Promises

P6

P7

P8

#### Depends on

S2

#### Slice work

None.
