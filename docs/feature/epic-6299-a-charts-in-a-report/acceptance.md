# Acceptance brief: epic\-6299\-a\-charts\-in\-a\-report

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
In a real browser the step Sections of the report wizard lists only what is in the report, in its order. 'Add sections' opens a picker that stays open until Done, and each section added goes to the end. Sections move up and down by mouse and by keyboard alone and can be removed. An emptied list says 'No sections yet' and the report cannot be saved; the saved report shows the order that was chosen.
```

```text
Seen in one browser engine and for the moves tried. Screen reader wording and every list length are left to the tests.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
In the picker of a metrics report, a search by a section's name in the organisation's own words, after terms are renamed, finds it in every group, and a search matching nothing says 'No section matches'. The sections stand in the categories of the Metrics tab, each with the number offered; while searching, headings and numbers stay, except that a category without a match is hidden. The Then & Now picker is a plain list.
```

```text
No real report type offers exactly one category, or some sections with and some without one, so the plain-list rule for one category is seen only on Then & Now, which has none. The rest is left to tests with a made-up type.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
The wizards of Then & Now and of a metrics report show the same step and picker. A new Then & Now report starts with its five metrics and the same numbers as before, each can be in the report only once, and a metric removed, saved and added again comes back with its values, numbers and settings.
```

```text
That the step knows no report type cannot be seen from outside; it is left to the tests with a made-up type and to candidate review.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
Editing a Then & Now report for which a metric was not captured, the picker does not let that metric be added and says why.
```

```text
Needs a stored report lacking a capture, made by the version before or prepared in the throwaway database. Other reasons for a missing capture are not tried.
```

yes

None.

None.

#### E5

##### Promises

P4

```text
A Then & Now report made by the version before this feature, opened by this one, has the same page and the same PDF text and pages. Opening its edit wizard and saving without a change to its sections leaves what the public API answers and what is stored for it as before.
```

```text
Compares the reports the command creates, not every stored shape in the field; visual layout is judged from text, order and page count, not pixel by pixel.
```

yes

None.

None.

#### E6

##### Promises

P5

```text
A user who may edit a unit creates a metrics report on a unit of each level: the days back start at 90, 1 and 3650 are accepted, 0 and 3651 are not. The same chart can be added twice and both are saved and shown. A user who may only read the unit cannot create one, in the app or over the public API.
```

```text
Only the boundary values and one unit per level are tried; other inputs rest on tests.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
The picker offers exactly the large charts that the Metrics tab of the same unit's level has, under the same group names. Asking the public API to create or edit a report with a chart that level does not have, or with an unknown chart, is refused and nothing is changed.
```

```text
Compares names offered with the tab for the three levels of the demo set-up; an organisation with other levels is not tried.
```

yes

None.

None.

#### E8

##### Promises

P6

```text
An open metrics report shows its sections in the chosen order at full width, each with the title, look and numbers that the Metrics tab of the same unit shows for the same days. Its header names the days covered, ending today and as many as chosen, and when the unit's data was last updated.
```

```text
'Same look and numbers' is judged on the titles, texts, values and drawn chart of the charts compared, with demo data; hover details and data shapes the demo set does not have are not compared.
```

yes

None.

None.

#### E9

##### Promises

P6

```text
A saved metrics report holds the days back and the chosen sections and no number: after the unit's data changes, the report shows the new numbers without being saved again, as the Metrics tab does.
```

```text
Opening on a later day cannot be observed without moving the server's clock. That the days end on the day of opening is left to tests; only today's range and the absence of stored dates and numbers are seen.
```

yes

None.

None.

#### E10

##### Promises

P7

```text
While one section's answer is held back it shows its title and a spinner, and when it fails it shows 'Could not load' with Retry, while the other sections show their charts; Retry brings the section back. After the days back are changed, no number of the earlier range is shown as if it belonged to the new one.
```

```text
Holds back and fails the requests of chosen sections only, not of every chart; sections that share one request are expected to fail together.
```

yes

None.

None.

#### E11

##### Promises

P8

```text
A metrics report is renamed, edited, noted on and deleted in the app, and each change is still there or gone after reload; a reader without edit permission can open it but not change or delete it. A save made on a report that somebody else changed meanwhile is refused with the same message as for Then & Now and loses nothing.
```

```text
One pair of users and one order of two saves; other interleavings are not tried.
```

yes

None.

None.

#### E12

##### Promises

P8

```text
A report whose stored row holds a section of a kind or a chart this version does not know still opens and shows the others, and after an edit and save the unknown section is still stored.
```

```text
The unknown entry has to be written into the throwaway database by hand, so it stands for one possible shape of a later version's data.
```

yes

None.

None.

#### E13

##### Promises

P9

```text
Without a Premium licence a unit can have one metrics report beside one Then & Now report. For a type whose report exists, the wizard's type step says so before anything is filled in, the other type can still be created, and a second one asked for over the public API is refused.
```

```text
Seen on one unit; a licence that changes while the wizard is open is not tried.
```

yes

None.

None.

#### E14

##### Promises

P10

```text
The wizard for several units offers Then & Now only and creates it as before; no metrics report can be picked there.
```

```text
The export half of this promise no longer shows once the PDF of this feature exists. Whether the API refuses a metrics report for several units is not part of the promise as worded and rests on the tests.
```

yes

None.

None.

#### E15

##### Promises

P11

```text
A metrics report exported as PDF has one portrait page per section, in the chosen order, each with its title, the unit, the days covered and the day of printing, light even when the app is dark, with the chart fully drawn, none cut off or split. Exported together with Then & Now reports, those pages have the same text and page count as before.
```

```text
The PDF is produced by Chromium only. That WebKit (Linux and Mac app, Safari) and Firefox also give portrait pages without shrinking cannot be observed by the declared commands; it rests on the maintainer's trial and a hand check.
```

yes

None.

None.

#### E16

##### Promises

P11

```text
The printed page sets no paper size and no direction: printing the same document as landscape still gives one page per section with no chart cut off or split.
```

```text
Landscape is produced by a Chromium print option in place of a reader choosing it in the print dialog; the dialog itself and other browsers are not observed.
```

yes

None.

None.

#### E17

##### Promises

P12

```text
Exporting while a section's request fails, also after that section had loaded on screen, makes no PDF; the message names the section and offers Retry, and once it can load again Retry leads to a PDF with every section. A PDF made after the unit's data changed since the page was opened shows the new numbers.
```

```text
Fails chosen sections in one browser engine. That every single answer arrived after the export started is seen only through failures and changed data; the timing rule itself rests on tests.
```

yes

None.

None.

#### E18

##### Promises

P6

```text
In an open metrics report every chart stands under the name the picker offers it by, for example 'Cycle Time Scatterplot' where the Metrics tab shows only 'Cycle Time', also after reload. This title is the one intended difference from the Metrics tab; look and numbers for the same days are the same.
```

```text
Compares the names of the charts the units of the demo set-up offer and that are added; names of sections after terms are renamed are sampled, not tried for every chart.
```

None.

None.

None.

#### E19

##### Promises

P13

```text
The step Sections of a metrics report's wizard shows 'Include notes in the PDF' and 'With author names' above the report name, both off at first. A report made without touching them exports a PDF with no note. With the choice on, the exported PDF prints the report's notes after the last section, with author names when that is chosen and without them when it is not. The saved choice is still set after reload and when the report is edited.
```

```text
Read from the PDF text of one browser engine with a few short notes; long notes that span pages, and the choice on report types that do not exist yet, are not observed.
```

None.

None.

None.

#### E20

##### Promises

P13

```text
A Then & Now report keeps the choice it has: one made by the version before with notes included, with or without author names, or without notes, shows that same choice in its edit wizard, and after a save that does not touch it its PDF prints notes and names as before. In one PDF of several reports, each report's notes follow its own choice.
```

```text
Covers the stored choices the command creates on the old version, not every stored shape in the field; the combined PDF is tried for one mix of reports.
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
