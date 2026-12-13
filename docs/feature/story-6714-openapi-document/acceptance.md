# Acceptance brief: story\-6714\-openapi\-document

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
The served OpenAPI document lists every property the answer always writes as required, and marks a property nullable only where the C# type allows null.
```

```text
Checks the served document only; does not show a consumer rejecting an answer whose required fields are missing at runtime.
```

yes

no

None.

#### E2

##### Promises

P2

```text
A nullable reference to another type or enum is described in the document so that the value may be null.
```

```text
Does not show that a real answer with null for that field is accepted by a client generated from the document.
```

yes

no

None.

#### E3

##### Promises

P3

```text
Each answer's content type in the served document is application/json only, with no text/plain or text/json entries, and the bytes the server sends are unchanged.
```

```text
Shows the declared media types, not the actual response headers and bytes for every endpoint.
```

yes

no

None.

#### E4

##### Promises

P4

```text
GET Version/hasupdate has a declared response type and a body schema in the served document.
```

```text
Checks the declaration only; does not show that the live endpoint returns a body matching that schema.
```

yes

no

None.

#### E5

##### Promises

P5

```text
Date-only query parameters are described in the document with format date, not date-time.
```

```text
Does not show that the server parses a date-only value correctly when called.
```

yes

no

None.

#### E6

##### Promises

P6

```text
The document is committed at Lighthouse.Backend/openapi/v1.json and its content equals a freshly built document.
```

```text
Compares one build on one machine; does not show the equality holds across other build environments or after later unrelated edits.
```

yes

no

None.

#### E7

##### Promises

P7

```text
The CI run fails when the committed openapi file differs from the one rebuilt in CI.
```

```text
Needs a CI run with a deliberately stale file to show the failure; the examiner cannot trigger CI.
```

yes

yes

None.

#### E8

##### Promises

P8

```text
The CI run fails when the rebuilt document breaks the previous main copy under oasdiff breaking with fail-on ERR, unless a pushed commit carries the trailer API-Breaking-Change.
```

```text
Needs a CI run with a deliberately breaking change and with and without the trailer; the examiner cannot trigger CI or push commits.
```

yes

yes

None.

#### E9

##### Promises

P9

```text
Every published release carries openapi.json as a release asset.
```

```text
Needs a real release to inspect its assets; a release is not produced by the examiner.
```

yes

yes

None.

### Waivers

None.

## Charter

None.

## Examination

None.
