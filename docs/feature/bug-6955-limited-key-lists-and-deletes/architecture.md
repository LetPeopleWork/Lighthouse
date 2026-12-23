# Architecture brief: bug\-6955\-limited\-key\-lists\-and\-deletes

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LimitedKeyHandlesKeysTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
A person owns keys with different limits and one without limits, and a request signed in with a limited key lists the keys and deletes them one by one
```

```text
The limited key lists and deletes the keys whose limits it could itself give out, and a key with more rights or without limits is not listed, answers as if it did not exist when deleted, and stays usable
```

```text
A limited key sees or deletes a key with more rights than its own or without limits, or a person's own sign-in or an unlimited key no longer handles all of the owner's keys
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
