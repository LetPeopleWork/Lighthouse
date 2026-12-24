# ADR-302: Flow metrics share named calculators, not a base class

- **Status**: **Proposed** (waits for the maintainer's DESIGN hold)
- **Date**: 2026-12-24
- **Feature**: story-6378-s07b-metrics-composition (Story S07b, ADO #6378, Epic #6508)
- **Deciders**: Benjamin Huser-Berta (maintainer)
- **Relates to**: [ADR-270](./adr-270-bounded-contexts-context-map-and-module-layout.md) (layout and role names),
  [ADR-298](./adr-298-a-read-side-query-port-composes-the-answer-a-route-serves.md) (query ports compose, metrics services compute)
- **Amends the placement in**: ADR-021, ADR-024, ADR-054 and ADR-061. Their other decisions stand.

## Context

The metrics services for leaf units and upper units derive from `BaseMetricsService`, a class of about 1,500 lines. It holds the
metrics cache, the walk over an item's state changes, the counts per day, the process behaviour charts, the comparisons with the
previous period and the predictability score. A change to any of them reaches both services, none can be tested without a
subclass, and the class finds two of its collaborators through the service provider.

ADR-021, ADR-024, ADR-054 and ADR-061 put the per-state calculations there as `protected` helpers. Their reason was that the
calculations differ in which items they count and how, so nobody should merge them or publish them as one shared service.

## Decision

1. **`BaseMetricsService` is deleted.** The two metrics services share behaviour through collaborators with a role name.
2. **A rule that needs nothing but its input is a static calculator in the module's `Domain`.** A rule that needs the instance's
   calendar is a plain class in `Application`, built from the clock by the service that uses it.
3. **No calculator gets an interface.** There is one implementation of each, and the per-state calculations must not become a
   shared service.
4. **The per-state calculations stay apart.** Age in state and cumulative state time are two types that do not depend on each
   other. Both use one walk over the state changes, `StateHistory`, and there is no second one.
5. **Collaborators are injected, not looked up.** Flow metrics' `Application` takes no service provider, except the background
   fill-in, which opens its own scopes.
6. **A metrics service reads and invalidates.** Saving a unit's update time after a refresh belongs to the reaction to that
   refresh, through Organisation set-up's `IUnitStore`.

Architecture rules check decisions 1 and 3 to 5.

## Alternatives considered

- **Keep the base class and split it into partial files.** Rejected: the files get shorter and the coupling stays.
- **One facade over all calculations.** Rejected: the same class under another name, with the same six reasons to change.
- **An interface per calculator.** Rejected: nothing would implement it a second time, and it opens the door ADR-024 closed.
- **One metrics service for every level.** Rejected here: it changes the published contracts. The move of Flow metrics to
  GraphQL can take it up.

## Consequences

- Each rule can be tested directly, and the GraphQL fields for the charts can use a calculator without the whole service.
- The analyzer no longer discounts constructor parameters passed to a base class, so each service's real number of
  collaborators counts. The upper-unit service stays within the limit; the leaf-unit service keeps its suppression until its
  reads are split by capability.
- A service that lacks the forecaster in its wiring fails when it is built instead of on the first question.
