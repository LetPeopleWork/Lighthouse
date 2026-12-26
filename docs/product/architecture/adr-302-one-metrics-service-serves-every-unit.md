# ADR-302: One metrics service serves every unit, composed of named calculators

- **Status**: **Accepted** (2026-12-24)
- **Date**: 2026-12-24
- **Feature**: story-6378-s07b-metrics-composition (Story S07b, ADO #6378, Epic #6508)
- **Deciders**: Benjamin Huser-Berta (maintainer)
- **Relates to**: [ADR-270](./adr-270-bounded-contexts-context-map-and-module-layout.md) (layout and role names),
  [ADR-298](./adr-298-a-read-side-query-port-composes-the-answer-a-route-serves.md) (query ports compose, metrics services compute),
  [ADR-301](./adr-301-the-api-moves-to-graphql-module-by-module-and-rest-is-retired.md) (an operation exists once for units on every level)
- **Amends the placement in**: ADR-021, ADR-024, ADR-054 and ADR-061. Their other decisions stand.

## Context

The metrics services for leaf units and upper units derive from `BaseMetricsService`, a class of about 1,500 lines. It holds the
metrics cache, the walk over an item's state changes, the counts per day, the process behaviour charts, the comparisons with the
previous period and the predictability score. A change to any of them reaches both services, none can be tested without a
subclass, and the class finds two of its collaborators through the service provider.

The two services on top of it are mostly the same code twice. They differ in where the items come from, how long an answer is
cached, how size is counted, and in a few answers only one level has. One more difference, blackout days in the predictability
score, was an error that the duplicate had hidden.

ADR-021, ADR-024, ADR-054 and ADR-061 put the per-state calculations there as `protected` helpers. Their reason was that the
calculations differ in which items they count and how, so nobody should merge them or publish them as one shared service.

## Decision

1. **One `IUnitMetrics` answers each metric for any unit.** `BaseMetricsService`, `ITeamMetricsService` and
   `IUpperUnitMetricsService` are deleted. What differs by level sits in a collaborator that picks by the unit's level: the item
   reader, the cache lifetime, the size. A difference between levels needs a reason; without one it is an error. An answer only one level has gets a class of its own; no
   method refuses a level.
2. **A rule that needs nothing but its input is a static calculator in the module's `Domain`.** A rule that needs the instance's
   calendar is a plain class in `Application`, built from the clock by the service that uses it.
3. **No calculator gets an interface.** There is one implementation of each, and the per-state calculations must not become a
   shared service.
4. **The per-state calculations stay apart.** Age in state and cumulative state time are two types that do not depend on each
   other. Both use one walk over the state changes, `StateHistory`, and there is no second one.
5. **Collaborators are injected, not looked up.** Flow metrics' `Application` takes no service provider, except the background
   fill-in, which opens its own scopes.
6. **A cached metric is named after the unit's level and number**, never after the type a caller happens to pass. A Team and a
   Portfolio from before the common counter (ADR-293) can have the same number.
7. **A metrics service reads and invalidates.** Saving a unit's update time after a refresh belongs to the reaction to that
   refresh, through Organisation set-up's `IUnitStore`.

Architecture rules check decisions 1 and 3 to 5, a unit test decision 6.

## Alternatives considered

- **Keep the base class and split it into partial files.** Rejected: the files get shorter and the coupling stays.
- **One facade over all calculations.** Rejected: the same class under another name, with the same six reasons to change.
- **An interface per calculator.** Rejected: nothing would implement it a second time, and it opens the door ADR-024 closed.
- **Keep one service per kind of unit on top of the calculators.** Rejected by the maintainer: it keeps the duplicate, and the
  GraphQL move would have to merge the two anyway.
- **One generic service per item type.** Rejected: every caller would have to know the item type.

## Consequences

- Each rule can be tested directly, and the GraphQL fields for the charts can use a calculator without the whole service.
- The per-level differences are named in one place each instead of being found by comparing two files.
- Lists of the items themselves stay typed per level, as Work Items or Features, until the GraphQL move gives them common types.
- While callers move, the two old contracts exist as forwarders. They are deleted in the same Story, once the last caller has moved.
- No metrics class needs a suppression for too many constructor parameters.
- A service that lacks the forecaster in its wiring fails when it is built instead of on the first question.
