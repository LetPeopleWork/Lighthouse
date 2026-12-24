# Architecture brief: story\-6870\-c\-access\-tokens\-and\-start

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepository\.cs

Create

```text
New path of the repository (git mv); plain-words comments.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/EmbedSessionTokenRepository\.cs

Extend

```text
Old path: the file leaves by git mv.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IEmbedSessionTokenRepository\.cs

Create

```text
New path of the port (git mv); plain-words comments.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IEmbedSessionTokenRepository\.cs

Extend

```text
Old path: the file leaves by git mv.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Startup\/EveryoneSignedInSeeder\.cs

Create

```text
New path of the seeder (git mv).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/EveryoneSignedInSeeder\.cs

Extend

```text
Old path: the file leaves by git mv.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Registers the repository and adds AddEveryoneSignedInSeeding.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Drops the repository line; calls AddEveryoneSignedInSeeding at the seeder's turn.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/EmbedSessionTokenService\.cs

Extend

```text
The old repository using goes; comments that cite numbers are rewritten.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepositoryTest\.cs

Create

```text
New path of the repository test, on ServicePortHarness.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/EmbedSessionTokenRepositoryTest\.cs

Extend

```text
Old path: the file leaves by git mv.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmbedSessionTokenServiceTest\.cs

Extend

```text
Using and header comment only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInAtThePortTest\.cs

Extend

```text
Using of the seeder's new namespace only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
Adds the port to AccessApplication, the repository to AccessAdaptersPersistence, the seeder to AccessAdaptersStartup.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Deletes the edge from EmbedSessionTokenService to the old port namespace; the comment above the list stops saying embed sessions use platform repositories.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformDatabaseAndSeedingLayoutArchUnitTest\.cs

Extend

```text
EveryoneSignedInSeeder goes from the seeders that stay to those in their module, leaving only RefreshLogSeeder.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
Deletes the Access entry that keeps the seeder in Services.Implementation.Seeding.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs

Extend

```text
Deletes the three production files that no longer stay.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Deletes the line of the repository test.
```

ARCHITECTURE\.md

Extend

```text
One context seeder left outside a module; Access has its token adapter and both seeders; the embed-session edge and the six-repositories wording in the Access rows are corrected.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Platform lane row and stay-outside notes name RefreshLogSeeder only; Access gets its persistence adapter; the embed-session edge leaves the Access outbound rule row.
```

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Extend

```text
State table gets a column for this feature: writers not yet in a module 4, other counts unchanged.
```

docs\/product\/architecture\/brief\.md

Extend

```text
The Access packaging section gets a dated note where it counts the repositories, seeders and embed-session edge outside the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~EmbedSessionTokenRepositoryTest|FullyQualifiedName~EmbedSessionTokenServiceTest|FullyQualifiedName~EveryoneSignedInSeederTest|FullyQualifiedName~EveryoneSignedInAtThePortTest|FullyQualifiedName~StartUpSeederOrderPinTest|FullyQualifiedName~AccessAndLicensing|FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest|FullyQualifiedName~PlatformLane|FullyQualifiedName~CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~ViewerEmbedSessionJourneyTests|FullyQualifiedName~EmbedSessionSingleUseConcurrencyTests)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartUpSeederOrderPinTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInSeederTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ViewerEmbedSessionJourneyTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/EmbedSessionSingleUseConcurrencyTests\.cs

None.

None.

#### Public oracle

```text
Build the product and run the ownership rule on the compiled code against the list of writers outside a module without its two Access lines.
```

```text
The rule passes: the list holds only the Delivery line and the three unit-settings lines, and no other ownership list has grown.
```

```text
The not-yet-in-a-module check names EmbedSessionTokenRepository or EveryoneSignedInSeeder, or the cross-context check names a new writer.
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
Move only, behaviour stays: Move only: no route, answer, stored data, service lifetime or start-up order changes. Every conditional update keeps its predicate and returns its affected-row count, so single use of a token is decided by the same statement.
```

```text
Repository and port move into Access: EmbedSessionTokenRepository moves to Modules.Access.Adapters.Persistence. IEmbedSessionTokenRepository moves to Modules.Access.Application, beside its only user EmbedSessionTokenService, after the pattern of IApiKeyPermissionStore and ApiKeyPermissionStore. Both names stay: this is a move, not a rename.
```

```text
Access registers the token repository: AccessModule.AddAccess registers IEmbedSessionTokenRepository as scoped, and the line in Program.cs goes: the composition root may not name a type inside a module.
```

```text
Seeder moves, keeps its turn: EveryoneSignedInSeeder moves to Modules.Access.Adapters.Startup, after the pattern of ApiKeyOwnerReconciliationSeeder. AccessModule.AddEveryoneSignedInSeeding registers it as a scoped ISeeder, and Program.cs calls that method exactly where the seeder is registered today, after AddCategoryListNormalisation.
```

```text
Carriers and owners stay unchanged: Carriers are unchanged: EmbedSessionToken and EveryoneSignedInSetting stay in Models, the affected-row count stays the single-use decision, the database context stays the only store, and there is no new error type and no per-process state.
```

```text
No formal model for this move: The change adds no shared state, protocol step or crash window: the statement that decides which of two redeemers wins moves unchanged, and the race test on PostgreSQL and the seeder test already check it.
```

```text
One oracle: the shortened ownership list: The oracle is the ownership list without its two Access lines; OnlyTheOwnerWritesItsTablesArchUnitTest holds it unchanged. Before the move its not-yet-in-a-module check fails and names both writers. Before craft only this list is edited, because a test that already names the new namespaces would not compile and would hide that failure.
```

```text
Repository test leaves the web host: The moved repository test sits at Modules/Access/Adapters/Persistence, drops IntegrationTestBase for ServicePortHarness with a real SQLite database, keeps its three tests and seeds the two API keys its tokens refer to. It leaves HostUsersStillToMove in the same change. It adds no test; show it still bites by breaking the expiry comparison once and restoring it.
```

```text
Seeder test stays in Acceptance: EveryoneSignedInSeederTest stays in Acceptance/SystemWideAccess: it already starts no host and runs on ServicePortHarness, and the placement rule does not judge the Acceptance folder. EveryoneSignedInAtThePortTest, which creates the seeder for it, only changes a using.
```

```text
Journey and race tests stay: ViewerEmbedSessionJourneyTests stays as the journey and EmbedSessionSingleUseConcurrencyTests as the race on a real database; neither changes.
```

```text
Move first, comments after: Moves and edits are separate commits, with git mv: first the moves with namespaces, registrations and rule lists, then the comment rewrites. Comments in the moved and touched files that cite decision, record or story numbers are rewritten to say why in plain words; in Program.cs only comments beside the changed lines.
```

##### Constraints

```text
No other ownership list grows and no rule is loosened. WritersNotYetInAModule ends with exactly four lines, each keeping its comment.
```

```text
The seeder order stays as StartUpSeederOrderPinTest writes it out, with EveryoneSignedInSeeder after CategoryListNormalisationSeeder and before the predefined additional fields seeder. That test is not edited.
```

```text
No database migration and no change to token lifetimes, hashing, pruning or the setting's concurrency token. The API key seeder is not touched.
```

##### Reuse

EmbedSessionTokenRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/EmbedSessionTokenRepository\.cs\:8

Reuse

```text
The only owner of the token statements; it moves unchanged.
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:9

Extend

```text
The module already registers its services and one seeder at its turn.
```

ApiKeyOwnerReconciliationSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Startup\/ApiKeyOwnerReconciliationSeeder\.cs\:8

Reuse

```text
Pattern for a seeder inside Access with its own registration method.
```

IApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyPermissionStore\.cs\:6

Reuse

```text
Pattern for a port in Application with its adapter in Adapters.Persistence.
```

ServicePortHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:28

Reuse

```text
In-process SQLite database with foreign keys, no web host.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepository\.cs

Migrated

```text
New path of the repository (git mv); plain-words comments.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/EmbedSessionTokenRepository\.cs

Changed

```text
Old path: the file leaves by git mv.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IEmbedSessionTokenRepository\.cs

Migrated

```text
New path of the port (git mv); plain-words comments.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IEmbedSessionTokenRepository\.cs

Changed

```text
Old path: the file leaves by git mv.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Startup\/EveryoneSignedInSeeder\.cs

Migrated

```text
New path of the seeder (git mv).
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/EveryoneSignedInSeeder\.cs

Changed

```text
Old path: the file leaves by git mv.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Changed

```text
Registers the repository and adds AddEveryoneSignedInSeeding.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Drops the repository line; calls AddEveryoneSignedInSeeding at the seeder's turn.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/EmbedSessionTokenService\.cs

Changed

```text
The old repository using goes; comments that cite numbers are rewritten.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepositoryTest\.cs

Migrated

```text
New path of the repository test, on ServicePortHarness.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/EmbedSessionTokenRepositoryTest\.cs

Changed

```text
Old path: the file leaves by git mv.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmbedSessionTokenServiceTest\.cs

Changed

```text
Using and header comment only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInAtThePortTest\.cs

Changed

```text
Using of the seeder's new namespace only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
Adds the port to AccessApplication, the repository to AccessAdaptersPersistence, the seeder to AccessAdaptersStartup.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
Deletes the edge from EmbedSessionTokenService to the old port namespace; the comment above the list stops saying embed sessions use platform repositories.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformDatabaseAndSeedingLayoutArchUnitTest\.cs

Changed

```text
EveryoneSignedInSeeder goes from the seeders that stay to those in their module, leaving only RefreshLogSeeder.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Changed

```text
Deletes the Access entry that keeps the seeder in Services.Implementation.Seeding.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs

Changed

```text
Deletes the three production files that no longer stay.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
Deletes the line of the repository test.
```

documentation

ARCHITECTURE\.md

Changed

```text
One context seeder left outside a module; Access has its token adapter and both seeders; the embed-session edge and the six-repositories wording in the Access rows are corrected.
```

documentation

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Changed

```text
Platform lane row and stay-outside notes name RefreshLogSeeder only; Access gets its persistence adapter; the embed-session edge leaves the Access outbound rule row.
```

documentation

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Changed

```text
State table gets a column for this feature: writers not yet in a module 4, other counts unchanged.
```

documentation

docs\/product\/architecture\/brief\.md

Changed

```text
The Access packaging section gets a dated note where it counts the repositories, seeders and embed-session edge outside the module.
```

catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

UnchangedCompatible

```text
Both entities stay named by the database context and owned by Access, so no row or reason changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartUpSeederOrderPinTest\.cs

UnchangedCompatible

```text
It lists class names without namespaces and the order is kept.
```

##### Agreement

None.

##### Not applicable

agreement

```text
The repository port has one consumer and one implementation in the same deployable and keeps its members; routes, payloads and stored data do not change.
```

contract_tests

```text
No producer and consumer can change apart: the move stays inside one assembly and no wire or persisted form changes.
```

prefactoring

```text
The slice is itself a preserving move. EmbedSessionTokenRepository, IEmbedSessionTokenRepository, EveryoneSignedInSeeder, AccessModule, Program and EmbedSessionTokenService each hold one type. EveryoneSignedInAtThePortTest, AccessModuleBoundariesArchUnitTest, PlatformLaneMembership and PlatformLaneUnitTestPlacementTest hold several types but only a using, a comment or a list line changes, so splitting them would be unrelated work.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
Only the owning context writes a table, and the list of writers outside a module only shrinks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

###### T2

```text
Program names no Access type it may not; Access registers its own repository and seeder.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

###### T3

```text
Every Access type lives in its layer and Access's outbound edges match its list in both directions.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~AccessAndLicensing)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

## ADRs

None.
