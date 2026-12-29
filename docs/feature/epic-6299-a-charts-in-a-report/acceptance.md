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


### S2

##### Covers

P5

```text
Ask what a new report may hold, for a unit of the lowest level and for an upper unit.
```

```text
The metrics report offers the 22 or 23 charts of the Metrics tab on that level; Then & Now offers none.
```

```text
The user can pick every chart their level has, and none it lacks.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_unit\_is\_offered\_exactly\_the\_charts\_its\_level\_has

```text
The charts are answered in another order.
```

###### Obligations




##### Covers

P1

P5

```text
Create a report over 1, 90 and 3650 days, with one chart twice and with every chart of each level, last first.
```

```text
The report reads back with the charts in the order asked, an id for each place, and days that end today, today included.
```

```text
The report holds what was picked, in that order.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_new\_report\_holds\_the\_picked\_charts\_in\_their\_order\_over\_the\_days\_up\_to\_today

None.

###### Obligations










##### Covers

P5

```text
Create a report with two charts and look at what is stored.
```

```text
The number of days back and the two charts with their ids are stored, and nothing else.
```

```text
The report stays up to date, because no day and no number is kept.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

The\_row\_of\_a\_new\_report\_holds\_the\_days\_back\_and\_the\_charts\_and\_nothing\_else

None.

###### Obligations

None.

##### Covers

P5

P6

```text
Read the same report on the day it was made and half an hour into the next day of the instance.
```

```text
The first covers 5 Jul to 2 Oct 2026, the second 6 Jul to 3 Oct 2026.
```

```text
Opened later, the report covers the days up to that day.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_report\_read\_on\_a\_later\_day\_covers\_the\_days\_up\_to\_that\_day

None.

###### Obligations


##### Covers

P5

```text
Ask for a report without a section, with an unknown chart, with a chart of another level, over 0 days and over 3651 days.
```

```text
Each is refused with its own reason and nothing is stored.
```

```text
The user is told why, and no broken report appears.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_report\_that\_could\_not\_be\_shown\_is\_refused\_with\_its\_reason\_and\_not\_stored

```text
Two reasons apply at once and the other one is named.
```

###### Obligations



##### Covers

P4

P5

```text
Send the content of one type under the other, or a metrics report without days and charts, for one unit and for several.
```

```text
The request is answered as invalid and nothing is stored.
```

```text
No report of a mixed kind can appear among the user's reports.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_request\_that\_mixes\_two\_types\_is\_an\_invalid\_request\_and\_stores\_nothing

```text
The words of the message are unhelpful.
```

###### Obligations

None.

##### Covers

P13

```text
Create a report without a choice about notes, and one with notes and the names of their authors.
```

```text
The first reads as no notes and stores no choice; the second keeps the choice in the words a Then & Now report uses.
```

```text
The notes choice works for this type as for the other.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

The\_choice\_about\_notes\_is\_kept\_for\_a\_metrics\_report\_too

```text
Notes that are turned off explicitly are stored in other words.
```

###### Obligations


##### Covers

P5

```text
Read a report of a later version that holds an unknown kind of section, an unknown chart and a chart of another level.
```

```text
The known sections are answered with their ids, and the stored report is unchanged.
```

```text
The report opens with what this version can show, and loses nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_report\_of\_a\_later\_version\_opens\_without\_what\_is\_unknown\_and\_reading\_leaves\_its\_row\_alone

```text
Nothing is written to the log about what was skipped.
```

###### Obligations


##### Covers

P5

```text
Read and list a report whose range is a fixed period, a word, or days that are no number.
```

```text
Reading it is refused as made by a later version, and the list still names it.
```

```text
The user never sees numbers for days nobody chose, and can still find the report.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_report\_whose\_range\_cannot\_be\_read\_is\_listed\_and\_says\_that\_a\_later\_version\_made\_it

```text
The range is missing altogether, or is a stored 0, and a default is taken.
```

###### Obligations

None.

##### Covers

P9

```text
On the free version, read what may be created with no report, with a Then & Now report and with one of each, and ask for a second metrics report.
```

```text
The full types are named, creation is blocked only when all are full, the first metrics report is made and the second refused.
```

```text
A user of the free version gets one metrics report beside their Then & Now report.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

The\_free\_version\_allows\_one\_report\_of\_each\_type\_and\_names\_the\_types\_that\_are\_used\_up

None.

###### Obligations

None.

##### Covers

P10

```text
Read the choices for several units, and ask for a metrics report on two units.
```

```text
Only Then & Now is offered; each unit is answered that the type is not supported, and nothing is stored.
```

```text
Nobody is offered something that cannot be made yet.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_metrics\_report\_is\_neither\_offered\_nor\_made\_for\_several\_units\_at\_once

None.

###### Obligations

None.

##### Covers

P4

```text
Read a Then & Now report together with the content of a metrics report.
```

```text
It is answered as before, and has no metrics content.
```

```text
An existing Then & Now report stays what it was.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_then\_and\_now\_report\_holds\_no\_days\_back\_and\_no\_charts

None.

###### Obligations

None.

##### Covers

P5

P9

```text
Ask for the list, the choices and a whole metrics report in one request.
```

```text
All of it is answered without an error.
```

```text
No page is refused for asking too much.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

A\_page\_may\_ask\_the\_list\_the\_choices\_and\_a\_whole\_report\_in\_one\_request

```text
The cost of the request rises but stays below the limit.
```

###### Obligations

None.

##### Covers

P5

P9

P13

```text
Compare the answers the browser tests use with those the server gives.
```

```text
They are the same.
```

```text
What the browser tests prove holds with the real server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

The\_answers\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

None.

###### Obligations

None.

##### Covers

P6

```text
Open a report with three charts, the scatterplot twice, where the organisation renamed its terms.
```

```text
The charts show in the chosen order under their picker names, once each, for the days the server names; the header names the days and the last update.
```

```text
The user reads the report as it was put together, and knows what it covers.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

shows its charts in the chosen order\, one of them twice\, each once under its name in the organisation\'s words\, for the days the server names

```text
The order is reversed, because this report reads the same both ways; the rows about upper units, loading, failures and scrolling catch that.
```

###### Obligations

None.

##### Covers

P6

```text
Open a report of an upper unit with its finished items, its started items and their size, first while its data loads and then loaded.
```

```text
Both times the charts are named after the level's own items, and the totals above the finished and the started ones count them by the same word.
```

```text
The user reads the words of their level, in the title and in the total.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

names the charts of a unit on an upper level after that level\'s own items\, and counts them by that word

```text
The word for the size is wrong inside the body of the chart.
```

###### Obligations

None.

##### Covers

P6

```text
Open the explanation of a chart in a report.
```

```text
The explanation opens; there is no list of data, no trend and no rating.
```

```text
The report is for reading, and still explains its charts.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

explains a chart\, and has none of the Metrics tab\'s list\, trend and rating

```text
The same controls are there under other labels.
```

###### Obligations

None.

##### Covers

P7

```text
Open a report while the answers of its sections are held back one by one.
```

```text
Each section shows its title and a spinner until its own answer is there.
```

```text
A slow section keeps no other from being read.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

shows each section\'s title and a spinner until its own answer arrives

None.

###### Obligations

None.

##### Covers

P7

```text
Open a report where two of three sections fail, then press Retry.
```

```text
The two say that they could not load, the third shows, and Retry asks exactly the two failed questions again.
```

```text
The user knows what is missing and can get it back.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

says which sections could not be loaded while the others show\, and Retry asks again only what failed

None.

###### Obligations

None.

##### Covers

P7

```text
Open a report while its unit cannot be read, then press Retry once.
```

```text
Every section says that it could not load, and all come back after the Retry.
```

```text
One press brings the report back.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

says that every section could not be loaded when the unit cannot be read\, until Retry reads it

None.

###### Obligations

None.

##### Covers

P7

```text
Open a report with one section 0.9 screens below what is in view and one 3 screens below, then scroll.
```

```text
The near one loads, the far one waits with its spinner until it comes near.
```

```text
A long report opens quickly.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

asks for a section only once it comes within one screen of what is in view

```text
The reach is any other distance from 0.9 up to 3 screens.
```

###### Obligations

None.

##### Covers

P6

```text
Open a report of a later version of which no section is known.
```

```text
It says that this version can show none of the sections.
```

```text
The user is not left with an empty page.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

says so when this version knows none of its sections

None.

###### Obligations

None.

##### Covers

P5

P6

```text
Compare the charts the page can draw with those the server offers, for the lowest level and for upper levels.
```

```text
They are the same charts, each once.
```

```text
Every chart that can be picked can also be shown.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.test\.ts

are exactly those the server offers a unit on the \%s side of the structure

```text
A name is tied to the wrong chart.
```

###### Obligations




##### Covers

P1

P5

```text
Choose Metrics, enter 30 days, add four charts with one of them twice, remove one, move one up, create.
```

```text
The steps are Type, Start and Sections; 90 days stand there at first; Create waits for a chart; the days and the charts are sent as listed, and the new report opens.
```

```text
The user gets the report they put together.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

goes from Type to Start to Sections\, starts with 90 days and no chart\, and sends the days and the charts as they are listed

```text
Pressing Create twice quickly sends two reports.
```

###### Obligations

None.

##### Covers

P5

```text
Enter 0, 3651, -5, 1.5 and nothing, then 1 and 3650.
```

```text
For the first five, Next is disabled and the field says 'Choose 1 to 3650 days'; for the last two, Next works and the words are gone.
```

```text
The user learns at once which numbers are possible.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

goes on only with a whole number of days from 1 to 3650\, and says so at the field for any other

None.

###### Obligations

None.

##### Covers

P5

```text
Go to the name with 90 days and with 1 day, then type a name and change the days again.
```

```text
The name reads 'Metrics, last 90 days', then 'Metrics, last day', and the typed name stays.
```

```text
The name fits the report, and one's own name is never overwritten.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

names the report after its days until the user names it

```text
A name that was emptied comes back after the days change.
```

###### Obligations

None.

##### Covers

P2

P5

```text
Open the picker on a unit of the lowest level with six renamed terms, and on an upper unit.
```

```text
The charts stand in the three groups of the Metrics tab with the number of each, in its order, under names in the organisation's words.
```

```text
The user finds a chart where and as they know it from the Metrics tab.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

offers the charts on the Metrics tab of a unit \$unit\, in the same groups

```text
The organisation renamed Work Item or Feature and the picker keeps the default word.
```

###### Obligations

None.

##### Covers

P5

P13

```text
Fill in a metrics report with notes in the PDF, change to Then & Now and back, then create.
```

```text
Days, charts and name start afresh each time; the notes choice stays and is sent with the names of the authors.
```

```text
Nothing of one type ends up in the other, and the notes choice is made once.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

starts anew when the type changes\, and keeps only the choice about notes\, which it sends

```text
Notes without the names of their authors are not sent for this type.
```

###### Obligations

None.

##### Covers

P4

P9

```text
Open the wizard with both types free and create without changing anything.
```

```text
Then & Now is chosen, and its report is sent exactly as before the new type existed.
```

```text
Users of Then & Now notice no difference.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

starts on Then \& Now while it is free\, and sends such a report as it always did

```text
A Then & Now report the user changed is sent differently; the existing tests of its steps hold that.
```

###### Obligations

None.

##### Covers

P9

```text
Open the wizard on the free version when one of the two types has its one report.
```

```text
The full type cannot be chosen and says why by its name; the other one is chosen and Next works.
```

```text
The user knows before filling anything in, and can still create the other type.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

says that the free version allows no second \$taken report\, and starts on \$free

```text
The sentence stands under the wrong type.
```

###### Obligations

None.

##### Covers

P10

```text
Open the wizard for several units.
```

```text
Then & Now is the only type.
```

```text
Nobody picks a type that would be refused.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

offers Then \& Now alone when a report is created for several units

None.

###### Obligations

None.

##### Covers

P13

```text
Save a report with notes and names, with notes without names, and with notes turned off.
```

```text
Each choice is stored in its own word, which other versions read.
```

```text
The choice made is the one the report keeps.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfAreKeptTest\.cs

The\_choice\_is\_stored\_in\_words\_other\_versions\_read

```text
Notes without names, or turned off explicitly, are kept wrongly for a metrics report alone; this test uses a Then & Now report.
```

###### Obligations


##### Covers

P13

```text
Read and rename a report whose notes choice this version has no word for.
```

```text
It reads as no notes, and the stored choice stays.
```

```text
No name is printed by mistake, and the later version finds its choice again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfAreKeptTest\.cs

A\_choice\_of\_a\_later\_version\_reads\_as\_no\_notes\_and\_stays

None.

###### Obligations


##### Covers

P4

P13

```text
Read a Then & Now report of an older version, choose notes, then change something else.
```

```text
It prints no notes at first, and keeps the choice after the other change.
```

```text
An existing Then & Now report keeps the choice it has.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

A\_report\_from\_before\_prints\_no\_notes\_until\_chosen\_and\_an\_edit\_about\_something\_else\_keeps\_the\_choice

None.

###### Obligations


##### Covers

P13

```text
Fill in the step Sections for a made-up type that knows nothing about notes, and choose notes without names.
```

```text
The choice stands between the sections and the name, and is sent once it was touched.
```

```text
Every type of report has the notes choice.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

stand above the choice for the notes and the name\, and the choice is sent once touched\, though the type knows of none

None.

###### Obligations


##### Covers

P5

```text
Look at the layer of every type of the reports module.
```

```text
Each one is placed in its layer, the new ones included.
```

```text
Nothing visible; later changes to reports stay cheap.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

EveryReportsType\_LivesInItsLayer\_AndNoneIsLeftUnderServices

None.

###### Obligations


##### Covers

P5

```text
Compare what the compiled reports module reaches, and who reaches it, with the lists of what is allowed.
```

```text
Reports reaches flow metrics through its public entry only, and flow metrics never reaches reports.
```

```text
Nothing visible; later changes to flow metrics do not break reports.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

AReportsListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P6

```text
The organisation calls Work Item Age 'Waiting Age'; draw the Load Balance Matrix.
```

```text
Its age axis reads 'Total Waiting Age'.
```

```text
The user reads their own word on the axis.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/LoadBalanceMatrixChart\.test\.tsx

names its age axis in the organisation\'s own word

```text
The other axis and the labels of the averages keep a fixed abbreviation.
```

###### Obligations

None.

##### Covers

P7

```text
Change the days of a section that shows its chart, hold the new answer back, let it fail, then press Retry.
```

```text
While it loads only the title and a spinner stand there, without the total or drawing of the days before; the failure shows 'Could not load' and Retry, also without the old total; then the new answer appears.
```

```text
The user never takes a number of earlier days for a current one.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.test\.tsx

shows nothing of the days before while the answer for other days is on its way\, nor when that fails\, until Retry brings it

```text
Reading the same days again hides the chart meanwhile.
```

###### Obligations

None.

##### Covers

P7

```text
Change the days of a Cycle Time Scatterplot that counts an outlier, while one of its two answers is held back and then fails.
```

```text
The count of outliers is gone from beside the title while it loads and after it failed.
```

```text
The user sees no count of earlier days and no control without a chart.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.test\.tsx

counts the outliers beside its title only while the chart itself is there

None.

###### Obligations

None.

##### Covers

P6

```text
Open the chart of finished items of a unit on the lowest level and of one above it, outside of any report.
```

```text
The total counts Work Items on the lowest level and Features above it, as the title does.
```

```text
The user reads one word for the items in title and total, on the Metrics tab too.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ThroughputOutsideTheTab\.test\.tsx

draws a bar per day for \%s\, counts its items by their own word and opens those behind a bar

None.

###### Obligations

None.

##### Covers

P2

P6

```text
The organisation calls Work Item Age 'Ticket Age' and its items Tickets.
```

```text
The chart of the total age over time is called 'Tickets Total Ticket Age Over Time'.
```

```text
The user reads their own word for the age wherever the chart is named.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/utils\/charts\/chartWords\.test\.ts

calls \%s \%s everywhere

```text
A place takes the name of the chart from somewhere other than the one list of names.
```

###### Obligations

None.

##### Covers

P2

P5

```text
The organisation calls Work Item Age 'Waiting Age'; search the picker of a new metrics report for 'waiting age'.
```

```text
Both charts about it are found: the total over time and its process behaviour chart.
```

```text
The user finds every chart about the age by their own word.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

finds every chart about the age of the Work Items by the word the organisation has for it

None.

###### Obligations

None.

### S3

##### Covers

P12

```text
A report without any section, in time and after time ran out
```

```text
Ready both times
```

```text
The dialog opens only on a complete report, and a failure names every chart at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

is ready without any section\, as a report of another type is

```text
Sections are ignored altogether; the rows for sections on their way and failed catch that
```

###### Obligations


##### Covers

P12

```text
Any number of loaded sections up to ten, in time and after time ran out
```

```text
Ready both times
```

```text
The dialog opens only on a complete report, and a failure names every chart at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

is ready when every section is loaded\, even if time ran out meanwhile

```text
Sections are ignored altogether; the rows for sections on their way and failed catch that
```

###### Obligations


##### Covers

P12

```text
One to ten sections on their way among up to ten loaded ones, in any order
```

```text
Preparing in time, a failed part once time ran out
```

```text
The dialog opens only on a complete report, and a failure names every chart at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

waits for the sections on their way\, and has failed when they are not in in time

```text
A section tells that it is loaded while it holds an answer from before the export; the export from the open report catches that
```

###### Obligations


##### Covers

P12

```text
One to ten failed sections among up to ten loaded ones, in any order
```

```text
A failed part, in time and after
```

```text
The dialog opens only on a complete report, and a failure names every chart at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

has failed once a section failed and no other is on its way

```text
The message names the wrong chart; the exports from the list catch that
```

###### Obligations


##### Covers

P12

```text
One to ten failed sections with one to ten on their way and up to ten loaded, in any order
```

```text
Preparing in time, a failed part once time ran out
```

```text
The dialog opens only on a complete report, and a failure names every chart at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

does not tell a failed section while another is on its way\, until time runs out

```text
The message names only the first failed chart; the export with two failing charts catches that
```

###### Obligations


##### Covers

P11

```text
The PDF is made on real paper sizes, portrait and landscape, with long names, in Chromium, Firefox and a WebKit browser
```

```text
Two charts to a portrait page of A4 or Letter where both fit, one when the sheet is turned; no chart cut or split, one that does not fit whole stands on the next page; the notes follow the last chart; Then & Now pages of the size they have today
```

```text
The printed pages look right in the reader's browser
```

##### Disposition

NotTested

```text
The test browser lays nothing out, so where a browser breaks a page, and that two charts really fit on one, cannot be seen there. That is measured in real PDFs, by the host
```

host

##### Covers

P10

P11

P12

P13

```text
A reader has a metrics report with Work Distribution and Work Items Completed open, in the dark theme; its data is updated, and Export PDF is pressed while the unit's settings and then the names of the parents are on their way
```

```text
The print dialog stays shut while either is on its way and opens once after the last. The charts follow each other in the report's order and the notes with their authors follow the last one, with no page break asked for between them. The line on top names the unit, the report, the last 10 days with their dates and the time of printing. The figures and parent names are the new ones, each title stands once, in dark ink, in a box 95 mm high that is never split, and the paper is asked for a margin only. One usage event is noted, the export of a metrics report
```

```text
The PDF shows the report as it is now, its charts one below the other, with its notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

has its charts one after the other in the report\'s order and then the notes\, none on a sheet of its own\, all as the server answers now and not as the page still shows them

```text
Two charts do not fit on one page of paper, which only a real PDF shows, the box is of the wrong width, or a chart kind other than these two keeps an answer of the screen
```

###### Obligations


##### Covers

P12

P11

```text
A report of three charts is exported from the list; one chart fails at once and one never answers. After the failure Retry is pressed with the server answering again
```

```text
Nothing is said before 33 seconds. Then one message names both charts, not the one that loaded, and says that no PDF was made; no dialog opens. Retry asks the server again and prints all three charts with the new figures, and only the export that printed is noted as usage
```

```text
The reader knows which charts to remove or to try again, and never waits for ever
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

is not made when one chart fails and another never answers\: both are named once the time for three charts is up\, and Retry asks again

```text
The further two seconds for each further report are not given, or the clock is off by less than about two seconds
```

###### Obligations



##### Covers

P12

```text
A report of Work Item Aging, Cycle Time Scatterplot and Work Distribution is exported while the risk, the blackout periods and the parents' names cannot be read; then Retry with the server answering again
```

```text
No dialog opens and all three charts are named as not loaded. Retry prints all three charts with the parent's name and no bare id
```

```text
A printed chart never lacks something without a word
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

is not made of charts that lack what the screen can do without\: their risk\, their blackout days or the names of their parents

```text
Retry prints the aging chart without its risk colours or the scatterplot without its blackout days although both could be read
```

###### Obligations


##### Covers

P4

P10

P11

```text
A reader whose system wants motion exports a Then & Now report alone, then together with a metrics report that also names a chart this version does not know
```

```text
One dialog. The metrics report has each chart that is known, one after the other with no page break asked for between them, under its own line and with its bars at full height at the moment of printing; the sheets of the Then & Now report have the same text and line as when it was exported alone
```

```text
Reports of both kinds go into one PDF, and Then & Now prints as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

goes with a Then \& Now report into one PDF\, fully drawn at once and without a chart only a later version knows\, and leaves the sheets of the other as they are alone

```text
The look of the Then & Now pages changes without its text or its sheets changing, or a chart kind that is not a bar chart is still moving
```

###### Obligations

None.

##### Covers

P12

```text
The print page of a metrics report is opened by its address while one of its two charts cannot be read; then Retry with the server answering again
```

```text
The page names that chart and is not ready. Retry asks for that chart once more and not for the other, and the page becomes ready with both charts
```

```text
The print page says what is missing and mends itself on Retry
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

opened by its address names the chart that failed\, and Retry asks only for that one again

```text
Retry on this page does not ask again for a chart that lacks only its risk, blackout days or parents' names
```

###### Obligations


##### Covers

P11

```text
Everything the print pages are made of
```

```text
None of it reaches for the services of the app; it reads through what it is handed
```

```text
A print reads only what a print may read
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

is the read port it is handed\, never the app\'s services

```text
The print pages reach the usage reporter through more than the three charts that report a click; the rule about that is changed while the slice is built, and until then its present form forbids all of them
```

###### Obligations


##### Covers

P11

```text
A metrics report is exported by a reader who agreed to usage data
```

```text
The export itself is the only usage noted
```

```text
Printing counts as one export and as nothing else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

has its charts one after the other in the report\'s order and then the notes\, none on a sheet of its own\, all as the server answers now and not as the page still shows them

```text
A chart kind other than Work Distribution and Work Items Completed notes something when it is printed
```

###### Obligations


##### Covers

P12

```text
A report of three charts is exported while what each asks beside its figures cannot be read: the risk, the blackout days, the parents' names
```

```text
The export hears of each of these failures and names all three charts
```

```text
No chart asks for something the export knows nothing of
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

is not made of charts that lack what the screen can do without\: their risk\, their blackout days or the names of their parents

```text
One of the other twenty charts asks a service by itself; the general check over all 23 charts is a file the design has the crafter create
```

###### Obligations


##### Covers

P12

P10

```text
A Then & Now report and a metrics report are picked and exported as one PDF while one chart of the metrics report cannot be read; then Retry with the server answering again
```

```text
No print dialog opens. The dialog 'No PDF was made' names the chart by the name it is picked by, says that it could not be loaded, does not name the chart that loaded, and offers Cancel and Retry only. Retry asks again and the print dialog opens once, with the sheets of both reports
```

```text
The reader of a selection also learns which chart failed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

is not made of a selection when one chart fails\: the dialog names that chart\, and Retry asks again and prints once

```text
Two metrics reports of one selection each have a failing chart and only those of the first are named
```

###### Obligations


### S4

##### Covers

P1

P8

```text
A report a later version stored, with settings, a list and unknown members and sections, is only renamed; gets other days; has sections moved, added and removed; has two sections of the same chart change places; has a chart removed and added again over the longest range
```

```text
The row differs only in what was asked, member by member. Asked sections stand in the asked order with all they held, a new one gets a number above every stored one, sections this version does not show stand behind, and the list of section ids follows. The answer names the days and the shown sections as saved
```

```text
After a change the report shows what the user chose, and nothing a newer version stored is lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_change\_stores\_what\_was\_asked\_and\_keeps\_everything\_else

None.

###### Obligations









##### Covers

P1

P8

```text
In one change the last section is removed and another added; in the report of an upper unit a chart only upper units have is kept and added
```

```text
The added section gets an id the report never had, the kept ones keep theirs, and the upper unit holds its own chart twice
```

```text
An added chart is a new section and does not take over what a removed one held
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_changed\_report\_holds\_the\_charts\_its\_unit\_has\_each\_with\_an\_id\_of\_its\_own

None.

###### Obligations


##### Covers

P8

P13

```text
A metrics report is saved with another choice about notes in the PDF, and nothing said about days and sections
```

```text
The new choice is answered and stored, and the rest of the row stays as it was apart from the name
```

```text
The choice whether notes are printed can be changed on a metrics report too
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

Another\_choice\_about\_notes\_is\_stored\_and\_changes\_nothing\_else

None.

###### Obligations

None.

##### Covers

P1

P8

```text
A section the report does not hold, one of an unknown kind, one whose chart the level lacks, one given another chart, one named twice, no section left, an unknown chart, a chart the level lacks, 0 days and 3651 days
```

```text
Each is refused with its own reason, and the row stays as it was, its name included
```

```text
The user is told why the change was not saved, and the report stays as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_change\_that\_cannot\_be\_made\_is\_refused\_with\_its\_reason\_and\_changes\_nothing

```text
the reason named first differs when one request is wrong in two ways
```

###### Obligations



##### Covers

P8

```text
Other days and sections are saved on a report somebody else changed meanwhile
```

```text
The save is refused as outdated, with the answer the wizard is tested with, and the row stays
```

```text
Nobody overwrites another person's change without knowing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

Sections\_chosen\_on\_an\_outdated\_report\_are\_refused\_and\_the\_other\_persons\_choice\_stays

```text
two saves arriving at the same moment both succeed
```

###### Obligations

None.

##### Covers

P4

P8

```text
Charts sent for a Then & Now report, numbers of a metric sent for a metrics report, shown metrics sent for a metrics report
```

```text
Each is an invalid request and leaves the row as it was
```

```text
A Then & Now report is not touched by the settings of another type, nor the other way round
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_change\_meant\_for\_another\_type\_of\_report\_is\_an\_invalid\_request\_and\_changes\_nothing

```text
the Then & Now part sent for a metrics report is accepted
```

###### Obligations

None.

##### Covers

P8

```text
Days back are sent for a report that belongs to another unit
```

```text
The change is refused as not found
```

```text
A report can be changed only on its own unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

Charts\_for\_a\_report\_of\_another\_unit\_are\_answered\_as\_not\_found

None.

###### Obligations

None.

##### Covers

P8

```text
A change of a report over a fixed period, of one whose row names its days twice, and of one whose row names a setting twice
```

```text
Each is refused as made by a newer version, and the row stays as it was
```

```text
A report this version cannot read safely is left alone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_report\_this\_version\_cannot\_read\_safely\_is\_refused\_as\_made\_by\_a\_later\_one\_and\_not\_overwritten

None.

###### Obligations

None.

##### Covers

P8

P13

```text
The report types, the list, the report and a save of new days, order, charts and name are asked of the server
```

```text
The answers equal the sample the browser tests read, apart from the token a save makes anew
```

```text
What the wizard and the page are tested with is what users get
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

The\_answers\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

None.

###### Obligations

None.

##### Covers

P8

P13

```text
Edit is pressed on the page of a report over 45 days; the days are changed and the steps walked back to the type
```

```text
The wizard shows the stored charts in order, the notes choice, 45 days and the stored name. The name stays when the days change, and the type cannot be changed
```

```text
The user changes the report as it is and does not start again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChangingAMetricsReport\.test\.tsx

opens on the stored charts\, notes choice\, days and name\, keeps that name when the days change\, and locks the type

```text
the step for the type leaves out the other types
```

###### Obligations

None.

##### Covers

P1

P8

```text
A chart is moved up, one of two equal charts is removed and the same chart added again, the name and the days are changed, and the report is saved
```

```text
The new name, the days and the charts in the listed order are sent with the token as read, with an id only for stored sections. The page then shows the new name, days, charts and order
```

```text
The page shows the report as the user changed it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChangingAMetricsReport\.test\.tsx

sends the new days and the charts as they are listed\, by their ids where they were stored\, and shows the report as saved

```text
the page shows something wrong for a moment before the report is read again
```

###### Obligations



##### Covers

P8

```text
Edit is pressed in the list of reports, only the name is changed, and the report is saved
```

```text
The wizard starts with what is stored. Only the name and the token are sent, no days and no sections, and the list shows the new name
```

```text
A report can be renamed from the list without touching its content
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChangingAMetricsReport\.test\.tsx

renames the report from the list\, and says nothing about its days and charts

```text
days and sections are sent after a move that was moved back
```

###### Obligations


##### Covers

P8

```text
A save is refused for an unknown section, for a section named twice, and because somebody else changed the report
```

```text
The wizard stays open with the entered name and charts and names the reason; an outdated save reads as it does for Then & Now
```

```text
The user learns why nothing was saved and loses no work
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChangingAMetricsReport\.test\.tsx

says why a save was refused and keeps what was entered\, also when somebody else changed the report meanwhile

```text
the words name a section but do not help the user
```

###### Obligations

None.

##### Covers

P8

```text
Somebody without the right to change the unit creates, changes or deletes a report
```

```text
It is refused and nothing is stored or removed. The right is judged before the report is looked up, so its type makes no difference
```

```text
Only those who may change a unit change its reports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportChangesOverGraphQlTest\.cs

Without\_the\_right\_to\_change\_nothing\_is\_stored\_or\_removed

```text
the right is judged by the type of the report, since the example is a Then & Now report
```

###### Obligations

None.

##### Covers

P8

```text
Somebody who may change a unit writes, changes and removes notes on a report
```

```text
The notes are stored, changed and removed by code that knows no type
```

```text
Notes work on a metrics report as on any other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

Someone\_who\_may\_change\_a\_unit\_writes\_changes\_and\_removes\_notes\_on\_any\_level

```text
notes are refused for one type of report, since the example names no metrics report
```

###### Obligations

None.

##### Covers

P8

```text
A stored metrics report is deleted
```

```text
It is gone from the unit
```

```text
A metrics report can be deleted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsWithoutGraphQlTest\.cs

A\_stored\_metrics\_report\_is\_listed\_opens\_without\_content\_and\_can\_be\_deleted

None.

###### Obligations

None.

##### Covers

P8

P1

```text
Any run of up to 20 adds, removals and moves on 1 to 8 stored charts, some of them unknown to this version, with the days changed or not
```

```text
The listed charts are sent in the listed order, with an id for exactly those that were stored and none twice. A stored chart this version cannot name is sent once with its id. Days and charts are left out when both are as they were, also after a move that was moved back
```

```text
However the user rearranges the charts, the report holds what the wizard lists and loses nothing the wizard cannot show
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportChangeLaws\.test\.ts

is the listed charts in the listed order\, with an id for exactly those that were stored\, and nothing about days and charts while they are as they were

```text
a chart this version cannot name is sent at another place among the others
```

###### Obligations





##### Covers

P8

```text
Open a metrics report at its own address, press Delete and confirm.
```

```text
The list of the unit's reports opens without it; the deleted report is not asked for again, and the page never says that it no longer exists.
```

```text
The user lands on the list and sees no message about a report they just deleted.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/ChangingAMetricsReport\.test\.tsx

leads to the list without it\, and neither asks for it again nor says that it no longer exists

```text
The loading look of the report shows for a moment before the list opens, without a question to the server.
```

###### Obligations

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

#### E21

##### Promises

P6

```text
An open metrics report shows its sections in the chosen order at full width, each chart under the name the picker offers it by, with the look and numbers the Metrics tab of the same unit shows for the same days. Its header names the days covered, ending today and as many as chosen, and when the unit's data was last updated.
```

```text
Compared on the charts, texts, values and drawings reached with demo data; a wider report may draw more axis ticks and lines, and hover details and data shapes the demo set does not have are not compared.
```

None.

None.

None.

#### E22

##### Promises

P11

```text
A metrics report exported as PDF has upright pages with the sections one below the other in the report's order, two charts on an A4 or Letter page, each with its title, and on every page the unit, the days covered and the day of printing, in the light theme also when the app is dark, with the charts fully drawn and none cut off or split; a section that does not fit whole moves to the next page. Exported together with Then & Now reports, those pages look as before.
```

```text
The PDF is produced by Chromium only; WebKit, Firefox and the print dialog are not observed. Then & Now pages are compared by text and page count, not pixel by pixel.
```

None.

None.

None.

#### E23

##### Promises

P13

```text
The step Sections of a metrics report's wizard offers 'Include notes in the PDF' above the report name, off at first; ticking it brings 'With author names', already ticked. A report made without touching it exports a PDF with no note. With notes included, the PDF prints the report's notes after the last section, with author names when that is ticked and without them when it is not. The saved choice is still set after reload and when the report is edited.
```

```text
Read from the PDF text of one browser engine with a few short notes; long notes that span pages, and report types that do not exist yet, are not observed.
```

None.

None.

None.

#### E24

##### Promises

P8

```text
After Delete on a metrics report's own page and confirming, the reader is on the list of reports, the report is gone from it, and nothing tells the reader that the report no longer exists.
```

```text
Seen for the deleting reader only, in one browser engine; a message that shows and vanishes very quickly may be missed, and others who have the deleted report open are not covered.
```

None.

None.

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
metrics-reports-show wizard: sections numbered in order; Add sections picker stays open after each Add until Done; new ones at end; moved by click and keyboard only and removed; emptied list says 'No sections yet' and Create greyed; saved report and reload show chosen order including a chart twice. Picker: categories with counts, search keeps headings, hides empty category, 'No section matches'; renamed terms (Lead Time, Output, Load, Waiting Age, Tickets) shown and found; Then&Now picker plain list. Days start 90; 0 and 3651 refused in UI and GraphQL RANGE_OUT_OF_BOUNDS, 1 and 3650 accepted; reports on levels 1,2,3. Notes box off at first, ticking gives With author names ticked; stored and kept in edit.
```

### E2

met

#### Observations

```text
metrics-reports-show wizard: sections numbered in order; Add sections picker stays open after each Add until Done; new ones at end; moved by click and keyboard only and removed; emptied list says 'No sections yet' and Create greyed; saved report and reload show chosen order including a chart twice. Picker: categories with counts, search keeps headings, hides empty category, 'No section matches'; renamed terms (Lead Time, Output, Load, Waiting Age, Tickets) shown and found; Then&Now picker plain list. Days start 90; 0 and 3651 refused in UI and GraphQL RANGE_OUT_OF_BOUNDS, 1 and 3650 accepted; reports on levels 1,2,3. Notes box off at first, ticking gives With author names ticked; stored and kept in edit.
```

### E3

met

#### Observations

```text
wizard probe section 10: Then & Now step and picker are the same component: five metrics with numbers, plain list without heading, 'in report' ones have no Add button; Load removed after ticking Average, report saved, edit re-adds Load at end with Average still ticked and its captured values shown; stored captures kept.
```

### E4

met

#### Observations

```text
before probe, report with WIP captures removed from its row: picker shows 'WIP <Not captured for this report>' with no Add button, also when searched; other metrics stay addable.
```

### E5

met

#### Observations

```text
metrics-reports-show before: five Then & Now reports made by the previous version (notes with names, without, none, nothing chosen, own order): page text, PDF text and page count, REST answer and stored row unchanged under this version; edit wizard shows each notes choice; Save without change keeps page, PDF with its notes, stored content (only concurrencyToken changes).
```

### E6

met

#### Observations

```text
metrics-reports-show wizard: sections numbered in order; Add sections picker stays open after each Add until Done; new ones at end; moved by click and keyboard only and removed; emptied list says 'No sections yet' and Create greyed; saved report and reload show chosen order including a chart twice. Picker: categories with counts, search keeps headings, hides empty category, 'No section matches'; renamed terms (Lead Time, Output, Load, Waiting Age, Tickets) shown and found; Then&Now picker plain list. Days start 90; 0 and 3651 refused in UI and GraphQL RANGE_OUT_OF_BOUNDS, 1 and 3650 accepted; reports on levels 1,2,3. Notes box off at first, ticking gives With author names ticked; stored and kept in edit.
```

```text
metrics-reports-show change: rename, days and sections edit, note add (there after reload) stored; reader Sam sees only Export, GraphQL create/edit/delete and REST delete refused; second save on outdated report refused 'This report was changed by someone else. Reload to see their changes.' for metrics and Then&Now, nothing lost. Stored row with unknown kind s90 and unknown chart s91 opens and keeps both after rename, move and add.
```

### E7

met

#### Observations

```text
metrics-reports-show charts: per level, picker offers the tab's large charts under the same group names; on levels 2 and 3 it also offers Estimation vs. Cycle Time, which that unit's tab does not show (public docs: the tab hides it when no estimation field is configured; report section says 'No estimates to show'). Charts titled as in picker incl. 'Cycle Time Scatterplot' (tab 'Cycle Time'), also after reload; values and drawings match tab apart from axis ticks and a tab hover label. After 7 new items the unsaved report showed 38 instead of 31, as the tab did; stored row holds only days and sections. Wrong-level and unknown charts refused on create and edit (CHART_NOT_ON_THIS_LEVEL, UNKNOWN_CHART), stored row unchanged.
```

### E9

met

#### Observations

```text
metrics-reports-show charts: per level, picker offers the tab's large charts under the same group names; on levels 2 and 3 it also offers Estimation vs. Cycle Time, which that unit's tab does not show (public docs: the tab hides it when no estimation field is configured; report section says 'No estimates to show'). Charts titled as in picker incl. 'Cycle Time Scatterplot' (tab 'Cycle Time'), also after reload; values and drawings match tab apart from axis ticks and a tab hover label. After 7 new items the unsaved report showed 38 instead of 31, as the tab did; stored row holds only days and sections. Wrong-level and unknown charts refused on create and edit (CHART_NOT_ON_THIS_LEVEL, UNKNOWN_CHART), stored row unchanged.
```

### E10

met

#### Observations

```text
metrics-reports-show slow: failing section 'Could not load.' with Retry, held section a spinner, others drawn; Retry brings it back; after days 90 to 30 and 30 to 60 with held or failing answers no old number was shown.
```

### E11

met

#### Observations

```text
metrics-reports-show change: rename, days and sections edit, note add (there after reload) stored; reader Sam sees only Export, GraphQL create/edit/delete and REST delete refused; second save on outdated report refused 'This report was changed by someone else. Reload to see their changes.' for metrics and Then&Now, nothing lost. Stored row with unknown kind s90 and unknown chart s91 opens and keeps both after rename, move and add.
```

### E12

met

#### Observations

```text
metrics-reports-show change: rename, days and sections edit, note add (there after reload) stored; reader Sam sees only Export, GraphQL create/edit/delete and REST delete refused; second save on outdated report refused 'This report was changed by someone else. Reload to see their changes.' for metrics and Then&Now, nothing lost. Stored row with unknown kind s90 and unknown chart s91 opens and keeps both after rename, move and add.
```

### E13

met

#### Observations

```text
metrics-reports-show free: without Premium the type step says 'Community includes 1 Metrics report per Team. Delete it, or use Premium for unlimited reports.' and greys that type before anything is filled, Then&Now still creatable, a second of each refused over GraphQL REPORT_CAP_REACHED. Wizard for several units offers only Then & Now and created 3.
```

### E14

met

#### Observations

```text
metrics-reports-show free: without Premium the type step says 'Community includes 1 Metrics report per Team. Delete it, or use Premium for unlimited reports.' and greys that type before anything is filled, Then&Now still creatable, a second of each refused over GraphQL REPORT_CAP_REACHED. Wizard for several units offers only Then & Now and created 3.
```

### E16

met

#### Observations

```text
pdf probe 2,8 (scratch/pdf.log): dark app gives white A4 portrait pages; 3 charts on 2 pages, 23 charts on 12 pages (two per page), each with unit, days, 'Produced' time; landscape option gives 3 and 23 pages, one chart per page, none split; page states only @page margin 12mm; axis titles not found by text extraction are the rotated ones; 'Average = n' labels of some Process Behaviour Charts also not found.
```

### E17

met

#### Observations

```text
pdf probe 6-7: failing chart that had loaded gives 0 print calls and 'Work Items Completed could not be loaded, so no PDF was made. / Retry'; Retry after recovery prints once; after data change the PDF made from the open page shows Total 70 (page had 63).
```

### E18

met

#### Observations

```text
metrics-reports-show charts: per level, picker offers the tab's large charts under the same group names; on levels 2 and 3 it also offers Estimation vs. Cycle Time, which that unit's tab does not show (public docs: the tab hides it when no estimation field is configured; report section says 'No estimates to show'). Charts titled as in picker incl. 'Cycle Time Scatterplot' (tab 'Cycle Time'), also after reload; values and drawings match tab apart from axis ticks and a tab hover label. After 7 new items the unsaved report showed 38 instead of 31, as the tab did; stored row holds only days and sections. Wrong-level and unknown charts refused on create and edit (CHART_NOT_ON_THIS_LEVEL, UNKNOWN_CHART), stored row unchanged.
```

### E20

met

#### Observations

```text
metrics-reports-show before: five Then & Now reports made by the previous version (notes with names, without, none, nothing chosen, own order): page text, PDF text and page count, REST answer and stored row unchanged under this version; edit wizard shows each notes choice; Save without change keeps page, PDF with its notes, stored content (only concurrencyToken changes).
```

```text
metrics-reports-show pdf: dark app gives white upright A4 pages, two charts per page in report order, each titled, unit/days/produced line on every page, drawings not cut; 23 charts on 12 pages, landscape one per page none split; no notes when untouched, notes after last chart with names when ticked, without when names unticked; combined PDF with two Then&Now keeps their text and each its own notes choice; failing chart: no print, 'Work Items Completed could not be loaded, so no PDF was made. / Retry', Retry prints.
```

### E21

met

#### Observations

```text
metrics-reports-show charts: per level, picker offers the tab's large charts under the same group names; on levels 2 and 3 it also offers Estimation vs. Cycle Time, which that unit's tab does not show (public docs: the tab hides it when no estimation field is configured; report section says 'No estimates to show'). Charts titled as in picker incl. 'Cycle Time Scatterplot' (tab 'Cycle Time'), also after reload; values and drawings match tab apart from axis ticks and a tab hover label. After 7 new items the unsaved report showed 38 instead of 31, as the tab did; stored row holds only days and sections. Wrong-level and unknown charts refused on create and edit (CHART_NOT_ON_THIS_LEVEL, UNKNOWN_CHART), stored row unchanged.
```

### E22

met

#### Observations

```text
metrics-reports-show pdf: dark app gives white upright A4 pages, two charts per page in report order, each titled, unit/days/produced line on every page, drawings not cut; 23 charts on 12 pages, landscape one per page none split; no notes when untouched, notes after last chart with names when ticked, without when names unticked; combined PDF with two Then&Now keeps their text and each its own notes choice; failing chart: no print, 'Work Items Completed could not be loaded, so no PDF was made. / Retry', Retry prints.
```

### E23

met

#### Observations

```text
metrics-reports-show wizard: sections numbered in order; Add sections picker stays open after each Add until Done; new ones at end; moved by click and keyboard only and removed; emptied list says 'No sections yet' and Create greyed; saved report and reload show chosen order including a chart twice. Picker: categories with counts, search keeps headings, hides empty category, 'No section matches'; renamed terms (Lead Time, Output, Load, Waiting Age, Tickets) shown and found; Then&Now picker plain list. Days start 90; 0 and 3651 refused in UI and GraphQL RANGE_OUT_OF_BOUNDS, 1 and 3650 accepted; reports on levels 1,2,3. Notes box off at first, ticking gives With author names ticked; stored and kept in edit.
```

```text
metrics-reports-show pdf: dark app gives white upright A4 pages, two charts per page in report order, each titled, unit/days/produced line on every page, drawings not cut; 23 charts on 12 pages, landscape one per page none split; no notes when untouched, notes after last chart with names when ticked, without when names unticked; combined PDF with two Then&Now keeps their text and each its own notes choice; failing chart: no print, 'Work Items Completed could not be loaded, so no PDF was made. / Retry', Retry prints.
```

### E24

unmet

#### Observations

```text
metrics-reports-show free: without Premium the type step says 'Community includes 1 Metrics report per Team. Delete it, or use Premium for unlimited reports.' and greys that type before anything is filled, Then&Now still creatable, a second of each refused over GraphQL REPORT_CAP_REACHED. Wizard for several units offers only Then & Now and created 3.
```

```text
metrics-reports-show change, second run: same as first: right after confirming Delete on the metrics report's page the address is /levels/1/units/1/reports and the page reads 'Reports / This report no longer exists. / Back to Reports' instead of the list; a later view shows the list without the report.
```

product_violation

#### Waiver

None.
