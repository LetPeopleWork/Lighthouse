# Epic 6959, first batch: GraphQL foundation and reports

This record covers **S1 (Story #6960) only**. S2 to S5 (Story #6970) come later, as an nwdes feature of their own, and add
their part here.

Delivered 2026-12-25: the list of a unit's reports is read over GraphQL, on any level. With it comes everything the next
modules build on: one address, `POST /api/graphql`, for which every field says how its access is checked; the committed schema,
from which the frontend's types are generated in the build and in CI; blocked mode, and errors that arrive as the `ApiError` the
app knows. The user sees one difference: when the right to read a unit goes away while its Reports tab is open, the tab says
"You don't have access to these reports."

The whole-candidate review was accepted in round 2, after one real finding: unreadable text in a request gave a server error and
is now a bad request. EXAMINE accepted E1 to E10. Both judged the commits before the rebase onto `main`; the reviewed candidate
`3852e5b88` is `6c1b7208c` on `main`.

## What was delivered

| Part | Main commits |
|---|---|
| Preparation without a change in behaviour: one owner for the right per level and for the blocked-mode refusal; the report screens in one frontend module | `3276d6370`, `219ca6a2d` |
| The list over GraphQL, and the tests that describe it | `928d5be28`, `b33c08445`, `7c2e9fe0b`, `7cf8ac6f3`, `6c1b7208c` |
| Public docs and the commands that show it from outside | `161b89903`, `983fff6ce` |
| Tests that mutation testing asked for | `4763e834d`, `39be79d8a`, `5141c7c19` |
| Found on the way: the "Copied!" timer, a smaller Overview page, `pnpm test:fast` | `dabbe52ab`, `7d14f9d50`, `e43d18a33` |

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
- The two no-access texts name nobody to ask. Look again in #6970.
- `POST /graphql`, without `/api`, answers with an empty 500.
- 21 packages used only for building were younger than 7 days on 2026-12-24.
