# Story 6785 S08-F4 — A Delivery refers to its Features by id

Delivered 2026-12-11. ADO #6785, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6785-s08-f4-features-by-id/`.

## What was delivered

Backend only, with no migration. Behaviour-free, except for the defect below.

- **S1.** A Delivery knows its Portfolio by id only.
- **S2.** `DeliveryMetrics` in Promises works out the numbers of a Delivery; the Delivery computes nothing.
- **S3.** Reading Deliveries loads no Feature work. Promises asks Work Items (`IFeatureWorkReader`) and Forecasting once
  each, for all the Deliveries it shows, records or publishes.
- **S4.** A Delivery stores link rows with Feature ids, in the same table as before.
- **S5.** Features are put into a Delivery by id. Neither the Delivery nor its repository names a Feature.

No entity of Promises navigates into another context any more.

## The defect it fixed

When somebody archived a Delivery while a refresh was taking a Feature out of it, the refresh let go of the Delivery but
not of the pending removal. Its next save, for something else, took the Feature out of the archived Delivery. The refresh
now lets go of both.

## What was learnt

- Pinning the biggest risk before changing it paid off: the pin for the race was red on the old code. The test that was
  there covered a Feature being added, not one being removed.
- EXAMINE: all five expectations met, with no waiver. Scenario names that say what is done and what comes back are what
  the examiner can see, so every oracle was asked for such names.
- A shared oracle is frozen once approved, so an oracle of an early slice may not use what a later slice removes. Saying
  so in every dispatch kept all five oracles untouched.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because it creates Deliveries with a rule, and the refresh fills them as before. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | ADR-291 (the Delivery), ADR-113 (where the code lives now) and `ARCHITECTURE.md` section 8. The edge from Work Items to Promises existed; it has one more port. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 83 % on the changed lines (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- When a refresh finds more than three Features gone that its Deliveries held, its save fails. It did before, too.
- Recording the day looks up one row per Delivery, so that number of reads still grows with the Deliveries.
- `WorkItem.Team`, `Feature.Portfolios`, `LeafCapacity.Team`, `DefaultSizeGuess.Portfolio` and `Portfolio.OwningTeam` are
  still references across contexts or aggregates. Epic 6455 takes them.
