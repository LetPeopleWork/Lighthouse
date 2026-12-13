# ADR-297: API contract gate: the committed OpenAPI document is the contract
Status: Accepted (2026-12-13)

**Builds on**: ADR-288 (REST stays; the OpenAPI document is the contract that types are generated from).

## Context

```text
ADR-288 makes the OpenAPI document the source the frontend's and the clients' types are generated from. That only works
if the document says exactly what the API answers, and if nobody can change the contract without seeing it. The served
swagger was inexact (properties always written were optional, nullable references could not be null, every answer listed
three media types, Version/hasupdate had no body schema, date-only parameters were date-times), and nothing compared one
version of it with the next. Work goes straight to main, so there is no pull request in which a reviewer could notice.
```

## Decision

```text
1. The contract is a committed file: Lighthouse.Backend/openapi/v1.json. One owner, ApiDocumentConfiguration, holds the
   MVC JSON options and the Swashbuckle set-up, so Program.cs and the test that writes the file build the same document.
   The document is built in-process from the controllers, with no host, database, licence or tracker, and is written in
   a stable order (ordinal order of paths, parameters, tags, schemas, properties and required lists; LF; one final
   newline), so equal code gives equal bytes on every machine.

2. A stale file fails a test. OpenApiDocumentTest compares the built document with v1.json byte for byte. To regenerate:
   LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test --filter "FullyQualifiedName~OpenApiDocumentTest" (the switch is ignored when
   CI=true). It is an ordinary fast test, so dotnet test and Test-Fast.ps1 both run it before any push.

3. A breaking change fails CI unless a pushed commit says why. The CI workflow ci_checks.yml, called from ci.yml beside
   the builds (it needs only the change detection, not the Sonar wait), runs .github/scripts/openapi-contract.mjs. The
   script reads v1.json at the previous tip of the push, runs oasdiff (pinned to 1.43.0, release tarball checked against a
   sha256 kept in the workflow) with "breaking --fail-on ERR", and refuses the push unless a commit in the pushed range
   carries the trailer "API-Breaking-Change: <why>" with a non-empty reason. A let-through push prints every break and the
   reason in the job summary. An additive change needs no trailer. The pre-push hook (.githooks/pre-push) runs the same
   script on the same range, so a red CI is the exception. If oasdiff is not installed the hook says so and lets the push
   go; CI then is the backstop and never skips.

4. The dependency audits (frontend and backend) moved from ci_sonar_gates.yml into the same parallel checks workflow, so
   neither waits behind Sonar. Every job that needs the Sonar gates before packaging or releasing also needs the checks.

5. Each release attaches the committed file as openapi.json (ci_release.yml copies it from the release commit, which CI
   proved fresh).

6. The document is exact about answers by use, not by name. AlwaysWrittenIsRequiredFilter walks the CLR types that
   operations answer with and marks their properties required; a type only ever used as a request body is left alone.
   Nullable references are expressed so they can be null (allOf plus nullable).

7. A new answer field is not a break. Swashbuckle closes almost every answer object (additionalProperties: false), so
   oasdiff would report each added answer field as an error. .github/openapi-severity-levels.txt lowers exactly the two
   checks for an added answer property to INFO; every other break stays an error. Lighthouse adds answer fields in minor
   releases, and a client that rejects unknown fields is not protected by the gate. (Added 2026-12-13, when the first
   additive change after the gate, Epic 6455 A3, was refused by it.)
```

## Known limit

```text
The document hides the text/plain and text/json media types from every answer (JsonOnlyAnswersFilter), but the wire still
serves them: the server's output formatters are unchanged on purpose, so no client gets a 406 or a different body. A
string answer such as GET /api/latest/version/current answers text/plain to Accept: */* (observed live 2026-12-13), while
the document says application/json. Generated clients that trust the document must send Accept: application/json for
such routes. Closing the gap means changing what the wire serves, which is a behaviour change of its own and was not part
of this decision.
```

## Consequences

```text
- A contract change is visible in the diff of v1.json in the same commit as the code that causes it.
- A deliberate break costs one trailer line, which is searchable in the history and printed in the job summary.
- oasdiff's verdict can be a false positive (a required property added to a type the server only writes); the trailer is
  the way through, and the reason is recorded with the commit. There is no ignore file.
- Changing the oasdiff version is a deliberate edit of the version and checksum in ci_checks.yml.
- RecurringBlackoutRuleDto request bodies show id and summary as required, because the by-use rule counts a type used in
  both directions as an answer type.
```
