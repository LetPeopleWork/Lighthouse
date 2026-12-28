# Acceptance brief: story\-6963\-b\-flow\-metrics\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a unit on a level that has them, the time per state with its drill-down and the flow efficiency answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only, not every unit and level. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E2

##### Promises

P1

```text
For a unit on a level that has them, the blocked items and their history answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E3

##### Promises

P1

```text
For a unit on a level that has them, the Feature sizes, the estimates and the work distribution answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E4

##### Promises

P1

```text
For a unit on a level that has them, the Features in progress and worked on, the SLE risk and the forecast inputs answer the same numbers as before the change, for the same unit and range, on every such level.
```

```text
Compares answers of the seeded demo data only. The numbers a chart draws are not seen here; only the project's own tests can compare them, and a person at the screen has not been observed.
```

yes

no

None.

#### E5

##### Promises

P1

```text
Each moved chart draws the same words and the same look as before the change for a unit and range, on the Metrics tab.
```

```text
Not seen by any capture of answers; only the project's own tests can show the drawn picture, and a person at the screen has not been observed. The decided difference in the View Data list of the Feature size process behaviour chart is a new requirement and is not part of this claim.
```

no

no

None.

#### E6

##### Promises

P2

```text
Over GraphQL, a reader who may not read a unit gets a 'not allowed' answer with no number for each of these metrics, the same answer whether the unit exists or not.
```

```text
Seen for one or two readers only, with the demo data. The time an answer takes is not seen here, and the project's own tests are the only check of that.
```

yes

no

None.

#### E7

##### Promises

P2

```text
Over GraphQL, a reader who may read a unit gets a 'not found' answer for a unit number that does not exist on the named level, and no number.
```

```text
Covers only the missing-number case for a reader with the right; a unit that exists on another level answered with numbers is not seen here.
```

yes

no

None.

#### E8

##### Promises

P3

```text
Over GraphQL, a range whose start is after its end, and a question for the time in one state that names no state, each return an error with the code invalid-request and no number.
```

```text
Only the tried metric fields and levels are seen, not every one; the refusal reason text is not part of this row.
```

yes

no

None.

#### E9

##### Promises

P4

```text
When the data of one moved chart cannot be loaded, that chart says so as it does today and the other moved charts still show their data.
```

```text
A failure has to be provoked; only the project's own tests can provoke it, a person at the screen has not been observed, and each chart is not failed in turn.
```

yes

yes

None.

#### E10

##### Promises

P5

```text
When the unit, the range or a choice on a moved chart changes, that chart never shows the answer for the earlier unit, range or choice as if it were current.
```

```text
Nobody changes the unit, range or choice in a browser here; the moment between change and answer on a slow connection is visible only to a person at the screen, and late answers are hard to provoke. Only the project's own tests can do this.
```

yes

yes

None.

#### E11

##### Promises

P6

```text
Every moved chart, the aging chart and the WIP tile of part A included, shows its data outside the Metrics tab when it is given only a unit and a range.
```

```text
There may be no screen outside the Metrics tab where an observer can place a chart; then only the project's own tests can show this, and not necessarily for every moved chart.
```

yes

no

None.

#### E12

##### Promises

P7

```text
A request for a metric that the unit's level does not have is answered with a null value, which differs from the empty list given for nothing in the range.
```

```text
Only the tried metrics and levels are seen; how a chart on screen presents the two answers is not part of this row.
```

yes

no

None.

#### E13

##### Promises

P8

```text
Over GraphQL, a list of flow items that leaves out items the reader may not open also states how many items were left out.
```

```text
Needs a reader without the right to some items; the demo data is answered for readers who may read everything. Only the project's own tests can set that up, and a person at the screen has not been observed.
```

yes

no

None.

#### E14

##### Promises

P9

```text
The forecast view and the backtest of a leaf unit give the same answers as before the change for the same unit and range, in the demo scenarios.
```

```text
Compares answers in the demo scenarios only, with the forecast's random numbers pinned; the look of the forecast view and units outside the demo data are not seen.
```

yes

no

None.

#### E15

##### Promises

P10

```text
The REST addresses of the flow metrics return the same answers as before the change for the same unit and range.
```

```text
Compares answers of valid requests in the demo scenarios; refused requests on these addresses and unusual units are not seen.
```

yes

no

None.

#### E16

##### Promises

P10

```text
The checked-in public API description marks every REST address of the flow metrics as deprecated.
```

```text
Read from the checked-in description only; it shows the mark, not what a running product returns for these addresses.
```

yes

no

None.

#### E17

##### Promises

P11

```text
The web app sends no request for a flow metric over the REST addresses when a page shows a flow chart or tile.
```

```text
Only the project's own tests can show which requests a page sends, and a person at the screen has not been observed. Whether old code is gone is not a user-observable claim and is left to candidate review; public observations cannot prove its absence.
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
