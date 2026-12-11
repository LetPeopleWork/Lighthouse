# Story 6784 S08-F3 — Delivery rules move onto the Delivery

Delivered 2026-12-11. ADO #6784, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6784-s08-f3-delivery-rules/`.

## What was delivered

Backend only, behaviour-free, with no migration. Three rules that only the controllers checked are now refused by values
in the model, which the Delivery and the note accept instead of plain text. Stored rows are never judged, so an old row
that breaks a rule still loads.

- **S1. `DeliveryNoteText`**: a note has text. `DeliveryNote.Write` is the only way to make a note.
- **S2. `DeliveryRuleSet`**: rule-based selection has at least one condition. It also holds the one reading of the mode
  (and, or), which two controllers each had.
- **S3. `DeliverySource`**: a source-bound Delivery names its source.

## What was learnt

- A value is only as tight as the ways around it. The first review found that `new DeliveryNote()` still made a blank
  note, and the oracle had not looked for a constructor.
- EXAMINE: four of five expectations met. The fifth, that the order of refusals is as before, is an observation gap; the
  host waived it under the maintainer's permission, naming the tests that cover it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | The seeder builds its rule sets through the value; the stored rows are the same. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | ADR-291 rows 3, 5 and 7. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 97 % on the changed lines (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The Deliveries controller builds a rule set and a source twice, once to refuse and once to write. Handing them on would
  have changed four signatures.
