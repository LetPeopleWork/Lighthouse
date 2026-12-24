# Product brief: epic\-6959\-graphql\-foundation\-and\-reports

## Request

```text
Move everything a user does with reports to GraphQL: the foundation every module needs (Story 6960) and reports (Story 6970). Screens, words, refusals and the PDF stay as today, except that someone who may not read a unit is told so.
```

## Work

L

```text
Reports run over one GraphQL schema for units on every level, so the next report features are built on it once
```

### Rework

None.

## Promises

### P1

Outcome

```text
Someone who may read a unit sees its reports, on any level. Someone who may not is told they do not have access, whether or not the unit exists: 'You don't have access to this report.' for a report and 'You don't have access to these reports.' for a unit's list
```

#### Amendment

None.

### P2

Outcome

```text
For someone who may read, a unit number that does not exist on the named level is not found, and never answers with the unit of the same number on another level
```

#### Amendment

None.

### P3

Outcome

```text
A report opens with the same numbers as today, on screen and in the PDF
```

#### Amendment

None.

### P4

Outcome

```text
Creating, editing and deleting a report need write access on the unit, and each refusal of today keeps its reason: the limit of the free version, a window that starts too early, unusable input, a template this version does not know
```

#### Amendment

None.

### P5

Outcome

```text
An edit made on an outdated report is refused, and nothing of the other person's is lost
```

#### Amendment

None.

### P6

Outcome

```text
Notes of a report can be read, written, edited and deleted under today's rules
```

#### Amendment

None.

### P7

Outcome

```text
The list across units shows only reports of units the reader may read
```

#### Amendment

None.

### P8

Outcome

```text
Creating or removing many reports answers per unit or per report, so one refusal does not hide the others; creating many needs Premium
```

#### Amendment

None.

### P9

Outcome

```text
A failed or slow request for reports looks as it does today
```

#### Amendment

None.

### P10

Outcome

```text
The GraphQL address keeps the protections of the REST address: a caller who is not signed in is refused, blocked mode refuses, an API key works, and an unexpected error shows no internals
```

#### Amendment

None.

### P11

Outcome

```text
A change to the schema that the frontend does not match, or a field that does not say how it checks access, stops the build or the fast tests and is named
```

#### Amendment

None.

## Scope

```text
Reports: list, read, PDF, create, edit, delete, notes, and the page of all reports
```

```text
The GraphQL foundation: schema, access check with guard test, generated types in build and CI, blocked mode and errors
```

```text
Report parts and their settings (Epic 6707) and charts in reports (Epic 6299)
```

```text
Any other module on GraphQL
```

```text
Removing REST or the OpenAPI check (Story 6969)
```

```text
A documented public GraphQL API
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Opening the reports of a unit on any level lists them over GraphQL, with today's look, or says that access is missing
```

#### Promises

P1

P2

P9

P10

P11

#### Depends on

None.

#### Slice work

L

```text
The first real page on GraphQL, with the access check, generated types and protections every later module uses
```

##### Rework

None.

### S2

```text
Opening a report over GraphQL shows today's numbers on screen and in the PDF
```

#### Promises

P1

P2

P3

P9

#### Depends on

S1

#### Slice work

M

```text
Reports can be read and exported over GraphQL
```

##### Rework

None.

### S3

```text
Creating, editing and deleting a report over GraphQL works as today, with every refusal and its reason
```

#### Promises

P4

P5

#### Depends on

S2

#### Slice work

M

```text
Reports can be managed over GraphQL
```

##### Rework

None.

### S4

```text
The notes of a report are read, written, edited and deleted over GraphQL under today's rules
```

#### Promises

P6

#### Depends on

S2

#### Slice work

S

```text
Notes move with their report
```

##### Rework

None.

### S5

```text
The page of all reports lists, creates for several units and removes several over GraphQL, and the REST report endpoints are marked deprecated
```

#### Promises

P7

P8

P9

#### Depends on

S3

S4

#### Slice work

M

```text
No report screen uses REST any more
```

##### Rework

None.
