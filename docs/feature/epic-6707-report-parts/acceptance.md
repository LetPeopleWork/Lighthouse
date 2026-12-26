# Acceptance brief: epic\-6707\-report\-parts

## Slices

None.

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

### Waivers

None.

## Charter

None.

## Examination

None.
