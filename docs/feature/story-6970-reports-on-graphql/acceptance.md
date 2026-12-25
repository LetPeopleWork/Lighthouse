# Acceptance brief: story\-6970\-reports\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A reader who may read a unit sees the same report numbers as before, on each level, on screen and in the PDF.
```

```text
Does not show whether the numbers match for every report kind and level, or only for the sampled report; the PDF is not compared to the screen for each one.
```

yes

no

None.

#### E2

##### Promises

P1

```text
A reader who may not read a unit is refused on each report of it, and the page says: You don't have access to this report. Whether or not the unit or the report exists, the refusal looks the same.
```

```text
Does not show whether a refusal for a missing report differs from one for an existing report in status, timing or wording.
```

yes

no

None.

#### E3

##### Promises

P2

```text
Creating, editing or deleting a report is refused for a reader without write access on the unit.
```

```text
Does not show whether a refused write leaves the report unchanged, nor a reader with write access on a different unit.
```

yes

no

None.

#### E4

##### Promises

P2

```text
Each refusal of today keeps its reason and words: the limit of the free version, a window starting before the kept history (with the earliest possible day), unusable input, and an unknown template.
```

```text
Does not show each of the four refusals reached through the public paths, nor the exact earliest day at the boundary of kept history.
```

yes

no

None.

#### E5

##### Promises

P3

```text
An edit on an outdated report is refused as changed by someone else, and none of the other person's change is lost.
```

```text
Does not show the refusal text for a second stale edit, nor that the reader's own unsaved input survives the refusal.
```

yes

no

None.

#### E6

##### Promises

P4

```text
Notes of a report are read, written, changed and deleted under today's rules, with today's refusals.
```

```text
Does not show a reader with read access but no write access being refused on note writes, nor the note refusal words compared to before.
```

yes

no

None.

#### E7

##### Promises

P5

```text
The page of all reports lists, and offers creation for, only units and reports the reader may read, on every level.
```

```text
Does not show a reader with write access on a unit they cannot read, nor the list on every level in one sample session.
```

yes

no

None.

#### E8

##### Promises

P6

```text
Creating or removing many reports at once answers for each unit or report on its own; one refusal does not hide the others.
```

```text
Does not show a mixed batch where a refusal sits between two successes, nor the per-item answer order.
```

yes

no

None.

#### E9

##### Promises

P6

```text
Creating many reports at once needs Premium, and one run holds no more than today's maximum.
```

```text
Does not show the boundary of the maximum (one more is refused, the maximum is accepted) nor the Premium check on a free instance.
```

yes

yes

None.

#### E10

##### Promises

P7

```text
A failed or slow request for a report, its notes or the page of all reports looks as it does today, and a request that cannot change by asking again is not offered again.
```

```text
Does not show a slow answer that arrives after the reader has moved on, nor the loading and failure looks on a throttled connection.
```

yes

yes

None.

#### E11

##### Promises

P8

```text
The REST addresses for reports keep answering as before, and the API description marks them deprecated.
```

```text
Does not show the deprecated marker in the published description for each address, nor the answer shape for each address.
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
