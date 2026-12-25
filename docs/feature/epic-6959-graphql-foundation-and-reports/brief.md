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
Someone who may read a unit sees the list of its reports, on any level. Someone who may not is refused access, whether or not the unit exists, and the list says: 'You don't have access to these reports.'
```

#### Amendment

```text
Maintainer, 2026-12-24
```

```text
note for now we just want to deliver 6960. the other slices come later
```

### P2

Outcome

```text
For someone who may read, a unit number that does not exist on the named level is not found, and never answers with the unit of the same number on another level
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
The GraphQL foundation: schema, access check with guard test, generated types in build and CI, blocked mode and errors
```

```text
Reports: the list of a unit's reports, on any level (Story 6960)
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

```text
Opening, exporting, changing and noting reports, and the page of all reports (Story 6970, later)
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
