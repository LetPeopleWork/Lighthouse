# Product brief: story\-6756\-rbac\-guard\-fails\-closed

## Request

```text
Story #6756 (from a customer security review, 2026-12-03): RbacGuardAttribute lets the request through when IRbacAdministrationService cannot be resolved (fail-open). In practice the service is always registered, but the guard must fail closed: return 403 when permissions cannot be checked.
```

## Work

S

```text
A guarded endpoint refuses the request with 403 when the permission check cannot run, so a wiring mistake can never open a protected endpoint.
```

### Rework

None.

## Promises

### P1

Outcome

```text
When permissions cannot be checked because the RBAC administration service cannot be resolved, a guarded endpoint answers 403 and the request does not go through.
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A request to an endpoint guarded by RbacGuardAttribute, on a host where IRbacAdministrationService cannot be resolved, is refused with HTTP 403 instead of being let through.
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.
