# Product brief: story\-6714\-openapi\-document

## Request

```text
Make the Swashbuckle document exact by configuration (SupportNonNullableReferenceTypes, UseAllOfToExtendReferenceSchemas, a filter marking every always-written property required, JSON-only answers, a response type for Version/hasupdate, date-only query parameters described as dates). Commit the document at Lighthouse.Backend/openapi/v1.json as the baseline. CI rebuilds it and fails when the committed copy is out of date, and runs oasdiff breaking --fail-on ERR against the previous main copy. Each release attaches openapi.json as an asset.
```

## Work

M

```text
The published OpenAPI document says exactly what the API answers, and a push fails when the contract moves without anyone meaning it
```

### Rework

None.

## Promises

### P1

Outcome

```text
The served document marks every property an answer always writes as required, and says nullable only where C# allows null
```

#### Amendment

None.

### P2

Outcome

```text
A nullable reference to another type or enum is expressed so it can be null
```

#### Amendment

None.

### P3

Outcome

```text
Each answer lists application/json only, not also text/plain and text/json; what the server sends stays the same
```

#### Amendment

None.

### P4

Outcome

```text
GET Version/hasupdate has a declared response type with a body schema
```

#### Amendment

None.

### P5

Outcome

```text
Date-only query parameters are described as dates (format date), not date-times
```

#### Amendment

None.

### P6

Outcome

```text
The document is committed at Lighthouse.Backend/openapi/v1.json and equals the freshly built document
```

#### Amendment

None.

### P7

Outcome

```text
CI fails when the committed file differs from the rebuilt one
```

#### Amendment

None.

### P8

Outcome

```text
CI fails when the rebuilt document breaks the contract of the previous main copy (oasdiff breaking --fail-on ERR), unless a pushed commit carries the trailer API-Breaking-Change
```

#### Amendment

None.

### P9

Outcome

```text
Every release has openapi.json as an asset
```

#### Amendment

None.

## Scope

None.

```text
String-typed enums to C# enums, /api/latest/* routes in the document, validation of request bodies, the weekly regeneration job, anything in the frontend or the clients
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The served document is exact: required, nullable, JSON-only, a type for hasupdate
```

#### Promises

P1

P2

P3

P4

#### Depends on

None.

#### Slice work

M

```text
The served OpenAPI document states exactly what each answer always writes and may be null
```

##### Rework

None.

### S2

```text
Date-only query parameters say date
```

#### Promises

P5

#### Depends on

S1

#### Slice work

S

```text
Date-only query parameters are described as dates
```

##### Rework

None.

### S3

```text
The document is written and committed, and the committed copy equals the built one
```

#### Promises

P6

#### Depends on

S2

#### Slice work

M

```text
One committed v1.json that equals the built document, built the same twice
```

##### Rework

None.

### S4

```text
A stale or breaking push is refused
```

#### Promises

P7

P8

#### Depends on

S3

#### Slice work

M

```text
A stale or contract-breaking push is refused locally and in CI, with a trailer to let a deliberate break through
```

##### Rework

None.

### S5

```text
Each release carries openapi.json
```

#### Promises

P9

#### Depends on

S3

#### Slice work

S

```text
The release page carries openapi.json
```

##### Rework

None.
