# Epic 6511 — Aggregates and data ownership

Finished 2026-12-11. ADO Epic #6511, one of the six improvement Epics split out of Epic 6264. Decisions:
[ADR-291](../../product/architecture/adr-291-aggregates-and-invariants-per-context.md) (aggregates and their rules) and
[ADR-292](../../product/architecture/adr-292-every-table-has-one-owning-context-and-only-that-context-writes-or-navigates-into-it.md) (who owns which table).

## Before and after

| | Before | After |
|---|---|---|
| A rule such as "a note has text" | checked in controllers, sometimes twice, sometimes only on edit | refused by the value or entity itself, wherever it is built |
| Creating a Team or Portfolio | accepted settings that a later edit refused | checks the same rules as editing (#6781, the one planned behaviour change) |
| Loading a Feature | brought its whole forecast history along | brings no forecast row; Forecasting is asked for it |
| A Delivery | loaded its Portfolio, its Features and their work, and did the maths | holds ids; Promises fetches and computes |
| A Team or Portfolio | held its connection as an object | holds its connection's id |
| Who may write a table | nowhere written down | one owner per table, and the build fails when another context writes it |

## Numbers

| | Before | After |
|---|---|---|
| Rows a Team refresh loads (dev data) | 24,544 | 13,970 |
| Rows a Portfolio load loads | 516 | 233 |
| Navigations into another context's entity | 12 | 4 |
| Writes into another context's table | 26 | 20 |

The rows were last measured on 2026-12-10, before #6784 and #6785. The answers did not get 20 % faster as a whole, which
was the target: each query takes less than a millisecond on that data, so fewer rows hardly show in the time.

## Stories

| Story | What it did | Record |
|---|---|---|
| S08 #6381 | The catalogue of aggregates and rules | ADR-291 |
| S07c #6379 | Decided against a `WorkTrackingOptions` value object; no code | ADR-291 |
| S13 #6395 | The forecast of an item stands alone; units by id in loads | [A](../story-6395-s13a-forecast-of-an-item/evolution.md), [B](../story-6395-s13b-units-by-id-in-loads/evolution.md) |
| S10 #6384 | One owner per table; owner writes; connection by id | [A](../story-6384-s10a-data-ownership/evolution.md), [B](../story-6384-s10b-owner-writes/evolution.md), [C](../story-6384-s10c-connection-by-id/evolution.md) |
| #6781 | Create checks what edit checks | [record](../story-6781-create-checks-settings/evolution.md) |
| #6782 | Unit settings become value objects | [record](../story-6782-s08-f1-unit-settings/evolution.md) |
| #6783 | Removed: it would have moved the rules without removing the work around them | ADR-291 |
| #6784 | Delivery rules move onto the Delivery | [record](../story-6784-s08-f3-delivery-rules/evolution.md) |
| #6785 | A Delivery refers to its Features by id | [record](../story-6785-s08-f4-features-by-id/evolution.md) |
| #6786 | Connection rules | [record](../story-6786-s08-f5-connection-rules/evolution.md) |
| #6787 | Access aggregates and policies | [record](../story-6787-access-aggregates/evolution.md) |
| #6788 | Blackout rules | [record](../story-6788-s08-f7-blackout-rules/evolution.md) |

## What was learnt

- **Removing a navigation hides its cost in the reader.** Twice a reader then asked inside a loop. The answers were right
  and every test was green. What finds it is a test that counts the reads.
- **Pin the biggest risk before changing it.** In #6785 that pin was red on the old code: a refresh could take a Feature
  out of a Delivery that had just been archived.
- **A Story that does not pay can be dropped at design.** #6783's design showed that the value objects would move rules
  without removing anything, so it ended there.
- **A rule on what the code names is cheap to write first and stays as the guard.** Most slices began with such a rule
  being red.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because no screen changed except that a refused create now shows its reason (#6781), which no page describes. |
| Demo data | N/A, because the stored rows are the same. |
| Clients (CLI, MCP) | N/A, because routes and shapes are the same; a create gets the refusals an edit already gave (#6781). |
| Context map, `ARCHITECTURE.md`, ADRs | ADR-270 (Work Items to Promises, the Delivery), ADR-291 and ADR-292 (state at the end), `ARCHITECTURE.md`. |
| Usage-data event | N/A, because the Epic adds no user action to count. |
| Mutation | Per Story, 80 % or more on the changed lines, except S10 C #6384 at 79.1 % (86.7 % without mutants that only change wording); see each record. |
| Release notes | Written at /release. |

## Left open

Waiting for another Epic:

- **Epic 6455:** `WorkItem.Team`, `Feature.Portfolios`, `LeafCapacity.Team`, `DefaultSizeGuess.Portfolio`,
  `Portfolio.OwningTeam`.
- **Epic 6349:** the parent-sources check against the connection's fields (ADR-291 row 15).

For the maintainer to decide:

- Whether the throughput window and the rule sets (ADR-291 rows 8 and 10) ever become values.
- Whether the 38 listed writers outside a module, mostly controllers, get a Story.
- Two defects that were there before, with no Bug yet: a refresh's save fails when a Feature that more than
  three Deliveries hold is deleted meanwhile; a Team created without a premium license stores its cycle times unchecked.
- StrykerJS does not start since `cross-spawn` was pinned to 8.0.0, so the frontend has no mutation run.
