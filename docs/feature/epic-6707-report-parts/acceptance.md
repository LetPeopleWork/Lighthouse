# Acceptance brief: epic\-6707\-report\-parts

## Slices

### S1

##### Covers

P1

P3

```text
A report is created for one unit and for several, once without a choice and once with chosen numbers, one of them named twice and a hidden metric naming none
```

```text
Without a choice: Cycle Time 85th and 50th, Throughput total and per day, WIP and Work Item Age median and max, Arrivals total and per day. With a choice: the chosen numbers, once each, in the order of the sections asked, Arrivals per day alone, the same for every unit
```

```text
Each new report shows the numbers its creator chose, or two per metric
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_new\_report\_says\_which\_numbers\_it\_shows

None.

###### Obligations

None.

##### Covers

P3

```text
A report is created by a caller that names no sections
```

```text
Every section is written out with its starting numbers, hidden ones too
```

```text
A later change of the starting numbers does not change a saved report
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsAreKeptTest\.cs

A\_report\_created\_without\_a\_choice\_stores\_the\_numbers\_it\_starts\_with

None.

###### Obligations

None.

##### Covers

P4

```text
A metric with a chosen number is hidden, shown again, then all its numbers are shown
```

```text
The choice comes back, other sections keep theirs, and the Then values are the ones captured on creation
```

```text
Hiding a number or a metric loses nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_number\_hidden\_with\_its\_metric\_comes\_back\_when\_the\_metric\_is\_shown\_again

None.

###### Obligations

None.

##### Covers

P2

```text
A report without sections is opened by a reader without write access and then renamed
```

```text
Every number of every metric in the usual order, before and after
```

```text
An old report looks as it did
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_report\_from\_before\_shows\_every\_number\_in\_the\_usual\_order\_also\_after\_it\_is\_renamed

None.

###### Obligations


##### Covers

P2

```text
A report without sections is renamed at the service port
```

```text
Only the name changes; the stored content is the same text as before
```

```text
A rename changes nothing else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsAreKeptTest\.cs

Renaming\_a\_report\_from\_before\_writes\_no\_sections\_and\_no\_notes\_choice

None.

###### Obligations


##### Covers

P1

P4

```text
One creation, a run for two units and an edit each ask for: no number of a shown metric, Arrivals included; a number the metric or Arrivals lacks; an unknown section; a section twice; no metric at all
```

```text
Each is refused with its own reason, for every unit of the run, and nothing is stored or changed; no metric shown is judged first
```

```text
The user learns why the choice is refused and the report stays as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_choice\_that\_cannot\_be\_shown\_is\_refused\_with\_its\_reason\_and\_changes\_nothing

None.

###### Obligations

None.

##### Covers

P6

```text
Two people save chosen numbers from the same version of a report
```

```text
The second is refused as changed meanwhile, and the numbers of the first stay
```

```text
Nobody overwrites the choice of somebody else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

Numbers\_chosen\_on\_an\_outdated\_report\_are\_refused\_and\_the\_other\_persons\_choice\_stays

None.

###### Obligations

None.

##### Covers

P6

```text
A report holding an unknown section between two known ones, unknown numbers, an unknown setting and an unknown notes value is opened and its numbers are changed
```

```text
It opens with the known sections and numbers; after the edit everything unknown is still stored and an unchanged entry is as it was
```

```text
A report of a later version opens and loses nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_report\_a\_later\_version\_saved\_opens\_without\_what\_is\_unknown\_and\_an\_edit\_of\_its\_sections\_keeps\_that

None.

###### Obligations






##### Covers

P6

```text
A report of a later version is edited by name and shown metrics only
```

```text
The unknown shown metrics stay behind the ones asked for; sections and notes choice stay as stored
```

```text
A metric of a later version is still shown after the next upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsAreKeptTest\.cs

An\_edit\_of\_name\_and\_shown\_metrics\_keeps\_everything\_a\_later\_version\_stored

None.

###### Obligations



##### Covers

P6

P2

```text
Six reports whose stored sections or notes choice have a shape this version does not expect are opened and renamed
```

```text
Each opens with every number, and the stored values stay as they were
```

```text
No stored shape stops a report from opening
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

A\_report\_with\_sections\_of\_another\_shape\_opens\_with\_every\_number\_and\_keeps\_them\_when\_renamed

None.

###### Obligations

None.

##### Covers

P1

P2

P3

```text
The choices for one unit and for several, a report with chosen numbers and one from before are asked with the fields the app selects
```

```text
The answers equal the sample the browser tests read
```

```text
The app understands what the server really answers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

The\_answers\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

None.

###### Obligations


##### Covers

P5

```text
The header is drawn for reports with: a hidden number that improved; one that is unchanged; one that got worse; several of one metric; nothing comparable but a hidden one worse, another without a Then; a metric switched off; Throughput hidden
```

```text
The groups follow the shown numbers. The warning names exactly the hidden numbers that got worse, as a line under the columns with an icon a screen reader skips, or is not there. The number of closed items stays
```

```text
The reader learns of a hidden number that got worse and of nothing else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the header of a report with hidden numbers

```text
The warning names Work Item Age by a word other than its panel title; the sketches show no such line
```

###### Obligations

None.

##### Covers

P1

P5

```text
The printed report is drawn from the answered report
```

```text
Each panel shows the chosen numbers on all three sides and no others; Arrivals keeps its own Throughput per day while the Throughput panel hides it; the warning is there
```

```text
The PDF shows what was chosen and the same warning
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the PDF of a report \> draws the chosen numbers and no others\, and the header\'s warning

None.

###### Obligations

None.

##### Covers

P2

```text
The printed report is drawn from an answered report made before the choice
```

```text
Every number in the usual order, no warning
```

```text
An old report prints as it did
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the PDF of a report \> draws every number of a report made before the choice\, in the usual order and without a warning

None.

###### Obligations

None.

##### Covers

P3

P1

```text
The step Sections is opened for a new report, for one unit and for several, and for an edit
```

```text
Each metric, Arrivals included, offers its numbers as a group named after it, the starting ones or those of the report ticked
```

```text
The creator sees and changes which numbers are shown
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the wizard\'s step for the sections of a report \> starts a new report for \%s with two numbers per metric

None.

###### Obligations

None.

##### Covers

P4

```text
Numbers are unticked and ticked, the metric is hidden and shown, the last number is unticked, the metric without a number is hidden and shown, and another number is ticked
```

```text
The choice survives hiding; a shown metric without a number says Choose at least one number and the step is not complete; a hidden one does not hold the step up; at the end every section is sent with its numbers
```

```text
The wizard does not save a shown metric without a number and says why
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the wizard\'s step for the sections of a report \> asks for a number while a shown metric has none\, and sends what was chosen

None.

###### Obligations

None.

##### Covers

P1

```text
The types of the reports module are checked
```

```text
Every new type sits in its declared layer
```

```text
None directly: the rules stay apart from storage and transport
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

ReportsModuleBoundariesArchUnitTest

None.

###### Obligations


##### Covers

P1

```text
What a browser may send as usage data is checked, lists included
```

```text
No text can be sent, only words of a closed list
```

```text
Usage data never carries a name or other text
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

UsageDataPayloadPurityTest

None.

###### Obligations


##### Covers

P2

```text
A report from before is opened for editing and only its name is changed
```

```text
The edit carries the new name and names no sections
```

```text
A rename leaves the numbers of an old report alone
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the wizard\'s step for the sections of a report \> sends no sections when an edit changes only the name

None.

###### Obligations

None.

##### Covers

P1

P4

```text
A report from before is opened for editing and one number is unticked
```

```text
The edit carries every section in order, the hidden one too, with the changed numbers
```

```text
A choice made on an existing report is saved, and no section moves
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the wizard\'s step for the sections of a report \> sends every section of an edited report in order\, hidden ones too\, once a number is changed

None.

###### Obligations

None.

### S2

##### Covers

P7

```text
Open the wizard's step on a new report, hide one section and move another up twice with the mouse, read what would be saved, then show the hidden one
```

```text
Before any move the sections stand in the usual order and nothing is said; the moved one swaps with its neighbour, hidden ones included; a polite message names the new place of five; what is saved while one is hidden names all five in the new order; the first cannot go up and the last cannot go down; the shown section is back in its place
```

```text
The creator moves a section and hears where it is
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

```text
Excluded on purpose: pressing a disabled end button is not exercised, because the press reaches no handler and such a check cannot fail; the disabled ends are the proof here, and that the draft is unchanged at an end is a case of the crafter's table of moves in sectionsDraft.test.ts
```

###### Obligations

None.

##### Covers

P7

```text
Move a section to both ends with the keyboard only
```

```text
Focus stays on the pressed button and goes to the row's other button at an end
```

```text
A keyboard user never loses their place
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

None.

###### Obligations

None.

##### Covers

P7

```text
Move a section on a new report for one unit, for several units, and on an edit
```

```text
The request names every section in the new order, hidden ones too, each with its numbers
```

```text
The saved report has the order the creator set
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

None.

###### Obligations

None.

##### Covers

P7

```text
Edit a report saved with its sections in another order
```

```text
The step lists the sections in that order
```

```text
The creator sees the order they saved
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

None.

###### Obligations

None.

##### Covers

P7

```text
Draw the PDF of a report whose sections were moved
```

```text
The panels (ReportPanels) follow that order; the header (ThenAndNowSummary) names metrics in that order within each group and in the warning
```

```text
The reader meets the metrics in the creator's order
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

```text
Excluded on purpose: a PDF of several reports has no case of its own, because each of its reports is drawn through the same report document as this one
```

###### Obligations

None.

##### Covers

P7

```text
Move a section to the top while hiding it, then show it again
```

```text
Both edits are saved and the report stores the section at the top
```

```text
A section shown again is where it was put
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionOrderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionOrderTest\.cs

```text
Passes before the change because the order is already kept. Seen failing under a deliberate break, then restored: an edit that reorders only the shown sections stored cycle-time, wip, throughput instead of throughput first
```

###### Obligations

None.

##### Covers

P2

```text
Open, print or rename a report nobody moved
```

```text
It keeps the usual order and a rename sends no sections
```

```text
Existing reports look the same until someone changes them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

None.

###### Obligations

None.

##### Covers

P2

```text
Read and edit stored sections with known and unknown entries, in any order
```

```text
Unknown entries are kept, every known section is read once, unchanged entries stay as stored
```

```text
Nothing a report stores is lost by reading or editing it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsAreKeptTest\.cs

An\_edit\_of\_name\_and\_shown\_metrics\_keeps\_everything\_a\_later\_version\_stored

None.

###### Obligations













##### Covers

P1

```text
Draw a report whose Arrivals shows Total alone and both in its PDF, and Per day alone as the report page draws it
```

```text
Arrivals draws the chosen lines and no others; the gap sentence always stays with its change mark on its row; the header judges the gap and the warning never names Arrivals
```

```text
The reader sees the chosen numbers of Arrivals and always the gap, on screen and in the PDF
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

the numbers of Arrivals on a report and in its PDF \> draws \$chosen\, keeps the gap and judges it\, and warns of nothing in Arrivals

None.

###### Obligations









##### Covers

P1

```text
Print a report whose Arrivals shows Per day alone and has no total
```

```text
No note about a missing value
```

```text
The reader is not told about a number that was not chosen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

the numbers of Arrivals on a report and in its PDF \> says nothing about a missing total that was not chosen

None.

###### Obligations



##### Covers

P1

```text
On a new report, untick Per day of Arrivals, then Total
```

```text
The request names Total alone; with neither ticked the step says to choose at least one number and cannot be completed
```

```text
The creator chooses the numbers of Arrivals and keeps at least one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

the numbers of Arrivals in the wizard \> sends the chosen number\, and asks for one once neither is ticked

None.

###### Obligations

None.

##### Covers

P1

P3

P2

```text
Ask what is offered, create for one and several units with and without chosen Arrivals numbers, ask for a lacking number and for none, read a report stored without Arrivals numbers
```

```text
Total and per day are offered and started; a chosen one is kept, for one report and for every unit of a run of two, as the chosen case of A_new_report_says_which_numbers_it_shows asks with per day alone; a lacking number and none are refused; the older report reads as both
```

```text
Arrivals has the same choice as the other metrics and older reports look the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

The\_answers\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

None.

###### Obligations

None.

##### Covers

P1

```text
Print a report with chosen Cycle Time, Throughput and WIP numbers
```

```text
The chosen numbers are drawn and a hidden one that got worse is named
```

```text
The other metrics show and warn as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

the PDF of a report \> draws the chosen numbers and no others\, and the header\'s warning

None.

###### Obligations


### S3

##### Covers

P8

```text
A report whose notes are printed without names is opened for its PDF
```

```text
The same lines without the name, and the name nowhere on the page, not even hidden
```

```text
The PDF shows the notes with their dates and nobody's name
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

leaves the author\'s name off the whole page when names are not wanted

None.

###### Obligations

None.

##### Covers

P8

```text
Notes are to be printed and the report has none
```

```text
The notes are asked for once, the PDF is ready and says nothing about notes
```

```text
No empty Notes heading in the PDF
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

says nothing about notes when the report has none

None.

###### Obligations

None.

##### Covers

P8

```text
Three reports on two levels in one PDF: with names, without names, not printed
```

```text
Each report's own table holds its notes after its panels, by its own choice, under its own unit's line; notes are asked for twice
```

```text
In a PDF of several reports each follows its own choice
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

follow each report\'s own choice and stay with their report

None.

###### Obligations

None.

##### Covers

P8

```text
On the Sections step of a new report, for one unit and for several, notes are turned on, then names off
```

```text
First box off and the second absent; both on after turning notes on; the boxes stand above Name; the request says nothing, then WITH_NAMES, then WITHOUT_NAMES
```

```text
Notes are off until chosen, names are on until switched off, for one unit and several
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

is off for a new report for \%s\, and turning it on includes the names until they are switched off

None.

###### Obligations

None.

##### Covers

P8

```text
In an edit the notes are turned off and on again
```

```text
The second box goes; NONE is sent; turned on again both are on and WITH_NAMES is sent
```

```text
Notes can be switched off again, and names come back with them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

sends that an edited report no longer prints its notes\, and brings the names back with the notes

None.

###### Obligations

None.

##### Covers

P8

```text
The server is asked for the three reports and the notes the browser tests read
```

```text
Exactly the content of the shared sample
```

```text
The app understands the server's real answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

The\_answers\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

None.

###### Obligations


##### Covers

P8

```text
A report is created with names, edited to without names, then switched off
```

```text
The row holds with-names, without-names, none
```

```text
Other versions of Lighthouse read the same choice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfAreKeptTest\.cs

The\_choice\_is\_stored\_in\_words\_other\_versions\_read

None.

###### Obligations

None.

##### Covers

P2

```text
A row holding an unknown word or another shape for the notes is opened, renamed, then given a choice
```

```text
Reads NONE, the stored value is untouched by the rename, and the new choice replaces it
```

```text
A report saved by a later version opens, prints no notes and loses nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfAreKeptTest\.cs

A\_choice\_of\_a\_later\_version\_reads\_as\_no\_notes\_and\_stays

None.

###### Obligations

None.

##### Covers

P8

```text
A report whose notes are printed with names is opened for its PDF while the cache still holds an older note, and the notes of now arrive later
```

```text
Not ready and nothing of the older note on the page while waiting; then after the last panel the heading Notes and the notes, newest first, line breaks kept, each kept on one page, with '2026-12-20 · Ann Example · edited 2026-12-21', and only the date where no author is known
```

```text
The PDF carries the notes as they are now, with who wrote them
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

waits for the notes as they are now\, never drawing older ones\, and prints them after the sections

```text
The older note were drawn for an instant before the fresh notes are asked for
```

###### Obligations

None.

##### Covers

P8

P2

```text
A report that prints no notes is opened for its PDF while notes cannot be read
```

```text
Ready, no notes asked for, nothing about notes. Green before the change; it guards that notes nobody wants never delay or stop a PDF
```

```text
Reports without the choice print as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

does not ask for notes nobody wants printed\, so they cannot stop the PDF

None.

###### Obligations

None.

##### Covers

P9

```text
Reading the notes fails once although an older note is in the cache, then Retry is pressed
```

```text
This report couldn't be loaded, so no PDF was made.; not ready; after Retry the notes are asked for again and printed
```

```text
No PDF without its notes, and a way to try again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

make no PDF\, and Retry asks for them again and then prints them

None.

###### Obligations

None.

##### Covers

P9

```text
The notes never arrive and the time allowed runs out
```

```text
This report couldn't be loaded, so no PDF was made., with Retry, and not ready
```

```text
The user is told that no PDF was made
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

count as a report that could not be loaded when they are not there in time

None.

###### Obligations

None.

##### Covers

P9

```text
The notes are answered with not allowed (403), not found (404) or made by a newer version (422)
```

```text
No PDF, the sentence that says why, and no Retry
```

```text
The user learns why and is not invited to try in vain
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

say why and offer no Retry when \%s

None.

###### Obligations

None.

##### Covers

P9

```text
In a PDF of three reports the notes of one cannot be read
```

```text
No PDF; the failure offers Retry and names that report and no other
```

```text
The user knows which report stopped the PDF
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

make no PDF when one report\'s notes cannot be read\, and that report is named

None.

###### Obligations

None.

##### Covers

P2

P8

```text
A report printing its notes with names, without names or not at all is opened for editing and only renamed
```

```text
The boxes show its choice; the change sent says nothing about notes
```

```text
Renaming a report changes nothing about its notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

opens an edit of a report that prints them \%s as it is\, and a new name alone sends nothing about notes

None.

###### Obligations


##### Covers

P8

P2

```text
createReport without and with a choice, createReports with one choice for two units, each report read back
```

```text
NONE without a choice; the choice given; the same choice for every unit
```

```text
A new report prints notes only when asked, and every unit gets the choice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

A\_new\_report\_says\_whether\_its\_notes\_are\_printed

None.

###### Obligations

None.

##### Covers

P2

P8

```text
A report from before is opened, renamed, given a choice, renamed and switched off
```

```text
NONE, NONE, WITH_NAMES, WITH_NAMES, NONE, and its sections stay as they were
```

```text
Only choosing changes whether notes are printed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

A\_report\_from\_before\_prints\_no\_notes\_until\_chosen\_and\_an\_edit\_about\_something\_else\_keeps\_the\_choice

None.

###### Obligations

None.

##### Covers

P8

```text
The PDF page is drawn with no router and without the app's services around it, only with the reads it is handed; the first read of the notes fails and the reader clicks Retry
```

```text
The page asks its own read port for the notes, twice in all, and then prints them. A page that navigates throws without a router, and one that takes its notes from the on-screen notes never asks the port, so either fails here. Which modules the print code imports is checked by the crafter's own reportPrint.enforcement.test.ts, which is not this row's test
```

```text
Making a PDF never moves the reader and never changes a note
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

make no PDF\, and Retry asks for them again and then prints them

None.

###### Obligations


##### Covers

P8

```text
The PDF page of a report with notes is drawn with a read port that answers three reads and nothing else: the report, the unit and the notes
```

```text
The page becomes ready and prints the notes with those three reads alone. A page that needs any other read, or a write, calls something the port does not have and does not become ready. The declared list of the port's members is checked by the crafter's own printReadPort.test.ts, which is not this row's test
```

```text
Making a PDF never changes anything on the server
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

waits for the notes as they are now\, never drawing older ones\, and prints them after the sections

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
For Cycle Time, Throughput, WIP and Work Item Age the creator of a Then & Now report chooses which numbers are shown, and that metric's panel on screen and in the PDF shows the chosen numbers and no others. Arrivals offers no choice of numbers.
```

```text
Text of rendered pages does not show how the choice looks or is clicked, or how the printed PDF file lays the panel out; only the combinations tried are seen.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A report made before this change shows the same numbers in the same order as before and prints no notes until someone changes its sections or its notes choice; renaming it changes none of these.
```

```text
A report created for the test by the new version is not a report made before the change; only a report in the old stored form shows this.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A new report starts with two numbers per metric: Cycle Time 85th and 50th percentile, Throughput total and per day, WIP median and max, Work Item Age median and max.
```

```text
What the creator sees pre-ticked in the wizard before saving is only visible to a person at the screen or a rendered wizard.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Whoever creates reports for several units makes the choice of numbers once, and every report created gets it.
```

```text
The single pass through the wizard is not clicked in a browser; answers for the created reports do not show how often the creator had to choose.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
When a shown metric has no number chosen, the wizard does not save and says 'Choose at least one number'.
```

```text
Without clicking in a browser, the disabled or refused save and the moment the message appears are only seen in a rendered wizard or by a person at the screen.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
Hiding a number deletes nothing: when it is shown again, its Then value is still there.
```

```text
Only the numbers hidden and shown again in the test are checked.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
The header sorts metrics into Improved and Got worse by the shown numbers only.
```

```text
Only the value combinations in the observed data are judged; how the header looks is seen only by a person at the screen.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
When a hidden number of a shown metric got worse, a visible line on screen and in the PDF says so and names metric and number (for example 'Not shown, but got worse: WIP (Average)'), also when nothing else can be compared. When no hidden number of a shown metric got worse there is no such line, and a metric switched off as a whole is not mentioned.
```

```text
Page text does not show that the line is visible to the eye, and data where a hidden number got worse while nothing else can be compared may not arise in the observed reports.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
A save made on an outdated report is refused as today, and nothing of the other person's sections, order or notes choice is lost.
```

```text
What the second person sees on screen at the refusal is not observed through answers alone.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
A report that a later version saved with sections or numbers this version does not know still opens, without them.
```

```text
No later version exists; a hand-made stored report only stands in for the shapes a later version might save.
```

None.

None.

None.

#### E11

##### Promises

P7

```text
The report and its PDF show the sections in the order the creator set, and a section that was hidden returns to its place when shown again.
```

```text
Rendered text shows the order but not the printed PDF file; only the orders tried are seen.
```

None.

None.

None.

#### E12

##### Promises

P7

```text
The creator moves sections up and down with the mouse or the keyboard, a screen reader hears the new place, and the first section cannot move up and the last cannot move down.
```

```text
Nobody clicks or tabs in a browser and no screen reader listens; mouse, keyboard, focus and spoken announcement are only seen by a person at the screen or with a screen reader.
```

None.

None.

None.

#### E13

##### Promises

P8

```text
When 'Include notes in the PDF' is on, the PDF prints the report's notes after its sections, each with its date and, where the author is known, the author's name; with 'With author names' off, without the name. When the choice is off or there are no notes, the PDF says nothing about notes. In a PDF of several reports each report follows its own choice.
```

```text
Rendered print-page text is not the PDF file, so page breaks and print layout are unseen.
```

None.

None.

None.

#### E14

##### Promises

P9

```text
When notes are to be printed and cannot be loaded, no PDF is made and the user is told that it failed; for a PDF of several reports the message names the report.
```

```text
A failing notes load has to be forced; without a browser, whether a PDF file is produced and what the user sees is only seen by a person at the screen.
```

None.

None.

None.

#### E15

##### Promises

P1

```text
For Arrivals in a Then and Now report, the Total number is shown on screen and in the PDF when the creator chooses Total, and is not shown when the creator does not choose it.
```

```text
Rendered page text shows whether the Total number appears, not how the choice looks or is clicked, and not how the printed PDF lays out the panel; only a person at the screen sees the control.
```

yes

None.

None.

#### E16

##### Promises

P1

```text
For Arrivals, choosing Per day shows or hides Arrivals per day and Throughput per day together, on screen and in the PDF.
```

```text
Rendered page text shows which numbers appear, not how the choice looks or is clicked, and not how the printed PDF lays out the panel; only a person at the screen sees the control.
```

yes

None.

None.

#### E17

##### Promises

P1

```text
The sentence about the gap between Arrivals per day and Throughput per day stays shown whatever numbers of Arrivals are chosen, on screen and in the PDF.
```

```text
Rendered page text shows that the sentence appears, not where it sits in the printed PDF file or how the panel looks; only a person at the screen or with the printed file sees the layout.
```

yes

None.

None.

#### E18

##### Promises

P3

```text
A new Then and Now report starts with Arrivals total and Arrivals per day.
```

```text
The boxes ticked in the wizard before saving are seen only by a person at the screen or in a rendered wizard; the saved numbers show what was kept, not what was pre-ticked.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
numbers.log sections 3-5: reports with one, some and all numbers show on page and real PDF only the chosen numbers for Cycle Time, Throughput, WIP, Total Work Item Age. Arrivals: Total only shows Total started and no per-day lines; Per day only shows Arrivals per day and Throughput per day and no Total; both shows all; neither per-day line when Per day is off. The gap sentence (started than finished per day) appears in every case, page and PDF.
```

```text
numbers.log sections 1-2: new report pre-ticked Cycle Time 85th+50th, Throughput Total+Per day, WIP Median+Max, Work Item Age Median+Max, Arrivals Total+Per day. WIP or Arrivals with no box ticked says 'Choose at least one number' and Create is greyed out and cannot be pressed; unticking the metric itself allows Create.
```

expectation_defect

#### Waiver

None.

### E2

met

#### Observations

```text
before.log (report-sections-show before): two reports with a note each made by the previous version, then opened by the current one: page (97 and 50 lines) and real PDF (104 and 57 lines) do not differ, no notes printed. Renaming via Edit report changed only the name; metrics shown, then window, captures unchanged; sections and notes choice stay unstored. A hand-altered later-version row (number p99, setting chart, metric flow-efficiency, section of kind text, notes choice with-initials, extra member) opens on page and PDF without them; rename kept them stored unchanged.
```

### E3

met

#### Observations

```text
numbers.log sections 1-2: new report pre-ticked Cycle Time 85th+50th, Throughput Total+Per day, WIP Median+Max, Work Item Age Median+Max, Arrivals Total+Per day. WIP or Arrivals with no box ticked says 'Choose at least one number' and Create is greyed out and cannot be pressed; unticking the metric itself allows Create.
```

### E4

met

#### Observations

```text
several.log: Create reports for three units, Sections step passed once (numbers, order, notes without names); 3 reports created; each stored with the same numbers, order and notes choice, its Edit report boxes show them, and its page shows only the chosen numbers.
```

### E5

met

#### Observations

```text
numbers.log sections 1-2: new report pre-ticked Cycle Time 85th+50th, Throughput Total+Per day, WIP Median+Max, Work Item Age Median+Max, Arrivals Total+Per day. WIP or Arrivals with no box ticked says 'Choose at least one number' and Create is greyed out and cannot be pressed; unticking the metric itself allows Create.
```

### E6

met

#### Observations

```text
numbers.log section 6: Average of WIP hidden then shown again: stored Then values stayed Average 6.8, Median 6, Min 4, Max 10 throughout; page shows Then Average 7 again after re-ticking.
```

### E7

met

#### Observations

```text
summary.log: header groups follow shown numbers (Cycle Time Improved although hidden 95th and 70th got worse; WIP Got worse although hidden Average and Min improved). Line 'Not shown, but got worse: Cycle Time (95th, 70th)' on page and PDF; ticking them turns Cycle Time to Mixed and removes the line. No hidden number worse: no line. WIP switched off with all numbers worse: not mentioned. Nothing comparable (CHANGE shows a dash): line 'Not shown, but got worse: Cycle Time (95th)' still on page and PDF.
```

### E8

met

#### Observations

```text
summary.log: header groups follow shown numbers (Cycle Time Improved although hidden 95th and 70th got worse; WIP Got worse although hidden Average and Min improved). Line 'Not shown, but got worse: Cycle Time (95th, 70th)' on page and PDF; ticking them turns Cycle Time to Mixed and removes the line. No hidden number worse: no line. WIP switched off with all numbers worse: not mentioned. Nothing comparable (CHANGE shows a dash): line 'Not shown, but got worse: Cycle Time (95th)' still on page and PDF.
```

### E9

met

#### Observations

```text
two-people.log: Alex saved new numbers, order and notes choice. Sam, with the wizard opened before that, hid Throughput, moved Arrivals and saved: refused with 'This report was changed by someone else. Reload to see their changes.'; a second Save refused too; stored numbers, order and notes choice stayed exactly Alex's. After reload Sam saw Alex's choices and could save.
```

### E10

met

#### Observations

```text
before.log (report-sections-show before): two reports with a note each made by the previous version, then opened by the current one: page (97 and 50 lines) and real PDF (104 and 57 lines) do not differ, no notes printed. Renaming via Edit report changed only the name; metrics shown, then window, captures unchanged; sections and notes choice stay unstored. A hand-altered later-version row (number p99, setting chart, metric flow-efficiency, section of kind text, notes choice with-initials, extra member) opens on page and PDF without them; rename kept them stored unchanged.
```

### E11

met

#### Observations

```text
order.log: Move buttons by mouse and by keyboard alone (Tab, Enter, Space) reorder sections; focus stays on a move button; status region text reads e.g. 'WIP is now 2 of 5', 'Arrivals is now 1 of 5'; first section Move up and last Move down greyed out. Page and real PDF use the order; Arrivals hidden and shown again returned to second place. No screen reader and no human eye ran; the status region text is what was captured.
```

### E12

met

#### Observations

```text
order.log: Move buttons by mouse and by keyboard alone (Tab, Enter, Space) reorder sections; focus stays on a move button; status region text reads e.g. 'WIP is now 2 of 5', 'Arrivals is now 1 of 5'; first section Move up and last Move down greyed out. Page and real PDF use the order; Arrivals hidden and shown again returned to second place. No screen reader and no human eye ran; the status region text is what was captured.
```

### E13

met

#### Observations

```text
notes.log sections 1-3: Include notes off in a new report; ticking it shows With author names ticked. Real PDF: with names, notes follow the last panel newest first with date and author, line breaks kept, the note with no known author dated only; without names no names, edited date kept; choice off with existing notes prints nothing about notes; choice on with no notes prints nothing about notes; one PDF of four reports follows each report's own choice.
```

### E14

met

#### Observations

```text
notes.log section 4: notes answer 500, broken connection, or never (30 s): print dialog asked 0 times, message 'This report couldn't be loaded, so no PDF was made.' with Retry; Retry after recovery prints with notes. 5 s delay prints with notes. Report with notes off prints even when notes fail. Four reports with one failing: 0 prints, dialog 'No PDF was made' naming Portfolio Project Apollo's report "Notes without names", with Cancel / Leave it out / Retry.
```

### E15

met

#### Observations

```text
numbers.log sections 3-5: reports with one, some and all numbers show on page and real PDF only the chosen numbers for Cycle Time, Throughput, WIP, Total Work Item Age. Arrivals: Total only shows Total started and no per-day lines; Per day only shows Arrivals per day and Throughput per day and no Total; both shows all; neither per-day line when Per day is off. The gap sentence (started than finished per day) appears in every case, page and PDF.
```

### E16

met

#### Observations

```text
numbers.log sections 3-5: reports with one, some and all numbers show on page and real PDF only the chosen numbers for Cycle Time, Throughput, WIP, Total Work Item Age. Arrivals: Total only shows Total started and no per-day lines; Per day only shows Arrivals per day and Throughput per day and no Total; both shows all; neither per-day line when Per day is off. The gap sentence (started than finished per day) appears in every case, page and PDF.
```

### E17

met

#### Observations

```text
numbers.log sections 3-5: reports with one, some and all numbers show on page and real PDF only the chosen numbers for Cycle Time, Throughput, WIP, Total Work Item Age. Arrivals: Total only shows Total started and no per-day lines; Per day only shows Arrivals per day and Throughput per day and no Total; both shows all; neither per-day line when Per day is off. The gap sentence (started than finished per day) appears in every case, page and PDF.
```

### E18

met

#### Observations

```text
numbers.log sections 1-2: new report pre-ticked Cycle Time 85th+50th, Throughput Total+Per day, WIP Median+Max, Work Item Age Median+Max, Arrivals Total+Per day. WIP or Arrivals with no box ticked says 'Choose at least one number' and Create is greyed out and cannot be pressed; unticking the metric itself allows Create.
```
