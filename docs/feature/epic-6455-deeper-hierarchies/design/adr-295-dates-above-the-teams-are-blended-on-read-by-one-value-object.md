# ADR-295: Dates above the Teams are blended on read by one value object

- **Status**: **Proposed** (draft)
- **Date**: 2026-12-11
- **Feature**: epic-6455-deeper-hierarchies

## Context

Units on every level have a throughput, but only the Teams' drives forecasts, so every date above them comes from the Teams' work beneath. Deliveries do this today, with
the rule spread over four places and "cannot be forecast" checked twice. Items of any level need the same rule.

## Decision

1. `CompletionOutlook`, immutable, in Forecasting, is one of three: nothing left, a forecast (at least one row per (item,
   Team)), or no forecast (at least one reason). For a level 2 item it comes from its remaining Work Items, never from missing rows.
2. `Blend` joins rows, or joins reasons if any part has one. `Combine` takes the latest per Team, then joins the Teams.
   Only display calls `Combine`.
3. An open item with no children is a reason, on every level, unless level 2's default size stands in. A finished item with no
   children has nothing left. An item with children is what they say.
4. Worked out on read, not stored. Deliveries use it first.
5. Default size and the order of work belong to level 2 alone.
6. Start dates are not blended.
7. Progress is a separate value, `ItemProgress` (done, total), counting the items one level below; on level 2, Work Items. Work
   per Team (`FeatureWork`) exists on level 2 only, is deleted when an item's level moves off it, and is never read as progress of an item above it.

Laws, each a generated test: order and grouping do not matter; blending twice changes nothing; nothing left changes
nothing; no reason is lost; more items never give an earlier date; never "nothing left" while a Work Item beneath remains.

## Alternatives

- **One blended histogram per Team at each level.** A shown date differed in 35 of 400 random cases when forecasts used
  different numbers of simulations.
- **Combine the Teams at each level.** Later dates in 79 of 200 cases.
- **Store upper forecasts.** Stale whenever a level below moved.

## Consequences

- Positive: one rule for items and Deliveries, and a gap has a name.
- Negative: a Delivery that holds a Feature without Work Items and without a default size loses the date it has today.
- Negative: progress and date can differ: 3 of 4 Epics Done, but every Work Item finished.
- Negative: a read touches all forecasts beneath. Measure with a large unit in B4.
