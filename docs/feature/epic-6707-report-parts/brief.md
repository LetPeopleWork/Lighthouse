# Product brief: epic\-6707\-report\-parts

## Request

```text
Choose what a report shows (Epic 6707): the creator of a Then & Now report chooses which numbers each of its sections shows, in which order the sections come, and whether the notes are printed in the PDF. Existing reports look the same until someone changes them.
```

## Work

M

```text
A flow coach puts together the report its reader needs: the numbers that matter, in the order of the meeting, with the notes that explain them
```

### Rework

None.

## Promises

### P1

Outcome

```text
For Cycle Time, Throughput, WIP, Work Item Age and Arrivals the creator of a Then & Now report chooses which numbers are shown. The report on screen and its PDF show those numbers and no others in that metric's panel. Arrivals offers Total and Per day: Per day shows or hides Arrivals per day and Throughput per day together, and the sentence about the gap between them always stays
```

#### Amendment

```text
The maintainer, 2026-12-26 (feature-delta.md, decisions V10 and V14)
```

```text
arrivals have no settings at all? a bit strange no?
```

### P2

Outcome

```text
A report made before this change shows the same numbers in the same order as before and prints no notes, until someone changes its sections or its notes choice. Renaming it changes none of these
```

#### Amendment

None.

### P3

Outcome

```text
A new report starts with two numbers per metric: Cycle Time 85th and 50th, Throughput total and per day, WIP and Work Item Age median and max, Arrivals total and per day. Whoever creates reports for several units makes the choice once and every report gets it
```

#### Amendment

```text
The maintainer, 2026-12-26 (feature-delta.md, decisions V10 and V14)
```

```text
arrivals have no settings at all? a bit strange no?
```

### P4

Outcome

```text
A shown metric shows at least one number: the wizard does not save without one and says 'Choose at least one number'. Hiding a number deletes nothing: when it is shown again, its Then value is still there
```

#### Amendment

None.

### P5

Outcome

```text
The header sorts metrics into Improved and Got worse by the shown numbers only. When a hidden number of a shown metric got worse, a visible line says so and names metric and number, for example 'Not shown, but got worse: WIP (Average)', on screen and in the PDF, also when nothing else can be compared. When none got worse, there is no such line. A metric that is switched off as a whole is not mentioned
```

#### Amendment

None.

### P6

Outcome

```text
A save made on an outdated report is refused as today, and nothing of the other person's sections, order or notes choice is lost. A report that a later version saved with sections or numbers this version does not know still opens, without them
```

#### Amendment

None.

### P7

Outcome

```text
The creator moves sections up and down, with the mouse or the keyboard, and a screen reader hears the new place. The report and its PDF use that order, and a section that was hidden returns to its place. The first section cannot move up and the last cannot move down
```

#### Amendment

None.

### P8

Outcome

```text
When 'Include notes in the PDF' is on, the PDF prints the report's notes after its sections, each with its date and, where the author is known, the author's name; with 'With author names' off, without the name. When it is off, or there are no notes, the PDF says nothing about notes. In a PDF of several reports each report follows its own choice
```

#### Amendment

```text
Story 6958 as agreed with the maintainer in DISCUSS (feature-delta.md, Story 3)
```

```text
The Story says: given a note without a known author, then it is printed with its date only. The host left that out when recording the promise
```

### P9

Outcome

```text
When notes are to be printed and cannot be loaded, no PDF is made and the user is told that it failed. For a PDF of several reports the message names the report
```

#### Amendment

None.

## Scope

```text
The wizard's step 'Sections' (before: 'Metrics & name') when creating one report, creating for several units and editing; the open report; its PDF, alone or with others
```

```text
The usage-data event 'A report was created' also says which sections the report shows
```

```text
Charts, item lists, items behind a number, templates, the same section twice, last-day values, a link from the PDF back to Lighthouse, percentiles the user adds
```

```text
Any change to the REST addresses of reports: what is new is offered over GraphQL only
```

## Decisions

```text
Hidden numbers that did not get worse are not mentioned anywhere in the report (maintainer, 2026-12-23)
```

#### Status

Confirmed


```text
A part of a report is called a section, on screen, in code, in the stored data and in the glossary (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
The notes choice is off for existing and new reports; once it is on, author names are on until switched off (maintainer, 2026-12-23)
```

#### Status

Confirmed


```text
The sketches of the step, the header's warning and the notes in the PDF are approved as drawn in feature-delta.md (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
The Sections step has a line between sections and puts a section's numbers close beside its name, the move buttons at the right; no boxes and no chips (maintainer, 2026-12-26)
```

#### Status

Confirmed


```text
The warning about hidden numbers never names Arrivals: only its gap counts as better or worse, and the gap is always shown (maintainer, 2026-12-26)
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
Story 6956: the creator chooses which numbers each metric of a report shows, and the header warns when a hidden number got worse
```

#### Promises

P1

P2

P3

P4

P5

P6

#### Depends on

None.

#### Slice work

None.

### S2

```text
Story 6957: the creator puts the sections of a report in the order they want, chooses the numbers of Arrivals too, and sees which numbers belong to which section
```

#### Promises

P7

P2

P1

P3

#### Depends on

S1

#### Slice work

None.

### S3

```text
Story 6958: the notes of a report are printed in its PDF, with or without author names
```

#### Promises

P8

P9

P2

#### Depends on

S1

#### Slice work

None.
