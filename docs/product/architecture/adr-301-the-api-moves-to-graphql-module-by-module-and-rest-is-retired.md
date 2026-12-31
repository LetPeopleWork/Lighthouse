# ADR-301: The API moves to GraphQL, module by module, and REST is retired at the end
Status: Accepted (2026-12-23)

**Replaces**: ADR-288 (keep REST; generate types from the OpenAPI document).
**Keeps until REST is gone** (#6969): ADR-297 (the OpenAPI contract gate), which protects the clients and users' scripts.
**Keeps**: ADR-027 and ADR-270 (one process, one context map), ADR-298 (read-side ports compose the answers).

## Context

```text
ADR-288 kept REST mainly to protect the CLI and MCP clients and because the rewrite cost more than it gained. The clients
are going away (Epic #6749 moves MCP into the server), a proof of concept ran the Deliveries tab over GraphQL without a
blocker, and the maintainer accepts the cost for the gains: a mismatch between backend and screen stops the build, a chart
or report asks for exactly its fields, and a module could later run on its own. Evidence, including what speaks against:
docs/feature/story-6886-graphql/.
```

## Decision

```text
 1. One GraphQL schema at /api/graphql, in the one process. No federation now. Every module adds its own part from
    Modules/<Module>/Adapters/GraphQl and refers to other modules' things by key only, so the schema can be split later.
 2. The move goes module by module. A moved module has no switch back to REST. Its REST endpoints are marked deprecated and
    frozen; what is new is offered over GraphQL only. All REST endpoints go at the end (#6969).
 3. The schema knows a unit on a level: Unit, named by (level, number). Team and Portfolio appear in no name. An operation
    exists once for units on every level. A difference is a field that says so, never a second set of operations.
 4. Schema types are types of their own in the module's GraphQl folder. Domain types, EF entities and REST DTOs are not
    exposed.
 5. Every field that reads or changes something says how it checks access: a guard on a unit, or a marker with the reason.
    This holds for entry fields and for every field a module adds to Unit. A test names a field that says nothing. Which
    right counts on which level is decided in one place, shared with the REST guard.
    A right that belongs to no unit, such as System Admin or deleting a unit, is asked for the same way, with a marker that
    names the right. Creating a unit asks for the right of the level it is created on
    (added 2026-12-30, Stories #6967 and #6966).
 6. Access is checked before existence. Without the right the answer is "not allowed" for any number, so it does not tell
    whether the unit exists. With the right, a missing thing is "not found".
 7. An expected refusal is part of the answer: a payload with the value or a refusal, whose reason is an enum. The errors
    list of GraphQL is for what is not expected, and for a unit that may not be read or does not exist.
 8. Closed sets are enums. A value that a later version may have stored (a report's type, a metric's key) stays a string, so
    an older version can still show or keep it.
 9. The schema file is written from the code and committed; a fast test compares it byte for byte. The frontend's types are
    generated from it in every build and test run and are not committed.
10. In the frontend a moved module lives in src/modules/<module>, with its queries, its own narrow API port and one public
    entry, its index.ts. Screens use the generated types. A new module follows this from its first commit: code outside it,
    another module included, imports only from index.ts. The one exception is ApiServiceContext, which creates the API ports
    and names each by its file. Story #7036 adds the check to the layer check of ADR-269 (added 2026-12-31).
11. Until most modules have moved, GraphQL works with API keys and may still change. After that it becomes the stable
    contract instead of /api/v1. A breaking-change gate for the schema is added then.
12. A REST endpoint that is rate limited or never compressed keeps that protection when it moves.
13. An answer is compressed only when every field asked for is marked as safe to compress; a change never is. The mark is needed
    on every field a module adds to a type by extension (added 2026-12-26, ADR-304).
14. A field that waits for a tracker is marked, and a request with such a field has no time limit of its own, because the user
    sets how long a tracker may take. Every other request keeps the limit. A request may be as large as over REST, because a
    CSV file is part of a unit's settings; what it may cost and how long its query text may be stay limited (added
    2026-12-30, Stories #6967 and #6966).
```

## Alternatives

```text
Keep REST and generate types from OpenAPI (ADR-288). Catches the same mismatches with less work. Rejected by the maintainer:
it gives no field selection across modules and none of the learning.
Federation inside the process. Works, but undocumented, and the user got lost on the way (spike findings).
A switch per screen between both APIs. Rejected: both paths need tests; the way back is the previous release.
A refusal as a union type (Report | Refused). As safe, but every query and every reader pays with a type check.
"Not found" for a denied read, as REST does. Rejected: "not allowed" is clearer, and rule 6 keeps existence hidden.
```

## Consequences

```text
Two API styles exist for several releases. REST needs no new work in that time, but its guards, filters and contract gate
stay. MVC filters do not run for GraphQL, so blocked mode and unexpected errors have their own handling there.
Users' scripts against /api/v1 stop working when REST goes; that is announced once Reports has shipped.
An open browser tab from before an update may ask for a field that no longer exists and shows its failure look until it is
reloaded. The same can happen with REST today.
SonarCloud does not analyse .graphql files.
```
