# Acceptance brief: story\-6540\-connection\-read\-only

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Reading one connection with GET leaves the stored connection exactly as it was: the same fields and no new or changed record afterwards.
```

```text
Checks only the connection as the user reads it; does not see writes to other tables, logs or audit records caused by the read.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
After the connection is created, saved or refreshed, the System Admin sees the predefined Flagged field exactly once, not duplicated or missing.
```

```text
Covers the three named triggers only; does not cover a reload after an unrelated change or a connection whose field was edited outside Lighthouse.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
The predefined Flagged field shows the same stable id on every read and the Reference the connector resolves, including when the stored Reference had drifted.
```

```text
Cannot see the connector's resolution logic; observes only the displayed id and Reference, not whether the Jira field lookup itself is correct.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
