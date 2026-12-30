# Acceptance brief: epic\-6299\-b\-settings\-lists\-templates

## Slices

### S1

##### Covers

P2

```text
Create a metrics report with a title and settings per chart, one chart twice, one title blank
```

```text
Each section reads back and is stored with its own title and settings; a blank title is no title
```

```text
The report keeps what each section was set to show and is called
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

A\_report\_keeps\_each\_sections\_own\_title\_and\_settings\_also\_for\_the\_same\_chart\_twice

```text
The page draws defaults over the stored settings; the page rows observe that
```

###### Obligations

None.

##### Covers

P1

P4

```text
Ask for one value of every setting on every chart
```

```text
Only the settings a chart has are accepted; the others are refused as not on this chart
```

```text
Nobody can set a chart to something it does not have
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

Each\_chart\_accepts\_exactly\_the\_settings\_it\_has

None.

###### Obligations


##### Covers

P4

```text
Create a report with one fine section and one holding a value outside the closed list, an empty choice or a title too long
```

```text
Refused with its reason and nothing stored; the refusal of a setting a chart does not have is observed in the edit row
```

```text
A wrong choice is told and never silently put right
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

A\_value\_that\_cannot\_be\_drawn\_is\_refused\_and\_nothing\_is\_stored

None.

###### Obligations


##### Covers

P4

P13

```text
Read a report a later version stored, then save it without titles or settings
```

```text
Unreadable values are left out when read; the row is unchanged by reading and its sections by the save
```

```text
Nothing is lost by opening or saving a report
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

What\_this\_version\_cannot\_read\_is\_left\_out\_of\_the\_answer\_and\_kept\_by\_an\_edit\_that\_names\_no\_settings

None.

###### Obligations



##### Covers

P4

```text
Edit a stored report sending new settings, an empty title and a new title
```

```text
Sent settings replace readable ones, an empty title removes it, unknown members stay, and reading back shows what was sent
```

```text
A change takes effect and keeps what a later version added
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

Sent\_settings\_replace\_the\_readable\_ones\_and\_keep\_what\_this\_version\_cannot\_read

None.

###### Obligations


##### Covers

P4

```text
Edit a report with one valid and one wrong setting
```

```text
Refused and the row unchanged
```

```text
A refused save changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

An\_edit\_with\_one\_wrong\_setting\_changes\_nothing

None.

###### Obligations

None.

##### Covers

P1

```text
Ask which settings each chart offers, for a lowest and an upper unit
```

```text
The same settings per chart as the sample the browser is tested with
```

```text
The wizard offers for a chart only what it has
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsOverGraphQlTest\.cs

The\_settings\_offered\_for\_each\_chart\_are\_those\_the\_browser\_knows

None.

###### Obligations


##### Covers

P2

```text
Name the sections of generated reports with copies and titles
```

```text
A title wins; untitled names never repeat; a chart there once keeps its plain name
```

```text
A reader can always tell two charts apart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/sectionName\.test\.ts

is the title where there is one\, never the same as another untitled one

```text
Copies differ only by a suffix in words the user cannot connect to the settings
```

###### Obligations





##### Covers

P2

```text
Open a report with a titled chart, its untitled copy and an ageing chart without settings in a browser that remembers bands
```

```text
Each draws its own lines under its own name; no remembered bands; nothing to switch
```

```text
Every reader sees the report as its author set it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

draw what each section is set to under its own name\, with nothing to switch

None.

###### Obligations


##### Covers

P3

```text
Open a report with a set background, measure and states
```

```text
Drawn as set with no switch, selector or clickable legend; the remembered choice is not written
```

```text
Nothing on a report can be switched
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

draw the set background and measure\, and only the set states\, with nothing to switch

None.

###### Obligations

None.

##### Covers

P3

P2

```text
Export the report to paper
```

```text
Same names, lines and outlier line, no controls
```

```text
The PDF looks like the report
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

carry the names\, settings and outlier line of the page\, with nothing to switch

None.

###### Obligations

None.

##### Covers

P3

```text
Draw a scatterplot with three, one or no hidden outliers, or with outliers shown
```

```text
One line counting the outliers not drawn, none otherwise
```

```text
A reader is told what is left out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

say of the outliers

None.

###### Obligations

None.

##### Covers

P4

```text
Open a report set to a deleted or broken Cycle Time, or to estimates no longer set up
```

```text
That section says so in its sentence and draws no plot, and the others draw. Filtered throughput, also part of P4, is not in this slice: S2 cites P4 and brings it
```

```text
A lost choice is told, never replaced by another chart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

say so in the section of

None.

###### Obligations

None.

##### Covers

P4

```text
Open the report while the unit has not answered
```

```text
Loading, then the sentence
```

```text
No false alarm while loading
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

say nothing of a lost Cycle Time while the unit is still on its way

None.

###### Obligations

None.

##### Covers

P4

```text
Export a report with a deleted Cycle Time
```

```text
The paper carries the sentence and is ready to print
```

```text
The export still works
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

count a section that says its Cycle Time is gone as ready to print

None.

###### Obligations

None.

##### Covers

P1

```text
Open the settings of one section, then another
```

```text
One panel open; a chart without settings offers only the title
```

```text
Each chart offers only what it has
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

open one section at a time\, a chart without settings offering its title only

None.

###### Obligations

None.

##### Covers

P1

P2

```text
Set a title, the expectation line and percentiles and save
```

```text
What is saved is what was set; the chart name stays visible; the other section is sent as before
```

```text
The editor gets what they set
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

save what was set\, the chart still named beside its title

None.

###### Obligations

None.

##### Covers

P13

```text
Open and save an existing report without changing it
```

```text
Its sections are stored as before
```

```text
Saving without a change changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/MetricsReportSettingsTests\.cs

What\_this\_version\_cannot\_read\_is\_left\_out\_of\_the\_answer\_and\_kept\_by\_an\_edit\_that\_names\_no\_settings

None.

###### Obligations

None.

##### Covers

P13

```text
Change a stored report that has no settings, naming only part of it
```

```text
What the change does not name stays as stored
```

```text
An existing report is not rewritten
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ChangingAMetricsReportOverGraphQlTest\.cs

A\_change\_stores\_what\_was\_asked\_and\_keeps\_everything\_else

None.

###### Obligations


##### Covers

P2

P3

```text
Use the controls of a chart on the Metrics tab
```

```text
The tab still switches what it shows; the same holds in the existing scatterplot and Feature Size chart tests
```

```text
The Metrics tab keeps its controls
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/WorkItemAgingChart\.test\.tsx

toggles service level expectation visibility when chip is clicked

None.

###### Obligations


##### Covers

P1

```text
Compare the browser table of settings per chart with the sample the server test also reads
```

```text
Each of the three charts has exactly the settings of the sample
```

```text
Server and page offer the same settings for a chart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.test\.ts

gives each of the three charts exactly its settings

None.

###### Obligations

None.

##### Covers

P2

P3

```text
Turn the stored settings of a section into what a chart holds
```

```text
Names and values are translated, lists become switches, and an absent or empty member stays absent
```

```text
A chart shows what was set, not something else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.test\.ts

reads \%j as \%j

None.

###### Obligations

None.

##### Covers

P2

P13

```text
Turn any stored settings into what a chart holds and back
```

```text
The same settings again, with nothing that was not set
```

```text
Saving a report does not change what was not touched
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.test\.ts

are stored again as they were read\, with nothing that was not set

None.

###### Obligations

None.

##### Covers

P1

```text
Open a report whose scatterplot section has no settings
```

```text
SLE line shown, outliers hidden and counted, of equal percentiles only the highest, no controls
```

```text
A chart nobody set starts as it looks on the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

start a chart without settings as the Metrics tab does

None.

###### Obligations

None.

##### Covers

P1

P13

```text
Add a chart in the step Sections, touch none of its settings, save
```

```text
The new section is sent with its chart only
```

```text
Nobody gets settings they did not choose
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

save a new section nobody touched without any settings

```text
Green before the slice by design: it guards against a wizard that writes the defaults
```

###### Obligations

None.

##### Covers

P3

```text
Click a point of the scatterplot in a titled, set section on the report page
```

```text
The dialog with the items of that point opens
```

```text
A report chart still shows its items on click
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

open the items of a point that is clicked\, under the section\'s own title

None.

###### Obligations

None.

##### Covers

P4

```text
Open a report where the read of a set scatterplot fails, then Retry
```

```text
Could not load with Retry in that section only, the other section drawn; after Retry it is drawn as set
```

```text
A failed read is told where it happened and recovers
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

say a section with settings could not be loaded\, there alone\, and draw it as set after Retry

None.

###### Obligations

None.

##### Covers

P4

```text
Open a report when the unit cannot be read, then Retry
```

```text
Every section says it could not be loaded, until Retry reads the unit
```

```text
A failed unit read is never shown as an empty chart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

says that every section could not be loaded when the unit cannot be read\, until Retry reads it

None.

###### Obligations

None.

##### Covers

P2

```text
Open the report of a unit on an upper level with Work Item Aging and Feature Size
```

```text
Neither chart has a switch, selector or clickable legend
```

```text
A report looks the same on every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

have nothing to switch either in the report of a unit on an upper level

None.

###### Obligations


### S2

##### Covers

P1

P2

```text
Create a report with each remaining setting set and read it back
```

```text
Each setting is answered and stored as sent, a switched-off one included
```

```text
What the author set is what every reader gets
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

A\_report\_keeps\_what\_each\_of\_these\_charts\_is\_set\_to\_show

```text
the browser ignores a stored setting
```

###### Obligations

None.

##### Covers

P1

P4

```text
Ask for each setting that is new here on every chart in the list
```

```text
Only the charts that have a setting take it, every other one refuses and says the chart does not have it; the named Cycle Time is asked on every chart by the earlier settings row
```

```text
Nobody can store a setting a chart does not have
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

Each\_chart\_accepts\_these\_settings\_only\_where\_it\_has\_them

None.

###### Obligations

None.

##### Covers

P1

```text
Store each choice the Metrics tab offers for percentiles, horizon and measure
```

```text
Every one is accepted
```

```text
The author picks among the same choices as on the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

Every\_choice\_a\_chart\_offers\_on\_the\_Metrics\_tab\_can\_be\_stored

None.

###### Obligations

None.

##### Covers

P4

```text
Ask for a percentile source, horizon or measure that is not offered
```

```text
Refused as an unknown selection and nothing is stored
```

```text
A report never holds a choice that cannot be drawn
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

A\_choice\_outside\_the\_list\_is\_refused\_and\_nothing\_is\_stored

None.

###### Obligations

None.

##### Covers

P3

P13

```text
Open a report holding every chart the list offers, with a licence and a forecast filter on the unit
```

```text
No chart has a switch, selector, toggle or clickable legend. The 23 charts of an upper level are the whole list: the lowest level has the same without Feature Size process behaviour
```

```text
What a chart shows is what the report says
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

on the report page\: \%s

None.

###### Obligations

None.

##### Covers

P3

```text
Open the print page of a report holding every chart the list offers
```

```text
No chart on paper has a control
```

```text
The PDF looks like the report
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

on paper\: \%s

None.

###### Obligations

None.

##### Covers

P2

P3

```text
Switch off the WIP limit line or the trend line beside an untouched copy of the chart
```

```text
The switched-off line and its legend entry are gone, the untouched copy keeps both
```

```text
Each section shows the lines it was set to
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

leave the line of \%s and its legend away where it is switched off\, and keep both where nothing is said

None.

###### Obligations

None.

##### Covers

P2

P13

```text
Open sections set to a horizon, a measure, work item age percentiles or filtered throughput beside untouched ones
```

```text
Each section asks for the set choice and an untouched one for what the Metrics tab starts with
```

```text
The report shows what its author set
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

ask for what each section is set to\, and for the tab\'s start where nothing is said

None.

###### Obligations

None.

##### Covers

P4

```text
Open a report with filtered sections after the forecast filter or the licence is gone
```

```text
Each filtered section says why in place of the chart and the others still draw
```

```text
Unfiltered numbers never stand under a filtered setting
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

say why in place of a filtered chart when \%s\, and draw the others

None.

###### Obligations

None.

##### Covers

P4

```text
Open a time per state section set to a Cycle Time that was deleted
```

```text
The section says the Cycle Time no longer exists
```

```text
A lost choice is said, not drawn as something else
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

say in the section that the chosen Cycle Time of the time per state no longer exists

None.

###### Obligations

None.

##### Covers

P3

```text
Open a time per state section
```

```text
Completed and ongoing time are both shown with no item picker or toggle
```

```text
The reader sees both without switching
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

show both the completed and the ongoing time per state

None.

###### Obligations

None.

##### Covers

P1

```text
Open the settings of a throughput section with and without licence and forecast filter
```

```text
Filtered throughput is offered only with both
```

```text
The author is offered what can be drawn
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

\%s

None.

###### Obligations

None.

##### Covers

P2

```text
Hand the new stored settings to a chart and back
```

```text
They come back as stored
```

```text
A saved choice is not lost on an edit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportChartSettings\.others\.test\.ts

come back from a chart as they were stored\: \%j

None.

###### Obligations

None.

##### Covers

P3

```text
Put each chart of the server's list into a report and open it
```

```text
Each chart is drawn and offers nothing to switch
```

```text
No chart of a report can be changed by its reader
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

No chart of a metrics report has a control

None.

###### Obligations


##### Covers

P2

```text
Open each new setting once set and once unset
```

```text
The set value is drawn, else the Metrics tab's start
```

```text
A report shows its settings and otherwise the usual start
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

The other charts of a metrics report

None.

###### Obligations


##### Covers

P2

```text
Send every new setting through the schema and read it back
```

```text
It is stored and answered as sent
```

```text
A saved setting is what a reader gets
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

A\_report\_keeps\_what\_each\_of\_these\_charts\_is\_set\_to\_show

None.

###### Obligations


##### Covers

P13

```text
Save a report without touching the settings of its sections, among them ones without settings
```

```text
The stored row is unchanged and reads back the same. A section without settings left as stored is also shown by the earlier row on an edit that names no settings
```

```text
Saving without a change changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

Saving\_without\_touching\_the\_settings\_keeps\_them\_as\_they\_are\_stored

None.

###### Obligations

None.

##### Covers

P1

P4

```text
Edit a report whose throughput section is filtered after the forecast filter or the licence is gone
```

```text
The filtered box is still offered and ticked
```

```text
The user can switch the filtered choice off
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

stays offered and ticked for a filtered section

None.

###### Obligations

None.

##### Covers

P3

```text
Open a report with one section of a chart set to a choice its selector used to show
```

```text
The section says the choice in plain words, with no control; nothing is said for an unfiltered or default section
```

```text
The reader knows what the chart shows
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

where the selector stood

```text
the words stand in an odd place inside the frame
```

###### Obligations

None.

##### Covers

P1

```text
Open the settings of a throughput section with or without a licence and a forecast filter
```

```text
The filtered box is offered only with both, judged after unit and licence have arrived
```

```text
The choice is offered as on the Metrics tab
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

is not offered without a forecast filter

None.

###### Obligations

None.

##### Covers

P4

```text
Open a report whose time per state names a Cycle Time that can no longer be worked out
```

```text
The section says so and draws no chart
```

```text
The reader learns why the chart is missing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.otherSettings\.test\.tsx

can no longer be worked out

None.

###### Obligations

None.

### S3

##### Covers

P5

```text
Create a report with a chart and its list, a list alone, a list of blocked items and a chart alone, then read it; ask for a section with neither chart nor list, new and on a stored one; ask each chart for a list; edit a section leaving its list out, and sending no list in so many words
```

```text
The sections read back as set; neither is refused and nothing changes; only charts with items behind them accept a list, the others are refused as having none; a list left out stays, a list sent as null is removed unless nothing would be left
```

```text
A section shows its chart, its list or both, and a chart without items offers no list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/MetricsReportListsTests\.cs

An\_edit\_with\_no\_list\_in\_so\_many\_words\_removes\_it\_unless\_nothing\_would\_be\_left

```text
The answer is right but the page ignores it and draws the chart or no list; the browser tests have to show that
```

###### Obligations

None.

##### Covers

P6

```text
Ask for columns per chart and level, read the columns offered, and save lists with a repeated or unknown column, an unshown order column, no column, and 0 or 501 rows
```

```text
Each column is taken only where it can hold something; the wrong lists are refused and nothing is stored
```

```text
The user picks only columns that mean something there, orders by a shown one and shows all or the first N
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/MetricsReportListsTests\.cs

A list without a column is refused\, its order naming a column it does not show

```text
A column not named in the cases is offered where it holds nothing
```

###### Obligations



##### Covers

P7

```text
As somebody who may read the unit, and as somebody who may not, ask for the names of its additional fields
```

```text
A reader gets each id and name of the unit's own connection and no other; the other is refused and gets no name
```

```text
A field column is headed by the field's name, and names stay with those who may read the unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/ItemListsOverGraphQlTest\.cs

Somebody\_who\_may\_not\_read\_the\_unit\_is\_told\_no\_field\_name

```text
A field of a connection that no unit uses is named as well
```

###### Obligations


##### Covers

P4

P13

```text
With a stored column of a later version, read, save without a change, save a changed list, then remove the list
```

```text
The column is left out of the answer, stays stored through both saves and goes only with the list
```

```text
What a later version stored survives an older one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportLists\/MetricsReportListsTests\.cs

A\_stored\_column\_that\_cannot\_be\_named\_is\_left\_out\_of\_the\_answer\_and\_kept\_by\_a\_save

```text
The unknown column is moved to another place among the stored ones
```

###### Obligations

None.

##### Covers

P2

```text
Name copies of one chart that differ only in their list, and save a new, changed, unchanged and removed list
```

```text
The copies are named list and chart and list; a new report sends showChart and list; an unchanged list is left out, a removed one is sent as null
```

```text
The list is kept as set and the copies are told apart
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

are told apart by it

```text
The report answers are not asked for showChart and list after a reload, though the fake answers them
```

###### Obligations

None.

##### Covers

P5

```text
Open a report with a chart and list, a list alone and Work Distribution with a list; switch Show list on in the settings
```

```text
Each list stands under its chart with the items behind it; the list alone draws no chart; a new list starts with name, state and the chart's measure and names no person
```

```text
A section shows its chart, its list or both
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

stands under its chart with the items behind it\, first N of all\, and alone without the chart

```text
A list on a chart not rendered here, such as throughput or aging, takes rows other than View Data's; a list is offered on a chart without items
```

###### Obligations

None.

##### Covers

P6

```text
Start a list per chart and open Order by
```

```text
Start is name, state, own measure, highest first, 10, SLE risk added where offered; Order by offers picked columns only
```

```text
The user starts from a sensible list and orders by a shown column
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

of items in progress adds the SLE risk where it is offered

```text
The column picker, Desc or Asc and First N controls do not change the draft; editing the columns drops a stored column of a deleted field
```

###### Obligations

None.

##### Covers

P7

```text
Sort and cut item lists with missing, number, text, date and tied values, generated lists included, and build the line above
```

```text
Missing values last both ways, ties in chart order, first N with N of total, hidden counted, No Work Items match
```

```text
No item is silently lost or misordered
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

are the first N of the chart\'s items put in order\, none lost or invented\, a missing value last

```text
The component hides an empty list or does not pass the hidden count to the line; values of dates and numbers reach the sort as formatted text
```

###### Obligations





##### Covers

P7

```text
Open a list with a field column while the field names cannot be read; build columns with a deleted field
```

```text
The header says Could not load and keeps the column; a deleted field's column is left out
```

```text
A failed read is not taken for a deleted field
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

says Could not load in the header of a field whose name could not be read\, and keeps the column

```text
The failed header offers no way to ask again
```

###### Obligations

None.

##### Covers

P8

```text
Print a report with a list, and print one whose SLE risk is not yet answered
```

```text
The table has its header row in thead and rows that do not split, and the page is not ready until the SLE risk is in
```

```text
The PDF prints the complete list
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

is printed with a header row that repeats and rows that do not split

```text
The browser print engine splits or does not repeat the header despite the styles; the age band read is not waited for; the table sits inside the chart's fixed height
```

###### Obligations

None.

##### Covers

P8

```text
Print a report whose section shows only its list while the SLE risk is not yet answered, beside a drawn chart
```

```text
Not ready until the risk arrives, then the list is printed
```

```text
A printed list is never half filled
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

holds the print back until the SLE risk of a list without a chart has arrived

```text
The age band read is not waited for
```

###### Obligations

None.

##### Covers

P9

```text
Open View Data of Blocked over time on the Metrics tab
```

```text
The dialog shows the items blocked today
```

```text
Blocked over time has View Data
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

opens View Data with the items blocked today

```text
The dialog shows more items than the blocked ones
```

###### Obligations

None.

##### Covers

P7

```text
Open a list-only section while the SLE risk is on its way
```

```text
A spinner in that section and no table, then the list
```

```text
A half list is never taken for the whole
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

shows that it is loading\, and no table\, while the SLE risk is on its way

```text
The spinner stands outside the section of the list
```

###### Obligations

None.

##### Covers

P7

```text
Open a list-only section whose SLE risk read fails, then Retry
```

```text
Could not load with Retry and no table; Retry draws the list
```

```text
A failed read is said and can be asked again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

says Could not load when the SLE risk fails\, and draws the list after Retry

```text
Retry is offered for the whole page instead of the section
```

###### Obligations

None.

##### Covers

P7

```text
Open a list whose Features are all closed to the reader
```

```text
No match is said and 4 not shown
```

```text
Hidden items are never silently left out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

says that nothing matches\, and how many the reader may not open

```text
The count is dropped when some rows are shown
```

###### Obligations

None.

##### Covers

P6

```text
Pick a further column, turn the direction and set First N on a list holding a deleted field
```

```text
The changed list is handed on, the deleted field kept
```

```text
The settings change the list and lose nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.lists\.test\.tsx

hand on a further column\, the other direction and the count\, and keep a column that is not offered

```text
All cannot be chosen again
```

###### Obligations

None.

##### Covers

P6

```text
Start a new list for Blocked over time and for the charts with a number as their measure
```

```text
Blocked over time starts with blocked since ascending, so the longest blocked stands first; the others start largest first
```

```text
A new list of blocked items shows the longest blocked first
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/itemList\.test\.ts

of \%s starts with name\, state and the chart\'s own measure\, the 10 largest or longest first

```text
The table words an ascending date as lowest first instead of longest blocked first
```

###### Obligations

None.

### S4

##### Covers

P10

```text
Choose a template in the wizard, then another, change days and name, create; or choose Empty
```

```text
No question asked; old sections gone; days, sections and name editable; the request holds no start; Empty leaves no sections
```

```text
The user starts from a template and changes it freely
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.test\.tsx

starting a report from a ready\-made template

None.

###### Obligations

None.

##### Covers

P10

P12

```text
Create a report with the written-out content of each template for a unit of each level
```

```text
The server refuses none
```

```text
A template never leads to a refused report
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsTests\.cs

The\_content\_of\_a\_start\_is\_accepted\_for\_a\_unit\_of\_its\_level

```text
The wizard sends other content than the written-out one; the browser rows hold that side
```

###### Obligations

None.

##### Covers

P11

```text
Open the wizard for a type without templates, give it a made-up one, and edit an existing report
```

```text
No Start from without templates or when editing; a made-up template of another type is offered and fills the report
```

```text
Templates belong to any report type
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/StartFrom\.test\.tsx

is offered for whichever type hands in starts\, and for no type without

None.

###### Obligations

None.

##### Covers

P10

```text
Ask which starts a metrics report offers, and fill a report from each, for a unit of each level and for several units
```

```text
Daily 30 days, the two others 90 days; the charts, lists, settings and name of each as agreed; what the level lacks is dropped
```

```text
A ready-made template fills the report
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportStarts\.test\.ts

the ready\-made starts of a metrics report

```text
A start sets a setting the agreed content does not name is caught; a different order of equal blocked items is not
```

###### Obligations



##### Covers

P12

```text
Ask what can be created for several units, create a metrics report for three units, and create one with a chart that only upper units have
```

```text
The metrics type is offered; every unit gets the same title, settings, list and notes choice; units that cannot have the chart are refused with the reason and the others are created
```

```text
A metrics report is made for several units at once and one refusal stops no other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsOverGraphQlTest\.cs

MetricsReportsForSeveralUnitsOverGraphQlTest

None.

###### Obligations


##### Covers

P12

```text
Ask which charts several units are offered, with units on both levels, on one level, and on none
```

```text
Only what every level has, including its settings and columns; everything of the one level; nothing breaks without a level
```

```text
No picked unit lacks a chart that was offered
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/templatesForOwners\.test\.ts

the charts offered for several units

```text
The wizard passes other levels than those the user may create on; only the leaf and upper pair is exercised by the wizard test
```

###### Obligations

None.

##### Covers

P12

```text
Open the list settings of a section while no unit is known
```

```text
Columns, order and count can be chosen; no additional field is asked for or offered
```

```text
Lists can be set up for several units
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/listChoices\.noUnit\.test\.tsx

the list settings without a unit

None.

###### Obligations

None.

##### Covers

P12

P10

```text
In the wizard for several units pick a metrics report, a template and a unit, include the notes, create
```

```text
The request holds days, sections with settings and lists, the notes choice and the unit
```

```text
The reports of several units are what was configured
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.metricsReport\.test\.tsx

a metrics report for several units

None.

###### Obligations

None.

##### Covers

P12

```text
Ask what can be created for several units
```

```text
Each type says its charts per level role with settings and columns, as one unit of that level is told; Then & Now says none, as before
```

```text
The several-units wizard is told what each level has
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportStarts\/MetricsReportsForSeveralUnitsOverGraphQlTest\.cs

The\_choices\_say\_the\_charts\_of\_a\_metrics\_report\_for\_each\_level\_with\_their\_settings\_and\_columns

None.

###### Obligations

None.

##### Covers

P13

```text
Create Then & Now reports for several units
```

```text
Each unit answered once and a report created only where it may be
```

```text
Then & Now for several units works as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_run\_answers\_each\_unit\_once\_in\_the\_order\_asked\_and\_creates\_only\_where\_it\_may

None.

###### Obligations

None.

##### Covers

P13

```text
Open a metrics report whose charts have no settings
```

```text
Drawn as the Metrics tab draws them
```

```text
Such reports look as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.settings\.test\.tsx

start a chart without settings as the Metrics tab does

None.

###### Obligations

None.

##### Covers

P13

```text
Save a stored report without a change
```

```text
The stored row is unchanged, also for a section without settings
```

```text
Saving changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSettings\/OtherChartSettingsTests\.cs

Saving\_without\_touching\_the\_settings\_keeps\_them\_as\_they\_are\_stored

None.

###### Obligations

None.

##### Covers

P12

```text
A unit is deleted while a run for several units is going
```

```text
Only its row is not created; the others are
```

```text
A unit that disappears does not stop the run
```

##### Disposition

NotTested

```text
Already proven by BulkReportOwnerDeletedMidRunOnPostgresTests, run with a Then & Now report; the per-unit loop that handles it does not depend on the report type
```

Integration\/Containers\/BulkReportOwnerDeletedMidRunOnPostgresTests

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

#### E19

##### Promises

P12

```text
A metrics report is created for several units at once; the wizard offers only the charts that every level has on which the user may create a report, with no named Cycle Time, no additional field, no choice of what Feature Size is drawn against and no Filtered Throughput; a unit that is refused, for whatever reason, is named with its reason while the others get their report.
```

```text
The probe sees the levels and rights it sets up itself; that the refusal reason is right for every possible cause is proven by the tests.
```

yes

yes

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
probe metrics-reports-show settings, Alex, level1 unit1 Team Zenith, 22 charts, step Sections: each row settings open under its row one at a time (press row1 -> row1 settings; press row2 -> row2 only; press row2 again -> none). Log says most open at once 1, dialogs on page 1 (wizard itself); no screenshot, so no-dialog claim only partly shown. Title-only settings for Load Balance Matrix and Predictability Score; Cumulative Time per State shows Cycle Time drop-down. Percentiles shown only 50/70/85/95 (Cycle Time Scatterplot, Features Size). Filtered Throughput checkbox on Work Items Completed, Predictability Score, Throughput PBC on level1 with forecast filter; absent on level2 unit (Project Apollo, no filter).
```

```text
probe settings section 2: level2 unit3 Project Apollo, 23 charts. Offered only on level2: Features Completed, Features In Progress, Features Total Work Item Age, Features Started, Features Size PBC; Work Items Completed, Work Items In Progress Over Time, Work Items Total Work Item Age, Work Items Started absent. PBC Over Time measure adds Feature Size. Predictability Score here has Title only (no filtered Throughput).
```

### E2

unmet

#### Observations

```text
probe metrics-reports-show settings, Alex, level1 unit1 Team Zenith, 22 charts, step Sections: each row settings open under its row one at a time (press row1 -> row1 settings; press row2 -> row2 only; press row2 again -> none). Log says most open at once 1, dialogs on page 1 (wizard itself); no screenshot, so no-dialog claim only partly shown. Title-only settings for Load Balance Matrix and Predictability Score; Cumulative Time per State shows Cycle Time drop-down. Percentiles shown only 50/70/85/95 (Cycle Time Scatterplot, Features Size). Filtered Throughput checkbox on Work Items Completed, Predictability Score, Throughput PBC on level1 with forecast filter; absent on level2 unit (Project Apollo, no filter).
```

```text
probe settings section 2: level2 unit3 Project Apollo, 23 charts. Offered only on level2: Features Completed, Features In Progress, Features Total Work Item Age, Features Started, Features Size PBC; Work Items Completed, Work Items In Progress Over Time, Work Items Total Work Item Age, Work Items Started absent. PBC Over Time measure adds Feature Size. Predictability Score here has Title only (no filtered Throughput).
```

```text
probe settings section 3, Metrics tab level1 unit1 (read): cycleScatter controls Cycle Time, Hide outliers on, 50/70/85/95, SLE, Bug and User Story toggles; aging controls Off, Pace percentiles off, 50/70/85/95, SLE, Cycle Time on, Work Item Age off, legend includes Service Level Expectation; throughput Use filtered Throughput off; PBC/Within SLE/feature size controls match wizard defaults. Metrics tab aging SLE toggle state not printed; new Work Item Aging section starts with SLE line unticked (section 1 wizard), so start-state equality for aging SLE is not shown.
```

observation_gap

#### Waiver

None.

### E3

unmet

#### Observations

```text
probe settings section 4 reload: on the first look before reload sections 4 and 5 (PBC Over Time, daysBack 90) drew 39 lines from 2026-11-30; after page reload they drew 98 and 99 lines from 2026-10-02 (matching PDF header Last 90 days, 2 Oct to 30 Dec 2026). First look therefore did not show the chart as set until background history filled; log says nothing added for 8 s before first look. Reload result for Alex: sections otherwise identical. Log shows no Sam read: line as Sam who may only read this unit has no lines beneath it (reader-B observation missing).
```

```text
probe change (Team Zenith, Alex and Sam): rename, change days 30 to 14 with add and remove and move, note, then Sam as reader: report shows Renamed with Work Items Completed 15 rect 26 line and CT scatter 5 path 33 line 16 circle, same as Alex after reload; Sam create, edit and REST delete refused not-allowed (GraphQL message You are not allowed to change this unit, REST 403); two saves with stale token: second gets CHANGED_MEANWHILE and dialog says changed by someone else, reload then save works; a stored report with unknown section kind text and unknown chart and unknown title setting: Alex renames and moves, after save unknown section and setting kept in stored content (s90 text, s91 chart kept); delete dialog names the report; old link says This report no longer exists.
```

observation_gap

#### Waiver

None.

### E4

unmet

#### Observations

```text
probe settings section 4 (copies report, Alex, level1): 7 sections set in wizard: Cycle Time Scatterplot x2 (85/95 pct; no SLE + Lead Time named cycle time), Work Item Aging (SLE, pace, from Work Item Age), PBC Over Time x2 (Throughput; Work Item Age), Work Items Completed x2 (plain; filtered Throughput). Step names rows 1 to 7 distinctly. Stored content matches the copies sections as set (GraphQL CreateReport payload and stored row). Created status 200 report 1.
```

```text
probe settings section 4 PDF of copies report (4 pages A4 portrait): each chart name on its page (Cycle Time Scatterplot (85%, 95%) p1; Cycle Time Scatterplot (no SLE line, Lead Time (End to End)) p1; Work Item Aging p2; PBC Over Time p2; PBC Over Time (Work Item Age) p3; Work Items Completed p3; Work Items Completed (filtered Throughput) p4). Each drawing text found on its page except axis titles Cycle Time (days) and Work Item Age (days) reported not found. Note 1 outlier line on p1 charts. Legend lines present (85% 95% SLE Bug User Story). PDF did not show a user title (no title set during that PDF).
```

```text
probe settings section 6, Alex: row 3 Work Item Aging title typed What is getting old, saved (200, report 1); page reads title What is getting old in row 3. Title emptied and saved: row 3 reads Work Item Aging again (name is chart name). Stored sections carry title field as typed.
```

```text
probe settings section 7 renamed terms: Cycle Time renamed Lead Time, Work Item Age to Waiting Age, Throughput to Output. Copies report names followed: Lead Time Scatterplot (85%, 95%), Lead Time Scatterplot (no SLE line, Lead Time (End to End)), PBC Over Time (Waiting Age), Work Items Completed (filtered Output); PDF texts follow too; terms then put back and names return. Stored content unchanged by renaming (content json shows same chart keys). Distinguishing names still tell copies apart.
```

observation_gap

#### Waiver

None.

### E5

unmet

#### Observations

```text
probe settings section 3, Metrics tab level1 unit1 (read): cycleScatter controls Cycle Time, Hide outliers on, 50/70/85/95, SLE, Bug and User Story toggles; aging controls Off, Pace percentiles off, 50/70/85/95, SLE, Cycle Time on, Work Item Age off, legend includes Service Level Expectation; throughput Use filtered Throughput off; PBC/Within SLE/feature size controls match wizard defaults. Metrics tab aging SLE toggle state not printed; new Work Item Aging section starts with SLE line unticked (section 1 wizard), so start-state equality for aging SLE is not shown.
```

observation_gap

#### Waiver

None.

### E6

met

#### Observations

```text
probe settings section 5 legend and marks, Alex, Copies report: pressing each legend entry of charts 1, 2, 3 (85 95 SLE Bug User Story / 50 70 85 95 Bug User Story / 50 70 85 95 SLE User Story) left drawing the same ('same drawing'). Hover on a mark shows item text, e.g. TZ-127 Final medical certification; click opens dialog listing items (Work Items closed on 10/19/2026 with Cycle Time of 13 days, 1 row). Work Item Aging and PBC marks: hover text shown, click no dialog. Work Items Completed (filtered) hover label reads the count twice in one tooltip (10/23/2026 / 2 Work Items twice), cosmetic.
```

```text
probe settings section 4 (copies report, Alex, level1): 7 sections set in wizard: Cycle Time Scatterplot x2 (85/95 pct; no SLE + Lead Time named cycle time), Work Item Aging (SLE, pace, from Work Item Age), PBC Over Time x2 (Throughput; Work Item Age), Work Items Completed x2 (plain; filtered Throughput). Step names rows 1 to 7 distinctly. Stored content matches the copies sections as set (GraphQL CreateReport payload and stored row). Created status 200 report 1.
```

### E7

met

#### Observations

```text
probe settings section 8: REST removed unit forecast filter and deleted Cycle Time Lead Time (End to End). Report reopened: row 2 title Cycle Time Scatterplot (no SLE line); message The Cycle Time chosen for this section no longer exists; Cycle Time drop-down reads No longer exists (greyed); chart drawing absent. Row 7 message There is no forecast filter any more, so filtered Throughput cannot be shown; chart absent. Other rows (1 3 4 5 6) still drew. Report opened, no error page.
```

### E8

met

#### Observations

```text
probe settings section 9: unknown setting aLaterSetting written into row 1 DB. Alex edited row 1 (ticked 50 pct, title Edited here), saved 200. Stored row after save keeps aLaterSetting kept as written plus percentileLines 50 85 95 and title Edited here. Row 1 drawn with 50 85 95 and title Edited here (page). Sent payload did not contain aLaterSetting; server kept it.
```

```text
probe settings section 10 GraphQL refusals, Alex, level1: CreateReport throughput with sleLine -> SETTING_NOT_ON_THIS_CHART; EditReport same -> same refusal, report 2 stored row unchanged; CreateReport arrivals with filtered -> SETTING_NOT_ON_THIS_CHART; percentileLines 10 -> PERCENTILE_OUT_OF_BOUNDS (create and edit); within-sle horizonDays 45 -> UNKNOWN_SELECTION (create and edit). Each refusal returns status 200 with refusal reason code only, no message text; no report created or changed.
```

```text
probe change (Team Zenith, Alex and Sam): rename, change days 30 to 14 with add and remove and move, note, then Sam as reader: report shows Renamed with Work Items Completed 15 rect 26 line and CT scatter 5 path 33 line 16 circle, same as Alex after reload; Sam create, edit and REST delete refused not-allowed (GraphQL message You are not allowed to change this unit, REST 403); two saves with stale token: second gets CHANGED_MEANWHILE and dialog says changed by someone else, reload then save works; a stored report with unknown section kind text and unknown chart and unknown title setting: Alex renames and moves, after save unknown section and setting kept in stored content (s90 text, s91 chart kept); delete dialog names the report; old link says This report no longer exists.
```

### E9

unmet

#### Observations

```text
probe lists part 3 level1 Team Zenith 16 charts all items by ID 2026-12-01 to 2026-12-30 versus View Data of same charts on Metrics tab: for each chart row count and IDs match (e.g. Cycle Time Scatterplot 31 vs 31, Blocked Over Time 1 vs 1 TZ-040, Features Size 11 vs 11). matched by ID only in report none, only in View Data none. Title lines: '31 of 31 Work Items, by ID, A to Z' style. Level 2 Project Apollo 17 charts: same match (Features counts 1 2 4 matched). Blocked Over Time level2: chart, no list, text No Features match. Estimation vs Cycle Time level2: no chart, no list, text No Features match. View Data button absent for those two.
```

```text
probe starts part 2 opened reports level1/level2: report 1 Daily: list-only Blocked Over Time shows 1 of 1 Work Items earliest Blocked since first; report 2 Are we predictable? level1 draws CT scatterplot, Within SLE 30 days, PBC charts, Predictability Score; report 3 How are we doing? draws Work Distribution table 8 rows ALT-97 20.4%. Level2 report 6 Within SLE Over Time: no shape, no list, text '30 days | No SLE set - define one in settings to see how many Work Items finish within it over time' (no chart, no list, message only). Level2 report 5 Blocked Over Time: no shape, no list, text 'No Features match'. Level2 report 7 Feature Size PBC drawn; Estimation/Blocked messages same pattern.
```

```text
probe several part 2: Alex three units (level 3 Program Artemis, level 2 Project Apollo, level 1 Team Zenith), sections fixed before units: Throughput, Arrivals, Cycle Time Scatterplot, Time per state, Total WIA, Work Distribution. Create 3 reports; each created. Reports opened: Team Zenith and Project Apollo draw all charts; Program Artemis draws Objectives Completed, Objectives Started, Cumulative Time per State, Objectives Total Work Item Age, Work Distribution (list 1 row No Parent 100 pct) but Cycle Time Scatterplot section shows no chart and no list (neither). Picker shown before units with the same 22 charts regardless of level; the wizard did not narrow the offer to charts every picked level has (P12 says it should) and gave no notice for the program level chart drawing nothing.
```

```text
probe lists part 8: Sam reads level1 Team Zenith only, lists of all 16 charts: each chart with items shows its list (31 33 35 rows). Features Size shows no chart and no list, only text '11 more Features you can't open / No Work Items match, 11 not shown' (wording says Work Items for Features). Sam reads level2 Project Apollo only: lists shown for 16 charts; Estimation vs Cycle Time: no chart, no list, No Features match.
```

product_violation

#### Waiver

None.

### E10

unmet

#### Observations

```text
probe lists part 2 list-offering per chart. Level1 22 charts: list offered for 17 (not for Load Balance Matrix, Cumulative Time per State, Predictability Score, Percentiles Over Time, Within SLE Over Time, PBC Over Time). Level2 23 charts: same pattern, Blocked Over Time new list starts Name State, Order Name A to Z. Default column sets sensible (Name State Cycle Time / Work Item Age / SLE Risk / Size). Columns offered include Owner and Entered (additional fields) and Story Points; Owner default absent in every list.
```

```text
probe lists part 4 orders with Work Items Team Zenith (31 rows, list only): name asc A to Z (TZ-174 Alert broadcast ...) / desc Z to A; cycleTime lowest first 3,3,3,3,4 ... highest first 58,18,15; closedDate earliest first / latest first; Story Points lowest first 1,1,1,2,2 ... then missing (-) last; highest first 13,13,13,8,8 ... missing last. SLE Risk lowest/highest first 39% 44% 49% 61%. Blocked since earliest/latest one value then missing (-) last both ways. Entered earliest/latest. Owner A to Z: Kim Sample, Kim Sample, Robin Example, then missing last; Owner Z to A: Robin, Kim, Kim, missing last. Titles say direction in plain words (Highest first, Lowest first, earliest Closed first, A to Z, Z to A).
```

```text
probe lists part 5: First 3 shows 3 of 31 Work Items highest Cycle Time first; First 500 shows 31 of 31; list with every column offered shows 14 columns ID Name Type State Tags Parent Estimate Started Work Item Age SLE Risk Blocked since Story Points Owner Entered, 4 rows by Name A to Z, missing values rendered dash.
```

expectation_defect

#### Waiver

None.

### E11

met

#### Observations

```text
probe lists part 2 list-offering per chart. Level1 22 charts: list offered for 17 (not for Load Balance Matrix, Cumulative Time per State, Predictability Score, Percentiles Over Time, Within SLE Over Time, PBC Over Time). Level2 23 charts: same pattern, Blocked Over Time new list starts Name State, Order Name A to Z. Default column sets sensible (Name State Cycle Time / Work Item Age / SLE Risk / Size). Columns offered include Owner and Entered (additional fields) and Story Points; Owner default absent in every list.
```

```text
probe lists part 5: First 3 shows 3 of 31 Work Items highest Cycle Time first; First 500 shows 31 of 31; list with every column offered shows 14 columns ID Name Type State Tags Parent Estimate Started Work Item Age SLE Risk Blocked since Story Points Owner Entered, 4 rows by Name A to Z, missing values rendered dash.
```

### E12

met

#### Observations

```text
probe lists part 3 level1 Team Zenith 16 charts all items by ID 2026-12-01 to 2026-12-30 versus View Data of same charts on Metrics tab: for each chart row count and IDs match (e.g. Cycle Time Scatterplot 31 vs 31, Blocked Over Time 1 vs 1 TZ-040, Features Size 11 vs 11). matched by ID only in report none, only in View Data none. Title lines: '31 of 31 Work Items, by ID, A to Z' style. Level 2 Project Apollo 17 charts: same match (Features counts 1 2 4 matched). Blocked Over Time level2: chart, no list, text No Features match. Estimation vs Cycle Time level2: no chart, no list, text No Features match. View Data button absent for those two.
```

```text
probe lists part 4 orders with Work Items Team Zenith (31 rows, list only): name asc A to Z (TZ-174 Alert broadcast ...) / desc Z to A; cycleTime lowest first 3,3,3,3,4 ... highest first 58,18,15; closedDate earliest first / latest first; Story Points lowest first 1,1,1,2,2 ... then missing (-) last; highest first 13,13,13,8,8 ... missing last. SLE Risk lowest/highest first 39% 44% 49% 61%. Blocked since earliest/latest one value then missing (-) last both ways. Entered earliest/latest. Owner A to Z: Kim Sample, Kim Sample, Robin Example, then missing last; Owner Z to A: Robin, Kim, Kim, missing last. Titles say direction in plain words (Highest first, Lowest first, earliest Closed first, A to Z, Z to A).
```

```text
probe lists part 5: First 3 shows 3 of 31 Work Items highest Cycle Time first; First 500 shows 31 of 31; list with every column offered shows 14 columns ID Name Type State Tags Parent Estimate Started Work Item Age SLE Risk Blocked since Story Points Owner Entered, 4 rows by Name A to Z, missing values rendered dash.
```

```text
probe lists part 6 deleted additional field Entered over REST: Every column list now 13 columns without Entered; order Name A to Z (Order-by reset from Entered); First 3 unaffected. Edit of row 3 showed Columns without Entered.
```

```text
probe lists part 8: Sam reads level1 Team Zenith only, lists of all 16 charts: each chart with items shows its list (31 33 35 rows). Features Size shows no chart and no list, only text '11 more Features you can't open / No Work Items match, 11 not shown' (wording says Work Items for Features). Sam reads level2 Project Apollo only: lists shown for 16 charts; Estimation vs Cycle Time: no chart, no list, No Features match.
```

### E13

met

#### Observations

```text
probe lists part 9 PDF: report with short list (3 rows of 94, ID Name Owner) and long list (90 rows of 90, ID Name State Owner) on A4 5 pages. Short list sits below its chart on page 1 with its header and 3 rows; long list starts page 2 below its chart and runs on pages 3 to 5 with header row ID Name State Owner repeated at top of each continuation page; rows complete, count 90 of 90; no row cut across. Chart axis label Cycle Time (days) not found in text of page (cosmetic, probe text match).
```

### E14

met

#### Observations

```text
probe lists part 3 level1 Team Zenith 16 charts all items by ID 2026-12-01 to 2026-12-30 versus View Data of same charts on Metrics tab: for each chart row count and IDs match (e.g. Cycle Time Scatterplot 31 vs 31, Blocked Over Time 1 vs 1 TZ-040, Features Size 11 vs 11). matched by ID only in report none, only in View Data none. Title lines: '31 of 31 Work Items, by ID, A to Z' style. Level 2 Project Apollo 17 charts: same match (Features counts 1 2 4 matched). Blocked Over Time level2: chart, no list, text No Features match. Estimation vs Cycle Time level2: no chart, no list, text No Features match. View Data button absent for those two.
```

### E15

unmet

#### Observations

```text
probe starts part 1 level1 Team Zenith: 'Start from' offers Daily, Are we predictable?, How are we doing?, Empty in step after Type. Daily fills 30 days, 4 sections (WIP Aging list first 5 by SLE Risk highest first; Blocked Over Time list only, no chart; WIP limit line; Throughput) and name Daily; Are we predictable? fills 90 days, 5 sections, name; How are we doing? fills 90 days, 6 sections; Empty shows 'No sections yet', Create greyed out until a section is added, then created with the one section. Created reports 1 to 4, status 200. User changes freely: removed Blocked Over Time, renamed to My own name, Create enabled. Re-picking a start replaces the sections and name.
```

```text
probe starts part 1 level2 Project Apollo: same four starts; Daily fills 30 days, sections Work Item Aging list Name State Work Item Age, Blocked Over Time list Name only, Features In Progress WIP line, Features Completed; Are we predictable? 90 days 5 sections incl Within SLE 30 days; How are we doing? 90 days 7 sections incl Features Size Process Behaviour Chart (absent level1); Level 1 How are we doing? lacked Features Size (level-specific). Created reports 5 to 8 status 200.
```

```text
probe starts part 3: after choosing Daily and editing (remove Blocked Over Time, name My own name), re-picking Are we predictable? replaces sections and name with its template; choosing Empty after that shows No sections yet and Create greyed out; Back returns to Start from list. Dialog kept Time range field per start (30 90 90 90). No error observed.
```

observation_gap

#### Waiver

None.

### E16

unmet

#### Observations

```text
probe starts part 4: Type Then and Now shows its first step after Type as Then and Now (radio, 'Set today's flow against a window that stays as it was') with Metrics radio beneath; Next leads to 'Then ends on' step (2026-10-01, 90 days) with no Start from step offered. Metrics type shows Start from on its first step after Type. Made-up type not reachable from probe, so any-type templating not observed.
```

observation_gap

#### Waiver

None.

### E17

unmet

#### Observations

```text
probe several part 1: Sam (changes 2 level-1 units) multi-unit wizard: Start from offered; sections picker shows all 22 charts (Flow Metrics 10, Predictability 9, Features 3) before units asked; units step last: box list Teams with Only units you are Admin of listed; Create 2 reports; dialog 2 reports created 0 not created, Team Voyager and Team Zenith Created Open. Level-1 multi report opened: charts drawn, no Filtered Throughput checkbox and no Cycle Time choice in settings shown (Cycle Time Scatterplot: SLE, 50/70/85/95, Hide outliers only).
```

```text
probe several part 2: Alex three units (level 3 Program Artemis, level 2 Project Apollo, level 1 Team Zenith), sections fixed before units: Throughput, Arrivals, Cycle Time Scatterplot, Time per state, Total WIA, Work Distribution. Create 3 reports; each created. Reports opened: Team Zenith and Project Apollo draw all charts; Program Artemis draws Objectives Completed, Objectives Started, Cumulative Time per State, Objectives Total Work Item Age, Work Distribution (list 1 row No Parent 100 pct) but Cycle Time Scatterplot section shows no chart and no list (neither). Picker shown before units with the same 22 charts regardless of level; the wizard did not narrow the offer to charts every picked level has (P12 says it should) and gave no notice for the program level chart drawing nothing.
```

```text
probe several part 3: Alex set Sam to lose Project Apollo (portfolio 3 member 2 removed, 204) while Sam had two units picked; Create 2 reports: dialog 1 report created, 1 not created; Project Apollo Not created: you are no longer Admin of Project Apollo; Team Zenith Created Open. Refusal named with reason and other unit created. Report for Team Zenith present.
```

```text
probe several part 4 GraphQL CreateReports: Sam with Team Zenith and Project Apollo: outcomes Team Zenith reportId 7 refusal null; Project Apollo refusal NOT_ADMIN reportId null. Alex with Team Zenith and Project Apollo and a Feature Size PBC chart: Team Zenith refusal CHART_NOT_ON_THIS_LEVEL reportId null, Project Apollo reportId 8 created. Per unit refusals with reason codes only (no message text), the rest created.
```

observation_gap

#### Waiver

None.

### E18

unmet

#### Observations

```text
probe before part (old version then current on same DB, Then and Now reports 1-5 on Team Zenith): page text 35 lines before and after identical for all five; PDF text 45/42/35 lines identical in order; stored name type metrics content identical; REST answer differs only in concurrencyToken. Edit then Save without change: status 200, stored content same, only concurrencyToken changed. Report lacking a metric (WIP removed in DB): picker shows WIP as Not captured for this report with no Add button; page without the missing metric still draws. P13 Then and Now part observed met; metrics part of P13 not in this topic.
```

```text
probe before-settings (report made before sections, Team Zenith, metrics 30 days, no sections chart-only): old version showed chart controls inside the charts (Default Hide outliers 50 70 85 95 SLE Bug User Story for Cycle Time Scatterplot; Off Pace percentiles 50 70 85 95 Cycle Time Work Item Age for Work Item Aging). Current version shows no controls in chart; same rect/path/circle counts for Work Items Completed and Cycle Time Scatterplot (5 path 34 line 28 circle), 1 outlier text moved below title. Work Item Aging: old 8 path 10 line 4 circle axis ticks 5 10 15 vs current 8 path 15 line 4 circle axis ticks 2 4 ... 16: drawn scale and line count differ, point counts same; the probe cannot say from its counts whether the same data is drawn. Save without change: status 200, payload has no sections, stored content same text as before (name Made before, sections s1 s2 s3). Pre-existing metrics report still opens and draws in current version.
```

observation_gap

#### Waiver

None.

### E19

unmet

#### Observations

```text
probe several part 1: Sam (changes 2 level-1 units) multi-unit wizard: Start from offered; sections picker shows all 22 charts (Flow Metrics 10, Predictability 9, Features 3) before units asked; units step last: box list Teams with Only units you are Admin of listed; Create 2 reports; dialog 2 reports created 0 not created, Team Voyager and Team Zenith Created Open. Level-1 multi report opened: charts drawn, no Filtered Throughput checkbox and no Cycle Time choice in settings shown (Cycle Time Scatterplot: SLE, 50/70/85/95, Hide outliers only).
```

```text
probe several part 2: Alex three units (level 3 Program Artemis, level 2 Project Apollo, level 1 Team Zenith), sections fixed before units: Throughput, Arrivals, Cycle Time Scatterplot, Time per state, Total WIA, Work Distribution. Create 3 reports; each created. Reports opened: Team Zenith and Project Apollo draw all charts; Program Artemis draws Objectives Completed, Objectives Started, Cumulative Time per State, Objectives Total Work Item Age, Work Distribution (list 1 row No Parent 100 pct) but Cycle Time Scatterplot section shows no chart and no list (neither). Picker shown before units with the same 22 charts regardless of level; the wizard did not narrow the offer to charts every picked level has (P12 says it should) and gave no notice for the program level chart drawing nothing.
```

```text
probe several part 3: Alex set Sam to lose Project Apollo (portfolio 3 member 2 removed, 204) while Sam had two units picked; Create 2 reports: dialog 1 report created, 1 not created; Project Apollo Not created: you are no longer Admin of Project Apollo; Team Zenith Created Open. Refusal named with reason and other unit created. Report for Team Zenith present.
```

observation_gap

#### Waiver

None.
