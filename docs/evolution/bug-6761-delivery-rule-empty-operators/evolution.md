# Bug 6761 — Delivery rules with Is Empty / Is Not Empty could not be saved

ADO: Bug #6761 (tagged Release Notes). Delivered 2026-12-04, fixed directly (the maintainer chose the direct route
over the nwdes bugfix route, so there is no handoff, candidate review or EXAMINE).

## What was delivered

In Add/Edit Delivery, a rule with the operator **Is Empty** or **Is Not Empty** showed "All rule fields must be
completed", and the rules could be neither validated nor saved. The modal checked its rules with its own copy of the
completeness test, which demanded a value for every rule. Those two operators compare against nothing, so they never
get a value. The rule builder and the other rule settings (forecast filter, stage rules, flow metrics) already used the
shared `isRuleConditionComplete`, which skips the value for them; the modal now uses it too. The backend already
accepted both operators with an empty value (`RuleEvaluatorTest`), so nothing changed there.

## Commits

- `06a6ac057` — fix: the modal's rule check uses the shared helper; 5 regression tests in
  `deliverySelectionTabs.test.ts`, all observed RED before the fix.

Gates on `06a6ac057`: `pnpm build` clean; `pnpm test` 10799/10800 (the one failure was the per-test time budget on the
untouched `ModifyTeamSettings.test.tsx`, 3.53 s against 2 s under the full run; it passes alone with 0 offenders).
Backend not touched.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: `docs/portfolios/detail.md` listed only three operators, in their internal spelling. It now lists all six under the labels the UI shows, and says Is Empty and Is Not Empty need no value. |
| Screenshots | N/A, because no layout or copy changed. |
| Demo data | N/A, because there is nothing new to show. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | N/A, because no concept, context or edge changed. |
| Usage-data event | N/A, because a bug fix adds nothing new to count. |
| Mutation | Frontend 100 % on the changed lines (2/2 killed); backend N/A, because no backend code changed. See `docs/feature/bug-6761-delivery-rule-empty-operators/mutation/results.md`. |
| Release notes | N/A; written at /release. |
