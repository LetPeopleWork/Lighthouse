# Story 6737: Feature WIP is a plain number

Parent: Epic 6474. It runs before Epic 6474 slice 07 (S5) continues. S5's local commits (ea9e33845 to a33d22ced)
sit under this Story on `main`, and the two are pushed together, because S5 alone leaves auto-adjusting Teams with
a stale Feature WIP in their settings.

## Maintainer decisions (2026-11-29)

- Remove the "Automatically Adjust Feature WIP based on actual WIP" setting and its behaviour. It is hardly used.
- Remove the "Use Feature WIP" checkbox. It switched nothing off, because the forecast treats a stored 0 as 1
  (`SimulatedRun.HowManyFeaturesAtOnce`).
- Feature WIP is a whole number greater than 0, default 1.
- A Team that auto-adjusts today keeps the Feature WIP it was last given.
- UI sketch approved: the Flow Metrics configuration in Team settings and the create wizard shows one number field
  for Feature WIP, with neither checkbox. Feature and WIP render as the instance's own terms.

```
 ┌──────────────────────────────────────────┐
 │ Feature WIP  [ 1 ]                       │   whole number, min 1
 └──────────────────────────────────────────┘
```

## Rigor profile

`thorough`, the profile Epic 6474 runs under: crafter, acceptance designer and architect on `opus`, reviewers and
EXAMINE on `sonnet`.

## DEVOPS

No platform risk: one data update in a migration, no new service or call.

Usage data: N/A, because the Story removes a setting and adds nothing a user starts. An event cannot count a
setting that no longer exists.

## Context map (ADR-270)

- Contexts touched: Forecasting (Feature WIP is a forecasting input of a leaf unit), FlowMetrics (the auto-adjust
  lived in `TeamMetricsService`), and the UI surface of a Team's Settings tab.
- New terms: none. Feature WIP keeps its glossary meaning; the auto-adjust leaves the glossary if it is listed there.
- Domain events: none new. The refresh no longer writes Feature WIP.

## Lighthouse-Clients

The CLI and MCP send `automaticallyAdjustFeatureWIP`; the API still accepts the field and ignores it, so no client
change is needed now. Whether the clients drop the field and whether they send a Feature WIP of 0 is checked at
finalize.
