# Acceptance brief: story\-6756\-rbac\-guard\-fails\-closed

## Slices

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

None.

## Charter

None.

## Examination

None.
