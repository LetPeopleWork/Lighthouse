# Feature delta: story-6886-graphql

ADO Story #6886. Status 2026-12-23: spike and proof of concept (PoC) done, **the move to GraphQL is decided**.
Evidence: `spike/findings.md` and `poc-results.md`.

## Maintainer decisions (2026-12-23)

1. **A PoC comes first, then the decision.** If the answer is yes, the whole API moves and REST is retired. A mix of the
   two is accepted only for the time of the move.
2. **The cost of a full move is accepted** for a moderate gain, because learning GraphQL and keeping the design flexible
   (modules that could one day run on their own, or in another language) count as reasons.
3. **The move follows the frontend modules** (Epic #6509): module by module. First written as "Delivery first"; replaced the
   same day by Reports first, because the next features are about reports.
4. **REST is retired after the MCP work** (Epic #6749).
5. **Once a module has moved to GraphQL, it gets no new REST endpoints.** This keeps the time with two API styles short.
6. **One schema now, built so that it can be split later** (see the rules below).

7. **Yes, Lighthouse moves to GraphQL** (after the PoC). Module by module: the frontend part, its GraphQL backend, and what
   that makes obsolete, together. The retirement of REST is announced early; REST and the OpenAPI check in the pipeline are
   removed after the MCP work.

Decisions 3 to 6 are now in effect. ADR-288 (keep REST) stays the written record until its replacement exists. The work is
Epic #6959.

## Rules for the schema, so that federation stays possible

- Each module owns its types and fields and registers them from its own folder. A module that adds a field to another
  module's type (Forecasting adds `forecast` to an item) does it as a type extension in its own folder.
- Modules refer to each other's entities by key only: a unit by (level, number), an item by its id.
- No module uses another module's schema types in its code. An architecture test guards this and the rule above.
- Schema types are their own types. Domain types and EF entities are never exposed.
- Every module checks access for what it returns itself; it does not rely on the parent field having been checked.
- Names follow the glossary in ADR-270: unit and level, not Team and Portfolio.

This prepares the edge only. What lets a module run on its own is that it owns its data (ADR-292). Running modules as
separate processes would also need a new answer to ADR-027 (one process) and to Standalone.

## The PoC

One real Delivery page from end to end, on a branch:

- reads through GraphQL, with types generated for the frontend and TanStack Query as the cache;
- one write with a refusal that names its reason, and one "changed meanwhile" conflict;
- one metric;
- real access rules and licence checks (the spike only simulated a refusal);
- a test on the fast lane, without a web host;
- a loading look and a failure look.

It answers: is a feature simpler to build this way than with REST and types generated from the OpenAPI document? It also
checks Docker, Windows, a larger data set, query cost limits, and what Sonar and Biome say.

## Order

Agreed with the maintainer on 2026-12-23 and on the board as Epic #6959. DISCUSS may split the Stories differently.

| Step | Item | Note |
|---|---|---|
| 1 | #6960 Foundation | The ADR that replaces ADR-288, the schema set-up, generated types in CI, and what the PoC did not test |
| 2 | #6970 Reports | Epic #6707 is then built on it. REST's retirement is announced once it has shipped |
| 3 | #6378, then #6963 Flow metrics | Epic #6299 is then built on it |
| 4 | #6961, #6962, #6964 to #6968 | Delivery, Work items, Forecasting, Refinement, Organisation setup, Tracker connections, Access and licensing, when they fit |
| any time | Epic #6749 | Independent: its tools call the application services, not the web API |
| last | #6969 Remove REST | With the OpenAPI document and its CI check. Needs every module moved, Epic #6749, and time for users with their own scripts |

Folded into the module Stories and set to Removed: #6715, #6716, #6387, #6388, #6390, #6391, #6392, #6394. Epics #6713 and #6509 are
Removed with them. Epic #6508 keeps #6378 and #6380.

Some plain HTTP endpoints stay in any case: sign-in and OAuth callbacks, file upload and download, health checks.
