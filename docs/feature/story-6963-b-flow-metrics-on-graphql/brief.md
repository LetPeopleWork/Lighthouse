# Product brief: story\-6963\-b\-flow\-metrics\-on\-graphql

## Request

```text
Flow metrics move to GraphQL. Dashboards and reports: each chart declares the fields it needs, so that a report can reuse it. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated. (Part B of two: the remaining charts B1 to B3, the old frontend service goes, and the REST addresses are marked deprecated. Part A moved the first four groups.)
```

## Work

L

```text
Every chart of the Metrics tab asks over GraphQL for exactly what it shows and can be placed outside the tab, and nothing in the web app reads flow metrics over REST any more
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every chart and tile moved in this part shows the same numbers as before for a unit on every level that has it: time per state with its drill-down and flow efficiency; blocked items and their history; Feature sizes, estimates and work distribution; Features in progress and worked on, SLE risk and forecast inputs
```

#### Amendment

None.

### P2

Outcome

```text
Someone who may not read a unit gets 'not allowed' and no numbers for these metrics over GraphQL, whether or not the unit exists. Someone who may read gets 'not found' for a unit number that does not exist on the named level
```

#### Amendment

None.

### P3

Outcome

```text
Over GraphQL a range whose start is after its end is refused as an invalid request, and so is a question for the time in one state that names no state. No numbers are returned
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
When the unit, the range or a choice on the chart changes, a moved chart never shows the answer for the earlier one as if it were current
```

#### Amendment

None.

### P6

Outcome

```text
Every chart moved in this part, and the aging chart and the WIP tile of part A, show their data outside the Metrics tab when they are given only a unit and a range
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
A list that leaves out items the reader may not open still says how many were left out
```

#### Amendment

None.

### P9

Outcome

```text
The forecast view and the backtest of a leaf unit work as before
```

#### Amendment

None.

### P10

Outcome

```text
The REST addresses of the metrics answer as before, and all of them are marked deprecated in the API description
```

#### Amendment

None.

### P11

Outcome

```text
The web app asks for no flow metric over REST any more, and the old services that did are gone
```

#### Amendment

None.

## Scope

```text
The Metrics tab, the forecast view and the backtest of a unit on any level, for the charts and tiles of the three groups named in the slices
```

```text
The GraphQL schema for these metrics, the removal of the old frontend services and hook, and the deprecation marks on the REST addresses
```

```text
Charts in reports, new metrics, metrics added to a level that lacks them, the forecasts themselves, any change of a chart's look or words
```

```text
Removing the REST addresses (Story 6969)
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


```text
A value of an earlier range stays hidden beside a current number (maintainer, 2026-12-28)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
B1: time per state with its drill-down and choices, flow efficiency, and blocked items with their history are read over GraphQL
```

#### Promises

P1

P2

P3

P4

P5

P6

P10

#### Depends on

None.

#### Slice work

M

```text
The charts of where time goes ask for exactly what they show
```

##### Rework

None.

### S2

```text
B2: Feature sizes, estimates against size and Cycle Time, and work distribution are read over GraphQL
```

#### Promises

P1

P4

P5

P6

P7

P8

P10

#### Depends on

S1

#### Slice work

M

```text
The charts of size and estimates ask for exactly what they show
```

##### Rework

None.

### S3

```text
B3: the last charts, Features in progress and worked on, SLE risk, forecast inputs and the backtest, are read over GraphQL, and the aging chart and the WIP tile stand alone
```

#### Promises

P1

P4

P5

P6

P7

P8

P9

P10

#### Depends on

S1

S2

#### Slice work

M

```text
Every flow metric of the web app can be asked over GraphQL
```

##### Rework

None.

### S4

```text
B4: the old way goes: no flow metric is read over REST in the web app, the old services and the bridge are gone, and the REST addresses are marked deprecated
```

#### Promises

P1

P9

P10

P11

#### Depends on

S3

#### Slice work

M

```text
One way to read flow metrics is left in the web app
```

##### Rework

None.
