# Epic 6455: levels, as many as needed (finalize of the whole Epic)

Epic 6455 ("Levels, as many as needed" / deeper hierarchies) was delivered as eight nwdes features, each finalized on its
own. This record closes the Epic: it adds the docs prose the features deferred (maintainer, 2026-12-21: "for the
finalization, no screenshots just yet, just docs; we do the main bulk of docs and screenshots after Epic 6349 when we
release"), lists the screenshots that wait for that release, and checks the Epic's decisions against what shipped.

## What the Epic delivered

| Feature | Delivered | Record |
|---|---|---|
| P, preparation | A level is named by its number; throughput, the forecast window and the settings moved to their owning modules; stored rows say their level | `../epic-6455-p-preparation/evolution.md` |
| A, one kind of unit | One `Units` table, one item holder, one set of unit routes `/levels/{level}/units/{unit}`, one unit page address | `../epic-6455-a-one-kind-of-unit/evolution.md` |
| B, units on any level | A System Admin adds a level on top; units on any level above the Teams; one completion outlook; dates, "Cannot forecast" reasons and progress above the Teams; the count of items without a parent; the Three Levels demo scenario | `../epic-6455-b-units-on-any-level/evolution.md` |
| C, everything a unit has | Metrics, access, reports, API keys, Deliveries (by hand, by rule, from a tracker) and the free tier by level position on every level | `../epic-6455-c-everything-a-unit-has/evolution.md` |
| F, reports and roles fixes | Report owner per level, owner step per level, "access to everything", the Delivery grid on any level | `../epic-6455-f-reports-roles-fixes/evolution.md` |
| E, every tracker and client | A connection offers only the levels its tracker can fill; the create and edit forms offer only fitting connections; CSV on any number of levels | `../epic-6455-e-every-tracker-and-client/evolution.md` |
| D, progress per unit below (Story 6920) | An item's Progress on level 3 and up shows the units below that hold its children, linked, with Overall Progress; one common read for the details dialog | no own record; workspace `docs/feature/epic-6455-d-progress-per-unit-below/` (mutation: backend 87.23 %, frontend 93.33 % after a kill round) |
| R and S, review and level-3 page fixes | Found by the maintainer's walkthrough of a level-3 unit: the Levels table and add-on-top, the "Configuration issues" box, create and edit forms reading the unit's own level; level words on the level-3 pages, settings and Overview | no own records; workspaces `docs/feature/epic-6455-r-review-fixes/` and `docs/feature/epic-6455-s-level3-page-fixes/` (mutation: R backend 98.53 %, frontend 87.18 % and 89.66 %; S backend 80.16 %, frontend 91.30 %) |
| Story 6922, Active Work on any level | The Active Work column on a unit page of any level, with the Teams the reader may see | `../story-6922-active-work-on-any-level/evolution.md` |

The Epic builds on Epic 6474 (units on levels, one refresh, the levels in Organization, Connection mapping); the docs of
Epic 6474 were written at its wrap-up (`6877bef4f`).

## Docs written in this commit

The features had already updated most pages (Structure & terms, Connection mapping, concepts, unit pages, Overview,
forecasts above the Portfolios, reports, access, API keys, licensing, usage data, demo data, CSV). What the records
left deferred, or what no record covered, is done here:

| File | Change |
|---|---|
| `docs/portfolios/detail.md` | New section "Active Work on Every Level" (any depth, the tooltip words, Teams the reader may not see); the Feature Progress paragraph for levels above the Portfolios now says units below with Overall Progress (it said "one bar without team rows", which Story 6920 made wrong) |
| `docs/settings/connectionmapping.md` | New section "Only the levels a tracker can fill" (Jira, Azure DevOps and CSV every level; Linear two; ServiceNow one), the silent removal and the 409 refusal |
| `docs/portfolios/edit.md` | The connection list offers only connections that can fill the level; the "no connection can fill" and "could not load the connections" texts |
| `docs/settings/terminology.md` | Adding a level is never blocked by a tracker's reach |
| `docs/concepts/concepts.md`, `docs/concepts/worktrackingsystems/linear.md`, `docs/concepts/worktrackingsystems/servicenow.md` | What each tracker fills |
| `docs/features/features.md` | The page is named *Features Ranking* in the top bar (in the organization's word for Features), not shown for Teams only; only the level right above the Teams is ranked |

The docs nav is Jekyll front matter (`title`, `parent`, `nav_order`); no page was added, so only the title of the Features
page changed, to match the top bar.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited against the Epic's recorded decisions and the audits of each feature record. Followed: DD1 to DD29 as each feature's record shows, DL4 to DL74 (the candidate reviews of B, C, E, F and 6922 checked them), DL34 and DL40 (top bar reads "{Features} Ranking", `Header.tsx:71`, now also in the docs), DL41 (own item word per Overview table), DL50 to DL53 and DL59 (progress per holder, `FeatureProgressIndicator.tsx`), DL33 (Default size, ownership and the estimation field on level 2 only), DL35 and DL32 (ADO demo board carries Objectives above Epics, `4d4ee256b`, `8e2dc968c`). **Departures and open items (nothing fixed here, it is docs only):** (1) **DL14** names: the renames its records list stay open (`Feature.Portfolios`, `FindPortfolio`, `FeaturesOfPortfolio/Team`, `GetReadablePortfolioIdsAsync`, `PortfolioMetricsView`, `ApiKeysSettings` chips, the report controllers and more); deferred by the maintainer (2026-12-15), timing open. (2) **DD27** write-back: a unit on level 3 or higher writes back with the Portfolio mappings; accepted for the push (2026-12-15), moves to Epic 6349. (3) **DD3** the reminder Story to drop the two old unit tables a few weeks after the upgrade, and **DL66** the follow-up items (the contract step for the old owner columns and wire fields of reports, role and API-key scopes and the Delivery's stored PortfolioId; at least one release after feature C ships): both are "created at the Epic wrap-up" and are **not created yet**: they need the maintainer's yes under the `/ado-sync` rules. (4) **DD21** "what is left of Portfolio": the DL14 list above is that note. (5) Feature records D, R and S have no finalize checklist of their own; their items are answered below. |
| Docs prose | Done in this commit, see the table above. Every page uses the configured terms with their seeded defaults. The wording of levels is "work level" and "levels above" in prose, and the UI's own words *Name*, *Item name* and *Groups the level below* only where the screens carry them. Checked against `levelReach.ts`, `ActiveWorkIndicator.tsx`, `FeatureProgressIndicator.tsx` and `Header.tsx`. **Gaps not closed:** no page describes the unit pages' items tab words (W15) beyond "reads in the words of the level"; the Home/website pages (`docs/index.md`) were not changed because no record says they name levels. Revisit with the big docs pass after Epic 6349. |
| Screenshots | **Deferred by the maintainer (2026-12-21) to the release after Epic 6349.** No image was changed or referenced. Tests to add or re-run, one per theme where the helper supports it, each with `--grep` on its own title: `Take @screenshot of the Structure & terms tab with its Levels box` (`structureandterms.png`), `... of renaming a level` (`structure_rename_level.png`), `... of the connection mapping tab`, `... of removing a type from the connection mapping`, `... of copying a connection mapping` (three images; the mapping now lists only fillable levels), `... of the portfolio detail page` (`portfoliodetail.png`, Active Work and Progress), `... of the populated overview page` (`overview.png`, one table per level), `... of the Features page` (`featuresview.png`, top bar reads Features Ranking), `... of the bulk report wizard choosing owners` (`report_bulk_owners.png`) and `... of the bulk report result with an owner not created` (`report_bulk_result.png`) in `Screenshots.spec.ts`; `Take @screenshot @auth of the rules for all units on a Team's Access tab` (`rbac_systemwiderules_notice.png`) in `AuthScreenshots.spec.ts`. **New tests to write:** the create-unit wizard connection step with only the fitting connections; a level-3 unit page of the Three Levels scenario (Active Work tooltip, progress rows per unit below); the Levels box with three levels and the frozen notice (needs a Premium licence, see the screenshot-run notes). |
| Demo data | Done in feature B (`c912fa777`): the in-app *Three Levels* scenario (id 16, Premium); the ADO demo board carries Objectives above Epics (`4d4ee256b`, `8e2dc968c`). Features C, F, E and 6922 needed no new shape, see their records. Guarded by `DemoDataFactoryTest`. A Jira third level: N/A (DL35). |
| Website assets | N/A now, because no image under `docs/assets/` changed; the images the website hot-links (`structureandterms.png`, `connectionmapping*.png`, `portfoliodetail.png`, `overview.png`, `featuresview.png`) change with the screenshots after Epic 6349, and that release checks the website then. |
| Clients (CLI, MCP) | Done as decided (DD29, DE3): the client check (`24f7f9c09`) found nothing broken on levels 1 and 2; all new fields are additive; the CLI and MCP keep working on levels 1 and 2 only until Epic 6749 revamps them. The lighthouse-clients commit of lane E (`d1061e69b`) is in the clients repository; whether it has a release is not recorded in the repo, ask at /release. |
| Context map, `ARCHITECTURE.md` | Verified, no change needed. ADR-270 holds the glossary rows Level, Unit, Upper unit, Frozen level, Completion outlook, Item without a parent, Level reach, Removing and adding a level, the `LevelIntroduced`, `LevelRenamed` and `LevelRemoved` events and the "Organisation set-up to Licensing" and "Tracker integration" edges; `ARCHITECTURE.md` §4 modules 3 and 4 describe the one `Units` table, the item holder, `LevelReach` and `UnitsHeldOn`. ADR-270's header still says "target only: per-level granularity", which is true (no per-level granularity of metrics exists). |
| Usage-data event | Done in feature B: `LevelAdded` (36) and `LevelRemoved` (35) with the level's place as a number, listed in `docs/settings/usagedata.md`; the tab-opening event covers every upper level. Features C, E, F, D and 6922 add none, with reasons in their records. |
| Expensive tests in the area | Per feature, see the records: A and B moved their classes down; C removed 26 lines from `HostUsersStillToMove`, F and E added none and moved `CsvWorkTrackingConnectorTest` and `S2_ConnectionListPayloadShapeTests`; 6922 moved its rows. Still on the list with a reason: `Slice04OneListPerOwnerScenarios`, the Reports and Access classes of lane T, `RenameLevelTest` (42.6 s, not measured since feature B), `CsvDemoJourneyWithStateMappingTest`, `ConnectorsWithoutDependenciesTest`, `S16_ValidateEndpointAccessTests`. The Epic has no class that was never looked at. |
| Mutation | Done per feature, each stack at or above 80 % on changed lines: see the records and `mutation/` folders. D, R and S have no record: backend 87.23 %, 98.53 %, 98.03 %, 80.16 %, frontend 93.33 %, 87.18 %, 89.66 %, 91.30 % (workspace results files). One exception to read in `docs/feature/epic-6455-d-progress-per-unit-below/mutation/results.md`: its second backend run (the S3 slice) scores 69.0 % over 10 whole files and 84.7 % without `WorkItemExtensions.cs`, whose older survivors are on unchanged code. N/A for this commit, because it changes docs only. |
| Release notes | N/A; written at /release. |

## Knowingly open

- The follow-ups of DD3 and DL66 are not yet ADO items; the maintainer says yes, then `/ado-sync` creates them.
- DL14 renames and the DD27 write-back gap (above).
- The question from feature C: does adding a Delivery or a Report to a frozen unit count as changing it? Today it is allowed.
- The "Knowingly open" lists of the feature records stay as they are; none was closed by this commit.
- The screenshots, the main docs pass and the website check wait for the release after Epic 6349.
