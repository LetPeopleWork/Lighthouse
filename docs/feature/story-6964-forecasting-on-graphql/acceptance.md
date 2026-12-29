# Acceptance brief: story\-6964\-forecasting\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For the same unit and the same input, the manual forecast, new item forecast, backtest and reality check show on their pages the same figures as before, apart from the variation that two runs of the same random forecast already have.
```

```text
The test fixes its own data and randomness, so it does not show whether a person who compares a real page, or the server answer, with the earlier REST answer for the same input sees the same labels and figures in all four forecasts.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A forecast that is asked for up to a picked day counts to exactly that calendar day, for any time of day and any time zone of the browser, both east and west of UTC.
```

```text
The test sets the clock and the time zone itself, so it does not show what a real browser sends for the picked day near midnight or at a change of daylight saving time.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Someone who may not read a unit and asks the server for one of these four forecasts gets the answer 'not allowed' and no forecast numbers, and the answer is the same for a unit number that does not exist.
```

```text
The test uses a prepared identity, so it does not show that no number, name or other hint about the unit appears anywhere in a full answer of the running server, or on the page of a really signed-in user.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Someone who may read and asks for one of these four forecasts with a unit number that does not exist gets the answer 'not found'.
```

```text
The test does not show what a person sees who opens the page of a missing unit in the web app, or whether all four forecasts of the running server use the same answer.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
On a level without its own throughput, each of the four forecasts is answered as 'not available' (null) to someone who may read the unit.
```

```text
The test uses a made level set, so it does not show what the pages of the web app show or send for a unit on such a level in a real installation.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
A backtest whose dates do not fit gives no result and says why, in the same words as before.
```

```text
The test checks the reasons it lists, so it does not show that each way of choosing dates on the page leads to a readable reason with exactly the earlier wording.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
When the input of a forecast on a page changes while an earlier forecast is still on its way, an earlier answer that arrives late does not replace the newer one.
```

```text
The test orders the answers itself, so it does not show the page on a slow connection with quick successive changes, for each of the four forecasts.
```

None.

None.

None.

#### E8

##### Promises

P6

```text
When a forecast fails, the page shows the same failure message as before.
```

```text
The test makes one kind of failure, so it does not show the message for a lost connection, a server error or a refused request on the running application.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
When a forecast fails, the last successful result stays on the page, under headings that describe the input of that result and not the input that failed.
```

```text
The test looks at chosen texts, so it does not show whether every heading, date and number that a person reads near the old result still belongs to it.
```

None.

None.

None.

#### E10

##### Promises

P7

```text
When there is too little data for a forecast, the server answer and the page say so as before, and do not present forecast figures as if they were real.
```

```text
The test builds its own thin data set, so it does not show what each of the four forecasts shows for a real unit with no or very little history.
```

None.

None.

None.

#### E11

##### Promises

P8

```text
Someone with write access to a unit can ask for a new forecast, and the answer says how many forecasts were asked for.
```

```text
The test reads the count from the answer, so it does not show that new forecasts then really appear, or what a person sees in the web app after asking.
```

None.

None.

None.

#### E12

##### Promises

P8

```text
Asking for a new forecast for a leaf unit asks for a new forecast of every unit that the leaf unit works for, and the number in the answer agrees with these.
```

```text
The test counts requests inside its own set-up, so it does not show that the pages of all those units show a newer forecast afterwards.
```

None.

None.

None.

#### E13

##### Promises

P9

```text
Each time someone with write access asks again for a new forecast, a new forecast is made, also when nothing changed since the last one.
```

```text
The test observes that the request is passed on, so it does not show that the running server does not skip a repeated or closely following request before a new forecast is stored.
```

None.

None.

None.

#### E14

##### Promises

P10

```text
Each reality check that is run can be found by an operator in the server log, with the same information as before.
```

```text
The test reads a captured logger, so it does not show that the entry appears in the log output of a running server at its normal log level.
```

None.

None.

None.

#### E15

##### Promises

P11

```text
The REST addresses of the forecasts still answer as before: the same requests give the same status codes and the same answer contents.
```

```text
The test calls chosen requests, so it does not show other inputs that an existing client sends, such as other date formats, times of day or invalid values.
```

None.

None.

None.

#### E16

##### Promises

P11

```text
The API description of the running server marks the REST addresses of the forecasts as deprecated.
```

```text
The test does not show that the published description marks every forecast address, and none that is not a forecast address, as a person who reads it would see.
```

None.

None.

None.

#### E17

##### Promises

P12

```text
Someone without write access who asks for a new forecast of an existing unit gets the answer 'not allowed', no forecast is asked for, and the stored forecasts stay as they were.
```

```text
The test watches its own stand-ins, so it does not show that the forecasts a reader sees on the running server are unchanged after the refused request.
```

None.

None.

None.

#### E18

##### Promises

P12

```text
Asking for a new forecast of a unit number that does not exist, by someone who would otherwise be allowed to, is answered 'not found', no forecast is asked for, and nothing stored is forgotten.
```

```text
The test checks one missing number, so it does not show that the forecasts of other units on the running server are unchanged afterwards.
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
