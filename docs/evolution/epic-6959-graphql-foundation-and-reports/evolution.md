# Epic 6959, first batch: GraphQL foundation and reports

The first part covers S1 (Story #6960). The second part, further down, covers S2 to S5 (Story #6970), an nwdes feature of its own.

Delivered 2026-12-25: the list of a unit's reports is read over GraphQL, on any level. With it comes everything the next
modules build on: one address, `POST /api/graphql`, for which every field says how its access is checked; the committed schema,
from which the frontend's types are generated in the build and in CI; blocked mode, and errors that arrive as the `ApiError` the
app knows. The user sees one difference: when the right to read a unit goes away while its Reports tab is open, the tab says
"You don't have access to these reports."

The whole-candidate review was accepted in round 2, after one real finding: unreadable text in a request gave a server error and
is now a bad request. EXAMINE accepted E1 to E10. Both judged the commits before the rebase onto `main`; the reviewed candidate
`3852e5b88` is `f5873fdd2` on `main`.

## What was delivered

| Part | Main commits |
|---|---|
| Preparation without a change in behaviour: one owner for the right per level and for the blocked-mode refusal; the report screens in one frontend module | `c483b2276`, `d0586094a` |
| The list over GraphQL, and the tests that describe it | `fa13242fd`, `2de71e4d9`, `450f391d5`, `46ea8f604`, `f5873fdd2` |
| Public docs and the commands that show it from outside | `507da7495`, `5f6a128c9` |
| Tests that mutation testing asked for | `84e524b56`, `eab50fde1`, `dd59089ac` |
| Found on the way: the "Copied!" timer, a smaller Overview page, `pnpm test:fast` | `b10de35de`, `4f4a73079`, `93d4268af` |

Decisions G1 to G10, D1 to D10, M1 to M6 and corrections C1 to C4 are in the feature's `feature-delta.md`; the rules for
every module are in ADR-301.

Cost: the program grew from 158.1 to 161.9 MB, the start time did not change measurably, and the frontend's first file grew from
1,150.55 to 1,152.24 kB.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited, no departure. G3: no name in the schema says Team or Portfolio, and a test keeps it so. G5: same screens and words, apart from the text of M2. G7: the docs say the address may still change. G8: no switch back to REST. V1, V2: "not allowed" whether or not the unit exists, "not found" only for a reader who may read. M1: `thorough`. M2: the text for the list ships as written; the one for a single report belongs to S2. M3, M6: reviewed before the first oracle, no third round. M4, M5: S1 only, mutation once at the end. C1 to C4 as confirmed; the package holds no ChilliCream file, and the build fails if one arrives. G6 and G9 (REST marked as deprecated) follow in S5, once all of Reports has moved. |
| Docs prose | Done: `docs/concepts/api-versioning.md`, "GraphQL (May Still Change)". No other page describes what changed. |
| Screenshots | N/A, because no screen changed its look. |
| Demo data | N/A, because no new data is shown; the demo's reports appear as before. |
| Website assets | N/A, because nothing under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because REST stays as it is for them. |
| Context map, `ARCHITECTURE.md` | Done: ADR-270 (the public HTTP API, Access, Organisation set-up to Access, the frontend modules), ADR-301 accepted, `ARCHITECTURE.md` section 4. |
| Usage-data event | N/A (DEVOPS), because users see no new capability. |
| Expensive tests in the area | The four classes on the list stay, with the reasons in `feature-delta.md` ("DESIGN / Tests"): three test the usage-data collector, one needs a real PostgreSQL. New is one host class, the named wire contract `GraphQlAddressWireContractTest`. |
| Mutation | Done: backend 89.09 %, frontend 95.0 %; survivors sorted in the feature's `mutation/results.md`. |
| Release notes | N/A; written at /release. |

## Knowingly open

- A variable name that holds half a character is logged as a server failure, although it is the caller's mistake.
- Content types ending in `+json` are accepted, and an operation name that is not in the query is ignored.
- The two no-access texts name nobody to ask. Decided in #6970 (R4): they stay so.
- `POST /graphql`, without `/api`, answers with an empty 500.
- 21 packages used only for building were younger than 7 days on 2026-12-24.

# Epic 6959, first batch, second part: the rest of Reports (Story #6970)

Delivered 2026-12-26. Everything the app does with reports now goes over GraphQL, on any level: opening and exporting a report,
creating, editing and deleting one, its notes, and the page of all reports with its runs over several units. The REST service for
reports is gone from the frontend. The REST addresses stay, answer as before and are marked deprecated.

The user sees two differences. When the right to read a unit goes away while its page is open, opening a report says "You don't have access to this report.", and a note offers its
author Edit and Delete right after it was added or changed.

The whole-candidate review accepted `4bd54e635` without findings. EXAMINE accepted it in its second round. The first met 9 of 11 rows; E2 and E10 promised more than was wanted (R15, R16) and were replaced by E12 and E13. No code changed in between.

## What was delivered

| Slice | What | Main commits |
|---|---|---|
| S1 | Open a report and export it as PDF; what the free version still allows is a field of its own | `924a7d835` |
| S2 | Create, edit and delete a report, with every refusal | `f5e55b29f`, `10821ece4`, `c98ec417c`, `1c7be1fbb` |
| S3 | The notes of a report | `f0eaf4a2e`, `a9adec0c0`, `e3f754b98`, `135cfdf01` |
| S4 | The page of all reports; the REST service in the frontend goes, the REST addresses are marked deprecated | `0bb88d847`, `ee4f83f69`, `a28ec3503`, `4e11c20d0` |
| Whole Story | Refactoring, the public docs, and the command that shows the work with reports from outside | `1119cfce6`, `2900a2510`, `4bd54e635`, `09b19886b` |

Decisions R1 to R16 and choices X1 to X14 are in the Story's `feature-delta.md`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited, no departure. R4: the text ships as written. R5: no log line per request; an unexpected failure names its operation. R6: `reportCreation { blockedByLimit freeLimit }`. R9: the one exception to "nothing changes", see X9. R14, R16: left as they are, no Bug. R15 narrows R4: a direct link without access keeps the text of the unit's page. R1 to R3, R7, R8 and R10 to R13 are about how the work ran: one push at the end, after the full gates. From the Epic: no name in the schema says Team or Portfolio (G3), no switch back to REST (G8), the REST addresses marked deprecated (G9). |
| Docs prose | Done: `docs/reports/reports.md` (no access), `docs/concepts/api-versioning.md` (GraphQL for all of reports, the REST addresses deprecated). `docs/settings/rbac.md` needed no change. |
| Screenshots | N/A, because no screen changed its look. |
| Demo data | N/A, because no new data is shown. |
| Website assets | N/A, because nothing under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because REST stays as it is for them until #6969. |
| Context map, `ARCHITECTURE.md` | Done in `5ac51ece2`: ADR-270, ADR-301, `ARCHITECTURE.md` section 4. |
| Usage-data event | N/A (DEVOPS), because users see no new capability. The existing report events still come from the browser, unchanged. |
| Expensive tests in the area | Done, see the table below. On the backend no class of reports is left on `HostUsersStillToMove`. |
| Mutation | Done per slice, backend / frontend: S1 89.06 / 93.65 %, S2 89.66 / 91.67 %, S3 81.61 / 87.21 %, S4 98.51 / 92.10 %. No behaviour changed after the runs, so none was repeated. Survivors are in the Story's `mutation/results.md`. |
| Release notes | N/A; written at /release. |

The slow component tests. "Before" is the CI run of 2026-12-25 (51749463450), "after" a local full run on 2026-12-26, so compare the
number of tests rather than the seconds. What left these files is proven on functions and hooks.

| Test file | Tests before | Tests after | Time before | Time after |
|---|---|---|---|---|
| `ReportView.exportPdf.failures` | 19 | 10 | 9.2 s | 4.1 s |
| `ReportView.exportPdf` | 23 | 19 | 7.3 s | 4.8 s |
| `ReportsTab.exportPdf` | 16 | 13 | 6.8 s | 3.9 s |
| `ReportView` | 91 | 35 | 6.5 s | 2.3 s |
| `ReportsTab` | 47 | 23 | 9.9 s | 5.3 s |
| `ReportsTab.createWizard` | 55 | 22 | 8.9 s | 4.1 s |
| `ReportView.editWizard` | 17 | 7 | 6.6 s | 2.9 s |
| `ReportsPage.combinedPdf` | 13 | 9 | 12.5 s | 6.1 s |
| `BulkReportWizard` | 41 | 23 | 10.1 s | 3.8 s |
| `ReportsPage.usageData` | 10 | 6 | 7.2 s | 3.6 s |
| `ReportsPage.removal` | 6 | 6 | 6.8 s | 3.7 s |

## Knowingly open

- Deleting several reports answers a number that no longer exists as "already gone", also to somebody without the right on its unit, as
  the REST address does (X11).
- A note added while the list of notes is still loading can stay hidden until the next read. It is saved (R14).
- Editing or deleting a note that was deleted in the meantime says "Try again", although that cannot help (R16).
- P1 and P7 in the brief are worded wider than what was decided. R15 and R16, and the expectations E12 and E13, hold what counts.
- GraphQL answers are not compressed. That matters for the Flow metrics (#6963), whose answers are large.
- `src/tests/bulkCreationAnswer.json` stays for the backend test of the REST answer, until the REST addresses go.
