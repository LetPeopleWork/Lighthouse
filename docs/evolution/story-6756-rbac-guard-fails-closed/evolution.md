# Story 6756 — RBAC guard denies access when permissions cannot be checked

Delivered 2026-12-04. ADO #6756, from a customer security review (2026-12-03).
Workspace: `docs/feature/story-6756-rbac-guard-fails-closed/`.

## What was delivered

`RbacGuardAttribute` used to let a request through when `IRbacAdministrationService` could not be resolved from the
request services (fail-open). It now fails closed: it answers with a plain 403 status result, and the action does not
run.

- **403, not `ForbidResult`.** `ForbidResult` asks the authentication handler to forbid. With authentication off there
  may be no forbid scheme, and then the guard would throw instead of answering 403.
- **Unchanged:** a guard switched off on purpose (`Check = false`) still does not check; every other path (allowed,
  forbidden, not found for reads, 500 for a missing scope route value) is as before.
- In a correctly wired host the service is always registered, so this is a safety net: a wiring mistake can no longer
  open a guarded endpoint.

The maintainer skipped DISCOVER, DIVERGE, DISCUSS and DESIGN for this Story in so many words; DEVOPS ran as one line
(no platform risk, no usage-data event). Rigor profile `thorough`. Delivered in AFK mode.

Commits: `47d4e7276` wave decisions and slice, `9ac80be9b` oracle (RED), `480dc77af` oracle approval, `a797830f4` fix,
`1efe45e69` candidate review, `f3517f7c4` and `59872e2d3` examine records, `57ff5365f` waiver.

## Gates

Oracle RED on the unfixed source: `RbacGuardAttributeTest` 1 of 12 failing (result was null). GREEN: 12 of 12.
Backend `dotnet build` 0 warnings; filtered `dotnet test` 17,717 passed, 0 failed, 2 skipped. Frontend gates N/A (no
frontend file changed). Whole-candidate review (Sonnet) accepted with no findings.

EXAMINE accepted on the third examination. The first one saw nothing (see "Found on the way"). The second judged E1
an observation gap: the public `backend-tests` probe shows the regression test passing by name, but no public probe
can show the 403 itself, because a correctly wired host never takes this path. The maintainer waived the gap
(`57ff5365f`). The third examination then judged E1 met from the same probe, so the waiver is on record but inert.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A: no page under `docs/` describes the guard's behaviour when permissions cannot be checked; the only mentions of the guard are historic design records. |
| Screenshots | N/A: nothing a user sees changed. |
| Demo data | N/A: the guard's behaviour does not depend on data. |
| Website assets | N/A: no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A: no API route or DTO changed; a client never sees this path in a correctly wired host. |
| Context map, `ARCHITECTURE.md` | N/A: Access context only, no new term, concept, edge or domain event; ADR-270 and `ARCHITECTURE.md` §4 still match. |
| Usage-data event | N/A, as DEVOPS answered: a security safety net on a path a correctly wired host never takes, not something a user starts. |
| Mutation | Done: backend **100 %** on the changed lines (2 of 2) and on the whole of `RbacGuardAttribute.cs` (35 of 35). See `docs/feature/story-6756-rbac-guard-fails-closed/mutation/results.md`. Frontend N/A. |
| Release notes | N/A; written at /release (the Story carries the `Release Notes` tag). |

## Found on the way

- **A parallel solution build can truncate the test assembly to 0 bytes.** The pre-push `dotnet build` (solution
  level) and the examiner's `backend-tests` probe built `Lighthouse.Backend.Tests` at the same moment; the DLL was left
  empty, so every later `dotnet test` reported "No test matches the given testcase filter" with exit 0, a false green.
  A `--no-incremental` rebuild of the test project fixed it. Run the pre-push build beside EXAMINE only when the
  examiner will not build the same project, or check the test count, not only the exit code.
