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
| R6 | `creationBlockedByCap` and `communityCap` leave the list for a field of their own on `Unit` (agreed before the start): `reportCreation { blockedByLimit freeLimit }`. The names were proposed by the host and not objected to |

Still binding from the Epic: G3, G5, G8, G9, D3 to D9, and the corrections C1 to C3.
