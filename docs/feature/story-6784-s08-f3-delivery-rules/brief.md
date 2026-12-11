# Product brief: story\-6784\-s08\-f3\-delivery\-rules

## Request

```text
Story 6784 (S08-F3): a note without text, a rule-based Delivery without a condition and a source-bound Delivery without its source are refused by the note and the Delivery themselves, instead of by checks in the controllers. Behaviour-free.
```

## Work

M

```text
A Delivery or note in a state the rules forbid cannot be made anywhere in the code, and nothing changes for the user
```

### Rework

None.

## Promises

### P1

Outcome

```text
Adding or editing a Delivery note without text is refused with the same status and text as before, and a refused note leaves nothing behind.
```

#### Amendment

None.

### P2

Outcome

```text
Creating or editing a rule-based Delivery without a condition is refused with the same status and text as before.
```

#### Amendment

None.

### P3

Outcome

```text
Creating or editing a source-bound Delivery that does not name its source is refused with the same status and text as before, and a refused edit leaves the Delivery as it was.
```

#### Amendment

None.

### P4

Outcome

```text
When one request breaks several rules, the first refusal is the same as before; a stored Delivery or note that breaks a rule still loads and is still listed.
```

#### Amendment

None.

## Scope

```text
The text of a Delivery note, the rule set of a rule-based Delivery and the source of a source-bound Delivery
```

```text
Any change of a route, status, text, order of refusals, schema, DTO or screen
```

```text
The name, date, license and archived checks, and how a stored Delivery or note is read
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A note without text is refused by the note itself, with today's answer and in today's order
```

#### Promises

P1

P4

#### Depends on

None.

#### Slice work

None.

### S2

```text
A rule-based Delivery without a condition is refused by its rule set, with today's answer and in today's order
```

#### Promises

P2

P4

#### Depends on

S1

#### Slice work

None.

### S3

```text
A source-bound Delivery that names no source is refused by the Delivery itself, with today's answer and in today's order
```

#### Promises

P3

P4

#### Depends on

S1

#### Slice work

None.
