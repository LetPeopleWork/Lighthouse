# Acceptance brief: epic\-6299\-a\-charts\-in\-a\-report

## Slices

### S1

##### Covers

P1

P3

```text
In an empty report of a made-up type press Add sections, add one section, another, and the first again, press Done, save, remove one of the two equal ones, then clear the name
```

```text
No sections yet and no saving at first; the picker stays open until Done; the sections stand in the order added, without a checkbox, and are saved so; removing one of two equal ones leaves the other; without a name nothing is saved
```

```text
The reader builds a report in one go and sees only what is in it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

are added in one go to the end\, the same one twice\, and saved in that order

```text
A number of an unsaved section is used again after the highest one was removed, which the design accepts
```

###### Obligations

None.

##### Covers

P2

```text
Open the picker over sections of two categories and one without; search a renamed word in other letter case, then a word no section has
```

```text
Speed (2), Load (2), Other (1) in this order; the search leaves one section under Speed (2); the unknown word finds nothing and the picker says No section matches
```

```text
The reader finds a section by the name they know
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

are picked from groups\, narrowed by a search for the names the reader sees

None.

###### Obligations

None.

##### Covers

P2

P3

```text
Open the picker with one section already in the report and one that cannot be added
```

```text
The one that cannot be added has no Add but its reason; the one in the report says in report and still has Add
```

```text
The reader knows why a section is not to be had
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

have no Add when they cannot be added\, and say why\; one that may repeat keeps it beside \'in report\'

```text
The reason stands in the picker, but not in the row of its section
```

###### Obligations

None.

##### Covers

P2

P3

```text
Open the picker of an empty report whose type has one category and whose sections may be there once; add the middle one of the three, then the last
```

```text
No heading; an added one says in report in place of Add; the keyboard goes to the next Add although an earlier one is left, then to Done
```

```text
A short list stays short, and nothing can be added twice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

are a plain list when all are of one kind\, and are added once when they may not repeat

None.

###### Obligations

None.

##### Covers

P1

```text
Move a section up and down and remove the first of two equal ones
```

```text
The order follows, the status line says the new place and the removal, the other equal one stays and is saved
```

```text
The reader orders the report and is told where a section went
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

are moved and removed one by one\, also when two of them are the same

None.

###### Obligations

None.

##### Covers

P1

```text
Remove all three sections with Enter
```

```text
The focus goes to the next remove button, then the previous one, then Add sections; then No sections yet and no saving
```

```text
The keyboard is never lost
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

are removed with the keyboard\, which goes on to the next one and at last to adding

None.

###### Obligations

None.

##### Covers

P13

```text
Open a report of a made-up type printed without author names, save, untick the notes, save
```

```text
The choice stands between sections and name and starts as the report has it; the first save sends no choice, the second does
```

```text
Every report can print its notes, whatever its type
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

stand above the choice for the notes and the name\, and the choice is sent once touched\, though the type knows of none

None.

###### Obligations

None.

##### Covers

P3

```text
Read every file of the shared step
```

```text
None names a report type; imports from the reports of a unit are only the step's own folder, the files directly beside the wizard and the hidden-text style
```

```text
A later type gets the same step
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

know no type of report\: they name none and import no part made for one

```text
Green from the start. Evidence: the moved files already keep the rule; the table of planted lines beside it shows what is refused. Still passes if a file reaches a type through a file directly in the wizard folder
```

###### Obligations


##### Covers

P2

```text
Ask for the groups of offered sections without, with one and with two categories, and with searches
```

```text
Plain list or groups in the order first named, Other last, counts of all offered, names only, any letter case, blanks ignored
```

```text
The reader gets headings only where they help
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPickingLaws\.test\.ts

the sections a picker lists \(eight rows\)

```text
Two rows, the key and the category not searched, are green on the empty shape; a planted search in the key and a planted empty group turned them red
```

###### Obligations






##### Covers

P2

```text
Generate up to 30 sections and a search
```

```text
Each match is in exactly one group, in the order offered, under the count of its whole category
```

```text
No section gets lost in the picker
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPickingLaws\.test\.ts

hold every match in exactly one group\, as offered\, under a heading that counts its whole category

```text
Groups stand in another order than first named; the row for two categories covers it
```

###### Obligations






##### Covers

P1

P3

```text
Generate a report with changed sections, a stored one nobody touched or a new one, the shown ones and up to 20 commands
```

```text
Every section stays with its numbers; the list is as asked; a move changes no hidden place
```

```text
Nothing of a report is lost by arranging it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPickingLaws\.test\.ts

are all kept with their numbers whatever is moved\, removed and added\; a move passes one shown section and no hidden one

None.

###### Obligations




##### Covers

P1

P3

```text
Go through the wizard of a new Then & Now report without touching its sections and create it
```

```text
Its five metrics with the starting numbers beside them, no checkbox in front; no sections are sent
```

```text
A new report starts as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

are its five metrics with their numbers\, and are not sent while nobody touched them

None.

###### Obligations

None.

##### Covers

P1

P3

```text
Untick a number of the first metric, remove it, add it again, create
```

```text
A plain list says in report four times and offers only the removed one; it comes back last with the number still unticked, and is sent so
```

```text
Removing is no loss
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

come back at the end with the numbers they had\, when removed and added again from a plain list

None.

###### Obligations

None.

##### Covers

P1

P3

```text
Remove the second metric, move the third up, create
```

```text
It is now 1 of 4; the removed one is sent at its old place and is not among the shown
```

```text
The place told is the place seen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

move past those in the report only\; a removed one is still sent in its place\, but not as shown

None.

###### Obligations

None.

##### Covers

P3

P4

```text
Edit a report that shows two of its metrics, rename it, save
```

```text
Only the two are listed; name, shown metrics and token are sent, no sections and no choice about notes
```

```text
Renaming a report changes nothing else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

are the shown ones alone\, and renaming the report changes none of them

None.

###### Obligations

None.

##### Covers

P3

```text
Edit a report that shows a metric it never captured; remove it and a captured one; open the picker
```

```text
Only the captured one can be added; the others read Not captured for this report
```

```text
The reader learns why a metric is not to be had
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

can be removed but not added when the report never captured them\, and the picker says so

None.

###### Obligations

None.

##### Covers

P3

P4

```text
Edit a report showing a metric without a panel; move and remove others; save
```

```text
The metric is neither listed nor offered and is sent as stored, at its place and as shown
```

```text
A newer version finds its metric again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

leave out a metric this version cannot show\, which stays as stored while the others move

None.

###### Obligations

None.

##### Covers

P1

P4

```text
Edit a report that shows only a metric without a panel
```

```text
No sections yet, and Save cannot be pressed
```

```text
Nobody saves a report that looks empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

are none yet when only such a metric is shown\, and the report cannot be saved

None.

###### Obligations

None.

##### Covers

P1

P3

```text
Remove a metric in the wizard for several units and create for one
```

```text
No checkbox in front of a metric; the removed one is not among the shown
```

```text
One step for one unit and for several
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

are removed as in the wizard for one unit\, and every unit gets the rest

None.

###### Obligations

None.

##### Covers

P13

```text
Tick Include notes, untick With author names, create
```

```text
WITHOUT_NAMES is sent
```

```text
The PDF prints what was chosen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

is sent with a new report once touched

```text
Green from the start. Evidence: with null handed on in place of the touched choice in the wizard's create, this test alone of the three went red
```

###### Obligations

None.

##### Covers

P13

P4

```text
Edit a report printed without author names, tick them, save
```

```text
It starts included without names; WITH_NAMES is sent
```

```text
A report keeps the choice it has
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

starts as the edited report has it\, and is sent once touched

```text
Green from the start. Evidence: with null in place of the touched choice in the wizard's save, and with the report's own choice dropped, it went red
```

###### Obligations

None.

##### Covers

P13

```text
Tick Include notes in the wizard for several units and create
```

```text
WITH_NAMES is sent
```

```text
All units get the same choice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

is sent once for all when a report is created for several units

```text
Green from the start. Evidence: with null in place of the touched choice in the wizard for several units, it went red
```

###### Obligations

None.

##### Covers

P1

P3

P4

```text
Edit a report that has a hidden captured metric before a shown one and shows a metric without a panel; add the hidden one and touch nothing else; save
```

```text
It stands last with its stored number ticked; all sections are sent with it at the end, the metric without a panel in its place and still shown
```

```text
A metric that comes back comes last, also in a report nobody arranged before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

come last with their own numbers when a hidden one is added and nothing else was touched\, and all are sent

None.

###### Obligations

None.

##### Covers

P3

```text
Give the guard six planted lines: a type's key, two imports from a type's folder, one of a type's panel part, and two allowed imports
```

```text
The first four are found, the last two are not
```

```text
A later type gets the same step
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

would be tied to a type by \%s\: \%j

```text
Green from the start: it proves the guard and not the step
```

###### Obligations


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
