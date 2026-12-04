# Architecture brief: story\-6756\-rbac\-guard\-fails\-closed

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/RbacGuardAttributeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RbacGuardAttributeTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run RbacGuardAttribute.OnAuthorizationAsync for an authenticated user with a request service provider that has no IRbacAdministrationService registered.
```

```text
The filter sets a result with status code 403 (Forbidden), so the action does not run.
```

```text
The filter leaves the result empty (the request goes through), or answers with any status other than 403, or throws.
```

##### Promises

P1

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
