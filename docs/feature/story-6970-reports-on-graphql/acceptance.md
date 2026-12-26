# Acceptance brief: story\-6970\-reports\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
A reader opens a report of a unit on each of three levels
```

```text
Each answer holds the same content as the application reads, with every metric and number
```

```text
The same numbers as before on any level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_reader\_of\_units\_on\_three\_levels\_opens\_each\_report\_as\_the\_application\_reads\_it

None.

###### Obligations



##### Covers

P1

```text
A report with a number that has no value and metrics never captured is asked for
```

```text
The answer is the committed sample; the number keeps its reason and an uncaptured metric is not listed
```

```text
A dash keeps its reason
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_reader\_gets\_a\_number\_without\_a\_value\_with\_its\_reason\_and\_no\_metric\_that\_was\_never\_captured

None.

###### Obligations




##### Covers

P1

```text
Someone without the right asks for a stored report, a missing report and a missing unit
```

```text
Not allowed, with the same whole answer each time
```

```text
Access is refused and nothing is given away
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

Someone\_who\_may\_not\_read\_a\_unit\_is\_told\_the\_same\_for\_a\_report\_that\_is\_there\_and\_one\_that\_is\_not

None.

###### Obligations


##### Covers

P1

```text
A report is asked for through another field that leads to a unit
```

```text
The report field itself refuses someone without the right
```

```text
A later field cannot open a report
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_report\_stays\_closed\_when\_another\_way\_leads\_to\_its\_unit

None.

###### Obligations

None.

##### Covers

P1

```text
A reader asks for a missing report number, one of another unit and one of another level
```

```text
Each is refused as not found
```

```text
The page says the report no longer exists
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_reader\_of\_a\_unit\_is\_answered\_only\_with\_the\_units\_own\_reports

None.

###### Obligations


##### Covers

P1

```text
A report of an unknown type is asked for
```

```text
A refusal that the type is not supported
```

```text
The page says a newer version made it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_report\_of\_a\_type\_this\_version\_does\_not\_know\_is\_refused\_as\_such

None.

###### Obligations


##### Covers

P1

```text
The application answers a metric and a reason this version does not know
```

```text
Both are passed on as text
```

```text
A report from a later version still opens
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A\_metric\_and\_a\_reason\_this\_version\_has\_no\_words\_for\_are\_passed\_on\_as\_they\_are

None.

###### Obligations


##### Covers

P1

```text
The schema is read
```

```text
One refusal reason per code plus the four further ones, and the list holds reports only
```

```text
Each refusal can be worded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

The\_reasons\_for\_refusing\_are\_those\_of\_the\_application\_and\_the\_list\_no\_longer\_says\_what\_may\_be\_created

None.

###### Obligations

None.

##### Covers

P1

```text
What may be created is asked for a free unit with no report
```

```text
Not blocked, free limit one
```

```text
Creating is offered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A free instance with no report of the unit may create one

None.

###### Obligations


##### Covers

P1

```text
What may be created is asked for a free unit with two reports
```

```text
Blocked, free limit one
```

```text
Creating is not offered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A free instance holding more reports than the limit may create none

None.

###### Obligations


##### Covers

P1

```text
What may be created is asked under Premium with one report
```

```text
Not blocked
```

```text
Creating is offered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

A Premium instance may create more than the free limit

None.

###### Obligations


##### Covers

P1

```text
A free instance with its one report asks for the unit's list and limit
```

```text
The list, and blocked by the limit of one
```

```text
The reader sees why no further report can be made
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

With\_access\_rules\_off\_and\_nobody\_signed\_in\_every\_stored\_unit\_is\_read\_and\_a\_missing\_one\_is\_not\_found

None.

###### Obligations


##### Covers

P1

```text
What may be created is asked through another field that leads to a unit
```

```text
Refused for someone without the right
```

```text
Nothing of the unit's reports is told
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

What\_may\_be\_created\_stays\_closed\_when\_another\_way\_leads\_to\_the\_unit

None.

###### Obligations

None.

##### Covers

P1

```text
The list with its limit is asked for
```

```text
The answer is the committed sample
```

```text
The reports tab reads what the server says
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

The\_list\_and\_the\_refusal\_are\_the\_sample\_answers\_the\_frontend\_is\_tested\_with

None.

###### Obligations

None.

##### Covers

P1

```text
The app reads the list of a unit
```

```text
The list with the limit values, from one request
```

```text
The reports tab looks as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.test\.ts

reads the server\'s list as the screens know it\, with the unit each report is on

None.

###### Obligations

None.

##### Covers

P1

```text
The app reads the sample report
```

```text
The report the screens and the PDF already take, from one request
```

```text
Screen and PDF look as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

reads the server\'s report as the screens know it\, with the unit it was asked for

None.

###### Obligations


##### Covers

P1

```text
The app reads a report with a later metric and reason
```

```text
The metric is kept and the reason reads as unknown
```

```text
A later report still opens
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

keeps a metric of a later version and reads a reason it has no words for as unknown

None.

###### Obligations

None.

##### Covers

P1

P7

```text
Reading a report is refused: gone report, gone unit, newer type, missing right
```

```text
The error the screens read, its own words, never asked again; another 403 is not called missing access
```

```text
The page says why, with no Retry
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

says so for good when \$when

None.

###### Obligations

None.

##### Covers

P1

```text
Edit is pressed in the list without the right to read
```

```text
You don't have access to this report.
```

```text
The reader is told that access is missing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

says that access is missing when Edit is asked for on a report of a unit the reader may not read

None.

###### Obligations

None.

##### Covers

P1

```text
What may be created is asked for a unit that is gone by the time it is read
```

```text
Unit null, refused as not found, as the list answers
```

```text
No report is offered for a unit that is not there
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

A\_unit\_deleted\_while\_what\_may\_be\_created\_is\_read\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P7

```text
Reading a report fails without a refusal: an unexpected failure or a lost connection
```

```text
No final words, so Retry stays and the read is asked again
```

```text
A failed request looks as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

keeps Retry and asks again when \$when

None.

###### Obligations

None.

##### Covers

P1

```text
The compiled code of the reports module is read after the new types are added
```

```text
Each type sits in its listed layer and no new dependency crosses a boundary
```

```text
Reports keeps behaving as one bounded part of the app
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

AReportsListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P1

```text
The reports types in the compiled code are compared with the map
```

```text
Every type has its entry with file and layer
```

```text
Reports keeps behaving as one bounded part of the app
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

TheReportsTypesInTheCompiledCode\_AreExactlyTheTypesTheMapListsToMove\_EachFoundOnce

None.

###### Obligations


##### Covers

P1

```text
The compiled code that uses access declarations is read
```

```text
Only listed outside types reach the access module
```

```text
Reports keeps behaving as one bounded part of the app
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


### S2

##### Covers

P3

```text
An edit is sent with an outdated token, or a delete loses against another change
```

```text
CHANGED_MEANWHILE and the stored report is unchanged
```

```text
Nothing of the other person's change is lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportChangesOverGraphQlTest\.cs

An\_edit\_made\_on\_an\_outdated\_report\_is\_refused\_and\_loses\_nothing

None.

###### Obligations


##### Covers

P2

```text
Somebody creates, edits and deletes a report on a unit of the lowest level and of an upper one, is refused, or lacks the right
```

```text
Writers change the report; each refusal gives its reason and earliest day and stores nothing; without the write right the answer is not-allowed whether or not anything exists; a missing unit is not found; a missing or foreign report is NOT_FOUND
```

```text
Changes work as today and every refusal keeps its words
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportChangesOverGraphQlTest\.cs

ReportChangesOverGraphQlTest

```text
a change that reads the report before refusing, but answers a stored and a missing one alike
```

###### Obligations









##### Covers

P2

P3

P7

```text
The reports screens' own interface is given the server's answers, a refusal, not-allowed or a lost connection
```

```text
Today's values and errors: the earliest day, changed by someone else, already gone, general words; the choices, new id, saved report and nothing for a delete
```

```text
The wizard and delete dialog say what they say today
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiChanges\.test\.ts

Changing a report

None.

###### Obligations

None.

##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
Each new Reports type sits in its layer and reaches only what is listed
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

AReportsListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
Every new Reports type has its row in the membership map
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

TheReportsTypesInTheCompiledCode\_AreExactlyTheTypesTheMapListsToMove\_EachFoundOnce

None.

###### Obligations


##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
The new Access contracts and adapters stay in place and each outside use is listed
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
A write declaration counts and a field with none is still reported
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

EveryActionDeclaresItsAccessArchitectureTest

None.

###### Obligations


##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
Every new Access contract has its row
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

ThePublishedSetOfEveryContext\_EqualsTheClosureMeasuredFromTheCompiledCode\_BothWays

None.

###### Obligations


##### Covers

P2

```text
The compiled code is checked against the module rules
```

```text
Every new Access type has its row
```

```text
Nothing a user sees; the module boundaries and access declarations hold
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

TheAccessTypesInTheCompiledCode\_AreExactlyTheTypesListed

None.

###### Obligations


### S3

##### Covers

P4

```text
An author writes, changes and removes notes, and another writer reads them and tries to change them, on units of two levels
```

```text
Notes newest first, signed, dated with the instance's day; only the author is offered and allowed a change; a refusal leaves the note as it was
```

```text
Each person sees the notes of a report and can change only their own
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

The\_notes\_of\_two\_reports\_asked\_at\_once\_are\_each\_judged\_for\_the\_person\_asking

```text
A delete answers the removed note besides no refusal; the design names no note for a delete, so none is pinned
```

###### Obligations



##### Covers

P4

```text
Somebody writes, changes and removes a note with sign-in and access rules off
```

```text
The note carries no name and anybody may change and remove it
```

```text
Without sign-in notes work for everybody
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

With\_sign\_in\_off\_a\_note\_carries\_no\_name\_and\_anybody\_changes\_and\_removes\_it

None.

###### Obligations


##### Covers

P4

```text
A reader and a stranger try to add, change and remove notes, also on things that do not exist
```

```text
Every attempt is not allowed with the same answer whether or not the thing exists, nothing is stored or removed, and a reader can still read
```

```text
Somebody without the right changes nothing and learns nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

Without\_the\_right\_to\_change\_no\_note\_is\_added\_changed\_or\_removed

None.

###### Obligations


##### Covers

P4

```text
A writer names a missing unit, report or note, one of another unit or level, or a blank or too long text
```

```text
A missing unit is not found; a misplaced report or note is refused as not found; a bad text is refused with its reason; nothing changes
```

```text
The user is told why the note was not saved and nothing else is touched
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

A\_text\_that\_is\_refused\_names\_its\_reason\_and\_keeps\_the\_stored\_notes

None.

###### Obligations



##### Covers

P4

P7

```text
The app reads, adds, changes and deletes notes and receives the server's committed answers, a refusal, not allowed, a gone report or a lost connection
```

```text
Notes as the screens know them, the same words for refusals as today, not found for a gone report, and no request sent again on its own
```

```text
The notes area looks and words failures as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

The\_answers\_about\_notes\_the\_frontend\_is\_tested\_with\_are\_the\_answers\_the\_server\_gives

```text
The hook and the notes area still call the old REST service; the component tests and the deletion of the old methods at craft are what catch that
```

###### Obligations

None.

##### Covers

P4

```text
The module boundaries and type lists are checked with the new types of notes present
```

```text
Each new type is in its place and listed, and reports never see who is asking
```

```text
No change the user can see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

AReportsListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P4

```text
The module boundaries and type lists are checked with the new types of notes present
```

```text
Each new type is in its place and listed, and reports never see who is asking
```

```text
No change the user can see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

TheReportsTypesInTheCompiledCode\_AreExactlyTheTypesTheMapListsToMove\_EachFoundOnce

None.

###### Obligations


##### Covers

P4

```text
The module boundaries and type lists are checked with the new types of notes present
```

```text
Each new type is in its place and listed, and reports never see who is asking
```

```text
No change the user can see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P4

```text
The module boundaries and type lists are checked with the new types of notes present
```

```text
Each new type is in its place and listed, and reports never see who is asking
```

```text
No change the user can see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

ThePublishedSetOfEveryContext\_EqualsTheClosureMeasuredFromTheCompiledCode\_BothWays

None.

###### Obligations


##### Covers

P4

```text
The module boundaries and type lists are checked with the new types of notes present
```

```text
Each new type is in its place and listed, and reports never see who is asking
```

```text
No change the user can see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

TheAccessTypesInTheCompiledCode\_AreExactlyTheTypesListed

None.

###### Obligations


##### Covers

P4

```text
Somebody signed in whom nobody can name reads an unsigned note and tries to add, change and remove notes
```

```text
No change is offered, each attempt is refused because the author is unknown, and nothing changes
```

```text
Somebody who cannot be named writes and changes no note
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

Somebody\_signed\_in\_whom\_nobody\_can\_name\_writes\_no\_note\_and\_is\_offered\_no\_change

None.

###### Obligations


### S4

##### Covers

P5

```text
Somebody with no right, a viewer of two units on different levels and an admin open the page and ask for the choices to create
```

```text
Empty lists, then only the two readable units and their reports, then all of them, each named with level, number and name; this also fails when the two page questions do not say who asks
```

```text
Nobody sees the name or the reports of a unit they may not read
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

The\_page\_names\_and\_offers\_only\_the\_units\_each\_person\_may\_read

None.

###### Obligations




##### Covers

P5

P6

```text
The page, the choices, a creation with one unit not allowed, a window reaching past the kept history, a run of 51 and a removal with a report already gone are asked
```

```text
The answers are the committed sample answers, a gone report reading as removed with its reason
```

```text
The page shows the same names, types, days, values offered and reasons as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

The\_page\_and\_its\_runs\_are\_the\_sample\_answers\_the\_frontend\_is\_tested\_with

None.

###### Obligations


##### Covers

P6

```text
One creation names a unit not allowed, an allowed unit twice and a missing unit; an admin names a missing unit
```

```text
One answer per distinct unit in the order asked, a missing unit told as today, one report stored only where allowed
```

```text
One refusal does not stop the other units
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_run\_answers\_each\_unit\_once\_in\_the\_order\_asked\_and\_creates\_only\_where\_it\_may

None.

###### Obligations


##### Covers

P6

```text
A removal names a report that may not be changed and an allowed one twice
```

```text
One answer per report, the first stays stored, the second is gone
```

```text
Only reports the person may change are removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_removal\_answers\_each\_report\_once\_and\_keeps\_what\_may\_not\_be\_removed

None.

###### Obligations

None.

##### Covers

P6

```text
The free version creates for one unit, for 51 units and for none, then removes two reports
```

```text
Each creation is refused as needing Premium and stores nothing; the removal works
```

```text
Creating many needs Premium, removing many does not
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

The\_free\_version\_is\_refused\_a\_run\_before\_anything\_else\_is\_judged\_and\_may\_still\_remove

None.

###### Obligations


##### Covers

P6

```text
A creation names 51 units, then 50 units with one of them twice
```

```text
The first is refused whole and stores nothing; the second answers 50 units
```

```text
One run holds at most 50 units
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_run\_holds\_fifty\_units\_each\_counted\_once\_and\_a\_longer\_one\_changes\_nothing

None.

###### Obligations


##### Covers

P6

```text
A removal sends 51 ids with one repeated, then 50 ids
```

```text
The first is refused whole and removes nothing; the second answers 50 reports
```

```text
One removal holds at most 50 reports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_removal\_holds\_fifty\_ids\_as\_sent\_and\_a\_longer\_one\_removes\_nothing

None.

###### Obligations


##### Covers

P6

```text
A creation without units, with level zero, or with 51 units and no windows, and a removal without ids are sent
```

```text
Each is an invalid request with the text used today, and nothing is stored
```

```text
A mistaken request changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

A\_run\_the\_app\_never\_sends\_is\_a\_mistake\_of\_the\_caller

None.

###### Obligations


##### Covers

P8

```text
The committed API description is read
```

```text
All 19 report addresses are listed and every operation on them is marked deprecated
```

```text
A script author sees that the old addresses are deprecated; they still answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

Every\_REST\_address\_of\_reports\_is\_marked\_deprecated

None.

###### Obligations

None.

##### Covers

P7

P5

P6

```text
The page's reading port is fed the committed answers, a whole refusal, a refused access and a lost connection
```

```text
Today's shapes and variables are produced, each failure is the error the page words today, and each call asks once
```

```text
The page is given the same failures as over REST, so it looks as it does today. How it looks is proven by two cases of src/modules/reports/all/ReportsPage.test.tsx that stay: 'while the reports are on their way it shows a loading look and no table' and 'when the reports cannot be loaded it says so, shows no empty table, and Retry loads them'. The change renames their wiring and nothing they assert. The page has one list and one cache entry, so there is no answer for another list that could arrive late
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiAcrossUnits\.test\.ts

The reports of every unit

```text
A refusal reached the screen with another problem code than today; the screen shows one failure look for any error of these runs, and the reason table has its own test
```

###### Obligations

None.

##### Covers

P6

```text
The production sources are searched for callers of the bulk runs
```

```text
Only the creation hook and the removal hook call them; already satisfied and kept green
```

```text
Report lists are read again after every run
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/all\/reportsPage\.enforcement\.test\.ts

only the bulk creation hook asks the server to create reports in bulk

None.

###### Obligations


##### Covers

P6

```text
The compiled Reports types are compared with the listed rows
```

```text
Every new type has its row with file and layer
```

```text
The module stays mapped
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

TheReportsTypesInTheCompiledCode\_AreExactlyTheTypesTheMapListsToMove\_EachFoundOnce

None.

###### Obligations


##### Covers

P5

```text
Every field of the built schema is checked for a declaration of access
```

```text
No field is without one
```

```text
No field is open by omission
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

EveryFieldOfTheProductionSchemaDeclaresItsAccess

None.

###### Obligations


##### Covers

P6

```text
The module's dependencies and writers are checked
```

```text
It never sees who asks and writes only through the single commands
```

```text
Rights cannot be bypassed inside the module
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

The\_Reports\_module\_never\_sees\_who\_is\_asking

None.

###### Obligations


##### Covers

P6

```text
The reach of the module's layers is compared with the listed rows
```

```text
Each new type sits in its layer list and no layer gains an unlisted edge
```

```text
No visible effect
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
The outside types reaching the access module are compared with the listed rows
```

```text
Each new schema type that declares its access is listed
```

```text
No visible effect
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A reader who may read a unit sees the same report numbers as before, on each level, on screen and in the PDF.
```

```text
Does not show whether the numbers match for every report kind and level, or only for the sampled report; the PDF is not compared to the screen for each one.
```

yes

no

None.

#### E3

##### Promises

P2

```text
Creating, editing or deleting a report is refused for a reader without write access on the unit.
```

```text
Does not show whether a refused write leaves the report unchanged, nor a reader with write access on a different unit.
```

yes

no

None.

#### E4

##### Promises

P2

```text
Each refusal of today keeps its reason and words: the limit of the free version, a window starting before the kept history (with the earliest possible day), unusable input, and an unknown template.
```

```text
Does not show each of the four refusals reached through the public paths, nor the exact earliest day at the boundary of kept history.
```

yes

no

None.

#### E5

##### Promises

P3

```text
An edit on an outdated report is refused as changed by someone else, and none of the other person's change is lost.
```

```text
Does not show the refusal text for a second stale edit, nor that the reader's own unsaved input survives the refusal.
```

yes

no

None.

#### E6

##### Promises

P4

```text
Notes of a report are read, written, changed and deleted under today's rules, with today's refusals.
```

```text
Does not show a reader with read access but no write access being refused on note writes, nor the note refusal words compared to before.
```

yes

no

None.

#### E7

##### Promises

P5

```text
The page of all reports lists, and offers creation for, only units and reports the reader may read, on every level.
```

```text
Does not show a reader with write access on a unit they cannot read, nor the list on every level in one sample session.
```

yes

no

None.

#### E8

##### Promises

P6

```text
Creating or removing many reports at once answers for each unit or report on its own; one refusal does not hide the others.
```

```text
Does not show a mixed batch where a refusal sits between two successes, nor the per-item answer order.
```

yes

no

None.

#### E9

##### Promises

P6

```text
Creating many reports at once needs Premium, and one run holds no more than today's maximum.
```

```text
Does not show the boundary of the maximum (one more is refused, the maximum is accepted) nor the Premium check on a free instance.
```

yes

yes

None.

#### E11

##### Promises

P8

```text
The REST addresses for reports keep answering as before, and the API description marks them deprecated.
```

```text
Does not show the deprecated marker in the published description for each address, nor the answer shape for each address.
```

yes

no

None.

#### E12

##### Promises

P1

```text
A reader who may not read a unit is refused on each report of it, and the refusal looks the same whether or not the unit or the report exists. A direct link shows the text of the unit's page (unavailable or no longer accessible, contact a System Admin). When the right goes away while the unit's page is open, opening a report says: You don't have access to this report.
```

```text
Does not show a direct link and a right taken away while the page is open side by side, for an existing and a missing report.
```

None.

None.

None.

#### E13

##### Promises

P7

```text
A failed or slow request for a report, its notes or the page of all reports looks as it did before the change. Reading a report that is gone, not readable or of a newer version is final: no Retry is offered and it is not asked for again. A note that was deleted in the meantime keeps its earlier words when it is edited or deleted, Try again included.
```

```text
Does not show a slow answer that arrives after the reader has moved on, nor the loading and failure looks on a throttled connection.
```

None.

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
probe-report.log: REST and GraphQL report numbers identical on levels 1, 2, 3 (then-and-now report, all metrics, differences none). On-screen page and PDF text of each level identical to the pages of commit ed0734b5e (before change): line differences none. Sampled one report per level, one report kind.
```

### E3

met

#### Observations

```text
probe-refusals.log: Sam (no right on L2 no3) GraphQL unit query: not-allowed, identical body for existing report, missing report and missing unit; REST 404 for all three. Page for all three shows 'This portfolio is unavailable or you no longer have access. Contact a System Admin...', never the words 'You don't have access to this report.' Same unit message as before-change pages (final-answers log). After Alex removes Sam right while report page open, page shows 'You don't have access to this report.' Sam writes on readable read-only L1 no1: GraphQL not-allowed, REST 403 empty body; data unchanged on re-read. Sam writes on L2 no3: GraphQL not-allowed, REST 404; unchanged. Admin of L3 no5 deleting report 7 of L2 no3: NOT_FOUND refusal, unchanged.
```

### E4

met

#### Observations

```text
probe-reasons.log: THEN_BEFORE_CUTOFF with earliestStart 2025-12-26 (GraphQL; REST 400 code then-before-cutoff) and wizard text 'keeps history from 26 Dec 2025'; window starting exactly on 2025-12-26 accepted; after DB cutoff change refusal gives earliestStart 2026-01-25. Refused over GraphQL and REST with reasons: NAME_MISSING, NAME_TOO_LONG, THEN_TOO_SHORT (wizard: 'Then needs at least 14 days.'), THEN_ENDS_IN_THE_FUTURE, NO_METRIC_SHOWN, UNKNOWN_METRIC, DUPLICATE_METRIC. TEMPLATE_NOT_SUPPORTED: stored newer-version report page says 'This report was made by a newer version of Lighthouse and can't be shown here.' REPORT_CAP_REACHED on free licence: wizard 'Community includes 1 Then & Now report per Portfolio. Delete it, or use Premium for unlimited reports.'; REST 403 report-cap-reached. CHANGED_MEANWHILE on stale edit (GraphQL and page, twice): text 'This report was changed by someone else. Reload to see their changes.', typed name kept in dialog; after reload other user change present; REST 409 concurrency-conflict. Before-change word comparison exists only for name-missing (rest log).
```

### E5

met

#### Observations

```text
probe-reasons.log: THEN_BEFORE_CUTOFF with earliestStart 2025-12-26 (GraphQL; REST 400 code then-before-cutoff) and wizard text 'keeps history from 26 Dec 2025'; window starting exactly on 2025-12-26 accepted; after DB cutoff change refusal gives earliestStart 2026-01-25. Refused over GraphQL and REST with reasons: NAME_MISSING, NAME_TOO_LONG, THEN_TOO_SHORT (wizard: 'Then needs at least 14 days.'), THEN_ENDS_IN_THE_FUTURE, NO_METRIC_SHOWN, UNKNOWN_METRIC, DUPLICATE_METRIC. TEMPLATE_NOT_SUPPORTED: stored newer-version report page says 'This report was made by a newer version of Lighthouse and can't be shown here.' REPORT_CAP_REACHED on free licence: wizard 'Community includes 1 Then & Now report per Portfolio. Delete it, or use Premium for unlimited reports.'; REST 403 report-cap-reached. CHANGED_MEANWHILE on stale edit (GraphQL and page, twice): text 'This report was changed by someone else. Reload to see their changes.', typed name kept in dialog; after reload other user change present; REST 409 concurrency-conflict. Before-change word comparison exists only for name-missing (rest log).
```

### E6

met

#### Observations

```text
probe-notes.log (current build only, no before-change baseline): Alex add/edit/delete works; empty, blank, 2001-char text refused NOTE_TEXT_MISSING / NOTE_TEXT_TOO_LONG with page texts 'A note needs some text.' and 'A note can have at most 2000 characters.'. Sam read-only: notes visible, no add field, GraphQL not-allowed and REST 403 on add, edit, delete. Sam Admin: own note add/edit/delete ok; other author note NOTE_NOT_YOURS (GraphQL) and REST 403 note-not-yours. Note deleted by someone else: edit gives NOT_FOUND, page shows 'This note couldn't be saved. Try again.' with Save and Cancel still offered; delete gives NOT_FOUND, page shows 'This note couldn't be deleted. Try again.' with Edit and Delete still offered. Repeat edit/delete of gone note: NOT_FOUND again (GraphQL), REST 404.
```

```text
probe-rest.log: 48 REST requests on team, portfolio, level-and-number and across-unit addresses, before-change build vs current build: status and body identical in all 48 after placeholders. Swagger description: report operations 34 before 20 deprecated, now 34 of 34 deprecated (every report path listed deprecated).
```

### E7

met

#### Observations

```text
probe-all-reports.log: Alex list covers levels 1-3, includes item 'Not supported in this version'. Sam reading L1 no1 and L2 no3 sees only those, Create reports greyed; Sam Admin of L2 no3 plus read L1: Create offered, wizard owners only Project Apollo; Nora (no right): empty list and creation options, Create greyed, text 'Reports are created on a Team or Portfolio Reports tab...'.
```

### E8

met

#### Observations

```text
probe-runs.log: GraphQL and REST run over 4 units: per-unit outcomes in request order, created and NOT_ADMIN mixed, one run succeeds around refusals. Mid-run right removal on page: per-unit outcome, others created, text 'Not created: you are no longer Admin'. Removal run: per-id outcomes (removed, ALREADY_GONE, NOT_ADMIN), others removed. 50 units: 50 outcomes, all created; removing 50 ids: all removed. 51 units GraphQL: whole-run refusal TOO_MANY, nothing created; REST 400 'A run holds at most 50 Teams and Portfolios.'; page wizard with 59 ticked: 'Pick at most 50.', Create greyed. Without Premium (sign-in off): GraphQL NEEDS_PREMIUM whole-run refusal, nothing created; REST 403 'Access Denied: Premium Features Required'; page Create greyed with 'This feature requires a premium license.'; removal without licence allowed.
```

### E9

met

#### Observations

```text
probe-runs.log: GraphQL and REST run over 4 units: per-unit outcomes in request order, created and NOT_ADMIN mixed, one run succeeds around refusals. Mid-run right removal on page: per-unit outcome, others created, text 'Not created: you are no longer Admin'. Removal run: per-id outcomes (removed, ALREADY_GONE, NOT_ADMIN), others removed. 50 units: 50 outcomes, all created; removing 50 ids: all removed. 51 units GraphQL: whole-run refusal TOO_MANY, nothing created; REST 400 'A run holds at most 50 Teams and Portfolios.'; page wizard with 59 ticked: 'Pick at most 50.', Create greyed. Without Premium (sign-in off): GraphQL NEEDS_PREMIUM whole-run refusal, nothing created; REST 403 'Access Denied: Premium Features Required'; page Create greyed with 'This feature requires a premium license.'; removal without licence allowed.
```

### E11

met

#### Observations

```text
probe-rest.log: 48 REST requests on team, portfolio, level-and-number and across-unit addresses, before-change build vs current build: status and body identical in all 48 after placeholders. Swagger description: report operations 34 before 20 deprecated, now 34 of 34 deprecated (every report path listed deprecated).
```

### E12

met

#### Observations

```text
refusals.log s1 (real browser, Sam may read L1 no1 only): direct link to a report of unit L2 no3 (Sam has no right) and to a missing report on that unit and to a report of a nonexistent unit: page text identical in all three: 'This portfolio is unavailable or you no longer have access. Contact a System Admin if you need access restored.' GraphQL unit(...) answers identical (status 200 not-allowed 'You are not allowed to read this unit.'). Reports tab of L2 no3 shows the same unavailable text. Missing report on readable L1 no1 shows 'This report no longer exists.' (other case).
```

```text
refusals.log s1b: Sam may read L3 no5 with Reports tab open; Alex removes Sam right (DELETE membership 204). Page receives GraphQL not-allowed. 8 s after clicking existing report 'L3 no. 5 Quarter & review one' the page shows 'You don't have access to this report.' Only an existing report tested here; missing report with right removed while page open NOT shown in this log.
```

### E13

met

#### Observations

```text
final-answers.log, current pages (before pages from commit ed0734b5e in same log, REST-based, GraphQL counts not comparable): 8 s after open, refusals that asking again cannot change: missing report on readable unit 'This report no longer exists.' (no Retry, 1 GraphQL request); report on unreadable unit 'This portfolio is unavailable...' (no Retry, 0 requests); report of newer version 'This report was made by a newer version of Lighthouse and can't be shown here.' (no Retry, 1 request); missing unit 'This team is unavailable...' (no Retry, 0 requests). No repeat requests shown.
```

```text
final-answers.log slow block, before and current identical: reader opens 'Slow to arrive' (answer held back, page 'Loading report…'), moves on to 'Opened meanwhile' without reload; then held answer released; 10 s later page shows 'Opened meanwhile' and never 'Slow to arrive'. Late answer did not land.
```

```text
slow-report.log, report page, before (REST) and current (GraphQL) side by side: answer held 5 s -> 'Loading report…' then content at 5.5 s, both versions. Server 500 -> 'Loading report…' with 3 requests, then 'This report couldn't be loaded. Reload to try again.' + Retry at 3.5 s, both. Connection break -> same 3 requests, same Retry text, both. 200-with-error answer: current same failure look as 500 (before: not possible). Only transient difference: current 5.5 s shows 'Notes' without count for 0.1 s before 'Notes (0)'. Loading and failure looks match before.
```

```text
slow-notes.log, notes panel, before (REST) and current (GraphQL): held answer 5 s -> 'Loading notes' then 'Notes (1)' list, both. Server 500 and connection break -> 'Notes / Could not load the notes / Retry' with 3 requests, both, at about 2 s. Current 200-with-error -> same failure look. Dimmed/spinner state identical in shape; timing differs by under 0.5 s only.
```

```text
slow-all-reports.log, page of all reports, before and current side by side: held answer 5 s -> blank then list at 5.5 s, both. Server 500 and connection break -> blank with spinner, then 'The reports couldn't be loaded. / Retry' at 3.5 s with 3 requests, both. 200-with-error current -> same failure look. Before and current identical.
```

```text
notes.log s1 (Alex, current only, no before run for this case): note 'Gone before Delete' deleted by another (DELETE 204) while page open, then Delete pressed: page shows 'Gone before Delete' with Edit/Delete and 'This note couldn't be deleted. Try again.' Words kept, error shows Try again. Note 'Gone before Edit is saved' deleted by another, then Edit and Save: note row shows an edit field (text not readable in capture: edit fields always show a zero-width marker, also after a 2001-char save) plus 'This note couldn't be saved. Try again.' with Save and Cancel. Earlier words inside the edit field NOT observable by this capture. GraphQL and REST edit/delete on the gone note: NOT_FOUND / 404, no retry loop.
```

```text
notes.log s2 and s4: Alex and Sam add, edit, delete notes; refusals NOTE_TEXT_MISSING / NOTE_TEXT_TOO_LONG / NOT_FOUND / NOTE_NOT_YOURS keep the same wording on GraphQL and REST (400/403/404 codes). Saves over GraphQL show the refusal text next to the still-open edit form. Notes reload after delete; Notes (0) after reload for gone notes. Notes list newest first with canModify per caller (consistent with S3).
```
