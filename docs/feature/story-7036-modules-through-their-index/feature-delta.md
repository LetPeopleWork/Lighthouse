# Feature Delta: story-7036-modules-through-their-index

**ADO**: Story #7036 *Frontend modules are only used through their index.ts*, under Epic #6959. Added after the Epic was designed.
It comes before #6966, which creates the next frontend module.

**Read first**: ADR-269 (the layer check), ADR-270 (frontend modules), ADR-301 rule 10.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| I1 | Code outside a module, another module included, imports only from the module's `index.ts`. The existing layer check enforces it | Decided in ADR-270; the check is this Story |
| I2 | **`ApiServiceContext.ts` may name a module's API port by its file** (`src/modules/<module>/<Name>Api.ts`), and no other file may. It creates the ports when it loads and module hooks import it back, so going through `index.ts` would be an import cycle | Confirmed (maintainer, 2026-12-31) |
| I3 | **Tests follow the rule too, with a list that only shrinks.** A module's own tests may import anything in it. Every other test, and the kits in `src/tests`, use `index.ts`, the module's API port file, or `testing.ts`, an optional second entry with samples and helpers. Production code may not import `testing.ts`. Today's deep test imports are listed pair by pair; a new one fails, in the old modules too, and a fixed one must be deleted from the list | Confirmed (maintainer, 2026-12-31): strict for new modules, "but also with a ratchet and so over time we clean up the existing modules" |
| I4 | The open module Stories say that they follow the rule from the start, in ADO and in git (ADR-301 rule 10, the documents of #6966 and #6962, the Epic's document) | Done (2026-12-31) |

## Wave: DISCUSS / What the code shows (2026-12-31)

Six production imports reach past an `index.ts`. The Story counts six too, but places one of them in the wrong file.

| File | Reaches | Fix |
|---|---|---|
| `App.tsx` | `reports/all/ReportsPage`, `reports/unit/print/reportPrintRoutes` | Export both from `index.ts`; the page stays lazy there, so it keeps its own chunk |
| `pages/Common/MetricsView/BaseMetricsView.tsx` | `flow-metrics/charts/useScopeChoice` | Export it |
| `services/UsageData/usageDataReporter.ts` | `reports/models/Report` (types) | Export the types |
| `services/Api/ApiServiceContext.ts` | `connections/ConnectionsApi`, `reports/ReportsApi` | Stays (I2) |

Under I3, 20 test files and kits reach past an entry in 62 file pairs: 43 into reports, 12 into flow metrics, 7 into forecasting, none into
connections. 47 of them come from the kits in `src/tests`. Imports of JSON samples are not among them: Fallow does not report them, so the
check does not see them.

## Wave: DESIGN / What a trial of Fallow 4.0.0 showed (2026-12-31, on a copy of `src`)

- A zone with `autoDiscover: ["src/modules"]` and `publicFiles: ["index.ts"]` reports an import past the entry, also from another
  module, for a type-only import, and for a module added later without a change to the configuration.
- Files directly in `src`, such as `App.tsx`, are checked only when a zone holds them.
- The rule `from: modules` must go. With it, one module may not import another module's `index.ts`, even with `modules` in its list.
  It allows every other layer today, so nothing is lost.
- Not reported: a file in a new top-level folder of `src`, and an import of a file that sits directly in `src/modules`.
  `coverage.requireAllFiles` reports both. It also reports files outside `src` (configuration, `public`, the schema), so those are
  named in `coverage.allowUnmatched` (`*` and `public/**`).
- A second run without `--production`, with `publicFiles: ["index.ts", "testing.ts", "*Api.ts"]`, reports the 62 pairs above on the
  real code. It also reports tests that cross the layers, so only findings with the reason `internal_file` count there.

## Wave: DESIGN / Decisions (2026-12-31)

| # | Decision | Why |
|---|---|---|
| D1 | EXTEND `.fallowrc.json`: `modules` gets `autoDiscover` and `publicFiles`, new zones for the files directly in `src` and for `src/tests`, coverage on, and the rule `from: modules` goes | One tool, one configuration (ADR-269) |
| D2 | EXTEND `layerBoundaries.enforcement.test.ts` with the run that includes tests. Its configuration is the same file with a longer `publicFiles`, made by the test, so the two cannot drift apart | A second committed configuration would |
| D3 | The I2 exception is one rule in the test, for `ApiServiceContext.ts` and `src/modules/<module>/<Name>Api.ts`, and not two list entries | A new module needs no new entry, and the list keeps its meaning: things to fix |
| D4 | The list of test imports is a list of its own beside `ALLOWED_LEAKS`, compared with the same function, in both directions | The clean-up shows as a shrinking list |

**How the list shrinks:** a change that touches a listed test file or kit removes its entries where that is cheap, as with any test it touches.
No clean-up Story of its own.

**One slice**, size S: the check with its cases first (RED), then the four imports to fix, the list, and the documents.
**Reuse:** nothing new besides the list. **Architecture summary:** no backend, port or adapter changes; only the check around the modules does.
**Slow tests in the area:** the check's own test starts Fallow once per case. The new cases share runs where they can.

## Wave: DEVOPS (2026-12-31)

No platform risk: no new dependency and no new pipeline stage, because the check runs in `pnpm test`. **Usage data:** N/A, because users see nothing.

## DISCUSS checklist

RBAC, Lighthouse-Clients, website, UI surface and sketches: N/A, because nothing changes for a user or an API. Context map: no new context,
term or event.

## Wave: DELIVER / Decisions taken while the maintainer was away (2026-12-31)

| # | Decision | Why |
|---|---|---|
| E1 | The run that includes tests also takes the layer rules out of its copy of the configuration (beyond D2) | A layer rule reports a test's import in place of the module entry it passes, without the `internal_file` reason, so hooks, components, models and utils tests were not checked |
| E2 | The deeper import E1 found, a 63rd pair (`ParentWorkItemCell.test.tsx` to `reports/unit/metricsReport/ItemListTable`), is fixed through a new `reports/testing.ts`, not listed | The list stays at 62 and may not grow |
| E3 | The layer allow lists name the new zone for the files directly in `src` | Without it, a layer file that imports one would newly fail |
| E4 | No test pins the two `ApiServiceContext.ts` pairs | D3: a new module needs no new entry |
| E5 | `src/tests/sourcesReached.ts` skips statements that are type-only as a whole | `usageDataReporter.ts` now takes its types from `reports/index.ts`, and two guards counted the whole module behind that erased import as reached |
| E6 | The full `pnpm test` ran once and is not repeated; acceptance sentence 10 is replaced (decided by the coordinator session) | That run failed only in the 8 tests of the two guards of E5, which pass after E5, as do the tests `pnpm test --changed` picks; only those two guards use the helper |

A project with no module at all is refused by the configuration (Fallow cannot discover zones in a missing `src/modules`), so the small
projects the check's cases write each hold one.
