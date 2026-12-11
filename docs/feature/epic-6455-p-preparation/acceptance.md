# Acceptance brief: epic\-6455\-p\-preparation

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
An API client asking for a unit's level gets 1 for Teams and 2 for the level above, and the words Team and Portfolio are neither accepted as a level nor returned in place of a level.
```

```text
Sees only the API answers the examiner captures; cannot show other endpoints, error bodies or documentation that still use the old words.
```

no

no

None.

#### E2

##### Promises

P6

```text
In an organization with levels 1 and 2, asking the API for level 99 returns 404, the same answer an unknown level gets today.
```

```text
Shows the single probed value 99 only; says nothing about other unknown numbers, Team or Portfolio words, or the response body.
```

no

no

None.

#### E3

##### Promises

P2

```text
The Organization pages, Connection mapping, upgrade notes and data freshness settings open, save and show the same values as before, with level numbers in place of the old names.
```

```text
No public examine command drives these pages; the examiner can only see what it captures through the documents and API answers it reads.
```

no

no

None.

#### E4

##### Promises

P3

```text
Forecasts, throughput charts, predictability and process behavior charts show the same numbers as before for the same data, and the upgrade causes no forecast to be computed again.
```

```text
The compare commands check the answers for their fixture data only; they do not prove absence of recomputation beyond the runs captured.
```

yes

no

None.

#### E5

##### Promises

P4

```text
Every Team and Portfolio setting shows and applies the value it had before the upgrade, including in demo data.
```

```text
No public examine command reads these settings or demo data; only settings the examiner captures through documents or the UI are seen.
```

no

no

None.

#### E6

##### Promises

P5

```text
Permissions, group rules and API key permissions carry the level number of their unit, for rows created before the upgrade and for new rows.
```

```text
The access compare covers the captured fixture rows only; it cannot show every permission or group rule in a real installation.
```

yes

no

None.

#### E7

##### Promises

P5

```text
Snapshots, refresh logs and type loss notices carry the level number of their unit, for rows created before the upgrade and for new rows.
```

```text
The refresh and deliveries compares cover captured fixture rows only; snapshots and notices outside those fixtures are not seen.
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
