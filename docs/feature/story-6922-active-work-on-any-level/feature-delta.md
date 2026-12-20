# Story 6922: Active Work on any level (DISCUSS, DEVOPS)

Parent: Epic 6455. Request: an item on any level is active when any item below it is (maintainer rule 2026-12-18).

## Maintainer decisions

- D1 copy: keep today's sentences, words configurable: "This {item word} is actively being worked on by: {Teams}" / "No {Team-level plural} are currently working on this {item word}" (item word = the level's item word, Team word = the configured/level-1 word).
- D2 RBAC: an item active only through Teams the reader may not read shows ACTIVE (dot, "being worked on") and lists only the readable Teams (possibly none). Today unreadable Teams are dropped and the item shows the hourglass -> this changes; copy for the "active, no readable Teams" case still to sketch.
- D3 who decides: always the leaf unit (Team). An item on any level is active when some Team has an in-progress work item anywhere below it; an intermediate unit/item never decides on its own. The level-2 check is the same rule at depth one.
- D4 copy (P3): active but no readable Team -> "This {item word} is actively being worked on." (today's sentence without "by: ..."). (2026-12-20)
- D5 DEVOPS usage data: N/A — the indicator is passive (shown on every list read); hovering is not a meaningful signal. No platform risk. (2026-12-20)

## Wave: DISCUSS (2026-12-20)

- Request: "Active Work on any level: an item is active when any item below it is" (#6922, parent Epic 6455).
- P1 Outcome: an item on any level shows active when some Team has a work item in progress anywhere below it, at any depth; the level-2 check stays as today.
- P2 Outcome: the tooltip names the Teams at work that the reader may see, in the configured words (item word of the level, Team-level word); today's sentences (D1).
- P3 Outcome: an item active only through Teams the reader may not see shows active with "This {item word} is actively being worked on." (D2, D4).
- Sad paths: no children -> hourglass; cycles / duplicate reference ids neither loop nor double-count (reuse the existing BelowThe walk with its seen-set); a child held by another unit still counts; readability filter stays.
- Context map (ADR-270): WorkItems (feature-list read, FeatureListActiveWork) + FlowMetrics (in-progress references, read only); no new concept/edge/event expected -> confirm at DESIGN; UI surface (ADR-271): the unit page's item list (existing).
- Slices: 1 (backend walk + tooltip words), maybe 2 if DESIGN splits backend and words. Expensive host tests to look at: FastWithManyFeatures Slice04OneListPerOwnerScenarios (check if it asserts active work).
- Joint finalize: docs/screenshots deferred to the 6455+6349 pass.

## Wave: DEVOPS (2026-12-20)

- Platform risk: none (no new external call, no migration, no configuration).
- Usage-data event: N/A (D5): the indicator is passive and shown on every list read; hovering is not a meaningful signal.

## Code map (read-only investigation, input for DESIGN)

- Today: FeatureListActiveWork.Of -> per readable Team, GetInProgressFeatureReferences(team, today) ∩ listed reference ids (one level). Level-3 items have no FeatureWork -> nothing matches -> hourglass everywhere.
- DTO: FeatureListDto.ActiveWork = [{teamId, featureReferenceIds}]; FE UpperUnitFeatureList.getActiveWorkTeams filters by upperUnit.involvedTeams (may miss deep Teams -> names may need to come from the backend).
- ActiveWorkIndicator.tsx fixed strings: "No teams are currently working on this feature", "This feature is actively being worked on by: <TeamLinksList>", aria "This feature is actively being worked on"; no terminology hook. Rendered inside UpperUnitFeatureList's TerminologyOverride (FEATURE = level item word).
- Existing any-depth walk: Modules/Forecasting/Application/UpperItemOutlooks.cs BelowThe (BFS, seen set, ChildrenOf per depth via IFeatureWorkReader); UpperItemFacts / UnitsBelow on list rows already use it -> reuse, no second walk.
- Keep level-2 check as is (IsRightAboveTheLeaf branch, like LeafUnitsWorkingOnTheItemsOf).
- Risks: duplicate ReferenceId across units (over-match, known warning); ChildrenOf loads full rows (perf on big trees); readability filter (GetReadableTeamIdsAsync) must stay; walk crosses unit boundaries.
- Tests: no test anywhere covers a level-3 item with active work. Port-level: UpperItemTeamsAndSizeTest, UpperItemsReadTheirUnitsBelowTest, ItemsWithoutParentTest, UpperItemDatesAndProgressTest, OneHolderPerItemTest; unit: FeatureListServiceTest (builds FeatureListActiveWork by hand), FeatureListRowsTest; host: FastWithManyFeatures Slice04OneListPerOwnerScenarios (check whether it asserts active work); FE: ActiveWorkIndicator.test.tsx, UpperUnitFeatureList.*.test.tsx; E2E: no spec asserts it (PortfolioDetailPage.ts:44 locator only).


## Wave: DESIGN (2026-12-20)

Paradigm: object_oriented. Design recorded in nwdes (handoff.json, architecture.md); formal model: model/active_walk.qnt (Quint: the walk never revisits, finds exactly what is reachable on any parent links, cycles included).

Decisions (the maintainer's D1 to D5 are carried unchanged):
- One walk: IUpperItemOutlookReader gets ItemsRightAboveTheTeamsBelowEach, answered by the existing UpperItemOutlooks.BelowThe (cycle-safe, batched per depth). The level is found by the structure, never by a level number.
- FeatureListActiveWork decides: a Team is at work under a listed item when it holds an item right above the Teams below it (the item itself at level 2) whose reference id it has in progress today. Level 2 keeps today's check.
- Wire, additive: ActiveWork keeps {teamId, featureReferenceIds} (an upper item's reference id joins the Team's list); a new activeThroughUnreadableTeams lists the reference ids of items that are active through Teams the reader may not read. No hidden Team id or name travels.
- Names of deep Teams come from upperUnit.involvedTeams, which already holds the Teams at any depth.
- Frontend: the indicator uses the configured item word and Team plural in today's sentences and adds "This {item} is actively being worked on." for active without readable Teams. Loading and failure looks are the list's own; no new fetch.
- Context map and ADR-270/ARCHITECTURE.md: no change (existing edge Work Items -> Forecasting Contracts; no new concept, event or surface).
- Expensive host tests: FastWithManyFeatures Slice04OneListPerOwnerScenarios asserts active work on level 2; its active-work rows move to the new port-level scenario in the slice, and the class leaves HostUsersStillToMove if no other row needs the host.

Slices:

| Slice | Delivers |
|---|---|
| S1 | The Active Work column is right on every level: each item shows active or idle by what Teams anywhere below it have in progress, readable Teams are named in the configured words, and an item active only through hidden Teams shows active without names. |

## Maintainer decisions at the start of DELIVER (2026-12-20)
- D6 (sketch): accepted as sketched. Same column and icons; "This {item} is actively being worked on by: {Teams}" (links), "This {item} is actively being worked on." when only hidden Teams are at work, "No {Teams} are currently working on this {item}" when idle. The hidden-Team rule applies on every level, level 2 included (today such a level-2 item shows the hourglass).
- D7 (rigor): thorough for S1: opus crafts, designs the oracle and fixes; sonnet reviews and examines.
- D8 (maintainer 2026-12-20, from a hand check): the tooltip's Team links are hard to read in light mode (dark green on the dark tooltip). Inside the tooltip, Team links take the tooltip's own text colour and are underlined, readable in both themes. The item word is the level's term (the instance above showed "feature" where its level is called "Epic"), as D1 already requires.

## Host rulings during DELIVER (2026-12-20)
- H1: the tooltip writes the configured words as configured ("This Epic ...", "No Squads are currently working on this Epic"), following the sketch the maintainer accepted (D6); the design's lower-case word cases (L4) are superseded on this point.
- D9 (maintainer 2026-12-20, end of day): wrap up #6922 fully, push, watch CI, then power off. EXAMINE: observation-gap rows may be waived in the maintainer's name (no probe runs the app; coverage = oracles and E2E); a real unmet blocks the push. If blocked: hold at the last safe point, write the resume note, power off. The by-eye contrast check of the tooltip is skipped; the colour assertions stand.
- H2: the candidate review's advice (no test fails if the reader's registration is dropped) is already covered: the oracle builds its services with the real `AddForecasting()` registration, so a module that stops registering `IUpperItemOutlookReader` turns its level-3 rows red; a missing `FeatureListActiveWork` registration fails the service-provider validation. No extra test.
