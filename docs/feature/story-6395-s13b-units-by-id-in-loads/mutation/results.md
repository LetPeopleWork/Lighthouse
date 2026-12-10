# Mutation testing: Story 6395 S13 feature B

One narrow run on the six files the maintainer agreed on 2026-12-08, fast tests only. Gate: 80 % on the backend lines
the feature changed. The frontend is N/A: the feature changes no frontend file.

Run 2026-12-10 against `38d7b154a`, config `stryker.6395-b.backend.json`: 108 mutants tested, about 6 minutes.

| file | killed, whole file | on changed lines |
| --- | --- | --- |
| `Modules/WorkItems/Domain/PortfolioFeatures.cs` (new) | 7 of 7 | 7 killed |
| `Modules/OrganisationSetup/Contracts/UnitNames.cs` (new) | 2 of 2 | 2 killed |
| `Models/Feature.cs` | 44 of 45 | 4 killed |
| `Services/Implementation/Repositories/TeamRepository.cs` | 17 of 28 | 2 killed, 1 survived |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 22 of 58 | 7 compile errors, see below |
| `API/FeatureDtoReadings.cs` (new) | no mutant (a record) | none |
| total on changed lines | | 15 of 16 (93.8 %) |

**The survivor is equivalent.** `TeamRepository.NamesOf`, the empty-list shortcut: without it the query over no ids
gives the same empty answer.

**The 7 compile errors in `FeatureRepository.cs` (lines 107 to 119) were never tested by Stryker**, so they were
checked by hand, each break restored after its run:

- `FeaturesOfPortfolioWithoutTheirPortfolios`, `==` to `!=`: 3 rows of `FastWithManyFeatures` fail (the Portfolio page,
  its settings, and the load of one Portfolio). No fast test covers this read.
- `FeaturesOfPortfolios`, the id filter negated: 2 rows of `FeatureListReaderRelationalTest` fail.
- `FeaturesOfPortfolios`, the grouping and the empty-Portfolio keys: broken by hand when S3 was reviewed, 2 rows fail
  each (`runs/craft.S3.json`).

**Survivors on lines the feature did not change** (not counted): the 32 uncovered mutants in `FeatureRepository.cs`
lines 71 to 131 are older metric reads whose tests the narrow filter leaves out; the survivors in
`TeamRepository.cs` lines 30 to 46 are log lines and the deletion of a Team's work, which the database cascade also does.

`WorkItemService.cs` (the fix of `7fc9ef579`) was not mutated: it is about 1,400 lines, and the fix has its own three rows, two
seen failing before it and the third failing against a deliberate break.
