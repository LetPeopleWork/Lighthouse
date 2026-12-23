# Feature delta: story-6886-graphql

ADO Story #6886. Status 2026-12-23: spike and proof of concept (PoC) done, **the move to GraphQL is decided**.
Evidence: `spike/findings.md` and `poc-results.md`.

## Maintainer decisions (2026-12-23)

1. **A PoC comes first, then the decision.** If the answer is yes, the whole API moves and REST is retired. A mix of the
   two is accepted only for the time of the move.
2. **The cost of a full move is accepted** for a moderate gain, because learning GraphQL and keeping the design flexible
   (modules that could one day run on their own, or in another language) count as reasons.
3. **The move follows the frontend modules** (Epic #6509): module by module, Delivery first.
4. **REST is retired after the MCP work** (Epic #6749).
5. **Once a module has moved to GraphQL, it gets no new REST endpoints.** This keeps the time with two API styles short.
6. **One schema now, built so that it can be split later** (see the rules below).

7. **Yes, Lighthouse moves to GraphQL** (after the PoC). Module by module: the frontend part, its GraphQL backend, and what
   that makes obsolete, together. The retirement of REST is announced early; REST and the OpenAPI check in the pipeline are
   removed after the MCP work.

Decisions 3 to 6 are now in effect. ADR-288 (keep REST) stays the written record until its replacement exists. How Epics
#6713, #6508 and #6509 change on the board is proposed, not agreed yet.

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

| Step | Item | Note |
|---|---|---|
| 1 | #6886 PoC and decision | On a yes: a new ADR replaces ADR-288 |
| 2 | #6391, #6392, #6390 | Needed either way. Behaviour-free, so no GraphQL inside these Stories |
| 3 | GraphQL per module, Delivery first | Only on a yes. New Stories, not created yet. Each ends by marking the module's REST endpoints deprecated |
| any time | Epic #6749 | Independent: its tools call the application services, not the web API |
| last | Retire REST | Needs: every module moved, the clients gone (deprecation notice in #6834), and notice given to users with their own scripts |

#6715 and #6716 (Epic #6713) wait. On a yes, #6716 is dropped, because types come from the GraphQL schema; #6715 (real enums)
helps either way. On a no, both go ahead as written and the PoC code is removed.

Some plain HTTP endpoints stay in any case: sign-in and OAuth callbacks, file upload and download, health checks.
