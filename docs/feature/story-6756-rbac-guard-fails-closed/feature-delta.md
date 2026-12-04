# Story 6756 — RBAC guard denies access when permissions cannot be checked

From a customer security review (2026-12-03). `RbacGuardAttribute` let the request through when
`IRbacAdministrationService` could not be resolved (fail-open). It must fail closed: answer 403.

## Waves

**Maintainer decision (2026-12-04):** skip DISCOVER, DIVERGE, DISCUSS and DESIGN ("yes go as proposed",
in reply to "Skip discover, diverge, discuss and design"). The Story states the outcome; there is one
sensible fix, no UI, no new concept, no event and no migration. Size S. Route: `/nw-bugfix` (nwdes, no
lane, one slice), in AFK mode.

### Context map (normally DISCUSS/DESIGN)

- Context touched: Access only (`Modules/Access/Adapters/Http`). No new term, no new concept, no domain
  event, no UI surface. ADR-270 and `ARCHITECTURE.md` §4 are unchanged.

### Design note (normally DESIGN)

- Answer with `StatusCodeResult(403)`, not `ForbidResult`. `ForbidResult` asks the authentication handler to
  forbid; with authentication off there may be no forbid scheme, and then the guard throws instead of
  answering 403.
- The `Check = false` path is unchanged: a guard switched off on purpose still does not check.

## DEVOPS

- Platform risk: none. One branch in an HTTP filter; no deployment, configuration, migration or CI change.
- Usage-data event: **N/A**, because this is a security safety net on a path that does not run in a
  correctly wired host, not something a user chooses to use.

## DELIVER

- Rigor profile: **`thorough`** for S1 (crafter and acceptance designer on `opus`, reviewers and examiner on
  `sonnet`), agreed with the maintainer on 2026-12-04, because the change comes from a customer security
  review.
- UI sketch: none needed; nothing a user sees changes.
- AFK session options: slice wrap-up refactor + review (mutation once in the final gates); push per slice
  with CI watched.

| Slice | What it delivers |
|---|---|
| S1 | A guarded endpoint answers 403 when the permission check cannot run, instead of letting the request through. |
