# Acceptance brief: story\-6756\-rbac\-guard\-fails\-closed

## Slices

### S1

##### Covers

P1

```text
An authenticated user calls an endpoint that requires system administration, on a host where the permission service cannot be found, so permissions cannot be checked.
```

```text
The guard refuses the request with status 403 Forbidden and the endpoint does not run; it does not throw.
```

```text
The user gets 403 Forbidden and the protected endpoint does nothing, instead of the request going through unchecked.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/RbacGuardAttributeTest\.cs

RbacGuardAttributeTest\.OnAuthorizationAsync\_PermissionsCannotBeChecked\_RefusesWithForbidden

```text
The guard answers 403 for a missing permission service but still lets the request through for another requirement (only the system-administration requirement is exercised), or answers 403 with a result type that carries a body; a ForbidResult, a null result, any other status or an exception all fail it.
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
When the permission check cannot run because the RBAC administration service cannot be resolved, a user calling a guarded endpoint receives a 403 response, and the action behind that endpoint does not happen (no data is returned or changed).
```

```text
The oracle sees the status code and a handler-not-run signal; it does not see side effects on other state, a non-403 error body or timing, nor guarded endpoints other than the ones exercised.
```

yes

no

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-04T08:31:09Z
```

```text
The fail-closed path is reachable only when the RBAC administration service cannot be resolved, which a correctly wired host never does, so no public probe can show the 403 over HTTP. Waived by the maintainer on 2026-12-04 (reply: wave e1).
```

```text
RbacGuardAttributeTest.OnAuthorizationAsync_PermissionsCannotBeChecked_RefusesWithForbidden drives the guard with no RBAC service registered and asserts a 403 status result; observed RED on the unfixed source (1 of 12, result null) and GREEN after the fix (12 of 12), seen passing through the public backend-tests probe in the second examination; mutation 100 % on the changed lines.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe 'backend-tests RbacGuard' ran 47 tests, 47 passed, 'Test Run Successful.' Relevant line: 'Passed OnAuthorizationAsync_PermissionsCannotBeChecked_RefusesWithForbidden [5 ms]'. Sibling lines pass for denied/allowed/scoped cases. Probe prints only test names and counts: the stimulus (provider without IRbacAdministrationService), the 403 status and the action-not-run signal are not captured, and no real guarded endpoint over HTTP was observed through admitted commands.
```

observation_gap

#### Waiver

None.
