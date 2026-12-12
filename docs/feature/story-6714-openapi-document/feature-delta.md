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
