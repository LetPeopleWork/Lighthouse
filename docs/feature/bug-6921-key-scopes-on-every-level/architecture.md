# Architecture brief: bug\-6921\-key\-scopes\-on\-every\-level

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ScopeRowList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/ApiKeys/ApiKeyScopeTargets.test.tsx
```

#### Supports

None.

None.

None.

#### Public oracle

```text
A System Admin adds a System scope in the Create New API Key dialog, chooses its access and creates the key; and opens the key list with keys limited to units on the Team, the Portfolio and a higher level
```

```text
Create is enabled once the access is chosen and the key is created with the System scope; the list shows the name of each unit
```

```text
Create stays disabled for a complete System row, or is enabled for an incomplete row, or the list shows a number for a unit that could be loaded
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
