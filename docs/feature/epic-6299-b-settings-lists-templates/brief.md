# Product brief: epic\-6299\-b\-settings\-lists\-templates

## Request

```text
Epic 6299 Custom Metric Reports, second half. The user changes what a chart in a report shows, adds the list of the items behind it, starts from a ready-made template, and creates a metrics report for several units at once. Stories 6999, 7000 and 7001.
```

## Work

L

```text
People shape each section of their report: what the chart shows, which items stand behind it, and a ready-made start
```

### Rework

None.

## Promises

### P1

Outcome

```text
A section's settings open under its row in the step Sections, one section at a time. Every section of a metrics report has settings, since each can have a title of its own; a chart without choices of its own offers only the title and, where it has items, its list. Each chart offers only what the table 'Which chart has which setting' with V10 to V15 gives it, and only the regular percentiles. Filtered throughput is offered as on the Metrics tab: with Premium and a forecast filter on the unit. A section added newly starts as the chart looks on the Metrics tab
```

#### Amendment

```text
Maintainer decision V15 of 2026-12-29 in docs/feature/epic-6299-metrics-report/feature-delta.md
```

```text
Every section of a metrics report can have a title of its own, so no section of it is without settings
```

### P2

Outcome

```text
The open report and its PDF show each chart as it was set, also after a reload and for every other reader. The same chart can be in the report several times, each with its own settings, and its name in the step, on the page and in the PDF says what tells the copies apart. A section can have a title of the user's own, which then stands on the page and in the PDF instead; left empty it is the chart's name, and the step always shows which chart it is. The Metrics tab does not change
```

#### Amendment

None.

### P3

Outcome

```text
On the open report and in its PDF a chart has no switch, selector or clickable legend: what it shows comes from the report's settings alone, and the legend says what is drawn. Values on hover and the items behind a point can still be looked at on the page
```

#### Amendment

None.

### P4

Outcome

```text
A chart set to a named Cycle Time that was deleted since says so in its section; so does a chart set to filtered throughput whose unit has no filter any more; the report still opens and the other sections still show. A setting that this version does not know is kept when the report is edited. A setting a chart does not have is refused when asked for, and nothing is stored
```

#### Amendment

None.

### P5

Outcome

```text
A section shows its chart, the list of the items behind it, or both, never neither. The list shows exactly the items the chart stands on, the ones View Data shows for it on the Metrics tab. A chart without items behind it offers no list
```

#### Amendment

None.

### P6

Outcome

```text
The user picks the list's columns from the fields Lighthouse knows of an item, additional fields included, orders by any picked column in a direction said in plain words (highest or lowest first for numbers, latest or earliest first for dates, A to Z or Z to A for text, high to low, Z to A or low to high, A to Z for additional fields), and shows all items or the first N. It starts with a sensible set, and shows nothing about a person unless the user picks a field that holds one
```

#### Amendment

```text
Maintainer decision V20 of 2026-12-30 in the same feature-delta; the exact words are the host's
```

```text
The direction of a list is said in plain words, not as ascending or descending
```

### P7

Outcome

```text
Items without a value in the column a list is ordered by come last in both directions. A list shortened to N says how many items there are in all. An empty list says so and is not hidden. A list that leaves out items the reader may not open says how many. A field deleted since is left out
```

#### Amendment

None.

### P8

Outcome

```text
The PDF prints the list with its rows and columns, up to the count set, below its chart; a list that does not fit on the page goes on with its header row repeated
```

#### Amendment

None.

### P9

Outcome

```text
Blocked over time gets a list of the items blocked today, and on the Metrics tab View Data with the same items
```

#### Amendment

None.

### P10

Outcome

```text
The step Start offers 'Start from' Daily, Are we predictable?, How are we doing? or Empty. A choice fills in the time range, the sections and the name, and the user changes them freely; a later change of a template changes no report. A chart the unit's level does not have is left out of it
```

#### Amendment

None.

### P11

Outcome

```text
Templates belong to no report type: any type can hand in its own, the wizard then offers 'Start from' on its first step after Type, and leaves it out for a type without templates, such as Then & Now
```

#### Amendment

None.

### P12

Outcome

```text
A metrics report is created for several units at once. The wizard asks for the units last, so it offers the charts, settings and columns that every level has on which the user may create a report, with no named Cycle Time, no additional field, no choice of what Feature Size is drawn against and no Filtered Throughput. A unit that is refused, for whatever reason, is named with its reason while the others get their report
```

#### Amendment

```text
Decided by the host for several units (B4, 2026-12-30) in the same feature-delta; a host decision, not the maintainer's
```

```text
No unit is known while the sections are picked, and creating for several units needs Premium, so the free limit cannot refuse a unit there
```

### P13

Outcome

```text
Existing reports, Then & Now and metrics reports without settings, show the same data as before on screen and in their PDF, metrics reports without the controls on the charts, and saving one without a change changes nothing of it
```

#### Amendment

None.

## Scope

```text
The report wizard for one unit, for several units and for editing; the open report; the print page and the PDF
```

```text
View Data of Blocked over time on the Metrics tab
```

```text
The docs pages under docs/reports and docs/metrics, as far as each slice makes them wrong
```

```text
Limits by value and filter rules on a list, picking single items in time per state, percentiles of the user's own, item types and special causes as a setting, the small tiles, forecasts, a fixed past period, templates users make themselves, landscape set by the app
```

```text
The REST addresses of reports: what is new is offered over GraphQL only
```

## Decisions

```text
All decisions M1 to M21 and E1 to E16 of docs/feature/epic-6299-metrics-report/feature-delta.md hold, with V1 to V16 of its last section winning (maintainer, 2026-12-26 to 2026-12-29)
```

#### Status

Confirmed


```text
The table 'Which chart has which setting' there, as changed by V10 to V15, is the closed list of settings (maintainer, 2026-12-26 and 2026-12-29)
```

#### Status

Confirmed


```text
The sketches under 'Approved sketches' are binding for layout and wording, without the button that adds a percentile (maintainer, 2026-12-29)
```

#### Status

Confirmed


```text
Templates to start from are a matter of any report type, not of the metrics report (maintainer, 2026-12-29)
```

#### Status

Confirmed


```text
The three templates hold the charts of V16 (maintainer, 2026-12-29)
```

#### Status

Confirmed


```text
Notes in the PDF are a setting of every report, whatever its type (maintainer, 2026-12-29)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
Story 6999, first part: a user sets up what the Cycle Time Scatterplot, Work Item Aging and Feature Size show in their report and gives any section a title of their own; those charts have no controls on the report page any more
```

#### Promises

P1

P2

P3

P4

P13

#### Depends on

None.

#### Slice work

None.

### S2

```text
Story 6999, second part: a user sets up every other chart that has a choice, filtered throughput included; no chart on the report page has controls any more
```

#### Promises

P1

P2

P3

P4

P13

#### Depends on

S1

#### Slice work

None.

### S3

```text
Story 7000: a section shows the list of the items behind its chart, on the report page as in the PDF, with the columns, order and number of rows the user picks
```

#### Promises

P2

P4

P5

P6

P7

P8

P9

P13

#### Depends on

S2

#### Slice work

None.

### S4

```text
Story 7001: a user starts from a ready-made template, and creates a metrics report for several units at once
```

#### Promises

P10

P11

P12

P13

#### Depends on

S3

#### Slice work

None.
