# Product brief: story\-6963\-a\-flow\-metrics\-on\-graphql

## Request

```text
Flow metrics move to GraphQL. Dashboards and reports: each chart declares the fields it needs, so that a report can reuse it. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated. (Part A of two: the chart groups A1 to A4. Part B moves the remaining charts, removes the old service and marks the REST addresses deprecated.)
```

## Work

L

```text
The charts of throughput, WIP, Cycle Time, age and process behaviour each ask over GraphQL for exactly what they show, work for a unit on any level, and can be placed outside the Metrics tab
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every chart and tile moved in this part shows the same numbers as before for a unit on every level that has it: throughput and arrivals; WIP over time, items in progress, Total Work Item Age and predictability; Cycle Time, Work Item Age and the share within the SLE; process behaviour charts and the charts over time
```

#### Amendment

None.

### P2

Outcome

```text
Someone who may not read a unit gets 'not allowed' and no numbers for its flow metrics over GraphQL, whether or not the unit exists. Someone who may read gets 'not found' for a unit number that does not exist on the named level
```

#### Amendment

None.

### P3

Outcome

```text
Over GraphQL a range whose start is after its end is refused as an invalid request, and no numbers are returned
```

#### Amendment

None.

### P4

Outcome

```text
A moved chart whose data cannot be loaded says so as it does today, and the other charts still show
```

#### Amendment

None.

### P5

Outcome

```text
When the unit or the range changes, a moved chart never shows the answer for the earlier one as if it were current
```

#### Amendment

None.

### P6

Outcome

```text
A moved chart shows its data outside the Metrics tab when it is given only a unit and a range. The two that still need data of part B, the aging chart and the WIP tile, are the exception until then
```

#### Amendment

None.

### P7

Outcome

```text
A metric that a level does not have is answered as 'not available on this level', which differs from an empty list for 'nothing in this range'
```

#### Amendment

None.

### P8

Outcome

```text
A GraphQL answer is sent compressed only when every field asked for is marked as safe to compress. An answer with an unmarked field, and the answer of a change, is never compressed
```

#### Amendment

None.

### P9

Outcome

```text
The REST addresses of the metrics answer as before
```

#### Amendment

None.

## Scope

```text
The Metrics tab of a unit on any level, for the charts and tiles of the four groups named in the slices
```

```text
The GraphQL schema for these metrics, and the compression of GraphQL answers
```

```text
Part B: time per state, flow efficiency, blocked items, Feature sizes and estimates, Features in progress and worked on, SLE risk, forecast inputs, the backtest, removing the old frontend service, marking the REST addresses deprecated
```

```text
Charts in reports, new metrics, metrics added to a level that lacks them, the forecasts themselves, any change of a chart's look or words
```

## Decisions

```text
Nothing changes for the user (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
Charts stand alone: each brings its own query, loading look and failure look (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
A chart that moved has no switch back to REST. Its REST addresses stay until all modules have moved (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
The rules of the design, D1 to D11 in feature-delta.md of the Story, are accepted (maintainer, 2026-12-26)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A1: throughput, its tile and arrivals of a unit on any level are read over GraphQL, and the throughput chart works outside the Metrics tab
```

#### Promises

P1

P2

P3

P4

P5

P6

P8

P9

#### Depends on

None.

#### Slice work

L

```text
The first charts stand alone, with the pattern every later chart follows
```

##### Rework

None.

### S2

```text
A2: WIP over time, the flow diagram, items in progress, Total Work Item Age and predictability are read over GraphQL
```

#### Promises

P1

P4

P5

P6

P9

#### Depends on

S1

#### Slice work

M

```text
The charts of current and past work in progress ask for exactly what they show
```

##### Rework

None.

### S3

```text
A3: Cycle Time with percentiles, outliers and named Cycle Times, the share within the SLE, Work Item Age percentiles and age per state are read over GraphQL
```

#### Promises

P1

P4

P5

P6

P9

#### Depends on

S1

#### Slice work

L

```text
The Cycle Time and age charts ask for exactly what they show
```

##### Rework

None.

### S4

```text
A4: the process behaviour charts with the items behind their points, and the charts over time, are read over GraphQL
```

#### Promises

P1

P4

P5

P6

P7

P9

#### Depends on

S1

#### Slice work

M

```text
A click on a point finds its item without another chart
```

##### Rework

None.
