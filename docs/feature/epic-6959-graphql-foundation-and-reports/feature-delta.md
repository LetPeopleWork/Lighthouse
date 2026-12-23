# Feature Delta: epic-6959-graphql-foundation-and-reports

**ADO**: Epic #6959 *Move the API to GraphQL, module by module*. This feature is its first batch: Story #6960 (foundation) and
Story #6970 (reports). The later modules become features of their own.

**Waves**: DISCUSS (2026-12-23), all questions answered. DESIGN is next.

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
| V1 | Someone who may read a unit sees its reports, on any level. Someone who may not is refused |
| V2 | A unit number that does not exist on the named level is "not found", never the unit with the same number on another level |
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
