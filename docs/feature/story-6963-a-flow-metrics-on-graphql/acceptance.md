# Acceptance brief: story\-6963\-a\-flow\-metrics\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a unit on every level that has them, the throughput and arrivals charts and tiles moved in this part show the same numbers as before.
```

```text
Comparing a few units and ranges does not show every data shape or range; rendered text does not show how a chart looks on screen.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
For a unit on every level that has them, the moved charts and tiles for WIP over time, items in progress, Total Work Item Age and predictability show the same numbers as before.
```

```text
Only the observed units, ranges and days are compared; values shown only on hover or drill-in may not appear in rendered text.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
For a unit on every level that has them, the moved charts and tiles for Cycle Time, Work Item Age and the share within the SLE show the same numbers as before.
```

```text
Only the observed units and ranges are compared; values shown only on hover or drill-in may not appear in rendered text.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
For a unit on every level that has them, the moved process behaviour charts and charts over time show the same numbers as before.
```

```text
Only the observed units and ranges are compared; limits and points drawn only as graphics may not appear in rendered text.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
Over GraphQL, someone who may not read a unit and asks for its flow metrics gets 'not allowed' and no numbers, the same whether or not the unit exists.
```

```text
Only the tried users, levels, unit numbers and metric fields are seen, not every combination.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
Over GraphQL, someone who may read and asks for flow metrics of a unit number that does not exist on the named level gets 'not found'.
```

```text
Only the tried levels, unit numbers and metric fields are seen.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
Over GraphQL, a flow metrics request with a range whose start is after its end is refused as an invalid request and returns no numbers.
```

```text
Only the tried metric fields and levels are seen, not every one.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
When the data of one moved chart cannot be loaded, that chart says so as it does today and the other charts still show.
```

```text
A failure has to be provoked; if only the project's own tests can provoke it, a person at the screen has not been observed, and each chart is not failed in turn.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
When the unit or the range changes, a moved chart never shows the answer for the earlier unit or range as if it were current.
```

```text
Nobody changes the unit or range in a browser; the moment between change and answer on a slow connection is visible only to a person at the screen, and late answers are hard to provoke.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
A moved chart other than the aging chart and the WIP tile shows its data outside the Metrics tab when it is given only a unit and a range.
```

```text
There may be no screen outside the Metrics tab where an observer can place a chart; then only the project's own tests can show this, and not necessarily for every moved chart.
```

None.

None.

None.

#### E11

##### Promises

P7

```text
A request for a metric that the unit's level does not have is answered as 'not available on this level', which differs from the empty list given for nothing in the range.
```

```text
Only the tried metrics and levels are seen; how a chart on screen presents the two answers is not part of this row.
```

None.

None.

None.

#### E12

##### Promises

P8

```text
A GraphQL answer to a request that asks for at least one field not marked as safe to compress is not sent compressed, so an answer is compressed only when every field asked for is marked.
```

```text
A user cannot see which fields are marked; only tried field combinations are observed, and compression is visible in response headers, not on screen.
```

None.

None.

None.

#### E13

##### Promises

P8

```text
The answer to a GraphQL change is never sent compressed.
```

```text
Only the changes that are tried are observed, and compression is visible in response headers, not on screen.
```

None.

None.

None.

#### E14

##### Promises

P9

```text
The REST addresses of the metrics answer as before.
```

```text
Only the tried addresses, parameters, users and units are compared with earlier answers, not every one.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
