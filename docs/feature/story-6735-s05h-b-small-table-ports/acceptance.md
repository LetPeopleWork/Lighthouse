# Acceptance brief: story\-6735\-s05h\-b\-small\-table\-ports

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
The project architecture check passes on the current tree and reports a failure when a new production class depends on the table repository for these tables outside the composition root and persistence adapters.
```

```text
A public run shows only the rule verdict on the tree it is given. It cannot show which port members each caller uses, and it cannot prove that no unobserved violating dependency exists.
```

yes

no

None.

#### E2

##### Promises

P1

```text
The refresh-log, user-profile and API-key-permission flows each work through a role-specific port with only the members that flow uses.
```

```text
A user sees behaviour, not port shape. Member scoping is only visible in source, which the examiner does not read, so no public observation can show it.
```

no

no

None.

#### E3

##### Promises

P2

```text
Calling the refresh-log, user-profile and API-key endpoints before and after the change gives identical responses, and the refresh-log lists entries in the same order.
```

```text
Only the sampled requests are observed. Rows written are seen only through responses, not through the stored data itself, and unsampled inputs are not covered.
```

yes

no

None.

#### E4

##### Promises

P2

```text
A lookup that filters by a condition returns the same rows on SQLite and on Postgres, and the condition is applied by the database and not after loading all rows.
```

```text
A user sees the returned rows, not where the filter ran. Same answers also occur when the filter runs in memory, so the database-side claim needs a query capture that the public run does not provide.
```

yes

yes

```text
Query capture on SQLite and Postgres for the filtering lookups.
```

#### E5

##### Promises

P3

```text
The screens, API routes and response shapes a user sees are unchanged, and no new usage-data event appears after using these flows.
```

```text
Only the sampled screens, routes and events are captured. A usage-data event that is emitted on an unsampled path is not seen, and one sample cannot show machine-wide absence.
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
