# Acceptance brief: story\-6870\-c\-access\-tokens\-and\-start

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
architecture-rules prints every rule as passed, including the rule that fails when code outside a table owner writes that table, so embed session tokens and the everyone-signed-in setting are written only by Access. Observed with: architecture-rules.
```

```text
The rules see only the write paths they name. A write through raw SQL, reflection or an unmatched path passes unseen. The command prints pass or fail, not which writes exist.
```

yes

no

None.

#### E2

##### Promises

P2

```text
An embed session token that was redeemed, revoked or has expired is refused, and of several attempts on one token only one succeeds. Observed with: backend-tests <embed-session fragment>.
```

```text
The printed results show only the cases the suite contains. Cases it does not contain, and attempts across a real backend restart, are not seen.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A start with no stored everyone-signed-in setting stores it as off, and a later start never changes a stored one. Observed with: backend-tests <everyone-signed-in fragment>.
```

```text
Only the starts the suite contains are seen. A store that already holds a value from before this change, and a real restart against stored data, are not seen.
```

yes

no

None.

#### E4

##### Promises

P3

```text
The seeders run at start-up in the recorded order. Observed with: backend-tests <seeder-order fragment> or architecture-rules, whichever prints the order.
```

```text
Only the order the printed result names is seen. A seeder that runs outside that record, or in another order under another configuration, is not seen.
```

yes

no

None.

#### E5

##### Promises

P3

```text
The database model is unchanged and no migration file was added or changed since the base revision. Observed with: ef-model-unchanged <base-revision>.
```

```text
The command compares the model and the migration file list only. It does not read stored data, so rows read back from an older database, or values rewritten in place under an unchanged model, are not seen.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
