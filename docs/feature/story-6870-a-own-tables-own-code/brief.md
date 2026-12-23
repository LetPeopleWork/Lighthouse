# Product brief: story\-6870\-a\-own\-tables\-own\-code

## Request

```text
Story 6870, feature A: move the writers outside a module into the context that owns the table. Behaviour-free: routes, answers, stored data and the order of start-up steps stay the same.
```

## Work

M

```text
Each context keeps the code that writes its own tables, and the build names anyone else who writes them
```

### Rework

None.

## Promises

### P1

Outcome

```text
Reports, Refinement, Work Items and the Platform lane write their own tables from their own code
```

#### Amendment

None.

### P2

Outcome

```text
Routes, answers, stored data and the order of start-up steps stay the same
```

#### Amendment

None.

### P3

Outcome

```text
Organisation set-up fills its own tables at the start, in the same order as before
```

#### Amendment

None.

### P4

Outcome

```text
The API stops writing a setting twice, filling in stored objects piece by piece and filling the closure record of a Delivery
```

#### Amendment

None.

### P5

Outcome

```text
The build names an aggregate in Models that writes a table of another context, and allows it to write its own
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
Reports, Refinement, Work Items and the Platform lane keep the code that writes their own tables in their own folder
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
Organisation set-up fills its own tables at the start: app settings, optional features, terminology and category lists
```

#### Promises

P3

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
No unit setting is written twice, new objects are built whole by their own type, and Promises fills the closure record of a Delivery
```

#### Promises

P4

P2

#### Depends on

None.

#### Slice work

None.

### S4

```text
The write rule counts an aggregate that still sits in Models as part of the context that owns it
```

#### Promises

P5

P2

#### Depends on

None.

#### Slice work

None.
