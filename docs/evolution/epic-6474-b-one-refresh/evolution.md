# Epic 6474 feature B — one refresh, Feature-level records, freshness per level, owners by unit

Delivered 2026-11-30. Feature B of four of Epic 6474 "One structure": DISCUSS slices 10, 12, 16 and 13, ADO Stories
6492, 6494, 6627 and 6495 (all Closed). Workspace: `docs/feature/epic-6474-b-one-refresh/` (nwdes feature
`epic-6474-b-one-refresh`, slices S1 to S4). Product authority: `docs/feature/epic-6474-one-structure/feature-delta.md`.

## What was delivered

As with feature A, nobody's numbers change. One thing is new to see: data freshness is one value per level.

- **S1, slice 10 (Story 6492): a Portfolio's default-size guess and forecast fingerprint live in their owners'
  records.** Work Items owns `DefaultSizeGuess` and Forecasting owns `ForecastFingerprint`, each one record per
  Portfolio keyed by its id. Expand-only migrations and seeders copy today's values, and the Portfolio columns are
  still written for the previous release. A refresh request publishes `UnitRefreshRequested`, and Forecasting forgets
  that Portfolio's forecast inputs. Settings payloads and forecasts are unchanged.
- **S2, slice 12 (Story 6494): one refresh per unit.** One `UnitUpdater` loop refreshes every unit by running the
  steps of the unit's level, with the same numbers and the same events in the same order. Upgrade and restart keep
  every unit refreshing. A unit that needs item types is skipped and still writes its refresh-log row, and a failing
  round on one level does not hold up the other.
- **S3, slice 16 (Story 6627): one data freshness value per level.** Settings → Refresh & ordering shows a "Data
  Freshness" group with one row per level, named in the configured words: "Refresh data that is older than [N]
  minutes". A row saves when the admin leaves the field; there is no save button. The upgrade value is each level's
  old Interval plus Refresh After. A new install shows 240 (see the decisions below). The loop checks a few times
  within each value and wakes early on `LevelFreshnessChanged`. Start Delay moves to the appsettings key
  `PeriodicRefresh:StartDelayMinutes` (default 10). `GET`/`PUT /api/latest/appsettings/DataFreshness` replace
  `TeamRefresh` and `FeatureRefresh`.
- **S4, slice 13 (Story 6495): access, free-tier limits and report owners resolve through the unit and its level.**
  `UnitId` and `LevelRole` move into the shared kernel. `StoredUnitKind` translates the stored owner kinds; it is
  owned by Access and held by `ReportOwner`. Permissions, report owners and the 90-day blocked history are read by
  unit, so a Portfolio is never mistaken for the Team with the same number. The free-tier limit has one owner, the
  Licensing contract `DefaultFreeTierLimit`. Its refusal now names the level's configured unit word: "Free users can
  use up to 3 Teams." and "… up to 1 Portfolio.". Before, it showed an internal counting number ("up to 2 Team.").

## Commits

Code commits by slice (`git log e9e2bc369..HEAD -- Lighthouse.Backend Lighthouse.Frontend Lighthouse.EndToEndTests`).
The run records (`chore: record …`) and the design documents are in the same range and are not listed. Commits by
other work on `main` in the same range (licensing, persistence-port and dependency updates) are not feature B's.

| Slice | Commits |
|---|---|
| S1 | `623d632b2`, `b53ec79cb` oracle, `cb7967df8` stubs, `7ed02b386` order pin, `34e5fcd5a` feature, `838f43aad`, `4614ebd08`, `bc7552931` refactors, `448687607`, `b8effbe59` mutation tests |
| S2 | `e3ac5f636` stubs, `438f061db` oracle, `7fe4e9c19` feature, `d3e7c7c73`, `2d063c727` refactors, `96bddd3b3`, `083a25877`, `0adc84ea7` fixes, `f6752afdd` mutation tests, `d6cd8911a` oracle harness |
| S3 | `fe98c6f9b`, `6e469618d` stubs, `b93547f7b`, `b8deae6cc`, `786faa52c` oracle, `02a5379c4` feature, `c9190e850`, `8986ad7db` refactors, `075d70628`, `857e162d1` handler order, `5361c643a`, `17c98493e` mutation tests, `38ae7d643`, `b50137bff` E2E and seeder tests |
| S4 | `0a4983bf6`, `7b035d5ba` stubs, `32c709fb5`, `4e8ca5303` oracle, `e558c4d0d` kernel move, `d0aff1415` feature, `f446a92e3`, `2613725bc` refactors, `1a2b1fc32` mutation tests, `d05dcd6e7` fix |
| Whole feature | `b81cb3d27`, `c46bc56d0` refactors, `3ea1f0601` one owner of the free-tier limit, `8e9880ef5`, `15e816c9e`, `c96934a3e`, `c47de9237` oracle revision |
| Docs | `ac3cd41e5` |

## Gates

- **Tests and builds:** filtered `dotnet test` passed 16,490 (2 skipped). `pnpm test` passed 10,616: four UI tests
  failed under the load of EXAMINE's probe builds, and their three files pass 50/50 alone. `dotnet build` and
  `pnpm build` are clean.
- **Slice reviews:** every slice's oracle review, slice review and mutation run passed. S4's craft was first blocked
  by the architecture rules, and its design was amended twice before it passed.
- **Whole-candidate review:** first refused by nwdes, because S3 had changed a test helper shared with S1's approved
  oracle. It also found the free-tier limits written twice and internal ids in oracle comments. All three were fixed,
  S2 to S4 were re-approved, and the review accepted at `cc553de54`.
- **EXAMINE:** accepted at `717710e70`. Against feature B's own base `e9e2bc369`, the forecast answers (128/128) and
  refresh answers (343/343) are identical. The first comparison ran against older bases and wrongly blamed feature B
  for changes made on `main` earlier. No public probe can show seven expectations (E1, E4 to E9). The maintainer
  waived each of them, and each waiver names the oracle tests, wire contract or probe that covers it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done in `ac3cd41e5`. `docs/settings/refresh.md` has the Data Freshness section and Start Delay as configuration. `docs/Installation/configuration.md` has the Refresh Start Delay key. `docs/licensing/licensing.md` has the refusal wording. Links and wording are updated in `taskmanager.md` (connection-health staleness), `logs.md`, `refreshhistory.md` and `configuration.md`. |
| Screenshots | Done in `ac3cd41e5`: `settings/datafreshnesssettings.png` from the one `@screenshot` test (`--grep`), against a new install with the premium licence. The helpers have no theme variants, so there is one image. The old `teamrefreshsettings.png` and `featurerefreshsettings.png` are deleted; nothing references them, the website included. |
| Demo data | N/A: the demo units take the level values like every other unit, and `DemoDataFactoryTest` is green. |
| Website assets | N/A: the website hot-links none of the changed images. |
| Clients (CLI, MCP) | N/A: no client calls the removed `TeamRefresh`/`FeatureRefresh` routes; the clients only trigger a refresh. |
| Context map, `ARCHITECTURE.md` | Done in this commit. ADR-270's glossary gains Data freshness, Forecast fingerprint and Free-tier limit, and Refresh and Default-size guess are updated. Its events table adds `UnitRefreshRequested`. `ARCHITECTURE.md` describes the one refresh loop. The kernel move was recorded at DESIGN (`03517a896`, `f95864c96`, `5693aadea`, `40c920c42`, `f960b5443`). |
| Usage-data event | N/A, as DEVOPS decided: the freshness value is set once, and no outcome KPI reads it. The other slices are invisible. |
| Mutation | Done per slice, backend and frontend, each at or above 80 % on changed lines: S1 90.91 %; S2 98.51 %; S3 backend 93.22 % and 85.71 %, frontend 85.51 %; S4 90.00 % and 84.21 %. See `docs/feature/epic-6474-b-one-refresh/mutation/results-S1.md` to `results-S4.md`. |
| Release notes | N/A; written at /release. |

## Decisions taken in AFK mode, worth a look

- A new install shows 240 minutes per level, not 300: the maintainer kept 240 at finalize.
- The free-tier refusal names the level's limit (3 Teams, 1 Portfolio). The create routes still count against
  their own override (2, 0) before the create, so the number shown always matches the refusal.
- A failed save of a freshness row puts the field back silently; no new copy was added.
- The group title "Data Freshness" was not in the sketch.
- S2: an upgraded unit whose types the connection does not map needs item types, and is no longer refreshed by
  schedule until an admin maps them.
- S4's design moved `UnitId` and `LevelRole` into the shared kernel (allowed for cross-context identifiers) rather
  than loosening an architecture rule.
- EXAMINE's observation gaps were waived in the maintainer's name, on the maintainer's word for this Request.

## Left open (follow-ups)

- From the final refactor, each blocked by an approved oracle or waiting for a design call:
  - `ForecastFingerprint` is still mapped inline in the shared context.
  - `UnitUpdater.UnitsOf` still names Team and Portfolio.
  - "Reads no item types" is decided in two places.
  - `needsItemTypes` is optional on `UnitRefreshEligibility.For`.
  - The dead schedule in `TeamUpdater`/`PortfolioUpdater` and its tests remain.
  - `RefreshSettingUpdater.tsx` still has its old name.
- `EffectiveAccess.AdminRoleOn` maps any level that is not the leaf to Portfolio Admin; make it explicit per level
  with Epic 6455.
- Feature A's oracle `UnitReadsItsSubsetTest.cs` still has internal-id comment prefixes.
- `LicenseStore.Current()` reads the licence with `FirstOrDefault()` without an order, which logs an EF Core warning.
  It came from the licensing refactor `bdf462bd8`, not feature B.
- Forecasting's `LeafCapacity` still takes five separate values, the pattern S1 removed from `DefaultSizeGuess`.
