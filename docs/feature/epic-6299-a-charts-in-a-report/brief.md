# Product brief: epic\-6299\-a\-charts\-in\-a\-report

## Request

```text
Epic 6299 Custom Metric Reports, first half: a new report type on the Reports foundation. The user picks a time range and chooses from all the charts Lighthouse already offers (the large widgets of the Metrics tab), building their own report. Sections are picked from groups with a search, in one step that every report type shares. The report can be exported as PDF. Stories 6997 and 6998.
```

## Work

L

```text
People put the charts they need into one report, always current, and hand it on as a PDF
```

### Rework

None.

## Promises

### P1

Outcome

```text
The step Sections of the report wizard lists only what is in the report, in its order. 'Add sections' opens a picker that stays open until Done; an added section goes to the end; each can be moved up and down, with mouse or keyboard, and removed. An empty list says 'No sections yet' and the wizard does not save without a section
```

#### Amendment

None.

### P2

Outcome

```text
The picker finds a section by its name in the organisation's own words, in every group; without a match it says 'No section matches'. It groups the sections by category when at least two different categories are offered, with the number of sections of each, and is a plain list otherwise. Headings do not depend on what the search finds, except that a category without a match is hidden
```

#### Amendment

None.

### P3

Outcome

```text
The step and its picker are the same for every report type and know none of them. Then & Now offers its five metrics as a plain list, starts with all five and their numbers as before, and cannot have one twice. A removed metric keeps its values, numbers and settings, and adding it brings them back. When editing, a metric that was not captured for the report cannot be added and the picker says why
```

#### Amendment

None.

### P4

Outcome

```text
Existing Then & Now reports look the same on screen and in their PDF, and saving one without a change to its sections changes nothing of it
```

#### Amendment

None.

### P5

Outcome

```text
A user who may edit a unit creates a report of the new type for it: a number of days back (1 to 3650, 90 at first) and any of the large charts of the Metrics tab that the unit's level has, in groups named as on the Metrics tab. The same chart can be in it more than once. A chart the level does not have is not offered and is refused when asked for
```

#### Amendment

None.

### P6

Outcome

```text
An open metrics report shows its sections in the chosen order at full width, each chart under the name the picker gives it, with the look and numbers the Metrics tab shows for the same days. Its header names the days covered and when the unit's data was last updated. Opened on a later day it covers the days up to that day; no number is stored
```

#### Amendment

```text
the maintainer, approved sketches of 2026-12-29
```

```text
The approved sketch names the chart 'Cycle Time Scatterplot' in the picker and above the section, where the Metrics tab shows only 'Cycle Time'
```

### P7

Outcome

```text
Each section loads on its own: its title with a spinner while it loads, 'Could not load' with Retry when it fails, while the others still show. A number of an earlier range is never shown as current
```

#### Amendment

None.

### P8

Outcome

```text
A metrics report can be renamed, edited, noted on and deleted like a Then & Now report, under the same permissions, and a save on an outdated report is refused as today. A section of a kind or chart this version does not know is skipped when shown and kept when edited
```

#### Amendment

None.

### P9

Outcome

```text
The free version allows one metrics report per unit, beside its one Then & Now report. The type step says so for a type whose one report exists already, before the wizard is filled in
```

#### Amendment

None.

### P10

Outcome

```text
Until a type can be created for several units, or exported, the app does not offer that for it: the wizard for several units offers Then & Now only
```

#### Amendment

None.

### P11

Outcome

```text
A metrics report can be exported as PDF, alone or together with other reports: upright pages with the sections one below the other in the report's order, two charts on an A4 or Letter page, each with its title, and on every page the unit, the days covered and the day of printing, in the light theme with the charts fully drawn. A section that does not fit whole moves to the next page. The page sets no paper size and no direction, so the reader can still choose landscape in the print dialog; a chart is then neither cut off nor split. Then & Now pages in the same PDF look as before
```

#### Amendment

```text
the maintainer, 2026-12-29, after trying the PDF
```

```text
One chart left half of an upright page empty: optimize for portrait and put two per page as a default
```

### P12

Outcome

```text
The PDF is made only when every section has an answer that arrived after the export started. When a section cannot be loaded, no PDF is made, and the message names that section and offers Retry
```

#### Amendment

None.

### P13

Outcome

```text
Whether a report's notes are printed in its PDF is a setting of every report, whatever its type: the step Sections offers 'Include notes in the PDF' and 'With author names' above the name, off at first. The notes then follow the last section. A Then & Now report keeps the choice it has
```

#### Amendment

None.

## Scope

```text
The report wizard for one unit, for several units and for editing; the Reports tab and the open report; the print page and the PDF export
```

```text
The usage-data events 'A report was created' and 'A report was opened' name the new type; its sections are not sent
```

```text
The docs pages under docs/reports and docs/settings/usagedata.md, as far as each slice makes them wrong
```

```text
Settings of a chart, lists of items, templates to start from and metrics reports for several units at once: the second half of the Epic (Stories 6999, 7000, 7001)
```

```text
The small tiles of the Metrics tab, forecasts as sections, filters, a fixed past period, presenting, sending reports
```

```text
The REST addresses of reports: what is new is offered over GraphQL only
```

## Decisions

```text
All decisions M1 to M21 and E1 to E16 of docs/feature/epic-6299-metrics-report/feature-delta.md hold, with V1 to V6, V17 and V18 of its last section winning, a later one over an earlier one (maintainer, 2026-12-26 to 2026-12-29)
```

#### Status

Confirmed


```text
The sketches under 'Approved sketches' are binding for layout and wording: steps Type, Start, Sections; remove button instead of checkboxes; picker dialog; full-width sections. In the PDF two charts stand on a portrait page, not one (maintainer, 2026-12-29, V3, V6 and V17)
```

#### Status

Confirmed


```text
Templates to start from are a matter of any report type, not of the metrics report. They come in the second half; nothing built here may stand in their way (maintainer, 2026-12-29)
```

#### Status

Confirmed


```text
A report stores what to show, never a number; the browser asks the flow metrics for the numbers as the Metrics tab does (ADR-305, maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
Notes in the PDF are a setting of any report, not of a type (maintainer, 2026-12-29, V7)
```

#### Status

Confirmed


```text
Two charts per page in the PDF, the notes right after the last chart (maintainer, 2026-12-29, V17)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
Story 6997, first part: the sections of a Then & Now report are added from a picker with a search, moved and removed, in a step any report type can use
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
Story 6997, second part: a user creates a report from the charts they pick and a number of days back, and opens it
```

#### Promises

P1

P2

P4

P5

P6

P7

P9

P10

P13

#### Depends on

S1

#### Slice work

None.

### S3

```text
Story 6998: a metrics report is exported as PDF, two charts on an upright page
```

#### Promises

P11

P12

P4

P10

P13

#### Depends on

S2

S4

#### Slice work

None.

### S4

```text
Story 6997, third part: a user changes a metrics report: its name, its days back and its sections
```

#### Promises

P8

P1

P4

P13

#### Depends on

S2

#### Slice work

None.
