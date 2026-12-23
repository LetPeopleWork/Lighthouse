# Acceptance brief: bug\-6955\-limited\-key\-lists\-and\-deletes

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
When a script signed in with a limited key asks for the key list, it gets the owner's keys that this key could itself have created (itself and equal or narrower ones), and no others: no key without limits, and no key with any scope that reaches another unit, gives more access, or is System Admin when this key is not.
```

```text
Sees only the scope combinations the scenarios set up: not every mix of scope types, levels and multi-scope keys, nor keys whose owner gained or lost rights after the key was created, nor the case with RBAC off; nor what else a list entry discloses.
```

yes

None.

None.

#### E2

##### Promises

P1

```text
A script signed in with a limited key can delete an owner's key that it could itself have created. Deleting any other key of the owner gets the same answer as deleting a key that does not exist, and that key stays and keeps working.
```

```text
Does not see timing or other side channels, every way of reaching a key besides list and delete, or whether the refusal holds for scope combinations the scenarios do not set up.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
A person signed in themselves, and a script signed in with a key without limits, still see every key of that owner in the list, with and without limits, and can delete any of them.
```

```text
Does not see the Settings screen in a real browser or the CLI and MCP clients, sign-in through a real identity provider, or the case with authentication or RBAC off.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
