# Spike findings: GraphQL inside the Lighthouse process (2026-12-23)

**Question.** Can the modules serve one GraphQL graph inside the single Lighthouse process, and does that need federation?

**Answer.** Yes, and it does not need federation. Both ways ran on .NET 11 with Hot Chocolate 16.8.3, in a debug build and
in the published single-file linux-x64 program. One shared schema is much simpler to set up.

**Set-up.** Four modules (organisation, work items, forecasting, flow metrics) over their existing ports. One query: levels,
units, items with forecast, throughput. SQLite, demo scenario "Product Launch" (2 Teams, 1 Portfolio, 20 items), no sign-in.

| | One shared schema | Federated, in process |
|---|---|---|
| Same answer | yes | yes |
| Median of 15 runs (debug / published) | 34 / 34 ms | 36 / 32 ms, so no real difference |
| Access checks for the query | 1 | 3, one per module |
| Set-up | type extensions per module | the gateway needs its own service container |
| `ClaimsPrincipal` parameter in a resolver | the signed-in user | **empty, without an error** |

## What we learned

- **Federation in one process works but is undocumented.** The package `HotChocolate.Fusion.Connectors.InMemory` exists, the
  documentation only describes HTTP. Hot Chocolate and Fusion both register the one `IRequestExecutorProvider`, so gateway
  and modules cannot share a container. The DDDToolkit project (github.com/DylansTechStack/DDDToolkit) found the same, and
  reports that composition errors are swallowed, so the application hangs at start. We did not test that last point.
- **The user gets lost in federation.** Resolvers saw no user through `ClaimsPrincipal`; through `IHttpContextAccessor` they did.
- **A refused unit stays hidden** in lists and in a direct lookup, both ways. The refusal was simulated with a header inside the
  shared access check, not made by real access rules.
- **Batching works where a port takes a list.** Items and forecasts took one port call each. Throughput ran once per Team,
  because the metrics port takes one Team. Results are cached per Team and date range, so this costs only on a cold cache.
  The fix, if needed, is one read that loads the items of several Teams, not a change to every method.
- **One call of 3 KB against 6 REST calls of 60 KB** for the same tree, uncompressed. Times were not compared. The earlier
  measurement stands: speed is not a reason for GraphQL (`docs/feature/api-shape-evaluation/spike/findings.md`).
- **An unknown field refuses the whole query** with a 400.
- **Set `HotChocolateImplicitUsings` to `disable`.** The package otherwise adds global usings that clash with `System.IO.Path`
  and `KeyNotFoundException` all over the backend.
- **Size:** 58 more assemblies, 25 MB, for both ways together.

## Not tested

A frontend page, a write, real access rules and licence checks, Docker, Windows, macOS, Standalone, a large data set, query cost
limits (switched off here), Sonar and Biome, and the test approach.

The spike code is throwaway: `Lighthouse.Backend/Lighthouse.Backend/Spike6886/`, on the branch
`worktree-iterative-giggling-pancake`, never to be merged.
