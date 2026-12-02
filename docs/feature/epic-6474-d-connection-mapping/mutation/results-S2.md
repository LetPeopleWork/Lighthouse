# Mutation testing — Epic 6474 feature D, slice S2 (Copy mapping from…)

Run 2026-12-02 against `main` @ `e975fc70c`. Gate is 80 % on each stack. One kill round, tests only, no production edit; the approved
oracle files (`ConnectionMappingEditTest.cs`, `ConnectionMappingWireContractTest.cs`, `ConnectionMappingTab.test.tsx`, `CopyMappingTest.cs`,
`ConnectionMappingCopyWireContractTest.cs`, `CopyMappingDialog.test.tsx`) are unchanged.

| stack | run | score | killed | survived | no coverage | timeout |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first run | 90.32 % | 140 | 8 | 7 | 0 |
| Backend (Stryker.NET) | **kill round** | **96.13 %** | 149 | 1 | 5 | 0 |
| Frontend (StrykerJS) | first run | 81.32 % | 222 | 39 | 12 | 0 |
| Frontend (StrykerJS) | **kill round** | **84.62 %** | 231 | 39 | 3 | 0 |

Wall clock: backend about 8 and 8 minutes, frontend 5 min 9 s (first run) and 18 s (incremental, only the changed test re-run).

## Backend

Config `stryker.6474d.S2.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` with `perTest` coverage. Mutated as whole files
(Stryker.NET ignores line ranges): `ConnectionMappingsController.cs`, `MappingRefusals.cs`, `ConnectionMappingAdministrationService.cs`,
`CopyRefusal.cs`, `ReadMapping.cs`, `UnitNarrowing.cs`, `ConnectionMapping.cs`. Tests: S1's filter plus
`Contracts.ConnectionMappingCopyWireContractTest`; the slow acceptance suites (`API.Integration`, `Architecture`, `Integration.Containers`,
`IntegrationTest`) stay out, the port-level `Acceptance.OneStructure` scenarios (including `CopyMappingTest`) are in.

Per file after the kill round (killed / survived / no coverage): controller 23 / 1 / 4, `MappingRefusals.cs` 20 / 0 / 0, service 66 / 0 / 1,
`UnitNarrowing.cs` 1 / 0 / 0, `ConnectionMapping.cs` 39 / 0 / 0. The service, `ConnectionMapping.cs` and the controller also have ignored and compile-error mutants, not counted.

### Closed (in `ConnectionMappingsControllerTest`, new tests)

| mutant | killed by |
| --- | --- |
| `MappingRefusals.cs:81, 88, 95` titles of the same-connection, different-kind and already-the-same refusals | `A_refused_copy_says_why_and_what_to_do` (one row per outcome: status, code, title, detail) |
| controller `:84` `?? []` dropped, `:86` empty text defaults | `A_copy_request_without_a_source_or_versions_or_units_hands_the_copy_zero_empty_text_and_no_units` |
| controller `:87` conditional false, `:96` both branches | `A_copy_whose_target_connection_is_missing_is_refused_naming_the_target`, `…source_connection_is_missing_is_refused_naming_the_source` |

### Accepted survivors and no coverage

| location | verdict |
| --- | --- |
| controller `:29, 43, 76, 113`, service `:84` (no coverage) | message of the `_ =>` throw; the outcome hierarchies are closed, so the arm never runs |
| controller `:89` level `string.Empty` to other text | equivalent: a copy never answers `LevelNotFound`, so the level argument of `Answer` is never read |

## Frontend

Config `stryker.6474d.S2.frontend.json` with `vitest.stryker.mutation.S2.ts` (S1's include list plus `CopyMappingDialog.test.tsx`), run from
`Lighthouse.Frontend/` as `pnpm exec stryker run ../docs/feature/epic-6474-d-connection-mapping/mutation/stryker.6474d.S2.frontend.json --incremental`.
Mutated: `CopyMappingDialog.tsx`, `ConnectionMappingTab.tsx`, `ConnectionMappingLevels.tsx`, `useLevelWords.ts`, `ConnectionMappingService.ts`, whole files
(not only S2's lines, so S1's accepted style survivors recur).

Per file after the kill round: `ConnectionMappingService.ts` 27 / 0 / 0, `useLevelWords.ts` 10 / 0 / 0, `ConnectionMappingLevels.tsx` 26 / 10 / 0,
`ConnectionMappingTab.tsx` 95 / 8 / 3, `CopyMappingDialog.tsx` 73 / 21 / 0.

### Closed

`ConnectionMappingService.ts` 9 no-coverage mutants (preview route and `from` query, copy route and body) killed by four new tests in
`ConnectionMappingService.test.ts`: the preview call and its parse refusal, the copy body, a refused copy.

### Not killed (stopped at the gate, per the one-round instruction)

| location | mutants | note |
| --- | --- | --- |
| `ConnectionMappingTab.tsx:109-111` (`onCopied`: ask again, stop editing) | 3 no coverage | real gap: no included test completes a copy through the tab. Follow-up: a tab-level test that finishes a copy |
| `CopyMappingDialog.tsx:57` `removed.length > 0` to `true` / `>= 0` | 2 | real gap: no test shows the dialog without a "Removed:" line when nothing is removed (the oracle row at `:337` does not discriminate). Follow-up |
| `CopyMappingDialog.tsx:117, 118, 149, 158, 187` (`copying`, `copyFailed` resets, spinner condition, Copy button disabled while copying or fetching) | 9 | real gaps in transient states; follow-up |
| `CopyMappingDialog.tsx:59, 64` text emptied, `:103` `sources[0]?.id`, `:108` query key part | 5 | text is asserted by the oracle for the filled case; the others are equivalent in the tested shapes (query key still differs by connection, sources never empty) |
| `sx` to `{}` / `""`, React `key` templates (dialog `:58, 63, 68, 81, 159, 162, 167, 176`; tab `:27, 74, 91, 191`; levels `:55-59, 90, 106`) | 20 | equivalent: layout only, as in S1 |
| `ConnectionMappingLevels.tsx:65` chip `color` | 2 | presentational, as in S1 |
| `ConnectionMappingTab.tsx:42` `hasContentToDim` | 1 | equivalent, as in S1 (wraps no content) |

## After the runs

`git status` showed only the S2 configs, results and the two edited test files. No `StrykerOutput` and no `.stryker-tmp-*` folder remains; reports went to the scratchpad or the gitignored `reports/`.
`dotnet build -warnaserror` of the test project: 0 warnings, 0 errors; `dotnet test --filter ConnectionMappingsControllerTest`: Passed 16. `pnpm build`: see the commit report.
