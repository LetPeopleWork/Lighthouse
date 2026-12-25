# Slice 24 — S07d Remove the remaining S107 suppressions on services

Epic #6264 · `@infrastructure` · job_id: infrastructure-only · **Size M**

## Goal

No non-API production type suppresses S107 (too many constructor parameters). Each one is removed by splitting, never by bundling.

## IN

The list as of 2026-12-25 (re-check at start), 11 types:

- ForecastRunPlan
- ForecastService
- WriteBackTriggerService
- ApiKeyService
- OAuthService
- ConnectionHealthService
- DemoDataService
- WorkTrackingAuthStrategyFactory
- BlockedCountSnapshotRecordingHandler
- DemoBlockedHistoryBackfillHandler
- RefinementViewQuery (see "Left to the GraphQL move")

**Correction to the brief**: StubOAuthProvider suppresses S1075 (a hard-coded URI), not S107, so it is not in scope.

## OUT

- API controllers and DTOs (S12a/b/c). The REST controllers go away with Epic #6959.
- TeamMetricsService: handled in S07b (#6378).
- WorkItemService: has no suppression any more.

### Left to the GraphQL move

A type that builds an answer for a screen is left to the GraphQL Story of its module (Epic #6959): GraphQL may split it by
itself, because each field can fetch its own part. Candidates: RefinementViewQuery, maybe ConnectionHealthService (to check
at the start).

## Hypothesis

Each class does more than one job. **Disproved for a class** if every parameter is a genuinely distinct seam of one cohesive job (e.g. `ForecastRunPlan`, an immutable plan). Then a kept suppression is an option, but only the maintainer decides that.

## Keeping a suppression needs the maintainer's approval

An agent never decides this, in AFK mode either. For each type where a suppression would stay, discuss it with the maintainer
first: what the class does, why a split does not help, and what the split would look like. Without an explicit yes for that
type, the suppression is not kept. With a yes, record it in this Story and keep a narrow suppression with an inline
plain-language justification.

## Acceptance criteria

- [ ] `grep -rln "disable S107" --include=*.cs Lighthouse.Backend/Lighthouse.Backend` lists only API types, types left to a GraphQL Story, or exceptions the maintainer approved one by one, recorded in this Story.
- [ ] No parameter objects, no `[FromServices]`. Behaviour-free, mutation score held.

## Dependencies

- Start after S07b (#6378): it handles TeamMetricsService and works in the same module as the two blocked-count handlers.

## Slicing

Carpaccio slicing into ≤ 1-day slices happens at this Story's DESIGN (one type per slice).
