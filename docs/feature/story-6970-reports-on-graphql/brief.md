# Product brief: story\-6970\-reports\-on\-graphql

## Request

```text
Move everything else a user does with reports to GraphQL (Story 6970): opening and exporting a report, creating, editing and deleting it, its notes, and the page of all reports. Screens, words, refusals and the PDF stay as today, except that someone who may not read a unit is told so. Afterwards the frontend has no REST code for reports left, and the REST addresses for reports are marked deprecated and keep working.
```

## Work

L

```text
Reports run on GraphQL alone, for units on every level, so the next report features (Epic 6707) are built once and never on REST
```

### Rework

None.

## Promises

### P1

Outcome

```text
Someone who may read a unit opens each of its reports, on any level, and sees the same numbers as before, on screen and in the PDF. Someone who may not is refused, whether or not the unit or the report exists, and the page says: 'You don't have access to this report.'
```

#### Amendment

None.

### P2

Outcome

```text
Creating, editing and deleting a report need write access on the unit. Each refusal of today keeps its reason and its words: the limit of the free version, a window that starts before the kept history (with the earliest possible day), unusable input, and a template this version does not know
```

#### Amendment

None.

### P3

Outcome

```text
An edit made on an outdated report is refused as changed by someone else, and nothing of the other person's change is lost
```

#### Amendment

None.

### P4

Outcome

```text
The notes of a report are read, written, changed and deleted under today's rules and with today's refusals
```

#### Amendment

None.

### P5

Outcome

```text
The page of all reports lists, and offers for creation, only units and reports the reader may read, on every level
```

#### Amendment

None.

### P6

Outcome

```text
Creating or removing many reports at once answers for each unit or report on its own, so one refusal does not hide the others. Creating many needs Premium, and one run holds no more than today's maximum
```

#### Amendment

None.

### P7

Outcome

```text
A failed or slow request for a report, its notes or the page of all reports looks as it does today, and what cannot change by asking again is not asked again
```

#### Amendment

None.

### P8

Outcome

```text
The REST addresses for reports keep answering as before and are marked deprecated in the API description
```

#### Amendment

None.

## Scope

```text
Everything a user does with reports in the app: on a unit's Reports tab, on a report, in the PDF and on the page of all reports
```

```text
What the free version still lets the reader create gets a place of its own beside the list of reports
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

```text
The text for a missing right on a report stays 'You don't have access to this report.' and names nobody to ask (maintainer, 2026-12-25)
```

#### Status

Confirmed


```text
A moved screen has no switch back to REST. The REST addresses are deprecated and frozen, and keep working until Story 6969 (maintainer, 2026-12-23)
```

#### Status

Confirmed


```text
The API knows a unit on a level and names no Team and no Portfolio. An operation exists once for every level (maintainer, 2026-12-23)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
Opening a report of a unit on any level, and exporting it as PDF, runs over GraphQL and looks as today, or says that access is missing
```

#### Promises

P1

P7

#### Depends on

None.

#### Slice work

M

```text
A report is read the same way on every level
```

##### Rework

None.

### S2

```text
Creating, editing and deleting a report runs over GraphQL, and every refusal keeps its reason and its words
```

#### Promises

P2

P3

P7

#### Depends on

None.

#### Slice work

M

```text
Everything that changes a report goes one way, with refusals the screen cannot forget to handle
```

##### Rework

None.

### S3

```text
Reading and writing the notes of a report runs over GraphQL under today's rules
```

#### Promises

P4

P7

#### Depends on

None.

#### Slice work

S

```text
Notes come with the report they belong to
```

##### Rework

None.

### S4

```text
The page of all reports lists, creates for several units and removes several over GraphQL, and the REST addresses for reports are marked deprecated
```

#### Promises

P5

P6

P7

P8

#### Depends on

None.

#### Slice work

M

```text
No screen reads reports over REST any more, so new report features need only GraphQL
```

##### Rework

None.
