# Product brief: story\-6785\-s08\-f4\-features\-by\-id

## Request

```text
Story 6785 (S08-F4): a Delivery refers to its Features, and to its Portfolio, by id. Promises asks Work Items for the Features it needs instead of holding and loading them. Behaviour-free.
```

## Work

L

```text
A Delivery can be loaded, locked and saved on its own, and nothing changes for the user
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every number of a Delivery is the same as before: likelihood, dates, sizes, work left, the order of its Features, and which Teams lack a forecast, on the Deliveries screen, in its metrics history, and published to its source.
```

#### Amendment

None.

### P2

Outcome

```text
Putting Features into a Delivery by hand, by rule, from its source or at a refresh gives the same Features and the same refusals as before; a Feature that left the Portfolio stays in the Delivery.
```

#### Amendment

None.

### P3

Outcome

```text
An archived Delivery never changes its Features or numbers, also when a refresh is under way while it is archived; what was recorded on an earlier day never changes.
```

#### Amendment

None.

### P4

Outcome

```text
Deleting a Feature, a Delivery or a Portfolio leaves and removes the same things as before, and no stored table changes.
```

#### Amendment

None.

### P5

Outcome

```text
Showing Deliveries takes the same number of database reads however many Deliveries and Features there are.
```

#### Amendment

None.

## Scope

```text
How a Delivery refers to its Features and its Portfolio, and where its numbers are worked out
```

```text
Any change of a route, status, text, schema, DTO or screen
```

```text
The references to Team and Portfolio left for Epic 6455
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A Delivery knows its Portfolio by id only, and deleting a Portfolio still deletes its Deliveries
```

#### Promises

P4

#### Depends on

None.

#### Slice work

None.

### S2

```text
The numbers of a Delivery are worked out outside the Delivery, and are the same as before
```

#### Promises

P1

#### Depends on

S1

#### Slice work

None.

### S3

```text
Reading Deliveries loads no Feature work; the Features come by id, in a fixed number of reads
```

#### Promises

P1

P3

P5

#### Depends on

S2

#### Slice work

None.

### S4

```text
A Delivery stores the ids of its Features, in the same table
```

#### Promises

P2

P3

P4

#### Depends on

S3

#### Slice work

None.

### S5

```text
Features are put into a Delivery by id
```

#### Promises

P2

#### Depends on

S4

#### Slice work

None.
