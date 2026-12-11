# ADR-296: A unit is addressed by its level and number

- **Status**: **Proposed** (draft; the address is the maintainer's decision of 2026-12-11)
- **Date**: 2026-12-11
- **Feature**: epic-6455-deeper-hierarchies
- **Relates to**: ADR-288 (the OpenAPI document is the contract), ADR-293

## Context

The API has `/teams` and `/portfolios`. A third level has no route. The level routes on `main` use the words Team and
Portfolio as ids, which people rename. They are in no release up to v26.11.28.7.

## Decision

1. `/api/v1/levels/{level id}/units/{unit id}`, both integers, with what belongs to the unit beneath it. A unit that is not
   on that level answers 404.
2. The app uses the same address for every unit. `/teams/{id}` and `/portfolios/{id}` redirect.
3. The API's `/teams` and `/portfolios` answer as before, deprecated, until after the clients' next major version. `/portfolios`
   is level id 2.
4. The unreleased text ids change to integers before the next release, with no alias. The addresses go first, on their own; the
   stored ids follow with ADR-293.
5. Each slice that brings something to every level adds its route.

## Alternatives

- **`/levels/Team/...`** A renamed word in an address.
- **`/units/{id}`** Team 3 and Portfolio 3 both exist.

## Consequences

- Positive: one shape for any number of levels; nothing released breaks.
- Negative: two ways to reach a Team until the old ones go.
