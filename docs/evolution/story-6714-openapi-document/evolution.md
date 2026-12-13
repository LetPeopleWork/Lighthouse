# Story 6714: OpenAPI document, exact, committed and checked in CI

Delivered 2026-12-13. Story #6714 of Epic #6713 (API contract generated from the OpenAPI document; continuous improvement).
Workspace: `docs/feature/story-6714-openapi-document/`. Decision record: ADR-297.

## What was delivered

No route, status code or answer body changed. The served swagger changed on purpose: it now says what the API answers.

- **S1. The served document is exact.** The inline JSON options and Swagger set-up moved into `ApiDocumentConfiguration`
  (`3506c6861`, a move with identical behaviour). Then `SupportNonNullableReferenceTypes`, `UseAllOfToExtendReferenceSchemas`,
  `AlwaysWrittenIsRequiredFilter` (by use, not by name), `JsonOnlyAnswersFilter` and a body type for `Version/hasupdate`
  (`f75e6d824`).
- **S2. Date-only query parameters say date.** `DateOnlyQueryParameterFilter` gives `format: date` to the `DateTime`
  parameters named `...Date` or `date` (`1da36a0bd`); the review found the blocked-items date parameter missed
  (`447cefdc7`).
- **S3. The document is committed.** `Lighthouse.Backend/openapi/v1.json`, written in-process without a host, in ordinal
  order, with `OpenApiDocumentTest` failing when it is stale (`e903d1f68`). The review found properties still in declaration
  order (`da4d35126`); the whole-candidate review found `required` lists not in order (`80b0c5896`).
- **S4. A stale or breaking push is refused.** `.github/scripts/openapi-contract.mjs` with oasdiff 1.43.0, the commit trailer
  `API-Breaking-Change: <why>`, the same check in `.githooks/pre-push` (`2e02fda12`), and the breaks it lets through written
  to the job summary (`fbb6197f8`). After the slice review the check and the dependency audits moved into the parallel
  workflow `ci_checks.yml`, so neither waits behind Sonar (`2095fe878`).
- **S5. Each release carries `openapi.json`.** `ci_release.yml` copies the committed file and lists it as an asset
  (`9297dcf3b`).
- **Docs.** ADR-297, `ARCHITECTURE.md` (section 10, section 15 CI line, ADR index), and one line on the System Info page
  of the user docs that each release attaches `openapi.json`.

Not pushed at the time of writing; the commit ids above are the worktree commits on `story-6714-openapi-document`.

Gates (2026-12-13, at 27c8cb669 plus docs): `dotnet build` 0 warnings; filtered `dotnet test` 18676 passed, 2 failed only for the gitignored licence fixture a worktree lacks, both green once it was copied in; `node --test .github/scripts/*.test.mjs` green. The kill-round unit tests (b1c49c059) came after and pass on their own.

Mutation: backend 92.23 % (95 of 103 mutants killed, 8 survivors accepted with reasons) after a kill round from 68.93 %; frontend N/A; see `docs/feature/story-6714-openapi-document/mutation/results.md`.

## Review and EXAMINE

Every slice had its own review; the S2 and S3 reviews rejected first and were accepted after the fixes named above, and
the S4 review accepted after the parallel checks rework. The whole-candidate review rejected
once (`de55b9a50`, fixes `03771ff13` and `80b0c5896`) and accepted afterwards (`d05eac9c9`). EXAMINE was indeterminate on
six observation gaps (`27c8cb669`). The maintainer waived them on 2026-12-13 (`fd0dfa49e`):

| Expectation | Gap, as the examiner recorded it | Why the waiver is sound |
|---|---|---|
| E1 | No admitted probe shows which C# properties are always written or their nullability | The S1 oracle checks a literal 35-name `FeatureDto` required list and the nullable cases by an independent schema walk, green at HEAD |
| E3 | No admitted probe serves the document or shows live headers | The served document comes from the same `ApiDocumentConfiguration` as the committed one; the live wire was probed by hand (see the open items) |
| E6 | No admitted probe builds the document fresh | `OpenApiDocumentTest` builds it fresh on every run and compares it with `v1.json` |
| E7 | The refusal of a stale push needs a CI run | The stale check is a test in `dotnet test`, which CI and the pre-push loop run |
| E8 | The refusal of a breaking push needs a CI run with oasdiff | The script's own tests cover every case; real oasdiff 1.43.0 exited 1 with `response-required-property-removed` when `FeatureDto.blockedSince` was removed, and 0 for identical documents |
| E9 | The release page shows the asset only at the next release | A test pins the copy step and the artifacts entry; the page itself is observed at the next release |

## What was learnt

- **A name rule for request types is a shortcut.** Deciding by use (which CLR types operations answer with) keeps a
  request-only type such as `CreateApiKeyRequest` optional without a naming convention.
- **Determinism has to be built in, not detected.** Reflection order is not guaranteed, so the document sorts paths,
  parameters, tags, schemas, properties and `required` lists. A slice review and the whole-candidate review each found one
  collection still unordered; a test that walks every such node now pins them.
- **Hiding a media type in the document is not changing the wire.** The document filter leaves the formatters alone, so no
  client sees a new 406, and the document and the wire now differ for string answers (see below).
- **A check that waits behind another one is slow for no reason.** The contract check and the audits do not need the Sonar
  result, so they run in their own workflow beside the builds.
- **Work goes straight to `main`, so the marker is a commit trailer.** There is no pull request to carry a label.

## Knowingly left open

- `RecurringBlackoutRuleDto` request bodies show `id` and `summary` as required. The by-use rule counts a type used in both
  directions as an answer type (D5), so the document asks a client to send what the server only writes.
- String answers still serve `text/plain`. `GET /api/latest/version/current` answers `text/plain` to `Accept: */*` (observed
  live 2026-12-13), while the document lists `application/json`. Closing it changes the wire and is its own decision.
- `ci_docker` pushes on `main` without waiting for `sonar-gates` or `checks`. This was already so before this Story.
- The release page is unverified until the next release attaches `openapi.json`.
- The nwdes-generated `architecture.md` in the workspace still says `ActionResult<bool>` for `hasupdate`. The built code
  keeps `Task<ActionResult>` with `[ProducesResponseType<bool>(200)]` (the fallback the design named). The file is written
  by nwdes and was not edited; `feature-delta.md` carries the corrected wording.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: one line on `docs/settings/systeminfo.md` (the API documentation link) that each release attaches `openapi.json`; ADR-297 and `ARCHITECTURE.md` carry the rest |
| Screenshots | N/A, because nothing a user sees in the app changed |
| Demo data | N/A, because no data shape was added |
| Website assets | N/A, because no asset hot-linked from `docs/assets/` changed |
| Clients (CLI, MCP) | N/A, because no route or DTO changed, so no command or version bump; the release asset is the source a later Story of the Epic will use |
| Context map, `ARCHITECTURE.md` | ADR-270 N/A, because no concept, context or edge was added (Platform / API surface, no glossary term); `ARCHITECTURE.md` updated: section 10, the CI line of section 15, ADR index row 293 |
| Usage data | N/A, because there is no user action to count; nothing was appended to `UsageDataEventName` |
| Mutation | Backend 92.23 % (gate 80 %), five `API/Swagger` files; frontend N/A, no frontend change; `.github/scripts/*.mjs` N/A, covered by node tests, no Stryker setup |
| Release notes | None, by decision D3 of the maintainer (2026-12-12); looked at again at /release |
