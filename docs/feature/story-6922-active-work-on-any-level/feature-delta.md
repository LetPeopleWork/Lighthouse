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

