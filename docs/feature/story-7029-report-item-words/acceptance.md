# Acceptance brief: story\-7029\-report\-item\-words

## Slices

### S1

##### Covers

P1

```text
Open a Then & Now report of a unit on a level whose items are called Initiatives, on the page and as the PDF document
```

```text
The closed line, the Throughput totals, the Arrivals totals and the note about no finished items name Initiative for one and Initiatives for several, never Work Item or Feature
```

```text
The reader sees the report speak of the unit's own items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

names its items with the words of the unit\'s level

None.

###### Obligations

None.

##### Covers

P1

```text
Export a report as PDF while the levels are still being read, and again when they cannot be read
```

```text
The PDF waits for the levels; a failed read counts as a failed read of the words, and Retry asks for the levels again
```

```text
A kept PDF never carries a stand-in word
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

The PDF of a report

None.

###### Obligations

None.

##### Covers

P2

```text
In a metrics report of a unit on the Initiatives level, have two copies of a chart told apart by the size measure: list the sections, show the report, open the section settings
```

```text
The section name, the section heading and the chosen measure read Initiatives Size
```

```text
The size measure is named like the size chart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

The size measure of a metrics report

None.

###### Obligations

None.

##### Covers

P3

```text
Open a Then & Now report of a unit on the lowest level, whose items are called Tickets
```

```text
The closed line, totals and note say Ticket or Tickets
```

```text
A unit of the lowest level keeps its own level's words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

names its items with the words of the unit\'s level\, on the page of the lowest level

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a Then and Now report of a unit, each item is named with the unit's own level word, singular and plural, both on the report page and in its PDF.
```

```text
Sees only the level word the unit shows; does not see a unit whose level word differs from the seeded default, nor PDF pages beyond the first printed section.
```

yes

no

None.

#### E2

##### Promises

P2

```text
The size measure of a metrics report is named with the unit's own level item word, in the same way the size chart already names it.
```

```text
Sees the size measure label only; does not see tooltips, legends or secondary measures, and does not compare against a level with a custom word.
```

yes

no

None.

#### E3

##### Promises

P3

```text
A report of a unit on the lowest level names its items with that level's word, not with a word of a higher level.
```

```text
Sees one lowest-level unit; does not see a lowest level whose word is customised, nor a unit that sits on an intermediate level.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe metrics-reports-show words exit=0 on throwaway instance, 3 levels renamed: level 1 (Teams, first/lowest level) items Ticket/Tickets; level 2 (Portfolios) Initiative/Initiatives; level 3 (Programs) Theme/Themes. Then and Now report of level 1 unit Team Zenith, page: 'Tickets closed' ('33 Tickets closed', '31 Tickets closed'), 'Total 33 Tickets', 'Total started 29 Tickets' / 'Total started 30 Tickets'. No 'Work Items', 'Feature', 'Initiative' or 'Theme' word on that page. Its PDF (1 page, A4, read as real PDF): '33 Tickets closed    31 Tickets closed', 'Total started 30 / Tickets', 'Total 33 Tickets', 'Arrivals 1.00 per day' lines; no higher-level word.
```

```text
Then and Now report of level 2 unit Project Apollo, page: singular '1 Initiative closed' (both windows), 'Total 1 Initiative', 'Total started 1 Initiative'; no 'Work Items' or 'Feature'. Its PDF (1 page, real PDF): '1 Initiative closed', 'Total started 1 Initiative', 'Total 1 Initiative'. Level 3 Then and Now report of Program Artemis, page and PDF: '0 Themes closed', 'Total 0 Themes', 'Total started 0 Themes', 'No finished Themes in Then/Now' (zero case uses plural Themes).
```

### E2

met

#### Observations

```text
Metrics report on level 2 unit Project Apollo created by Alex in wizard (status 200, report 4, name 'Told apart'), two PBC Over Time sections; second set to Measure 'Initiatives Size'. Measure options listed: Throughput | Work Item Age | WIP | Cycle Time | Arrivals | Initiatives Size. Section row reads 'PBC Over Time (Initiatives Size)'. Rendered report chart shows title 'PBC Over Time (Initiatives Size)' and axis text 'Initiatives Size'. PDF page 1 (real PDF, 1 page) shows heading 'PBC Over Time (Initiatives Size)' and 'Initiatives Size' with its axis labels; 16 of 16 texts found on the page. Features Size chart itself not captured in this run.
```

### E3

met

#### Observations

```text
Probe metrics-reports-show words exit=0 on throwaway instance, 3 levels renamed: level 1 (Teams, first/lowest level) items Ticket/Tickets; level 2 (Portfolios) Initiative/Initiatives; level 3 (Programs) Theme/Themes. Then and Now report of level 1 unit Team Zenith, page: 'Tickets closed' ('33 Tickets closed', '31 Tickets closed'), 'Total 33 Tickets', 'Total started 29 Tickets' / 'Total started 30 Tickets'. No 'Work Items', 'Feature', 'Initiative' or 'Theme' word on that page. Its PDF (1 page, A4, read as real PDF): '33 Tickets closed    31 Tickets closed', 'Total started 30 / Tickets', 'Total 33 Tickets', 'Arrivals 1.00 per day' lines; no higher-level word.
```
