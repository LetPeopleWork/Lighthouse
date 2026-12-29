# Acceptance brief: epic\-6299\-b\-settings\-lists\-templates

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Settings of a section open under its own row in the step Sections, one section at a time, with no dialog; a section without settings shows no settings control at all.
```

```text
Shows only the opening of one or two sections in a probe; does not prove that every one of the 23 charts behaves so, nor the no-dialog layout beyond what a capture shows.
```

yes

no

None.

#### E2

##### Promises

P1

```text
Each chart offers in its settings exactly the controls the table of which chart has which setting gives (V10 to V15): regular percentiles 50, 70, 85, 95 only; filtered throughput only with Premium and a forecast filter on the unit; a section added newly starts as the chart looks on the Metrics tab.
```

```text
Per-chart control sets are only seen for the charts a probe opens; the Premium and forecast-filter gate needs a licence and unit fixture; the equality with the Metrics tab needs a second capture of that tab.
```

yes

no

None.

#### E3

##### Promises

P2

```text
The open report and its PDF show each chart as it was set, also after a reload of the page and for another reader of the same report.
```

```text
A reload in one browser and a second reader need two sessions in the probe; a single session shows the saved state only, not what another reader's browser draws.
```

yes

yes

None.

#### E4

##### Promises

P2

```text
The same chart can be in a report several times, each copy with its own settings; the copies' names in the step, on the page and in the PDF tell them apart; a section title of the user's own stands on the page and in the PDF instead of the chart name, empty means the chart's name, and the step always shows the chart's name.
```

```text
Shows that the names are present and differ in a sample, not that they are clear to a stranger; a renamed term is followed only if the probe changes the terminology; the title rule is checked on the cases a probe enters.
```

yes

no

None.

#### E5

##### Promises

P2

```text
The Metrics tab looks and works as before: the same charts, the same controls, and creating or editing a metrics report changes nothing on it.
```

```text
Sameness needs a baseline capture of the Metrics tab from before the change; the probe compares only what it captured then and now.
```

yes

no

None.

#### E6

##### Promises

P3

```text
On the open report and in its PDF no chart has a switch, selector or clickable legend; what it shows comes from the report's settings alone, the legend says what is drawn, and values on hover and the items behind a point can still be looked at on the page.
```

```text
A PDF read as text cannot show a clickable legend or a switch; a hover check needs a pointer in a rendered page, so a probe that reads only the markup proves absence in markup, not in the view.
```

yes

no

None.

#### E7

##### Promises

P4

```text
A section set to a named Cycle Time that was deleted since says so in its section; a section set to filtered throughput whose unit has no filter any more says so too; the report still opens and the other sections still show.
```

```text
The probe must delete the named Cycle Time and the unit filter through the public surface first; the outcome of a deletion made elsewhere is not seen, and the wording is judged by the reader only once it is on screen.
```

yes

yes

None.

#### E8

##### Promises

P4

```text
A setting this version does not know is kept when the report is edited and saved; a setting that a chart does not have is refused when asked for, and nothing is stored.
```

```text
A setting unknown to this version cannot be created from the public surface, so keeping it needs a seeded stored value; the refusal is seen only through a direct request, not through any screen.
```

yes

yes

None.

#### E9

##### Promises

P5

```text
Each section shows its chart, the list of the items behind it, or both, never neither; the list shows exactly the items the chart stands on, the ones View Data shows for it on the Metrics tab; a chart without items behind it offers no list.
```

```text
Equality with View Data needs the same unit and range captured on both tabs; a chart with no items must be known in advance to be looked for, so a probe may miss a chart that has none.
```

yes

no

None.

#### E10

##### Promises

P6

```text
The user picks a section's list columns from the fields Lighthouse knows of an item, additional fields included, orders by any picked column ascending or descending, and shows all items or the first N; a sensible set of columns is there at the start.
```

```text
The set of known fields is seen only as far as the picker offers it; the order of rows for each direction is checked on the captured values, not on every field's type.
```

yes

no

None.

#### E11

##### Promises

P6

```text
A list shows nothing about a person unless the user picks a field that holds one.
```

```text
Which fields hold a person is known to the product, not to the probe; the probe sees a person only in a field it knows to be one, so an unlabelled person field could pass unseen.
```

yes

no

None.

#### E12

##### Promises

P7

```text
Items without a value in the column a list is ordered by come last in both directions; a list shortened to N says how many items there are in all; an empty list says so and is shown; a list that leaves out items the reader may not open says how many; a field deleted since is left out.
```

```text
Each case needs its own data set (no value, a hidden item, a deleted field, an empty list); a probe over one report covers only the cases it creates, and the hidden-items case needs a second reader without access.
```

yes

yes

None.

#### E13

##### Promises

P8

```text
The PDF prints a section's list with its rows and columns, up to the count set, below its chart; a list that does not fit on the page goes on to the next page with its header row repeated.
```

```text
Page breaks depend on the PDF engine and the browser; the probe reads the exported file, so a break that only a rendered view shows (a chart cut at a page edge) is not seen.
```

yes

no

None.

#### E14

##### Promises

P9

```text
Blocked over time gets a list of the items blocked today, and on the Metrics tab View Data shows the same items.
```

```text
Shows the list and the View Data for one unit and day; whether 'blocked today' matches the product's own blocked rule needs a known blocked fixture the probe may not have.
```

yes

no

None.

#### E15

##### Promises

P10

```text
The step Start offers 'Start from' with Daily, Are we predictable?, How are we doing? or Empty; a choice fills in the time range, the sections and the name, the user changes them freely, and a later change of a template changes no report already made; a chart the unit's level does not have is left out.
```

```text
The later-change-of-template rule needs a changed template, which a probe cannot change from outside; the level-based omission needs units at two levels; the probe sees what the wizard fills, not what a template change would do to an existing report.
```

yes

yes

None.

#### E16

##### Promises

P11

```text
Any report type can offer its own templates; the wizard then offers 'Start from' on its first step after Type, and leaves it out for a type without templates, such as Then & Now.
```

```text
Only the types the product ships are visible from outside; a type with its own templates cannot be made from a probe, so the made-up-type case is proven by the tests alone.
```

yes

no

None.

#### E17

##### Promises

P12

```text
A metrics report is created for several units at once; the wizard offers only the charts every picked unit has, and no named Cycle Time; a unit that already has its one free report is refused with the reason while the others are created.
```

```text
Needs at least two units with different charts and one unit at its report limit; a probe with one unit cannot show the intersection or the partial creation.
```

yes

yes

None.

#### E18

##### Promises

P13

```text
Existing reports, Then & Now and metrics reports without settings show the same data as before on screen and in their PDF; metrics reports show no chart controls; saving one without a change changes nothing of it.
```

```text
'The same data as before' needs a baseline captured before the change; a probe compares only the reports it has captured then and now, and the byte-level no-change of a save is seen only as far as the saved form is exported.
```

yes

yes

None.

### Waivers

None.

## Charter

None.

## Examination

None.
