# Architecture brief: bug\-6951\-emergency\-admin\-key\-limits

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~EmergencyAdminKeyLimitsTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
With RBAC on and an Emergency Admin configured who has no stored role, that person creates a key limited to one unit, and a request signed in with the key asks for rights inside and outside the limit
```

```text
Rights inside the limit are given; every other right, managing access included, is refused. A key with a System row, an unlimited key and the person's own sign-in have full System Admin rights
```

```text
The limited key reads, changes, creates or administers anything outside its limits, or it loses the rights its limits name
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
