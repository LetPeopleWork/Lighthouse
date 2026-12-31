# Feature Delta: epic-6959-graphql-foundation-and-reports

**ADO**: Epic #6959 *Move the API to GraphQL, module by module*. This feature is its first batch: Story #6960 (foundation) and
Story #6970 (reports). The later modules become features of their own.

**Waves**: DISCUSS (2026-12-23), all questions answered. DESIGN (2026-12-23), with DEVOPS in
one section of it. DELIVER is next.

**One line**: everything a user does with reports runs over GraphQL, and looks and behaves as today.

**Evidence**: `docs/feature/story-6886-graphql/` (spike, proof of concept, maintainer decisions, rules for the schema).

## Wave: DISCUSS / Request (maintainer, 2026-12-23, verbatim)

> then, let's start the discuss and design of the new epic. question there: we can do this stretched over many releases, right, so we start with 2-3 stories, and keep doing it in parallel to other work? Then as input, the next feature will be about reports, so we may start with this before...

> I will do epic 6707 after we did the reports story, so it should work against graphql already. that makes sense? Then we 6299 after we moved the flow metrics, it hink that'd be nice way.

> one major point: we used to have "team" nad "portfolio", but now we essentially talk about "units" on different "levels" and we would like to remove the specific endpoints and just have generic ones (for the most part all units on any level are the same, just minor differences). this si something we can probably also simplify while moving to graphql?

> and yes, create a new story for the reports, and then we do foundation adn report first, then the other epic

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| G1 | The move is stretched over several releases, beside other work. Every module Story can be released alone | Confirmed |
| G2 | Order: Foundation (#6960), Reports (#6970), then Epic #6707 on GraphQL; #6378 and Flow metrics (#6963), then Epic #6299. The others follow when they fit. Replaces "Delivery first" (decision 3 of Story #6886) | Confirmed |
| G3 | The schema knows a unit on a level, never a Team or a Portfolio. An operation exists once for units on every level | Confirmed |
| G4 | A real difference between units is a property of the level or the unit, not a second set of operations | Confirmed in principle ("minor differences"); the form is for DESIGN |
| G5 | Nothing changes for the user in this feature: same screens, words, refusals and PDF | Proposed |
| G6 | REST's retirement is announced once Reports has shipped | Proposed |
| G7 | GraphQL becomes the stable contract for users' scripts once most modules have moved. Until then it works with API keys and the docs say it may still change | Confirmed (2026-12-23) |
| G8 | A moved screen has no switch back to REST. Once a module is on GraphQL, that is what we support | Confirmed (2026-12-23) |
| G9 | General rule for every module: once it has moved, its REST endpoints are deprecated and frozen. They keep working until #6969; anything new is offered over GraphQL only | Confirmed (2026-12-23) |
| G10 | DESIGN covers #6960 and #6970 only. Every later module Story gets its own DESIGN. What binds all modules goes into the ADR that replaces ADR-288 | Confirmed (2026-12-23) |

## Wave: DISCUSS / What the code shows (2026-12-23)

- **Reports is ready.** Its rules live in `Modules/Reports` and already answer with named outcomes. The controllers only translate them.
- **34 REST endpoints, 14 different operations.** Ten of them exist three times: for a Team, a Portfolio and a unit on a level.
- **Metrics show how little differs.** Of 37 Team and 39 Portfolio endpoints, 33 have the same address. Four exist only for a Team
  (features in progress, features worked on, forecast input candidates, SLE risk), six only for a Portfolio (mostly Feature size,
  which a Team has in a controller of its own).
- **The PDF print page** reads reports too, through a narrow port of its own (ADR-245).

## Wave: DISCUSS / Promises

Behaviour stays, so each promise pins what holds today. The refusals are existing ones that must survive the move.

| # | Promise |
|---|---|
| V1 | Someone who may read a unit sees its reports, on any level. Someone who may not is told "not allowed", whether or not the unit exists (maintainer, 2026-12-23; REST says "not found") |
| V2 | For someone who may read, a unit number that does not exist on the named level is "not found", never the unit with the same number on another level |
| V3 | A report opens with the same numbers as today, on screen and in the PDF |
| V4 | Creating, editing and deleting need write access on the unit. Each refusal of today keeps its reason: the limit of the free version, a window that starts too early, unusable input, a template this version does not know |
| V5 | An edit made on an outdated report is refused, and nothing of the other person's is lost |
| V6 | Notes can be read, written, edited and deleted under today's rules |
| V7 | The list across units shows only reports of units the reader may read |
| V8 | Creating or removing many reports answers per unit or per report, so one refusal does not hide the others. Creating many needs Premium |
| V9 | A failed or slow request looks as it does today |

**Exploration judgment:** skipped for V1 to V9. No behaviour is new; order, races and refusals are settled and tested on REST. The
existing tests at the service port keep proving them.

## Wave: DISCUSS / Slices

| Slice | Story | What the user can do, over GraphQL | Size |
|---|---|---|---|
| S1 (skeleton) | #6960 | See the reports of a unit, on any level. Brings the schema, the access check with its guard test, generated types in build and CI, blocked mode and errors, and the check on Docker, Windows, macOS, Standalone, PostgreSQL and Sonar | L |
| S2 | #6970 | Open a report, and export it as PDF | M |
| S3 | #6970 | Create, edit and delete a report, with every refusal | M |
| S4 | #6970 | Read and write the notes of a report | S |
| S5 | #6970 | Use the page of all reports: list, create for several units, remove several. Then the REST service in the frontend goes and the REST endpoints are marked deprecated | M |

S2 to S5 build on S1. S5 comes last. Five slices is the most one feature may hold; if DESIGN finds S1 too large, the platform
checks become a feature of their own.

## Wave: DISCUSS / Not in this feature

Report parts and settings (#6707); charts in reports (#6299); any other module; removing REST or the OpenAPI check (#6969); a
documented public GraphQL API; running modules on their own.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. The same rules through `IRbacAdministrationService`; new is the guard test that no entry field forgets to say how it checks |
| Lighthouse-Clients CLI / MCP | None. REST stays for them until #6969 |
| Website marketing surface | N/A, because users see no change |
| Context map (ADR-270) | Touches Reports, reads Access, Licensing and Organisation set-up as today. No new concept, edge or domain event. The published language towards our own frontend becomes GraphQL: update the map's line on the public HTTP API |
| UI surface (ADR-271) | N/A, because no screen moves |
| Improvement backlog | Epic #6508 has #6378 (needed before Flow metrics, not here) and #6380 (independent). Nothing needs to come first |

## Wave: DESIGN / Decisions (2026-12-23, Proposed)

Record: ADR-301 (rules for every module). Below is only what this feature adds.

| # | Decision | Why |
|---|---|---|
| D1 | The mapping "which right counts on which level", today private in `RbacGuardAttribute`, moves to `Modules/Access/Contracts`. The REST guard and the GraphQL guard both use it | Two copies of an access rule would drift apart |
| D2 | GraphQL guards live in `Modules/Access/Adapters/GraphQl`: `[UnitRead]` and `[UnitWrite]` take the unit's key, `[ChecksAccessItself("why")]` is the marker | Same place and form as the REST guards |
| D3 | `unit(level, number)` gives a `Unit` that holds only its key. Every field on it is added by a module and guards itself. A missing unit or an unknown level makes `unit` null, with an error of code `not-found`; a denied read does the same with `not-allowed` | Rule 5 of the ADR; keeps the schema splittable. `Unit` belongs to Organisation set-up |
| D4 | `ReadableOwners` moves from `ReportsController` into the Reports application layer, behind a port for reading rights beside the existing one for writing. `CallerOf` for notes moves there too | Both APIs need them, and controllers go away |
| D5 | Reports gets GraphQL types of its own. The metrics map becomes a list: `metrics { key atThen { number value sampleSize absentReason } atNow { ... } }` | GraphQL has no maps with free keys. #6707 adds parts beside it without a break |
| D6 | The old `ownerKind` is not carried over | It is deprecated and names every upper unit "Portfolio" |
| D7 | One payload shape for reading one report and for every change: the value, or `refusal { reason earliestStart }` | One way to handle refusals; exhaustive in the frontend |
| D8 | A changed-meanwhile conflict is a refusal reason (`ChangedMeanwhile`), caught in the Reports adapter | The MVC filter does not run here |
| D9 | The frontend module has a narrow port `ReportsApi` with the method names of today's `ReportService` | The hooks, the print page's port and most of the 41 test files change an import, not their logic |
| D10 | (Option names to confirm in S1) GET requests, file uploads, request batching and the GraphQL tool page are off. Hot Chocolate's cost limits stay on. The operation name is logged | Smallest open surface; one address needs a name in the log |

## Wave: DESIGN / Schema of this feature

```graphql
type Query {
  unit(level: Int!, number: Int!): Unit
  reports: [ReportSummary!]!                       # every report the caller may read
  reportCreationOptions: ReportCreationOptions!
}
type Unit {                                        # the same for every level
  level: Int!
  number: Int!
  reports: UnitReports!                            # Reports adds these three
  report(id: Int!): ReportPayload!
  reportTemplates: ReportTemplates!
}
type Mutation {
  createReport(unit: UnitKey!, report: NewReport!): ReportPayload!
  editReport(unit: UnitKey!, id: Int!, edit: ReportEdit!): ReportPayload!
  deleteReport(unit: UnitKey!, id: Int!): DeleteReportPayload!
  createReports(units: [UnitKey!]!, report: NewReport!): BulkCreationPayload!   # Premium
  deleteReports(ids: [Int!]!): BulkRemovalPayload!
  addReportNote / editReportNote / deleteReportNote (...): ReportNotePayload!
}
type ReportPayload { report: Report  refusal: ReportRefusal }
type ReportRefusal { reason: ReportRefusalReason!  earliestStart: LocalDate }
enum ReportRefusalReason { NotFound NotAllowed ChangedMeanwhile ReportCapReached ThenBeforeCutoff ... }
```

`Report` has a `notes` field; with it, 14 REST operations become 5 reads and 8 changes. The enum has one member per code of
`ReportRefusalCodes` plus `NotFound`, `ChangedMeanwhile`, `NeedsPremium` and `TooMany`; a test compares the two lists.

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| Reports' queries, commands, notes, bulk ports, `ReportOutcome` | REUSE | They already answer with named outcomes for a unit on any level |
| `IReportOwnerLookup.OnLevel` | REUSE | Never answers for a unit of another level (V2) |
| `ReportOwnerWriteAccess` | EXTEND | Moves beside the new read right; both APIs use it |
| `RbacGuardAttribute` mapping | EXTEND (move) | D1 |
| `ServicePortHarness` | EXTEND | Runs the schema without a web host, as in the PoC |
| Guards, schema file test, `askGraphQl`, codegen set-up | CREATE_NEW, after the PoC | Nothing in the product does this; the PoC code is a model and is not merged |
| `models/Reports/*.ts` schemas, `ReportService.ts` | REPLACE | By generated types and `ReportsApi` |

**First step, behaviour-free, own commits:** D1 and D4, then moving the report files into `src/modules/reports`.

## Wave: DESIGN / Looks

No new screen, so no sketch to approve. Loading and failure stay as they are: the queries keep their keys and hooks, and a failed
GraphQL answer arrives as the same `ApiError`. "Not found" and "type not supported" stay final and are not retried; "not
allowed" joins them. **One visible change:** opening an address of a unit one may not read says "not allowed" instead of "not
found". The report pages have no text for that today. Proposed: **"You don't have access to this report."** and, for a unit's
list, **"You don't have access to these reports."**, in the place and style of today's "no longer exists" message.

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, on the fast lane. The existing tests at the service port stay.
- **Guard tests:** every entry field and every field on `Unit` says how it checks access; a forgetful one is named. The schema
  file equals the code. No name in the schema contains Team or Portfolio. No module uses another module's schema types.
- **One host test** as the named wire contract: not signed in is 401, blocked mode is 403, an API key works, GET is refused.
- **Expensive tests in the area:** four classes are on `HostUsersStillToMove`. The three usage-data classes test the collector,
  whose subject does not change here. `BulkReportOwnerDeletedMidRunOnPostgresTests` needs a real PostgreSQL. All stay.
- **E2E:** `UnitOnAnyLevel.spec.ts` waits for a REST address of a report and must wait for the GraphQL call in S2.
- **Formal model:** not used. No new state, order or concurrency; the conflict check is the existing one.

## Wave: DEVOPS (2026-12-23; the maintainer asked for no separate wave)

- **Platform risk:** none new. Same process, port, database and secrets. No new pipeline stage.
- **Build:** the generated types are missing on a fresh checkout. `build`, `build-docker`, `dev`, `test`, `test:fast` and
  `test:coverage` must each generate them first. The PoC missed `build-docker`, so its Docker image would not have built. The
  Dockerfile copies only `Lighthouse.Frontend`, so the schema file stays inside that folder.
- **Platforms:** Docker, Linux, macOS, Windows and Standalone are proven by the existing packaging and verify workflows, whose
  E2E runs open reports. Program size is compared before and after S1.
- **Usage data:** N/A, because users see no change. The report events come from the browser and stay.

## Wave: DESIGN / For the features that follow

- **#6707:** its design adds `parts` and `notesInPdf` to the REST answer. They go into the GraphQL schema only; a part's settings
  become a type per kind of part. Its new refusal codes become members of `ReportRefusalReason`. ADR-299 (storage) is not touched.
- **#6963 Flow metrics:** adds its fields to `Unit`. That is where rule 3 pays off most, and where the few real differences need
  a decision of their own.

## Wave: DELIVER / Maintainer decisions (2026-12-24)

| # | Decision |
|---|---|
| M1 | Rigor: S1 `thorough` (makers `opus`, reviewers `sonnet`), S2 to S5 `standard` (makers `sonnet`, reviewers `haiku`) |
| M2 | The two texts are approved as written: "You don't have access to this report." and, for a unit's list, "You don't have access to these reports." Place and style as under Looks |
| M3 | DELIVER starts with an independent architecture review of the design, before the first oracle |
| M4 | This DELIVER covers Story #6960 (S1) only. S2 to S5 (Story #6970) come later, as an nwdes feature of their own |
| M5 | S1 wraps up with refactor and review, mutation testing runs once at the end, and S1 is pushed to main once its gates are green |
| M6 | After the second architecture review: fix its one new finding (the blocked-mode refusal belongs in the Domain of Access) and go on without a third round. The architecture tests check the placement, and the final review sees the whole candidate |

## Wave: DELIVER / Corrections to the design (2026-12-24, taken in AFK mode, before the oracle)

| # | Correction | Why |
|---|---|---|
| C1 | Changes D2: the access attributes of the schema are plain attributes in `Modules/Access/Contracts`. The check that enforces them stays in `Modules/Access/Adapters/GraphQl` | Other modules put them on their fields, and a module may reach another one only through its Contracts |
| C2 | Changes D10: the product does not use `HotChocolate.AspNetCore`. A small POST-only endpoint of our own in `Platform/Host` runs Hot Chocolate's core | That package brings `ChilliCream.Nitro.App`: 17.9 MB under the ChilliCream License 1.0, whose terms would have to be passed on to every customer. The standard endpoint does not start without it (probed). The core packages do not need it (probed: a query, an unknown field, GET refused) |
| C3 | D4 moves to the slices that need it (S4 and S5) | Nothing in S1 uses it |
| C4 | The unit page stays as it is. It reads the unit first and stops with its own message when that is refused, so the new list text shows only when the right goes away while the page is open | Nothing else changes for the user (G5) |

C1 to C4 are confirmed by the maintainer (2026-12-24).

After the architecture review of the same day: the DISCUSS line "no new edge" no longer holds. Organisation set-up now depends on
Access, for the guard attributes in its Contracts only, because `unit` is a guarded field of Organisation set-up. This follows from C1.
S1 updates the context map in ADR-270 and `ARCHITECTURE.md` section 4.

## Wave: DELIVER / Changes outside the slice (2026-12-24, taken in AFK mode)

| Change | Why it is here | Who decided |
|---|---|---|
| `b10de35de`: "Copied!" on a table stays for two seconds after the last copy instead of the first, and its timer ends with the toolbar | The old timer kept running after a test had ended and failed the full `pnpm test`, which must be green before the push | Confirmed by the maintainer (2026-12-24) |
| `pnpm test:fast` leaves the component tests out again | `--exclude` had stopped working when the tests were split into two projects; found while building S1 | Asked for by the maintainer (2026-12-24) |

The REST address of the list is not marked deprecated in S1. The plan does that in S5 (#6970), once all of Reports has moved (G9).

## Where S1 (#6960) stands (2026-12-25)

Built, reviewed, examined, mutation-tested and rebased onto `main`. The closing record, with what is knowingly open, is
`docs/evolution/epic-6959-graphql-foundation-and-reports/evolution.md`. Next is #6970 (S2 to S5), as an nwdes feature of its own.

## For the slices and modules that follow (maintainer, 2026-12-25)

- **Start of #6970:** `creationBlockedByCap` and `communityCap` leave the list and get a field of their own on `Unit`, because they
  answer "may I create another report?" and not "which reports are there?". The names are open, for example
  `reportCreation { blockedByLimit freeLimit }`. Agreed by the maintainer.
- **The first module with a right that belongs to no unit** (system admin settings, creating a unit): its design adds an access
  declaration for it beside `[UnitRead]`, and ADR-301 describes it. The rules exist in `IRbacAdministrationService`.
- **Every module Story still open** (#6966, #6962, #6961, #6965, #6968, #6988): its frontend module is used only through its `index.ts`
  from the first slice on (ADR-301 rule 10). Story #7036 adds the check and comes before #6966 (maintainer, 2026-12-31).

### Slow component tests in the area of #6970 (asked for by the maintainer, 2026-12-25)

Local full run of 2026-12-25; the start of #6970 replaces the times with those of the latest CI artifact. The whole module: 48
component test files with 635 tests take 102 s, 25 logic test files with 364 tests take 0.7 s.

| Slice | Test file | Tests | Time |
|---|---|---|---|
| S2 (open, PDF) | `ReportView.exportPdf.failures` | 19 | 6.3 s |
| S2 | `ReportView.exportPdf` | 23 | 4.7 s |
| S2 | `ReportsTab.exportPdf` | 16 | 4.4 s |
| S2 | `ReportView` | 91 | 4.1 s |
| S3 (create, edit, delete) | `ReportsTab.createWizard` | 55 | 7.5 s |
| S3 | `ReportView.editWizard` | 17 | 4.6 s |
| S3 | `ReportsTab` | 47 | 8.0 s |
| S5 (all reports) | `ReportsPage.combinedPdf` | 13 | 8.4 s |
| S5 | `BulkReportWizard` | 41 | 7.0 s |
| S5 | `ReportsPage.usageData` | 10 | 4.4 s |

Plan: the rules a slice touches move onto a function, and their tests with them. Start with the two wizards: both create reports, so
look for cases they share. Nobody has read the files for this yet, so how many tests can move is open.

## Open for DELIVER

| Point | Owner |
|---|---|
| How long a cold start takes with the schema | Measured in S1: no difference that can be told from chance |
