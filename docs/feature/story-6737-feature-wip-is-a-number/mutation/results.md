# Mutation testing — 6737 (Feature WIP is a plain number)

Run 2026-11-29 against `main` @ `03a00baf6`, the Story's changes being `0d189c2ec..03a00baf6`. Gate is 80 % kill rate on both stacks.

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.1.0) | first, full scope | 70.63 % | 126 | 86 | 16 | 3 | 21 | 14 m 31 s |
| Backend | kill round, 5 files narrowed | 90.00 % | 90 | 81 | 8 | 0 | 1 | 2 m 34 s |
| Backend | **full scope after the kill round** | **88.89 %** | 126 | 109 | 13 | 3 | 1 | — |
| Frontend (StrykerJS 10.1.1) | first | 50.00 % | 14 | 7 | 6 | 0 | 1 | 1 m 57 s |
| Frontend | **second, `--force`** | **85.71 %** | 14 | 12 | 1 | 0 | 1 | 1 m 41 s |

The backend full-scope figure after the kill round adds the kill round's five files to `SimulatedRun.cs` from the first run (28 killed, 3 timeout, 5 survived);
the kill round changed only tests, and none of them reach `SimulatedRun.cs`.

Configs: `stryker.6737.backend.json` (first run), `stryker.6737.backend.killround.json` (kill round), `stryker.6737.frontend.json`, `vitest.stryker.mutation.ts`.
The frontend config runs from `Lighthouse.Frontend/` as `pnpm exec stryker run ../docs/feature/story-6737-feature-wip-is-a-number/mutation/stryker.6737.frontend.json --incremental`,
with `vitest.stryker.mutation.ts` copied to `Lighthouse.Frontend/` (gitignored there).

## Backend

The backend runs leave out the acceptance suite (`Tests.Acceptance`), `API.Integration`, `Tests.Contracts`, `Tests.Architecture` and every `*IntegrationTest`,
so the Story's port scenarios in `FeatureWipIsANumberTest` did not run for a mutant. That is why the first run showed the Forecasting capacity as uncovered;
the kill round closed it with unit tests at the lowest layer.

| file | first run: killed / survived / timeout / no cov | after the kill round |
| --- | --- | --- |
| `Modules/Forecasting/Domain/FeatureWip.cs` (new) | 1 / 0 / 0 / 5 | 6 / 0 / 0 / 0 |
| `Modules/Forecasting/Domain/LeafCapacity.cs` | 0 / 0 / 0 / 5 | 5 / 0 / 0 / 0 |
| `Modules/Forecasting/Adapters/Persistence/LeafCapacityStore.cs` | 0 / 0 / 0 / 8 | 7 / 0 / 0 / 1 |
| `Modules/OrganisationSetup/Domain/OwnerTerms.cs` | 20 / 4 / 0 / 1 | 24 / 1 / 0 / 0 |
| `API/Helpers/OwnerSettingRefusals.cs` | 37 / 7 / 0 / 2 | 39 / 7 / 0 / 0 |
| `Modules/Forecasting/Domain/SimulatedRun.cs` | 28 / 5 / 3 / 0 | not re-run |
| `Modules/Forecasting/Domain/FeatureWipRequest.cs` (new) | no mutants | — |

### Closed by this pass

- `FeatureWipTest`: a request of 1, 2 or `int.MaxValue` is accepted as asked; 0, -1 and `int.MinValue` are refused with the reason naming what was asked
  for; a stored value below 1 carries over as 1. Kills the `>=` boundary, both conditional mutants and the reason string.
- `LeafCapacityTest`: `Create`, `CreateForNewTeam`, `CopiedFrom`, `TakeTheColumnsOf` and `Take` hold every value, carry a stored Feature WIP below 1 over
  as 1, and always write the old auto-adjust column off (kills `AutomaticallyAdjustFeatureWip = false` → `true`).
- `LeafCapacityStoreTest` (over its own `ServicePortHarness` database, no host): staging below 1 is refused with the reason and the least and stages
  nothing, for a stored Team and for a new one; staging records or replaces every value; a Team with no record reads its own columns (0 reads 1); an
  unknown Team fails naming it; `All` is in Team order.
- `OwnerTermsTest`: seeded words, configured words (every key, `wip` included), a blank word falling back, the Feature WIP joining two words, `PluralFor`
  and `PossessiveOfPlural`.
- `OwnerSettingRefusalsTest.A_refused_Feature_WIP_is_refused_in_the_instances_own_words_with_the_reason_and_the_least`: status 400, code
  `team-feature-wip-refused`, title and detail in configured words.

### Accepted survivors

- `LeafCapacityStore.cs:76`, the message of `UnknownAnswerTo` (no coverage): `FeatureWipRequest` has a private constructor and only two nested answers, so
  the `_` arm of both switches cannot be reached; it exists for the compiler's exhaustiveness.
- `OwnerTerms.cs:18`, `First()` → `FirstOrDefault()` inside `GroupBy`: equivalent, a group is never empty.
- `OwnerSettingRefusals.cs:79, 91 (×2), 93 (×2), 95, 129`: lines this Story did not change. Stryker.NET mutates whole files, so the file's
  pre-existing Parent-source and Portfolio field-source refusals come along; they are pinned by host tests outside this run's filter. Line 129's
  `First()` → `FirstOrDefault()` is equivalent (it runs only after a repeated entry was found).
- `SimulatedRun.cs:25, 27, 39, 64, 74`: lines this Story did not change (the run loop's boundaries and draw index). The Story's line 109
  (`HowManyFeaturesAtOnce`) was killed.

### Not mutated

- `TeamController.cs` (308 lines, 4 changed), `TeamsController.cs` (241 lines, 4 changed): a whole-file mutation would bury the change; the refusal branch is
  pinned by the wire contract `FeatureWipWireContractTest`, a host test outside this run's filter, and the refusal it returns by `OwnerSettingRefusalsTest`.
- `TeamMetricsService.cs`, `DemoDataFactory.cs`, `TeamExtensions.cs`, `CreateTeamWizard.tsx`: the Story only deleted lines (and in `TeamExtensions` dropped one
  argument), so there is nothing of the change to mutate.
- `TeamSettingDto.cs`, `Team.cs`, `CapacityStaging.cs`, `LeafCapacityValues.cs`, `LeafCapacityView.cs`: the changes are a property initializer and record
  parameter lists with no logic; the DTO's default is pinned by `FeatureWipWireContractTest`.

## Frontend

Scoped by line range to the changed lines. `CreateTeamWizard.tsx` lost a line and `TeamMetricsView.tsx:98` and the import lines produce no mutants.

### Closed by this pass

- `FlowMetricsConfigurationComponent.tsx:146`, `[settings]` → `[]`: new `FlowMetricsConfigurationComponent.settingsResync.test.tsx`, newer settings
  arriving on a rerender show their System WIP limit.
- `PortfolioFeatureWipQuickSetting.tsx:128`, both `slotProps` mutants: each Team's input carries `min="1"` and `step="1"`.
- `WipSettingDialog.tsx:25`, `isUnset = false` → `true`: the icon button uses the primary colour when `isUnset` is left out; the existing unset test now
  asserts the disabled colour instead of only that the button exists.
- `TeamSettings.ts:7`, the hint emptied: new `TeamSettings.test.ts` pins `LEAST_FEATURE_WIP`, `DEFAULT_FEATURE_WIP` and the hint text. The component tests
  compare against the same constant, so they could not see it.

### Accepted survivors

- `FlowMetricsConfigurationComponent.tsx:426`, `<Grid size={{ xs: 12 }}>` → `size={{}}`: layout only, no behaviour a test can observe in jsdom.
- `FlowMetricsConfigurationComponent.tsx:432` (no coverage), the `""` fallback of the Feature WIP field: equivalent, a `type="number"` input sanitises any
  non-number value to `""`, so the mutant's string shows the same empty field.
