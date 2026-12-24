# Mutation testing: Story 6870 A (own tables, own code)

Run 2026-12-24 against `20ade5d1d`, on frozen code. The gate is 80 %.

| Stack | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|
| Backend (Stryker.NET) | **80.21 %** | 91 | 77 | 14 | 5 | 2 m 22 s |
| Frontend | N/A, because no frontend file changed | | | | | |

**The lines this feature changed: 17 of 17 killed.** Every survivor and every uncovered mutant is on an older line.

Config: `stryker.6870-a.backend.json`. The score counts the uncovered mutants as not killed.

| File | Killed | Survived | No coverage | On changed lines |
|---|---|---|---|---|
| `WriteBackMappingDefinitionDto.cs` | 8 | 1 | 0 | 3 killed |
| `NewAdditionalFieldTargets.cs` | 5 | 2 | 0 | none scored |
| `Models/Feature.cs` | 57 | 10 | 5 | 12 killed |
| `DeliveryMetricValues.cs` | 1 | 0 | 0 | 1 killed |
| `InProgressFeatureResolution.cs` | 6 | 1 | 0 | 1 killed |

## Accepted survivors

- **`Id <= 0` in `WriteBackMappingDefinitionDto`**: equivalent. An id of 0 is set to 0.
- **`First` to `FirstOrDefault` in `InProgressFeatureResolution`**: equivalent. A group is never empty.
- **`<= 0` twice in `NewAdditionalFieldTargets`**: older lines. Only a new field sent with the id 0 could tell the difference.
- **`Models/Feature.cs`, 10 survived and 5 uncovered**: older members this feature did not touch (child Work Items, level
  number, holding units). The filter selects a few unit test classes only, so a test elsewhere that covers these did not run.

## Not mutated

- The moved repositories, seeders and the clean-up service: they were moved, not rewritten.
- The registration methods on `OrganisationSetupModule`: the start-up order test pins them, and the filter leaves out tests
  that start a host.
- `DeliveriesController` and the two unit endpoints: the feature only moves or removes assignments there.
