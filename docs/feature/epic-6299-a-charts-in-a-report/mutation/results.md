# Mutation testing: Epic 6299, first half (charts in a report)

## A1 (slice S1: the shared Sections step with its picker, Then & Now moved onto it)

Run 2026-12-29 on `main` at `2ce0ec2e1`, slice base `f949b9c96`. Gate: 80 % per stack.

| stack | score | tested | killed | survived | wall clock |
| --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS), first run | **89.90 %** (276/307) | 307 | 276 | 31 | 9 min 3 s |
| Frontend after the kill round | **90.55 %** (278/307) | | 278 | 29 | 11 s |
| Backend | no run | | | | |

The slice changes no backend file, so there is nothing to mutate there.

The after-figure adds the two mutants the narrowed kill round killed to the first run. That round's own score (80.00 %, 4 of 5)
is not comparable: its one survivor, `if (true)` in `MetricNumbersChoice`, was killed in the first run by tests the round
leaves out.

Configs: `stryker.6997-A1.frontend.json`, `stryker.6997-A1.killround.frontend.json`, and their vitest configs. The slow
tests of the reports list and of the wizard for several units are left out; the wizard for several units is covered by
`ThenAndNowSectionsWithoutCheckboxes.test.tsx`.

| file | killed | survived |
| --- | --- | --- |
| `sections/SectionPicker.tsx` | 49 | 8 |
| `sections/SectionRow.tsx` | 2 | 17 |
| `sections/SectionsStep.tsx` | 61 | 2 |
| `sections/sectionsStepOf.ts` | 22 | 1, killed by the kill round |
| `sections/useSpokenLine.tsx` | 7 | 1 |
| `thenAndNow/MetricNumbersChoice.tsx` | 9 | 2, one killed by the kill round |
| `thenAndNow/thenAndNowSections.ts` | 54 | 0 |
| `sections/sectionPicking.ts` | 29 | 0 |
| `sections/sectionOrder.ts` | 15 | 0 |
| `sections/newSectionId.ts` | 11 | 0 |
| `notesInPdf.ts` | 11 | 0 |
| `useNotesInPdf.ts` | 4 | 0 |
| `ReportWizard.tsx`, `reportRefusalCopy.ts` (changed lines) | 2 | 0 |

### Closed by this pass

| test | scenario it pins |
| --- | --- |
| `SectionsStep.test.tsx`: shows no empty group of numbers beside a metric that offers none | a screen reader is not told of a group with nothing in it |
| `sectionsStepOf.test.ts`: is complete when the name of the report is made of the instance's words | a type may build the report's name from the configured words without the wizard breaking |

Written before the run, for two things the review had missed, and shown to fail by a deliberate break that was then restored:

| test in `ReportWizard.sectionPicker.test.tsx` | the break that makes it fail |
| --- | --- |
| closes alone on Escape: the wizard stays, with what was entered | the picker is no dialog of its own; the picker does not answer Escape |
| gives the keyboard back to 'Add sections' after Done | the picker's dialog does not give the focus back |

### Accepted survivors (29)

- Styling, 21: all 17 in `SectionRow.tsx` (the grid, its areas, wrapping) and in `SectionPicker.tsx` the paddings, the gap and
  the wrapping of long names. The tests run without a layout, so they cannot see these.
- `SectionPicker.tsx` line 84 (2): the key of a group's list. An empty text or another one makes no difference; the same key for
  every group makes React warn, and the groups hold no state that could end up in the wrong one.
- `SectionPicker.tsx` line 106: an empty text element where no reason is given. Nothing is read or seen.
- `SectionPicker.tsx` line 59 and `SectionsStep.tsx` line 62: the `?.` before `focus`. Done and "Add sections" are always
  drawn there; the check is for the compiler.
- `SectionsStep.tsx` line 87: `"down"` to an empty text. Every reader of the direction asks only whether it is `"up"` (equivalent).
- `useSpokenLine.tsx` line 9: counting down instead of up. The number only has to differ (equivalent).
- `MetricNumbersChoice.tsx` line 64: the margin of the message (styling, counted here and not above).

### Not mutated

- `reportTypeSections.ts`: types only. `metricNumbers.ts`, `NotesInPdfChoice.tsx` and the split type files: moved, not changed.
  `sectionsDraft.ts`: the slice only removes lines.
- The changed lines of `BulkReportWizard.tsx` and `reportTypes.ts`, and lines 143 and 224-225 of `ReportWizard.tsx`, were in
  scope but hold nothing Stryker changes. That the choice for the notes is sent is asserted through both wizards.
