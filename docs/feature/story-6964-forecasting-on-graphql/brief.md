# Product brief: story\-6964\-forecasting\-on\-graphql

## Request

```text
Forecasting moves to GraphQL. Forecasts of items, units and Deliveries, and manual forecasts. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated. (The forecasts of Deliveries move with Story 6961, the forecasts shown on items with Story 6962: maintainer, 2026-12-27.)
```

## Work

M

```text
The Forecast tab of a unit and asking for a new forecast work over GraphQL, with the forecasting code of the web app in one module, and a forecast counts to exactly the day that was picked
```

### Rework

None.

## Promises

### P1

Outcome

```text
Manual forecast, new item forecast, backtest and reality check give the same results as before for the same input, except that a forecast counts to exactly the day that was picked, whatever the time of day or the time zone of the browser
```

#### Amendment

None.

### P2

Outcome

```text
Someone who may not read a unit gets 'not allowed' and no numbers for these forecasts, whether or not the unit exists. Someone who may read gets 'not found' for a unit number that does not exist
```

#### Amendment

None.

### P3

Outcome

```text
On a level without its own throughput these four forecasts are answered as 'not available' (null)
```

#### Amendment

None.

### P4

Outcome

```text
A backtest whose dates do not fit says why, in the same words as before
```

#### Amendment

None.

### P5

Outcome

```text
A late answer to an earlier input never replaces the newer one
```

#### Amendment

None.

### P6

Outcome

```text
A failed forecast shows the same message as before, except for the technical text of an unexpected server error and except for a refused request, which now says "You are not allowed to read this unit." The last result stays, under headings that belong to that result. The reality check is exempt from keeping its last result: each run starts afresh, as before, and a failed one shows its message
```

#### Amendment

```text
The maintainer, 2026-12-29, choosing "Accept the other text", and later the same day, about the reality check: "exempt it." The maintainer, 2026-12-30, asked "Do you accept \"You are not allowed to read this unit.\" as the new message": "yes do so"
```

```text
Only this rare technical text differs, as in the charts and reports already moved. The reality check never kept its last result after a failure, before this Story either. The new text of a refusal was recommended to the maintainer because it tells the user what is wrong, where the old one named a status code
```

### P7

Outcome

```text
With too little data the forecast says so, as before
```

#### Amendment

None.

### P8

Outcome

```text
Someone with write access to a unit can ask for a new forecast. For a leaf unit that means every unit it works for, and the answer says how many forecasts were asked for
```

#### Amendment

None.

### P9

Outcome

```text
Asking again always leads to a new forecast, even when nothing changed
```

#### Amendment

None.

### P10

Outcome

```text
An operator finds each reality check in the log, as before
```

#### Amendment

None.

### P11

Outcome

```text
The REST addresses of the forecasts answer as before and are marked deprecated in the API description
```

#### Amendment

None.

### P12

Outcome

```text
Without write access asking for a new forecast is answered 'not allowed', for a missing unit 'not found', and in both cases no forecast is asked for and nothing is forgotten
```

#### Amendment

None.

## Scope

```text
The Forecast tab of a leaf unit: manual forecast, new item forecast, backtest and reality check
```

```text
Asking for a new forecast of a unit on any level, the removal of the old frontend forecast service, and the deprecation marks on the REST addresses
```

```text
Forecasts shown on items (Story 6962) and of Deliveries (Story 6961), forecast inputs and SLE risk (done in Story 6963), the settings of a forecast and the list of fields for the forecast filter (Story 6966)
```

```text
Forecasts of new kinds or for other levels, any change of a look or of words, and removing the REST addresses (Story 6969)
```

## Decisions

```text
Nothing changes for the user, except that a forecast counts to exactly the day picked (maintainer, 2026-12-27)
```

#### Status

Confirmed


```text
The forecasts of Deliveries move with Story 6961 and the forecasts shown on items with Story 6962 (maintainer, 2026-12-27)
```

#### Status

Confirmed


```text
The list of fields for the forecast filter is a setting and moves with Story 6966 (maintainer, 2026-12-27)
```

#### Status

Confirmed


```text
One nwdes feature with three slices (maintainer, 2026-12-27)
```

#### Status

Confirmed


```text
The rules of the design, E1 to E10 in feature-delta.md of the Story, are accepted (maintainer, 2026-12-27)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
The manual forecast and the new item forecast of a leaf unit are asked over GraphQL, and count to exactly the day picked
```

#### Promises

P1

P2

P3

P5

P6

P7

#### Depends on

None.

#### Slice work

M

```text
The two forecasts used most count to the right day
```

##### Rework

None.

### S2

```text
The backtest and the reality check of a leaf unit are asked over GraphQL
```

#### Promises

P1

P2

P3

P4

P5

P6

P7

P10

#### Depends on

S1

#### Slice work

M

```text
The whole Forecast tab reads from one module
```

##### Rework

None.

### S3

```text
A new forecast is asked for over GraphQL on any level; the old forecast service of the web app is gone and the REST addresses are marked deprecated
```

#### Promises

P8

P9

P11

P12

#### Depends on

S2

#### Slice work

M

```text
One way to ask for forecasts is left in the web app
```

##### Rework

None.
