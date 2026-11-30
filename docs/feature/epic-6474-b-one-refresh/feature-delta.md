# Epic 6474 feature B — one refresh, Feature-level records, freshness per level, owners by unit

DISCUSS and the shared DESIGN live in `docs/feature/epic-6474-one-structure/` (slices 10, 12, 16, 13). This file
holds what feature B's DELIVER needs on top.

## Slices

| nwdes | DISCUSS slice | ADO | Delivers |
|---|---|---|---|
| S1 | 10 | 6492 | A Portfolio's default-size guess and forecast fingerprint move to their owners' records keyed by the Portfolio id |
| S2 | 12 | 6494 | One refresh per unit, steps chosen by level, same numbers and events in the same order |
| S3 | 16 | 6627 | One data freshness value per level on Refresh & ordering (visible) |
| S4 | 13 | 6495 | Access, free-tier limits, report and snapshot owners resolve through the unit and its level |

## Maintainer decisions (2026-11-29, in chat)

- P1 amended to the design: two records with their own owners; the mapping fields, IgnoreDependencies and the owning
  Team stay on the Portfolio.
- P4 amended to MA5: free-tier messages name the level's configured unit word.
- **Freshness is one value per level**, not per organisation and not per unit. Each level's upgrade value is its own
  Interval + Refresh After; a new install gets 300 minutes on every level. A seam (`IDataFreshnessPolicy.For(UnitId)`)
  leaves room for a per-unit override later. The values live on Refresh & ordering until Organisation shows the
  levels (feature C), then move to each level's page.
- P3 wording: a refresh is requested no later than when the data reaches the value; a failed or slow fetch and the
  first check after Start Delay are the exceptions. Start Delay moves to appsettings (`PeriodicRefresh:StartDelayMinutes`).
- Sketch S3 (approved): one row per level, named in the configured words, "Refresh data that is older than [N] minutes",
  below: "Each is refreshed before its data gets older than this." No extra hint about the check period. Below 1:
  "At least 1 minute". Loading and failure: the page's existing looks.
- Waivers of EXAMINE observation gaps may be recorded in the maintainer's name only when he says so for this Request.
- S3 save (2026-11-30): the freshness rows save when the admin leaves the field; no save button for them.
- New install (2026-11-30, at finalize): a fresh database still carries the old refresh rows (Interval 60, Refresh After
  180), so a new install shows 240 minutes on each level, not 300. Kept: 240 is what a new install refreshed at before.

## Rigor profile

`thorough` for all four slices (as agreed for the AFK run of Epic 6474): crafter, acceptance designer and architect on
opus; reviewers and examiner on sonnet.

## DEVOPS

No platform risk beyond the expand-only migrations (Levels.FreshnessMinutes, the two Feature-level records) and the
appsettings key for Start Delay. Usage data: N/A, because the freshness value is set once and no outcome KPI reads it;
the other slices are invisible.

## Context map

Touches Organisation set-up (Level.Freshness, LevelRole), Work Items (DefaultSizeGuess record, the one refresh,
`LevelFreshnessChanged` handler), Forecasting (ForecastFingerprint record), Access and Licensing (owners through the
unit), Reports and FlowMetrics snapshots. New event: `LevelFreshnessChanged` (Organisation set-up publishes, the refresh
loop reacts). ADR-270 and ARCHITECTURE.md section 4 are updated at finalize.
