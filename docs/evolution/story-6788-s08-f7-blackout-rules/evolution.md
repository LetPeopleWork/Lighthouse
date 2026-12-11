# Story 6788 S08-F7 — The blackout rules live in their entities

Delivered 2026-12-11. ADO #6788, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6788-s08-f7-blackout-rules/`.

## What was delivered

Backend only, behaviour-free, with no migration.

- **S1. A blackout period refuses to start after its end** when it is built, not in its service.
- **S2. A recurring blackout rule refuses an invalid recurrence** when it is built: no weekday, an interval below one
  week, or an end before its start.
- **S3. Both entities are closed.** Setters are private, a change goes through `Become` with a valid replacement, and the
  weekdays are handed out read-only. A stored row that breaks a rule still loads as it was written.

## What was learnt

- Private setters alone did not close the rule: its weekday list was still the live one, so a caller could empty it
  after the check. The slice review found it. The closed check now names any property that hands out a changeable
  collection.
- The design asked for a test of the column names. `NoPendingModelChangesTest` already proves that, so none was added.
- EXAMINE proved little here: its probes show test names only, so all six expectations were observation gaps. The host
  waived them under the maintainer's permission, each naming the tests that cover it. The review and the full test suite
  are what vouch for this Story.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because no stored shape changed. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done: ADR-291 rows 21 and 22. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 92.3 % of 26 mutants (`mutation/results.md`). |
| Release notes | N/A; written at /release. |
