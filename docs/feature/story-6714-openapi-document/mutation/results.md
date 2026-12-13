# Mutation testing — Story 6714 (OpenAPI document: exact, committed and checked in CI)

Run 2026-12-13 against the lane branch @ `7c9b00eab` (plus the kill-round tests). Gate is 80 % kill rate on each stack touched.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET) | 68.93 % | 103 | 69 | 32 | 2 | 5 m 10 s |
| Backend, after the kill round (Stryker.NET) | **92.23 %** | 103 | 93 | 8 | 2 | 3 m 18 s |
| Frontend | N/A | | | | | |

Config: `stryker.6714.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` with `perTest` coverage.
`test-case-filter` lists test classes only (no host, no container): `OpenApiExactDocumentTest`, `OpenApiDateParameterTest`,
`OpenApiCommittedDocumentTest`, and after the kill round `DocumentOrderFilterTest` and `DateOnlyQueryParameterFilterTest`.
The config check printed `OK` before each run. "Will be tested" was 103 mutants, matching the five files.

## Backend

Both runs mutated the same five files with the same 103 mutants; the kill round only added tests.

| file | tested | survived (first run) | survived (after kill round) |
| --- | --- | --- | --- |
| DocumentOrderFilter.cs | 50 | 24 | 4 |
| DateOnlyQueryParameterFilter.cs | 16 | 4 | 0 |
| AlwaysWrittenIsRequiredFilter.cs | 19 | 3 | 3 |
| ApiDocumentConfiguration.cs | 12 | 1 | 1 |
| JsonOnlyAnswersFilter.cs | 6 | 0 | 0 |

### Closed by this pass

Two new unit-test classes call the filters directly on hand-built documents, because the real document is already
in order and every property is already present, so the document tests could not see a filter step that did nothing:

- `DocumentOrderFilterTest`: paths, schemas and tags come out ordinal; properties are sorted in schemas reached through
  items, additionalProperties, allOf, oneOf, anyOf and through a property; required names are sorted; parameters at path and
  operation level are sorted by place then name together with their schemas; request and answer body schemas are sorted;
  a single parameter stays; a document with a bare path item is accepted; a self-referencing schema is visited once.
- `DateOnlyQueryParameterFilterTest`: a date-named DateTime query parameter (also nullable) gets format `date`; a
  query parameter not named like a day, a date-named parameter outside the query, and a date-named non-DateTime parameter
  keep their type; an operation without parameters is accepted.

### Accepted survivors

| file:line | mutation | reason |
| --- | --- | --- |
| DocumentOrderFilter.cs:38 | `AsEnumerable()` to `Reverse()` over operations | Equivalent: the loop only sorts the schemas it reaches, so the iteration order shows nowhere. |
| DocumentOrderFilter.cs:43 | `AsEnumerable()` to `Reverse()` over responses | Equivalent, same reason. |
| DocumentOrderFilter.cs:43 | remove `?? []` on `operation.Responses` | Swashbuckle always creates `Responses` for an operation; a null is unreachable through the real document. |
| DocumentOrderFilter.cs:107 | `Count > 1` to `Count >= 1` | Equivalent: sorting a single parameter leaves it in place. |
| AlwaysWrittenIsRequiredFilter.cs:44 | `&&` to `\|\|` in the property filter | Needs a response type with an indexer or a write-only property; none exists, and the filter would need a hand-built `SchemaFilterContext` to show it. Not worth a test of its own. |
| AlwaysWrittenIsRequiredFilter.cs:65 | condition forced true on `IsGenericType` | Equivalent: `GetGenericArguments()` of a non-generic type is already empty. |
| AlwaysWrittenIsRequiredFilter.cs:83 | `??=` to `=` on `schema.Required` | Swashbuckle leaves `Required` null on an object schema with no `[Required]` property; in the real document the replaced set is empty, so nothing shows. |
| ApiDocumentConfiguration.cs:15 | remove `AddEndpointsApiExplorer()` | The document lists only controller actions, which controllers' own API description already provides; the call matters for minimal APIs the application does not have. |

### Not mutated

- `API/VersionController.cs`: the Story changed one line (a type on the `hasupdate` answer). A whole-file mutation of the controller
  would bury that line under untouched code, and Stryker.NET cannot scope to a line range. The line is pinned by
  `OpenApiExactDocumentTest` (the `hasupdate` answer type) and every mutant of the other lines would be scored for a change this Story did not make.
- `API/Swagger/LatestRouteFilter.cs`: not changed by the Story.
- `Program.cs` (13 changed lines): Stryker.NET ignores it in practice (774 mutants ignored or compile errors, none tested), and the
  move of the set-up into `ApiDocumentConfiguration` is covered by the same document tests.
- The `.github/scripts/*.mjs` check scripts: covered by node tests and not part of a Stryker setup.

## Frontend

N/A: the Story changed no file under `Lighthouse.Frontend/`.
