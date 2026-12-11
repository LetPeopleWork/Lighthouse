# Product brief: story\-6788\-s08\-f7\-blackout\-rules

## Request

```text
Story 6788 S08-F7: the blackout period and the recurring blackout rule refuse invalid values themselves (design/design.md)
```

## Work

M

```text
A blackout calendar cannot hold an invalid range or recurrence, whoever builds it
```

### Rework

None.

## Promises

### P1

Outcome

```text
A blackout period whose start lies after its end is refused, on create and on update, with the same status and text as today
```

#### Amendment

None.

### P2

Outcome

```text
A recurring blackout rule without a weekday, with a repeat interval below one week, or with an end before its start is refused, on create and on update, with the same status and text as today
```

#### Amendment

None.

### P3

Outcome

```text
Valid blackout periods and rules save, load and apply as before, and stored rows still load; no route, response shape or database schema changes
```

#### Amendment

None.

## Scope

```text
The two blackout entities, the two services that check them, and the tests that build them
```

```text
A stored rule with a repeat interval of zero, the frontend, the CLI and MCP, and where the entities live
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A blackout period refuses a start after its end when it is built or changed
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
A recurring blackout rule refuses an invalid recurrence when it is built or changed
```

#### Promises

P2

P3

#### Depends on

None.

#### Slice work

None.

### S3

```text
Nothing can set the values of a stored blackout past those checks
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
