# Acceptance brief: story\-6386\-s12a\-metrics\-query\-ports

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A maintainer reading the two metrics controllers finds only HTTP handling there, and the blackout annotation, blocked count reconciliation, blocked and in-progress history reads, over-time series reads and feature list assembly are answered by read-side query ports that the unit metrics controller can call.
```

```text
Public probes see responses, not code layout. Controller contents and port existence are architectural and go to candidate review. The term C1 in the promise is not defined in the supplied text.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
On the throughput run chart and the throughput process behaviour chart, both for a leaf unit and for an upper unit, days 23, 24 and 25 of the range (2026-12-24 to 2026-12-26) are marked as blackout days, the same as before this change.
```

```text
Covers one blackout period (a Proposal value), two named charts and two unit levels only. The before-change marking is not in the packet, so the as-before comparison cannot be checked from this promise alone. Other charts are not covered.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
A range with no blackout period marks no blackout days, and for the same range the blackout days are shown identically on every chart.
```

```text
One no-blackout range. Every chart is limited to the two named charts. Responses are captured, not rendered pixels, so visual marking is not shown.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
For a leaf unit with a throughput filter rule and range 2026-12-01 to 2026-12-14, asking the throughput chart, its process behaviour chart and the predictability score with view=filtered, with view=Filtered, and with no view gives the filtered throughput only for view=filtered in any letter case; any other or missing view gives the unfiltered throughput.
```

```text
One filter rule and one range. The unfiltered and filtered baseline values are not supplied, so as-before equality is not checkable. Only the three named view forms are covered.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
With no view parameter, the predictability score is the unfiltered answer even when the leaf unit has a throughput filter rule.
```

```text
Baseline score not supplied. The promise does not say whether the predictability score with view=filtered uses the filter; that ambiguity is left open and not judged here.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
For a leaf unit and for an upper unit with recorded snapshots, percentiles, process behaviour and within-SLE over time each refuse an inverted window (end before start), an unsupported process behaviour type, and a horizon other than 30, 60 or 90 with a 400 response carrying the same message as before.
```

```text
The prior 400 message wording is not supplied, so only status and presence of an error message are observable, not the wording as before.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A window with only a start bound or only an end bound is accepted as an open window, and a valid window returns the same recorded days as before.
```

```text
Expected recorded days are not supplied, so the day set cannot be compared with the baseline. Only acceptance and non-error status are observable.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
Asking which items were blocked on 2026-12-10, for today or later, returns the same items with the same blocked flags and blocked-since dates as before, for a leaf unit and for an upper unit.
```

```text
Baseline items are not supplied. The today-or-later boundary depends on the reader's current date, not a fixed day.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
The in-progress list as of a past day and the daily blocked count history return the same answers as before, for a leaf unit and an upper unit.
```

```text
Baseline answers are not supplied, so equality with the before-change answer is not checkable from the packet.
```

None.

None.

None.

#### E10

##### Promises

P5

```text
When the captured blocked count for 2026-12-10 is 3 and the list rebuilt from the blocked spells has 2 items, the rebuilt list for 2026-12-10 is still served.
```

```text
The count mismatch is the input scenario, not an observed output. The one-warning log line is a maintainer-side check (see the P7 row on the warning), not visible to the reader.
```

None.

None.

None.

#### E11

##### Promises

P6

```text
For an upper unit with three Features in progress that have forecasts and a blackout period inside the forecast window, the in-progress, cycle time data and size chart Feature lists each show, for every Feature, the same forecast dates, blocked flag, blocked-since date, estimate and unit names as before.
```

```text
Baseline values are not supplied. The effect of the blackout period on forecast dates is not separately observable from the row values.
```

None.

None.

None.

#### E12

##### Promises

P6

```text
The Features in progress of a leaf unit show the same forecast dates, blocked flag, blocked-since date, estimate and unit names as before.
```

```text
Baseline values are not supplied and no leaf-unit fixture with the blackout period is named, so equality is not checkable from the packet.
```

None.

None.

None.

#### E13

##### Promises

P7

```text
Every metrics route, DTO shape, serialized response and access guard is unchanged, so a reader sees no difference in any endpoint's paths, answers or access decisions.
```

```text
Public probes observe responses and status codes, not route tables or guard attributes. Absence of guard change needs a captured baseline or candidate review; no baseline is in the packet.
```

None.

None.

None.

#### E14

##### Promises

P7

```text
The moved logic sits in a read-side query port per capability, and its behaviour cases run without a host, at the port or unit level.
```

```text
Implementation constraint: public observations cannot show port existence or the absence of a host. Refer to candidate review and acceptance evidence.
```

no

None.

None.

#### E15

##### Promises

P7

```text
Each metrics endpoint keeps exactly one HTTP-level test covering routing, authorisation and response shape.
```

```text
Test inventory is not public, so an examiner cannot observe it. Owned by acceptance evidence and candidate review.
```

no

None.

None.

#### E16

##### Promises

P7

```text
The Team and Portfolio copies of the moved logic are removed, leaving one read layer described in the architecture document section 6.
```

```text
Global absence of duplicate logic cannot be proven by finite public observations. Refer to candidate review.
```

no

None.

None.

#### E17

##### Promises

P7

```text
When the reconstructed blocked count disagrees with the captured count, the service logs exactly one warning and the served answer is unchanged.
```

```text
The log is not a public surface. A maintainer-side log check is the only observer; public responses cannot show the warning.
```

None.

None.

None.

#### E18

##### Promises

P7

```text
The two controller class names TeamMetricsController and PortfolioMetricsController are unchanged, and every other touched name uses leaf unit or upper unit.
```

```text
Names are code-internal and not user-visible. The dated exception is a repository convention; refer to candidate review.
```

no

None.

None.

#### E19

##### Promises

P7

```text
The mutation score of the touched code is 80 percent or more, and architecture rules are not loosened.
```

```text
The mutation run and the architecture-rule diff are not in the public packet; owned by tooling evidence and candidate review.
```

no

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
