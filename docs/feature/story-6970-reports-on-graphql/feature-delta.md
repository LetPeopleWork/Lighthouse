# Feature Delta: story-6970-reports-on-graphql

**ADO**: Story #6970 *Reports move to GraphQL*, under Epic #6959. DISCUSS, DESIGN and DEVOPS were done for the Epic's first batch and
are in `docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md`; the rules for every module are in ADR-301. This file
holds what is decided during DELIVER of #6970.

**Slices.** nwdes numbers them from one, so its numbers differ from the plan:

| Here | In the plan | What the user can do, over GraphQL |
|---|---|---|
| S1 | S2 | Open a report, and export it as PDF. Before it: what the free version still allows gets its own field |
| S2 | S3 | Create, edit and delete a report, with every refusal |
| S3 | S4 | Read and write the notes of a report |
| S4 | S5 | Use the page of all reports. Then the REST service in the frontend goes and the REST addresses are marked deprecated |

## Wave: DELIVER / Maintainer decisions (2026-12-25)

| # | Decision |
|---|---|
| R1 | Rigor `standard` for all four slices: makers `sonnet`, reviewers and examiner `haiku` (M1 of the Epic) |
| R2 | AFK mode. Each slice ends with refactor, review and its own mutation run, and is pushed on its own with CI watched |
| R3 | Work happens in the main checkout, without a lane. `origin/main` was merged into it first |
| R4 | A missing right on a report says "You don't have access to this report." and names nobody to ask. The list text stays as shipped |
| R5 | GraphQL writes no log line per request. The Error entry of an unexpected failure names the operation (`aa5493b24`). Replaces the last sentence of D10 of the Epic |
| R8 | No 5-minute review window after a slice. The summary is still posted |
| R7 | Before each slice push, `origin/main` is merged into the local `main`, without asking again. The full gates run on the merged code; a conflict that is not trivial is a stop |
| R6 | `creationBlockedByCap` and `communityCap` leave the list for a field of their own on `Unit` (agreed before the start): `reportCreation { blockedByLimit freeLimit }`. The names were proposed by the host and not objected to |
| R9 | Edit and Delete show on a note right after it was added or changed (2026-12-26). An exception to "nothing changes for the user"; see X9 |
| R10 | S3 is pushed after a shorter set (2026-12-26): both builds, the backend tests of reports, GraphQL and the architecture, the frontend tests of reports and of the API services, and the browser tests of reports. CI runs the rest. The full gates run once at the end of the Story |
| R11 | The oracle of S4 was rejected in three review rounds. It goes to a fourth, focused one: the plan names the existing page tests for the loading and failure look, and only that change is judged (2026-12-26) |
| R12 | S4 is pushed after the shorter gate set too, its backend groups run one by one and timed. The full gates run once at the end of the Story. A fix gets a focused review by the same reviewer; the review of the whole Story stays full (2026-12-26) |
| R13 | S4 gets no push of its own. Everything not pushed yet goes out in one push once the whole Story was examined (2026-12-26). Replaces R12's push of S4; the full gates run before that push |
| R14 | A note added while the list of notes is still loading can stay hidden until the next read. It was so before this Story, the note is saved, and it is left as it is: no fix and no Bug (2026-12-26) |
| R15 | A direct link to a report of a unit one may not read keeps the text of the unit's page ("This portfolio is unavailable or you no longer have access. Contact a System Admin if you need access restored."). The report's own text shows when the right goes away while the page is open. Narrows R4 (2026-12-26, after EXAMINE) |
| R16 | Editing or deleting a note that was deleted in the meantime keeps saying "This note couldn't be saved. Try again." and "This note couldn't be deleted. Try again.", as before this Story: no fix and no Bug (2026-12-26, after EXAMINE) |

Still binding from the Epic: G3, G5, G8, G9, D3 to D9, and the corrections C1 to C3.

## Wave: DELIVER / Slow component tests, times of the CI run of 2026-12-25 (51749463450)

Replaces the local times in the Epic's list. All report test files together: 1,113 tests, 166 s.

| Slice | Test file | Tests | Time |
|---|---|---|---|
| S1 | `ReportView.exportPdf.failures` | 19 | 9.2 s |
| S1 | `ReportView.exportPdf` | 23 | 7.3 s |
| S1 | `ReportsTab.exportPdf` | 16 | 6.8 s |
| S1 | `ReportView` | 91 | 6.5 s |
| S2 | `ReportsTab` | 47 | 9.9 s |
| S2 | `ReportsTab.createWizard` | 55 | 8.9 s |
| S2 | `ReportView.editWizard` | 17 | 6.6 s |
| S3 | `ReportView`, the rest: summary and panel rules | 91 before S1, 35 after S3 | not measured in CI yet |
| S4 | `ReportsPage.combinedPdf` | 13 | 12.5 s |
| S4 | `BulkReportWizard` | 41 | 10.1 s |
| S4 | `ReportsPage.usageData` | 10 | 7.2 s |
| S4 | `ReportsPage.removal` (new on the list) | 6 | 6.8 s |

## Wave: DELIVER / Choices of the design (2026-12-25, taken in AFK mode)

| # | Choice | Why |
|---|---|---|
| X1 | A write without the right is an error `not-allowed`, as a read is, not a refusal in the payload | One way to say "no access" for reads and changes |
| X2 | Inputs that the app never sends (no units, no token) are an error `invalid-request` with today's text | They are mistakes of a caller, not refusals a screen shows |
| X3 | Who is asking reaches Reports through a small object that Access fills, never as the signed-in user | A rule of the module forbids Reports to see the user |
| X4 | `ReportRefusalReason` is complete from the first slice on | An enum that grows per slice would change the contract four times |
| X5 | `createdAt`, `lastEditedAt` and `daysSinceThenEnded` are not in the schema | No screen shows them; a field can be added when one does |
| X6 | Opening "Edit" from the list without the right shows the approved access text | It is the same failed read of a report |
| X7 | New types of the application live in `Modules/Reports/Domain`, not in `Models/Reports` as the design says (`ReportCreation` in S1) | The shared `Models` folder may only shrink; an architecture test refuses a new type there |
| X8 | Editing and deleting a note never answer `CHANGED_MEANWHILE`, although the design record of S3 lists it | Notes carry no version. The store answers a note deleted meanwhile as not found, as REST does. The reason stays for edits and deletes of a report |
| X9 | A note offers its author Edit and Delete right after it was added or changed. Until now it did so only once the notes were read again | The REST answer to a save said `canModify: false` for the writer's own note. REST keeps that answer until its addresses go |
| X10 | Who writes a note is decided in `Modules/Reports/Domain`, and the port is registered through `ReportsModule.AddReportCallerRights`, not in `Application` and `Program` as the design says | Architecture tests refuse the places the design names |
| X11 | Deleting several reports answers a number that no longer exists as removed ("already gone"), also to somebody who may not change the unit it was on. So the answer tells that person whether a number is in use, and nothing else | It is what the REST address does on purpose: a report that is gone has no unit left whose right could be checked, and two people cleaning up at once see no error. "Access before existence" holds for units and for one report, where the unit is named |
| X12 | `createReports` and `deleteReports` answer an empty `outcomes` when the whole run is refused | The design left it open |
| X13 | In `createReports` and `deleteReports` a unit or report that is missing or not allowed is told in its own outcome, never in the errors list | D3 of the Epic, which uses the errors list, is about `unit(level, number)`, one unit. The promise for several is: each is answered on its own, and one refusal does not hide the others. A review took the short form of D3 in its instructions for a rule about runs too |
| X14 | A run over several units or reports keeps its one line in the log, also when GraphQL asked for it | R5 is about a line per GraphQL request. This line belongs to the run itself, is there today and says what the run did; without it support would lose it when the REST address goes |

GraphQL answers are not compressed, REST reads were: the server compresses GET only. For reports this is a few kilobytes. It matters for
the Flow metrics (#6963), whose answers are large.
