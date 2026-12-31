# Story 7036: frontend modules are only used through their index.ts

ADO Story 7036, under Epic 6959. Delivered 2026-12-31 in one slice on the nwexpress route. Nothing changes for users.

## What was delivered

- **The layer check fails when code reaches past a module's `index.ts`**, from a page, another module, `App.tsx` or anywhere else, also for a type-only
  import. A new module is covered without a change to the configuration.
- **One exception:** `ApiServiceContext.ts` names a module's API port by its file, because going through `index.ts` would be an import cycle.
- **Tests follow the rule too.** They may also use the API port and `testing.ts`. The 62 older imports in 20 files are a list that only shrinks.
- **A file no layer holds fails the check**: a new folder in `src`, or a file directly in `src/modules`.
- The four other production imports that reached too deep go through an entry.
- ADR-301 rule 10, the documents of #6966 and #6962 and the open Stories of the Epic in ADO say that new modules follow the rule from the start.

## Numbers

| What | Before | After |
|---|---|---|
| Production imports past an entry | 6 | 2, both the exception |
| Test imports past an entry, by module | 63 | 62: reports 43, flow metrics 12, forecasting 7, connections 0 |
| Cases in the check | 22 | 27 |
| `ReportsPage` in the build, a file of its own | 19.15 kB | 19.20 kB |

## Found on the way

- Two guards that watch what the print pages load turned red. Their helper followed type-only imports, which the build erases. It skips them now; a real
  import still turns both red.
- The Story counted three leaks in `ApiServiceContext.ts`. There were two; the sixth was in `usageDataReporter.ts`.
- With the layer rules on, a test in `components`, `hooks`, `models` or `utils` that reached into a module was not reported. The run over the tests
  leaves the layer rules out; that found the 63rd import.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | I1 to I4 hold; the independent review checked them. |
| Docs prose | N/A for users. For developers: ADR-269, ADR-270, ADR-301, `ARCHITECTURE.md`, `brief.md` and the frontend half of the test-writing skill. |
| Screenshots | N/A, because no screen changes. |
| Demo data | N/A, because no feature is added. |
| Website assets | N/A, because no asset changes. |
| Clients (CLI, MCP) | N/A, because the clients are being retired and no route or DTO changes. |
| Context map, `ARCHITECTURE.md` | The frontend part of ADR-270 names the two entries for tests. No context, term or edge changes. |
| Usage-data event | N/A, because users see nothing. |
| Expensive tests in the area | None. The check starts Fallow once per case, about 0.15 to 0.4 s each, and passes the time budget. |
| Mutation | N/A (maintainer, 2026-12-31): production code only changed where it imports from. Deliberate breaks took its place: 9 by the author, 4 by the reviewer, all found. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The 62 listed imports. Whoever touches a listed file removes its entries where that is cheap; a few kits hold most of them.
- Fallow does not report imports of JSON samples, so the check cannot see those.
- Which module may use which other module is not checked. That can follow as the modules move.
