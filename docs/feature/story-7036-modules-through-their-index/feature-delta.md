# Feature Delta: story-7036-modules-through-their-index

**ADO**: Story #7036 *Frontend modules are only used through their index.ts*, under Epic #6959. Added after the Epic was designed.
It comes before #6966, which creates the next frontend module.

**Read first**: ADR-269 (the layer check), ADR-270 (frontend modules), ADR-301 rule 10.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| I1 | Code outside a module, another module included, imports only from the module's `index.ts`. The existing layer check enforces it | Decided in ADR-270; the check is this Story |
| I2 | **`ApiServiceContext.ts` may name a module's API port by its file** (`src/modules/<module>/<Name>Api.ts`), and no other file may. It creates the ports when it loads and module hooks import it back, so going through `index.ts` would be an import cycle | Confirmed (maintainer, 2026-12-31) |
| I3 | What tests may import | **Open**, with the maintainer |
| I4 | The open module Stories say that they follow the rule from the start, in ADO and in git (ADR-301 rule 10, the documents of #6966 and #6962, the Epic's document) | Done (2026-12-31) |

## Wave: DISCUSS / What the code shows (2026-12-31)

Six production imports reach past an `index.ts`. The Story counts six too, but places one of them in the wrong file.

| File | Reaches | Fix |
|---|---|---|
| `App.tsx` | `reports/all/ReportsPage`, `reports/unit/print/reportPrintRoutes` | Export both from `index.ts`; the page stays lazy there, so it keeps its own chunk |
| `pages/Common/MetricsView/BaseMetricsView.tsx` | `flow-metrics/charts/useScopeChoice` | Export it |
| `services/UsageData/usageDataReporter.ts` | `reports/models/Report` (types) | Export the types |
| `services/Api/ApiServiceContext.ts` | `connections/ConnectionsApi`, `reports/ReportsApi` | Stays (I2) |

Outside production code, 37 test files reach into a module in 44 file pairs. JSON samples are not counted: Fallow does not report them.

## Wave: DESIGN / What a trial of Fallow 4.0.0 showed (2026-12-31, on a copy of `src`)

- A zone with `autoDiscover: ["src/modules"]` and `publicFiles: ["index.ts"]` reports an import past the entry, also from another
  module, for a type-only import, and for a module added later without a change to the configuration.
- Files directly in `src`, such as `App.tsx`, are checked only when a zone holds them.
- The rule `from: modules` must go. With it, one module may not import another module's `index.ts`, even with `modules` in its list.
  It allows every other layer today, so nothing is lost.
- Not reported: a file in a new top-level folder of `src`, and an import of a file that sits directly in `src/modules`.
  `coverage.requireAllFiles` should report both. Not tried yet.
