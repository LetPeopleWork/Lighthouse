# Story #6714: OpenAPI document, exact, committed and checked in CI

Mode: PROPOSE (maintainer away). Every decision below is **Proposed** until the maintainer answers. Jev: not used (`"jev": "unauthorized"`).
Route: spine waves, DISCUSS now. Working size: **M** (about 5 slices of one day each, one nwdes feature).

## Links

- Parent Epic: ADO #6713 "API contract generated from the OpenAPI document" (tag Continuous Improvement).
- Prototype this comes from: `docs/feature/api-shape-evaluation/` (`diverge/recommendation.md`, `prototype/findings.md`,
  `prototype/backend-fix/swagger-settings.SCRATCH.md`, `prototype/scripts/`: `patch-program.py`, `run-and-fetch-doc.sh`,
  `trim-oasdiff.sh`, `validate-live.mjs`, `sizes.sh`).
- Consumer in the plan: `docs/feature/epic-6455-deeper-hierarchies/feature-delta.md`, slice A2 "needs A1, #6714". A2 changes the
  public routes on purpose (`/teams` and `/portfolios` deprecated beside one set of unit routes). #6714 must be on `main` first,
  so that oasdiff reports A2's change instead of nobody seeing it. Preparation runs beside A3 (row DL6).

## DISCUSS scope

Epic #6713 has **no catalogue** (no `[REF]` sections, no Wave Decisions of its own to inherit). So this Story runs its own short
DISCUSS, and the waves continue DESIGN -> DEVOPS -> DELIVER. The Epic's later Stories (generate frontend types, generate client
types) depend on this one and are **not** in scope here.

## The request (exact, from ADO)

> Make the Swashbuckle document exact by configuration: SupportNonNullableReferenceTypes, UseAllOfToExtendReferenceSchemas, a schema
> filter that marks every always-written property as required, JSON-only answers, a response type for Version/hasupdate, date-only
> query parameters described as dates. Commit the document at Lighthouse.Backend/openapi/v1.json as the baseline. CI rebuilds it and
> fails when the committed copy is out of date, and runs oasdiff breaking --fail-on ERR against main's copy. Each release attaches
> openapi.json as an asset. The prototype's backend-fix notes and scripts are the starting point.

## Job and who benefits

When I change an API route or DTO, I want the published OpenAPI document to say exactly what the API answers, and a build that
fails when the contract moves without anyone meaning it, so I can trust the document as the one description of the API.

| Who | What they get (supplied by the request or the prototype) |
|---|---|
| Frontend | A document it can generate types and checks from (Epic's later Stories). Today 3 of 39 checked answers fail the generated checks |
| Lighthouse-Clients CLI / MCP | The same document, attached to each release |
| API users (scripts) | A served swagger that states what is required and what may be null |
| Reviewers | oasdiff names a breaking contract change in the PR; the prototype replay of Bug #6254's reshape failed this check |

Emotion: not supplied. Business motivation beyond the above: open, not inferred.

## Promises (plain words)

| # | Promise | Observation |
|---|---|---|
| P1 | The served document marks every property an answer always writes as `required`, and says `nullable` only where C# allows null | Fetch `/swagger/v1/swagger.json`: a `FeatureDto.estimate` null case validates; a never-null property is not nullable |
| P2 | A nullable reference to another type or enum is expressed so it can be null | `FeatureDto.estimate` and `DeliveryWithLikelihoodDto.sourceUnavailableReason` accept null in the document |
| P3 | Each answer lists `application/json` only (not also `text/plain`, `text/json`) | No operation lists the other two media types |
| P4 | `GET Version/hasupdate` has a declared response type | The operation has a body schema |
| P5 | Date-only query parameters are described as dates, not date-times | Parameters the frontend sends as `yyyy-MM-dd` show `format: date` |
| P6 | The document is committed at `Lighthouse.Backend/openapi/v1.json` | The file exists and equals the freshly built document |
| P7 | CI fails when the committed file differs from the rebuilt one | A PR with a stale file is red, with the message "regenerate and commit" |
| P8 | CI fails when the rebuilt document breaks the contract of `main`'s copy (`oasdiff breaking --fail-on ERR`) | A PR removing a response property is red |
| P9 | Every release has `openapi.json` as an asset | The release page lists it |

Out of scope (suggestions, not promised): string-typed enums to C# enums (`InfoWidgetComparison.direction`, prototype follow-up 2);
`/api/latest/*` in the document (`LatestRouteFilter` keeps it out); validation of request bodies; the weekly regeneration job;
anything in the frontend or the clients.

## Does the change to the served document count as behaviour?

**Recommendation: no response behaviour changes; the served swagger does change, and that is the point.**
- No route, status code, header or response body changes. The "JSON-only answers" setting is the one to watch: if done as a
  `[Produces("application/json")]` or output-formatter change, a client that sent `Accept: text/plain` would now get 406 or JSON.
  Recommend `[Produces]` on the controllers' documented types only if it keeps the wire the same, else a document filter that only
  trims the listed media types (document-only). DESIGN decides; the oracle pins "same bytes, same content type for an `Accept: */*` call".
- The served swagger becomes more exact: `required`, `nullable`, `allOf` appear, the two extra media types go. For an API user who
  generates code from `/swagger`, a type can now be non-optional where it was optional. The prototype's diff counted **1,275 errors
  and 2,604 warnings** between the old and the exact document; that is the one-off cost and becomes the baseline, not a break.
- So the Story is **behaviour-free for answers, not behaviour-free for the document**. Recommend: treat it as an improvement item
  (no release notes by default), and **add one line to the release notes** only if the maintainer wants API-code-generator users warned
  (Open decision D3).

## Sad paths

| Situation | Proposed outcome |
|---|---|
| A PR changes the contract on purpose (Epic 6455 A2 is the first) | The same PR updates `v1.json` (so P7 passes). oasdiff (P8) then fails; the PR carries the label `api-breaking-change`, and the job lets it through when the label is present, naming each break in the job summary. Without the label: red. See D1 |
| oasdiff reports a false positive (e.g. a `required` added to a type only ever written by the server) | The PR label lets it through; the reason goes in the PR description. No ignore file in this Story |
| The additive change (new route, new optional property) | Passes with no label: oasdiff `ERR` level only |
| The document build fails in CI | The job is red with the build log; it never falls back to the committed copy |
| Build is not deterministic (ordering, timestamps) | Two builds in one job must be identical, else red. Slice 3 proves it |
| `main` has no committed copy yet (first PR) | The comparison is skipped once, stated in the log; N/A from the merge onward |
| Document build needs a licence, DB or tracker | It must not. Build needs no server data: slice 3 checks it |

## Baseline re-count (old -> new)

Measured **from `findings.md`** (prototype commit 5c26f30ee), **not re-measured on today's code**: producing the document needs a
backend build and start (not cheap in this session). Slice 3 re-measures and records the new numbers in the commit.

| Number | Prototype value | Today |
|---|---|---|
| Schemas | 285 | to re-measure in slice 3 |
| Schemas with `required` | 21 -> 196 after the filter | to re-measure |
| Properties `nullable` | 630 of 1,180 -> 335 | to re-measure |
| Operations (whole document) | not recorded; 39 checked in scope (38 team metrics GETs + 1 deliveries GET) | to re-measure |
| GETs without a body schema | 6 (login, oauth callback, embed start, backup and log downloads, `Version/hasupdate`); only `hasupdate` is JSON, so only it gets a type | to re-measure |
| Enum schemas | 69, all `type: string` | to re-measure |
| Checked answers passing the generated checks | 36 of 39 -> 39 of 39 | to re-run `validate-live.mjs` once |
| Media types per answer | 3 | to re-measure |

## Slices (at most 5, each <= 1 day, each shippable alone, in order)

Existing skeleton: none to extend (the Epic's first Story). Slice 3 is the walking skeleton of this feature (the thinnest path
from code to a committed, checked document).

| Slice | What someone observes | Shippable alone because |
|---|---|---|
| 1. The served document is exact | P1-P4: the 3 settings, the always-written-is-required filter (decide answer vs request type by use, not by the `Request` name), JSON-only listing, a type for `hasupdate`. An acceptance test builds the document in-process and checks the four promises on named operations | Served swagger only; nothing reads it yet |
| 2. Date-only query parameters say date | P5: the parameters the frontend sends as `yyyy-MM-dd` carry `format: date` | One more document line per parameter; independent of 1 |
| 3. The document is written and committed (walking skeleton) | P6: one command writes the document without starting the full app; two runs are byte-identical; `Lighthouse.Backend/openapi/v1.json` committed; the baseline numbers re-measured | The file is a plain artefact; no CI yet |
| 4. CI refuses a stale or breaking document | P7, P8 and the sad paths: rebuild + diff; oasdiff against `main`'s copy; the label way through | Adds a gate to the existing backend workflow only |
| 5. Each release carries `openapi.json` | P9: the release job attaches the committed file | Release page change; nothing else depends on it |

Order check: 4 needs 3 (a file to compare); 3 needs 1 and 2 (the baseline must be the exact document, else the first PRs fail on the 1,275 one-off errors).
Nothing is added beyond the request's six configuration points, the commit, the CI checks and the asset.

## DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | **N/A, because** no action, page or data is added; the document is already public (`/swagger`) and carries no permission. The build uses no permission. (If the swagger endpoint's own gating exists, it is untouched.) |
| Lighthouse-Clients CLI / MCP | **No API route or DTO changes, so no client command and no version bump.** The clients gain a source for later Stories (the release asset, slice 5); consuming it is the Epic's later Story. Stated, not silent |
| Website marketing surface | **N/A, because** an internal contract gate is not a capability users choose; no asset hot-linked from `docs/assets/` changes. A docs line "the API document is attached to each release" belongs in the API docs at finalize, to be decided with D3 |
| Context map (ADR-270, ADR-271) | Context: **Platform / API surface**. New glossary terms: **none** (API document, baseline and breaking change are tool terms, not domain terms). Domain events: none published or reacted to. UI surface: **none shown to a user**. ADR-270 and `ARCHITECTURE.md` section 4: no concept, context or edge added; the finalize step records "no change" |
| Terminology (configurable terms) | N/A, because no user-facing text; the CI message says "contract", not Epic/Story |
| Sketch (UI) | N/A, because nothing a user sees changes |
| Usage-data event (asked at DEVOPS) | Proposed N/A, because behaviour-free and there is no user action to count; confirmed at DEVOPS |
| Loading / failure look (DESIGN) | N/A, because no screen fetches data |
| Improvement backlog check | Epic #6713 is itself the improvement stream; `/continuous-improvement before 6714` is the 2026-12-11 check in the Epic 6455 delta (row "#6714 ... Before A2"). No other open item touches `Program.cs`'s Swagger block |

## Improvement checklist (tick through DELIVER)

- [ ] Behaviour-free: routes, status codes, response bodies and headers unchanged; existing API and response tests green unmodified (the served document is the one declared change)
- [ ] Ratchet in the same change: the CI check is the ratchet; it is added in slice 4 and never loosened
- [ ] Moves separate from edits: no move planned; any file move is its own `refactor(...)` commit
- [ ] Re-count before designing: baseline table above re-measured on today's code (slice 3)
- [ ] Mutation last, on frozen code: Stryker on the filter and the document-writing code, >= 80 %; `/mutation-testing`
- [ ] Architecture docs in the same change: `ARCHITECTURE.md`, and a short ADR or section on the contract gate and the way a break is let through
- [ ] Proof of payoff: the prototype's Bug #6254 reshape replayed against the committed baseline fails the oasdiff job
- [ ] No release notes by default (see D3)
- [ ] Quality gates: `dotnet build` zero warnings, filtered `dotnet test`; no frontend change expected
- [ ] DEVOPS usage-data question answered; DISCUSS checklist above carried to evolution record

## Open decisions (owner: maintainer; status Proposed)

| # | Decision | Options | Recommendation |
|---|---|---|---|
| D1 | How a deliberate contract break is let through | (a) PR label `api-breaking-change` makes the oasdiff job pass and print the breaks. (b) The committed file changes in the same PR and a `breaking-allowed` line in the PR body. (c) An oasdiff ignore file in the repo | **(a)**: visible on the PR, no file to rot, easy to see in review. The committed file must change in the same PR in every case (P7) |
| D2 | What "main's copy" is compared with when a PR sits on an old base | (a) `origin/main` head at job time. (b) the merge base | **(a)**: simplest; a later main change that conflicts shows as red and is rebased |
| D3 | Does the exact document count as a user-visible change needing a release-notes line | (a) No, improvement item, no notes. (b) One neutral line: "the API document now marks required and nullable properties exactly" | **(a)** now; revisit at release. Needs a maintainer yes because CLAUDE.md says release notes are positioning copy and written at /release |
| D4 | JSON-only answers: how | (a) `[Produces("application/json")]` on controllers. (b) remove the text formatters from MVC output. (c) a document filter that only hides the two media types | **(c) if the wire must stay identical, else (a)**; DESIGN picks after a test shows what `Accept: text/plain` does today |
| D5 | Answer-vs-request types in the required filter | (a) the prototype's `...Request` name rule. (b) decide by use in an operation (a type that is only a request body is left alone) | **(b)**; the prototype itself calls (a) a shortcut |

Only D1, D3 and D4 change observable behaviour of the process; D2 and D5 can be settled by DESIGN if the maintainer prefers.

## Wave: DISCUSS / [REF] Maintainer decisions (2026-12-12)

| # | Decision |
|---|---|
| D1 | **There are no pull requests here: work is pushed straight to `main`.** So nothing in the sad paths above that names a PR or a label applies. A push that breaks the contract of the previous `main` copy turns the oasdiff check red **unless one of the pushed commits carries the trailer `API-Breaking-Change: <why>`**; the job then passes and names each break in its summary. The committed `v1.json` changes in the same push in every case. The same two checks (stale copy, breaking change) also run locally before a push, so a red CI is the exception (DESIGN decides where: the build, a test, or the push command). Taken by the host on the maintainer's "we don't work with PRs"; the maintainer may change the marker. |
| D2 | Left to DESIGN: compare with the `main` copy before the push (the previous commit's `v1.json`). |
| D3 | **No release-notes line now**; looked at again at /release. |
| D4 | **A document filter hides the two extra media types**; what the server sends stays exactly the same. |
| D5 | Left to DESIGN. |

## Wave: DESIGN / [REF] Architecture and slices (2026-12-12, PROPOSE; maintainer away)

Paradigm: **object-oriented** (settled by the repo; ports-and-adapters). Jev: not used (refused by config). code-fact: not used (maintainer rule); reuse facts below come from ctx_search/ctx_read and are lexical, not call-graph proof.
Nothing was built or run (no .NET in this session). Every claim marked "designed" is DESIGNED_NOT_BUILT, never observed.

### Shape: before -> after

```
BEFORE                                          AFTER
Program.cs                                      Program.cs  (one line: ApiDocumentConfiguration.Configure*)
  AddJsonOptions(...)  \ inline                 API/Swagger/ApiDocumentConfiguration.cs   <- the one owner
  AddSwaggerGen(c => LatestRouteFilter)         API/Swagger/LatestRouteFilter.cs          (unchanged)
                                                API/Swagger/AlwaysWrittenIsRequiredFilter.cs   IDocumentFilter
 /swagger/v1/swagger.json (served, inexact)     API/Swagger/JsonOnlyAnswersFilter.cs           IDocumentFilter
 no committed copy, no check                    API/Swagger/DateOnlyQueryParameterFilter.cs    IOperationFilter
                                                API/Swagger/DocumentOrderFilter.cs             IDocumentFilter (stable order)
                                                Lighthouse.Backend/openapi/v1.json        committed baseline (LF)
                                                Tests: OpenApiDocumentTest (in-process, no host)
                                                .github/scripts/openapi-contract.mjs (+ .test.mjs)
                                                ci_backend.yml step "Contract"; .githooks/pre-push step; ci_release.yml asset

 code --Swashbuckle--> served doc            code --ServiceCollection(Controllers+SwaggerGen, same Configure)--> doc
                                                  |-> test: equals committed v1.json (stale = red in dotnet test / Test-Fast)
                                                  `-> push: v1.json(before-SHA) vs v1.json(HEAD) --oasdiff--> red unless trailer
```

### Cross-slice decisions (all Proposed; engineering choices taken by the architect)

| # | Decision | Reason / evidence |
|---|---|---|
| A1 | **One owner `ApiDocumentConfiguration`** holds both the MVC JSON options (enum-as-string, UtcDateTimeConverter; they change the schema) and the `SwaggerGenOptions` set-up. `Program.cs` calls it; the test host builds the same. EXTEND (Program.cs currently owns both inline, lines 307-318). CREATE_NEW for the class: no existing owner; `LatestRouteFilter` is a filter, not a configuration owner. | Without one owner the committed file could describe a different set-up than the served one (semantic duplicate). |
| A2 | **Producing the document: in-process, no host.** A test builds `ServiceCollection` with `AddControllers().AddApplicationPart(<backend assembly>)`, `AddEndpointsApiExplorer`, `AddSwaggerGen(ApiDocumentConfiguration...)`, then `ISwaggerProvider.GetSwagger("v1")`. Controllers are described, never constructed, so no DB, licence or tracker is needed. Rejected: Swashbuckle CLI (`swagger tofile`) runs the real Program start-up (DB, key ring, licence) and adds a tool restore; running the app (prototype `run-and-fetch-doc.sh`) is slow and flaky. The one minimal-API endpoint (`/.well-known/security.txt`) is not an API route and stays out of the document (the served one does not list it either: to be confirmed by the fidelity check in slice 3). | CLAUDE.md fast lane: no web host in new tests. The test carries no `Integration` category, so `Test-Fast.ps1` and plain `dotnet test` both run it. |
| A3 | **Serialisation**: `OpenApiSpecVersion.OpenApi3_0`, indented JSON, UTF-8 without BOM, LF, one final newline. `.gitattributes` gets `Lighthouse.Backend/openapi/*.json text eol=lf` (a CRLF worktree would break the byte compare; known trap). | Byte equality is the staleness test. |
| A4 | **Determinism by construction**: `DocumentOrderFilter` sorts paths, operations' parameters/tags, component schemas and the properties of every component schema by ordinal order, so neither reflection order nor DTO declaration order can change bytes across OS or runtime. A test asserts the ordinal key order of those collections; a second test builds twice and asserts identical text (same-process guard). | Reflection order is not guaranteed; first principle: remove the failure instead of detecting it. |
| A5 | **Local pre-push check, stale copy**: the staleness test itself. `dotnet test`/`Test-Fast.ps1` runs it, so no extra command. Regeneration: `LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test ... --filter OpenApiDocumentTest` rewrites the file (ignored when `CI=true`). The failure text states WHAT (committed v1.json differs from the code), WHY, HOW (the exact command). | GDP-3/4. The fast loop already runs it before the maintainer pushes. |
| A6 | **Local pre-push check, breaking change**: `.githooks/pre-push` (already installed by `Scripts/setup-git-hooks.sh`) calls the same node script as CI, with `remote_sha..local_sha` from its stdin. Runs only when the pushed range touches `v1.json`. If `oasdiff` is not installed it says so loudly and lets the push go (CI is the backstop); it runs **before** the existing early `exit 0` when the sonar CLI is missing. | Same script = same verdict locally and in CI. |
| A7 | **The contract script** `.github/scripts/openapi-contract.mjs --before <sha> --head <sha>` (node, beside the existing tested scripts; `node --test .github/scripts/*.test.mjs` already runs in CI): reads `v1.json` at `<before>` from git (no network), writes it to a temp file, runs `oasdiff breaking <old> <new> --fail-on ERR`, and reads trailers with `git log <before>..<head> --format='%(trailers:key=API-Breaking-Change,valueonly,unfold)'`. Non-empty trailer: pass and print each break plus the reason. Self-explaining failure: WHAT breaks (oasdiff lines), WHY red, HOW (fix the change, or add the trailer `API-Breaking-Change: <why>` to a pushed commit). Cases: before file absent (first push) -> skip, stated in the log; before-SHA all zeros (new branch) or not fetchable -> use `origin/main`; oasdiff missing in CI -> red, never skipped; trailer with empty value -> not accepted. | D1 + D2. |
| A8 | **CI (maintainer decision)**: the contract check does not run in `ci_backend.yml`. A new reusable `.github/workflows/ci_checks.yml`, called from `ci.yml` with `needs: changes` only (parallel to Verify Backend and Verify Frontend), holds three jobs: API contract (backend changed; checkout fetch-depth 0, setup-node from `.nvmrc`, pinned oasdiff 1.43.0 with sha256 check, then `node .github/scripts/openapi-contract.mjs --before ... --head ...`), Frontend audit (frontend changed, on main) and Backend audit (backend changed, on main), the last two moved from `ci_sonar_gates.yml`, which keeps only the Sonar waits. Every `ci.yml` job that needs `sonar-gates` before packaging or releasing also needs the checks job, with the `always() && !cancelled() && !contains(needs.*.result, 'failure')` pattern. The stale check needs no step. Payoff proof, real oasdiff 1.43.0: removing `FeatureDto.blockedSince` exits 1 with `response-required-property-removed`; identical documents exit 0. | Parallel start, no waiting behind Sonar. |
| A9 | **oasdiff install**: pinned release tarball (`oasdiff_<version>_linux_amd64.tar.gz`) from the GitHub release, `curl --fail --retry 3`, sha256 compared with a value kept in the workflow, version in one `env` variable. Exact version and checksum are looked up and written at DELIVER (not verifiable from this session; use the newest stable release then). Rejected: `go install` (compile time), unpinned `latest` (silent rule changes), a marketplace action (needs a new pin line in `action-pins` rules and trusts a third party). | Pinned, checksummed, fails loudly. |
| A10 | **Release asset**: `ci_release.yml` already checks out the release commit. Add a step `cp Lighthouse.Backend/openapi/v1.json openapi.json` and append `openapi.json` to the `ncipollo/release-action` `artifacts` list (same style as the other copies). The file at that commit was proven fresh by CI. | P9. |
| A11 | **Commit split** (each slice): (1) a `refactor(api)` commit that only moves the inline set-up into `ApiDocumentConfiguration` with identical behaviour (existing tests green, no document change), then (2) the `feat`/`fix` commit that edits it. Program.cs is touched once, in the move. | Moves separate from edits. |
| A12 | Architectural test: **N/A, because** no dependency or ownership law becomes reachable: the single owner is enforced by the compiler (Program.cs calls it) and the fidelity check in slice 3. Contract test: **N/A in the sense of Pact**; the producer (code) and consumer (frontend generator, later Stories) are in one repo and one commit; the committed file plus oasdiff is itself the contract check. |
| A13 | Formal checkers: **No model for the document**: no shared mutable state, no protocol, no concurrency or crash window; it is a pure function code -> text. The laws (determinism, staleness equality, filter effect) are checked by the tests in the slice table, not by Quint/TLA+/Agda. No checker was run or probed; nothing claimed `PASS` beyond DESIGN reading. Liveness: N/A, no eventual-progress claim. |

### D2 and D5 answered (and D1/D4 detail)

| # | Answer |
|---|---|
| D2 | Compare with the **previous tip of the same push** (`github.event.before` in CI; `remote_sha` in the hook), per the maintainer's D2. On a force-push or an unfetchable before-SHA, fall back to `origin/main`, stated in the log. |
| D5 | **(b), by use, decided on CLR types.** `AlwaysWrittenIsRequiredFilter` is an `IDocumentFilter`. `DocumentFilterContext.ApiDescriptions` gives each operation's response CLR types (`SupportedResponseTypes`). The filter walks those types transitively (property types, element types of arrays and generics, dictionary values), looks each up with `SchemaRepository.TryLookupByType`, and marks every property without `[JsonIgnore]` required (JSON name from `[JsonPropertyName]` else camelCase, as the prototype did). A type reachable only from request bodies is never visited, so no `Request` name rule. A DTO used in both directions counts as an answer type (it is written whenever answered). Rejected: schema filter (cannot see use), name rule (a designation, GDP-8). |
| D4 | **`JsonOnlyAnswersFilter` (document filter) removes `text/plain` and `text/json` from every response `content`.** Wire untouched: no `[Produces]`, no formatter change. Request-body media types stay as they are. |
| P2 | `SupportNonNullableReferenceTypes` + `UseAllOfToExtendReferenceSchemas` in `ApiDocumentConfiguration`. |
| P4 | `VersionController.IsUpdateAvailable` keeps `Task<ActionResult>` and gains `[ProducesResponseType<bool>(StatusCodes.Status200OK)]` (same `Ok(bool)` body and wire). As built: this is the fallback this row named, not `ActionResult<bool>`. |
| P5 | `DateOnlyQueryParameterFilter` (operation filter): a query parameter of CLR type `DateTime`/`DateTime?` whose name ends in `Date` (`startDate`, `endDate`, `asOfDate`, case-sensitive) or is exactly `date` (both `blockedItemsAtDate` operations, read as a day only) gets `format: date`. Not `DateOnly` in C#: that would change binding (a client sending a full timestamp would now get 400). The pin test lists every `DateTime` query parameter in the document with its expected format; a new `DateTime` parameter not ending in `Date` shows as `date-time` and the table makes that visible. Frontend sends `yyyy-MM-dd` (prototype findings, "Dates"); 88 `DateTime` parameter matches in `API/` were found lexically. |

### Slices (kept at 5; each <= 1 day, shippable alone)

All acceptance tests go through the public port named: the document the application's Swagger set-up produces (`ISwaggerProvider`, the same call `/swagger/v1/swagger.json` makes), written by one NUnit fixture `OpenApiDocumentTest` in `Lighthouse.Backend.Tests/API/Swagger/`. No host starts (fast lane).

| Slice | Changes (file -> change) | Test that pins it, and how it fails | Verification command |
|---|---|---|---|
| **1. The served document is exact** (P1-P4) | Move (commit 1): `Program.cs` JSON options + `AddSwaggerGen` -> `ApiDocumentConfiguration.cs`. Edit (commit 2): `SupportNonNullableReferenceTypes`, `UseAllOfToExtendReferenceSchemas`, `AlwaysWrittenIsRequiredFilter.cs`, `JsonOnlyAnswersFilter.cs`, `VersionController.cs` (`[ProducesResponseType<bool>(200)]`, return type stays `Task<ActionResult>`) | Test builds the document and asserts on **named** operations/schemas: `FeatureDto` has `required` containing every non-ignored property; `FeatureDto.estimate` and `DeliveryWithLikelihoodDto.sourceUnavailableReason` accept null (an `allOf` + `nullable`, validated by an independent walk of the schema, not a string match); a never-null property such as `FeatureDto.name` is not nullable; no response lists `text/plain` or `text/json`; `GET /api/Version/hasupdate` has a body schema; the request-only `CreateApiKeyRequest` (only the `[FromBody]` of `ApiKeyController.CreateApiKey`) has no `required` entry, so `Name`, `Description` and `Scope` stay optional. Wire guard (D4), in-process with no host: build the MVC options from the same `ApiDocumentConfiguration` JSON set-up and run output formatter selection for the answer types of `GET Version/hasupdate` and one DTO answer; the output formatter list equals the framework default plus the application JSON options, `Accept: */*` selects `application/json`, and `Accept: text/plain` selects the literal value recorded from the unmodified code (the behaviour-preserving move commit). Falsifier: remove any one configuration line or filter, the matching assertion fails; a use-blind rule marking `CreateApiKeyRequest` required fails the request-only case; adding `[Produces]`, removing a text formatter or changing the formatter list fails the wire guard. Existing API/controller tests also stay green unmodified | `dotnet test --filter "FullyQualifiedName~OpenApiDocumentTest"` after `dotnet build` |
| **2. Date-only parameters say date** (P5) | `DateOnlyQueryParameterFilter.cs`, one registration line in `ApiDocumentConfiguration` | Table test over **all** operations: every `DateTime` query parameter whose name ends in `Date` or is exactly `date` has `format: date`; every other `DateTime` parameter keeps `date-time`; named cases: `GET .../metrics/throughput` and both `blockedItemsAtDate` operations. Falsifier: drop the filter, the named case fails | same filter |
| **3. The document is written and committed** (P6; walking skeleton) | `ApiDocumentWriter` (in the test project; production code stays free of a file-writing path), `DocumentOrderFilter.cs`, `Lighthouse.Backend/openapi/v1.json`, `.gitattributes` line, short note in `ARCHITECTURE.md` and a one-page ADR "API contract gate" (see Docs below). Re-measure the baseline table and record it in the commit body; run the prototype `validate-live.mjs` once against a started instance to confirm 39/39 and that the served document equals the in-process one (the fidelity check; one-off, not a CI step) | `OpenApiDocumentTest.CommittedDocumentIsCurrent`: generated text equals `v1.json` byte for byte; failing message says "regenerate: `LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test ...`". An ordinal-order assertion over paths, parameters, tags, component schemas and every schema's properties (the order guard), and `BuildingTwiceGivesTheSameText` (same-process determinism guard only). Falsifier: add a property to any DTO without regenerating, the first test fails; remove the ordering filter or leave properties in declaration order, the ordinal-order test fails | `dotnet test --filter "FullyQualifiedName~OpenApiDocumentTest"`; `Test-Fast.ps1` |
| **4. A breaking or stale push is refused** (P7, P8, D1) | `.github/scripts/openapi-contract.mjs`, its `.test.mjs`, `ci_checks.yml` (new, three jobs), `ci.yml`, `ci_backend.yml` (no contract step), `ci_sonar_gates.yml` (no audits) (A8), `.githooks/pre-push` (A6), the section in `docs/ci-learnings.md` only if something is learned that no tool enforces | Node tests build a temp git repo: (a) before has a response property, head removes it, oasdiff stub reports ERR -> exit 1 and message names WHAT/WHY/HOW; (b) same plus a commit with `API-Breaking-Change: why` -> exit 0 and the break is printed; (c) trailer with empty value -> still red; (d) before has no `v1.json` -> skip stated; (e) zero before-SHA -> falls back to `origin/main`; (f) additive change -> exit 0. oasdiff is injected (classifying a break is oasdiff's job). Structure cases in the same oracle file: `ci_checks.yml` is called with `needs: changes` only and runs the script and the two audits; `ci_backend.yml` has no contract step; `ci_sonar_gates.yml` has no audits; every job needing `sonar-gates` for packaging or releasing also needs the checks job. Stale check is slice 3's test, already in `dotnet test`, so P7 in CI needs no step. Proof of payoff, once by hand, recorded: replay the Bug #6254 reshape from the prototype against the committed baseline and see the real oasdiff exit 1 | `node --test .github/scripts/openapi-contract.test.mjs`; the CI step itself on the first push |
| **5. Each release carries `openapi.json`** (P9) | `ci_release.yml`: copy step + `artifacts` entry (A10) | `.github/scripts/release-assets.test.mjs` (same style as `toolchain-pins.test.mjs`): the artifacts list names `openapi.json` and the copy source file exists in the repo. Falsifier: delete either, the test fails. The release page itself is **not observable before the next release: INDETERMINATE** until then | `node --test .github/scripts/*.test.mjs` |

Property tests (`nw-property-based-testing`): not needed. Finite domains (a fixed set of operations) use tables/named cases; the two laws over the whole document (determinism, staleness) are single deterministic examples. No broad generated domain exists, so no generator or shrinking is designed. Test budget: each test builds the document once per fixture (shared read-only world, built once; budgeted to the fixture's `OneTimeSetUp`, estimated well under the 5 s per-test default; measure at DELIVER with the nine-run rule). Share of the default suite: negligible, to be measured. No derogation requested.

Docs in the same change (slice 3, plus slice 4 for the hook/CI part): `ARCHITECTURE.md` and a short ADR on the gate and the marker (trailer, no PR). ADR-270 and context map: no change (Platform / API surface, no concept added). User-facing docs: one line in the API docs that the document is attached to each release is deferred to finalize, with D3 (no release notes).

### Impact closure (responsibility -> disposition)

| Locator | Kind | Decision | Reason |
|---|---|---|---|
| `Lighthouse.Backend/Lighthouse.Backend/Program.cs` (JSON options, AddSwaggerGen) | implementation | CHANGED | Moved into `ApiDocumentConfiguration`; shared-path rule forces the full integration run on that push (CI cost, see risks) |
| `API/Swagger/ApiDocumentConfiguration.cs` + 4 filters | implementation | CREATE_NEW | No candidate owns it: `LatestRouteFilter` is one filter |
| `API/Swagger/LatestRouteFilter.cs` | implementation | UNCHANGED_COMPATIBLE | Registered by the new owner |
| `API/VersionController.cs` | implementation | CHANGED | Return type only |
| `Lighthouse.Backend/openapi/v1.json`, `.gitattributes` | artefact | CHANGED (new) | The baseline |
| `Lighthouse.Backend.Tests/API/Swagger/OpenApiDocumentTest.cs` | test | CHANGED (new) | Acceptance oracle for slices 1-3 |
| Existing API/controller tests | tests | UNCHANGED_COMPATIBLE | No wire change; must stay green unmodified |
| `.github/workflows/ci_backend.yml`, `ci_release.yml` | CI | CHANGED | Steps added; no job, no input added |
| `.github/workflows/ci.yml` paths filter | CI | UNCHANGED_COMPATIBLE | `Lighthouse.Backend/**` and `.github/scripts/**` already trigger |
| `.githooks/pre-push` | hook | CHANGED | New step before the sonar early exit |
| `Lighthouse.Backend.csproj` (Swashbuckle 11.0.1) | build metadata | UNCHANGED_COMPATIBLE | No package added; Swashbuckle options used exist in 11 (prototype ran them on this version); `Microsoft.OpenApi` serialisation comes transitively |
| Frontend, Lighthouse-Clients, website | consumers | UNCHANGED_COMPATIBLE | Not consuming the document yet (Epic's later Stories); served swagger changes by design (D3 recorded) |
| Agreement analysis: the committed document is the shared contract. Producers: backend code (writes it), consumers: oasdiff job, later frontend generator and clients (Epic #6713), release asset. All `UnchangedCompatible` today; the later consumers are not in this Story. |

Prefactoring (per touched file): `Program.cs` holds several top-level types? Not assessed by reading all 1,654 lines; it holds `Program` (and possibly helper records). Decision: **not-applicable for layout**, because this slice moves two blocks out, adds no type, and a layout move of a 1,654-line file is outside it (a separate improvement item if the maintainer wants it). The slice-1 move commit is itself the declared preserving move: oracle = existing API tests green before and after, unchanged.
Test substrate: NUnit 4.6 `Lighthouse.Backend.Tests`, already references the backend project; `dotnet build` then `dotnet test --no-build --filter ...` (runs under the 120 s rule: use the background-job routine). Node 24 `--test` for scripts. Nothing to install for tests; oasdiff only in CI (and optionally locally).

### Risks

| Risk | Handling |
|---|---|
| The in-process document differs from the served one (a convention or option set only in the running app) | One-off fidelity check in slice 3 (served `swagger.json` vs the committed file); the one shared `Configure` owner removes the main cause. If they differ the slice stops and returns to DESIGN |
| First committed file is large (the prototype's was big; 285 schemas) and diffs are noisy | Stable ordering (A4); that is the baseline, reviewed once |
| `Program.cs` edit forces the full backend integration run on that push | Single touch, in the move commit; accept the one-time cost |
| Request/response sharing: a shared DTO marked required makes oasdiff flag later request changes | By-use rule (D5); a false positive is let through with the trailer, reason recorded |
| oasdiff version change alters rules | Pinned version and checksum, bumped on purpose |
| False "stale" on a different OS | LF + `.gitattributes` + ordering filter + a test that builds twice |
| Solo trunk: a trailer typo makes the push red after the fact | The hook runs the same script before the push |

## Open decisions (DESIGN; owner: maintainer, status Proposed)

| # | What changes for a user or API user | Recommendation |
|---|---|---|
| D6 | Whether `Version/hasupdate`'s typed answer is `bool` only, and the served swagger now says so for generated code (visible to API code-generator users). Same for `format: date` on date parameters: a generated client now sends a plain date. Both are document-only | Accept; covered by D3 (no release-notes line now) |
| D7 | The trailer name `API-Breaking-Change` is the marker the maintainer chose; an alternative the maintainer may prefer is a path-based allow (`docs/…` file). Not needed | Keep the trailer |

## Wave: DEVOPS / [REF] Platform and usage data (2026-12-12, PROPOSE)

| Question | Answer |
|---|---|
| Platform risk | Low. CI time: the staleness and determinism tests add a few seconds to "Test Backend" (one document build); the contract step adds about a 10 MB tarball download (about 10-20 s) plus a sub-second diff on pushes whose job already runs. The one network fetch is the oasdiff tarball (pinned URL, `curl --retry 3`, sha256 checked): a flaky download turns the step red with a clear message, never a silent skip. The previous copy of the document comes from git history (`fetch-depth: 0` already set), not from the network. Release job: one `cp` and one more asset name. No new secret, runner, job or permission. |
| Rollback | Remove the CI step and the hook step; the committed file and tests are harmless. A wrong baseline is regenerated with the documented command. |
| Pushes that skip CI | A docs-only push starts no run (known); the hook is the local backstop, and a push touching `Lighthouse.Backend/**` always runs the backend job. |
| Usage-data event | **N/A, because** the Story is behaviour-free for users: no feature, screen or user action is added, so there is nothing a name-only event could count. Nothing is appended to `UsageDataEventName`, and `docs/settings/usagedata.md` is unchanged. |
| KPI to signal | Outcome: no contract change reaches `main` unseen. Signal: the oasdiff step's job summary lists every break let through by a trailer; the count of red `Contract` steps is readable from the Actions run list. No alert or runbook added (solo maintainer; the red job is the alert). |

## Wave: DESIGN / [REF] Maintainer review (2026-12-12)

- Slices 1 to 5 approved as listed, delivered in that order after Epic 6455's A2 is pushed.
- D6 accepted: the document says `hasupdate` returns a bool and date-only parameters are dates; no release notes now (D3).
- D7: the `API-Breaking-Change: <why>` commit trailer stays the marker.

## Wave: DELIVER / [REF] Rigor (2026-12-12)

Standard for all five slices (maintainer): sonnet crafts and designs the oracles, haiku reviews and examines. Push per slice, after the Epic 6455 A2 push.
