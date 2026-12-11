# Architecture brief: story\-6786\-s08\-f5\-connection\-rules

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Carriers and owners. Write-back rule: first-class collection WriteBackMappings (Models/WriteBack, new) owns the rule and returns IReadOnlyList<string> refusals; WorkTrackingSystemConnection.WriteBackMappingRefusals() (a method, not a property, so EF maps nothing) is the connection answering for its own list. Connection-in-use rule: ConnectionInUsePolicy (TrackerIntegration Application, scoped, new) owns it and returns string? (null = may delete). Errors are refusal text, never an HTTP type; each controller keeps the status choice (400 with the list, 409 with the text) and the check order. No per-process state; the only effect in the new types is the one IUnitReader read in the policy.
```

#### D2

```text
Layers. Domain/Models: legal state is any stored or submitted mapping list; Refusals() is total and pure; the rule runs at save, never on load or in a constructor, so a stored row that breaks it is neither rewritten nor hidden. Application: ConnectionInUsePolicy.RefusalToDelete(id) is total over int ids. API: 404 (Exists false), then policy 409, then Remove+SaveChanges; create/update: 400 refusals before the licence 403 checks. Adapter and infrastructure: unchanged (UnitReader, stores); no schema, DTO, route or migration change.
```

#### D3

```text
Checker mapping. No model for the write-back rule and the in-use policy: each is a pure total function of one value with no shared state, no multi-step protocol, no concurrency or crash window inside this change; examples plus one seeded generated law cover its transitions. No Quint, TLA+ or Agda claim is made, so none is run. The delete-versus-new-unit race is a separate concurrency claim that this story neither closes nor models; the maintainer decided it is not a Bug and the host corrects the ADR-291 sentence about it at finalize.
```

#### D4

```text
Type strength (C#, no dependent types). Safety by construction covers only the return shape (a refusal is text; the collection of refusals is an immutable view) and the dependency direction (architecture tests). Mapping validity is not by type: WriteBackMappingDefinition stays a public mutable entity in a public List that the EF model, the DTO mapper and six readers use, so invalid lists stay representable until a save asks. Rejected: encapsulating the list, throw-in-setter, domain event or specification framework, policy in set-up, transaction or token for the race, stricter field-belongs-to-connection check. Claim strength: rule centralised in one owner, predicate not proved.
```

#### D5

```text
EXAMINE probes. backend-tests with a name filter shows P1, P2 and P3 through the two new oracle files and the moved WriteBackMappingsTest; architecture-rules shows the old helper is gone, the new Models type is catalogued and the policy sits in Application reaching set-up only through Contracts; ef-model-unchanged shows no mapped member, column or migration was added.
```

#### D6

```text
Test substrate. NUnit and Moq, no web host, no container: the oracles build the controllers with ActivatorUtilities over a ServiceCollection of mocks, resolve not-yet-existing types by name in the compiled assembly (so they compile before and after) and pin refusal texts as literals through the controller actions. Rules are covered by literal rows, no generated property. Order: slice 1 then slice 2 (both edit WorkTrackingSystemConnectionController.cs).
```

### Constraints

#### K1

```text
Behaviour is frozen: every status, message text, body shape and check order of create, update and delete stays byte-identical (400 JSON array of strings; 409 string body); POST validate still does not ask the write-back rule; "unknown field" still means only an unresolved negative placeholder id (no stricter field-belongs-to-connection check); no route, DTO, schema, migration or frontend change. Input bounds: the mapping list has no declared length bound and ids are any int; both stay unbounded and unchanged.
```

#### K2

```text
No slice edits ADR-291, docs/product/architecture/brief.md, ARCHITECTURE.md or ADR-270: the host edits them at finalize, including the corrected sentence about the delete race. Default test budgets apply; no derogation is requested and there is no infrastructure suite.
```

#### K3

```text
Maintainer 2026-12-10: correct ADR-291's sentence about the delete race; no Bug. Rigor standard.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producers and consumers of the new calls sit in one deployable and change in one commit; the controller-level oracles cover them. Wire shapes are unchanged.
```

### Boundaries

```text
WorkTrackingSystemConnectionsController.CreateNewWorkTrackingSystemConnectionAsync, WorkTrackingSystemConnectionController.UpdateWorkTrackingSystemConnectionAsync and DeleteWorkTrackingSystemConnectionAsync (controller actions, no web host)
```

#### Driven ports

```text
IUnitReader.AnyOnConnection (OrganisationSetup.Contracts)
```

```text
IConnectionReader.Exists/Find and IConnectionStore.Remove/SaveChanges (TrackerIntegration.Contracts, unchanged)
```

```text
API -> TrackerIntegration.Application.ConnectionInUsePolicy -> OrganisationSetup.Contracts.IUnitReader; API -> Models.WorkTrackingSystemConnection -> Models.WriteBack.WriteBackMappings (pure, reaches no module, no EF, no HTTP type)
```

#### Failures

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

#### C1

```text
Create and update both refuse an incomplete or duplicate write-back mapping set with the unchanged texts, and delete refuses a connection a unit uses, each through exactly one owner
```

```text
Two copies of a rule drift, or a rework Epic moves the lists and silently drops a refusal
```

WriteBackMappings\, WorkTrackingSystemConnection and ConnectionInUsePolicy

```text
any mapping list; any int connection id
```

WorkTrackingSystemConnection\.WriteBackMappingRefusals\; ConnectionInUsePolicy\.RefusalToDelete

WorkTrackingSystemConnectionsController\, WorkTrackingSystemConnectionController

```text
HTTP status and body of the three controller actions
```

```text
The public List can be filled by EF, the DTO mapper or a new caller that never asks; the validate endpoint deliberately never asks; the delete race window is unchanged
```

### States

Admitted

```text
Any stored or submitted mapping list, including ones that break the rule, until a save asks
```

WorkTrackingSystemConnection

Excluded

```text
A refusal expressed as an HTTP type inside the Models or the policy
```

Architecture tests

Unknown

```text
Whether a unit stored between the in-use check and the delete is lost to the cascade (read, not run)
```

Maintainer

### Models

None.

### Closure

```text
both rules, all layers
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: each rule is one synchronous total computation inside one request; no progress, retry or fairness claim exists to check.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: stored data already satisfies the write-back rule
```

```text
Save still refuses a list that breaks the rule, with the same text
```

```text
An old stored duplicate blocks the next save, as today
```

```text
Rule applied on load or in a constructor; a stored row rewritten or hidden
```

```text
None new; the rule runs only at save
```

WorkTrackingSystemConnection

#### Y2

Stressor

```text
Assumption: a unit cannot be put on a connection between the in-use check and the delete
```

```text
Same order 404, policy, remove; one read of IUnitReader; no new step
```

```text
The window stays exactly as today
```

```text
Widening it, or claiming this story closes it
```

```text
Check-then-act with no transaction, token or lock; the unit-to-connection foreign key cascades, so a unit stored in the window is removed with the connection (read from the mapping, not run). Separate concern, not a Bug by maintainer decision; the ADR-291 sentence is corrected at finalize
```

Maintainer \(ADR\-291 owner\)

#### Y3

Bypass

```text
Assumption: only create and update save a mapping list
```

```text
Both save paths ask the connection
```

```text
The validate endpoint does not ask (unchanged)
```

```text
A third save path that skips the question
```

```text
Public List and EF can still hold any list; the oracle and the removed helper make the two known callers the only ones
```

WorkTrackingSystemConnectionsController\, WorkTrackingSystemConnectionController

#### Y4

SinglePointOfFailure

```text
Second stressor set (walked, not executed): policy missing from DI; EF maps WriteBackMappings by accident; the delete controller still holds IUnitReader; a message edited while moving
```

```text
Controller activation, EF model, delete path and texts
```

```text
None
```

```text
Controller activation failing at runtime; a schema or migration appearing
```

```text
DI: the ActivatorUtilities delete test in UnitReaderTest resolves the real policy through AddTrackerIntegration. EF: a method not a property, plus the ef-model-unchanged probe. Texts: literals pinned in the oracles. None executed at design time (no dotnet here)
```

Crafter

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WriteBack\/WriteBackMappings\.cs

Create

```text
First-class collection holding the rule; Refusals() returns IReadOnlyList<string>
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

```text
Adds WriteBackMappingRefusals() method (not a property)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Create asks the connection at the same place; BadRequest(list)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
Update asks the connection at the same place; BadRequest(list); drops the Helpers using if unused
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WriteBackMappingValidator\.cs

Extend

```text
Deleted: holds WriteBackMappingValidator and WriteBackMappingValidationResult
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WriteBackMappingValidatorTest\.cs

Extend

```text
git mv to the new home below and renamed; cases ask the connection or WriteBackMappings, not the helper
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WriteBack\/WriteBackMappingsTest\.cs

Create

```text
New home of the 19 pure cases (moved, not rewritten)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackMembership\.cs

Extend

```text
Remove the staying-neighbour line for the deleted helper (a stale entry fails the membership test); line edit only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
One catalogue row for the new Models type WriteBack.WriteBackMappings (owner TrackerIntegration; blockers measured by the test, expect HeldBy); line edit only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ConnectionWriteBackRefusalsTest'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~WriteBackMappingsTest|FullyQualifiedName~WorkTrackingSystemConnectionControllerWriteBackTest|FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest|FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~WriteBackMembershipArchUnitTest'
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Through the controller actions CreateNewWorkTrackingSystemConnectionAsync and UpdateWorkTrackingSystemConnectionAsync (controllers built by ActivatorUtilities over mocks, no host): submit a connection DTO whose mappings hold each refusal kind (target unresolved negative id with no field, no target at all, FormattedText forecast source with no DateFormat, with a DateFormat .NET cannot render, two mappings on the same field and scope incl. two new fields with one reference), several at once, and a valid set. By name in the compiled assembly: ask the connection type for its public WriteBackMappingRefusals method returning the refusal list, and ask for the old API.Helpers.WriteBackMappingValidator and WriteBackMappingValidationResult types.
```

```text
Each refusal gives BadRequestObjectResult whose value is the ordered list of the exact old texts (per-mapping texts in list order, then the duplicate texts); nothing is saved; for create the refusal comes before the licence 403 checks, for update before HasLicenseFor; a valid set saves and answers Ok; the connection method returns the same list as the controller body; neither old helper type exists in the assembly.
```

```text
Change one character of a message, drop the duplicate check, run the licence check before the rule, skip the rule on the create path, or keep the helper type: the named row fails. RED today: the controller rows already hold (the story is behaviour-free) and only pin the texts; the rows that fail are the connection WriteBackMappingRefusals method (absent) and the old helper types (still present).
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

WriteBackMappingValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WriteBackMappingValidator\.cs\:14

Replace

```text
Only implementation of the rule; two callers; logic and messages move byte-for-byte into WriteBackMappings, helper and result class are deleted
```

WriteBackMappings

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WriteBack\/WriteBackMappings\.cs\:1

CreateNew

```text
No type owns the rule beside the helper; the connection already holds both lists but must stay small, and a first-class collection moves with the lists when Epic 6349 moves them
```

WorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:7

Extend

```text
Holds WriteBackMappingDefinitions and AdditionalFieldDefinitions, so it answers for its own list
```

NewAdditionalFieldTargets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/NewAdditionalFieldTargets\.cs\:12

Reuse

```text
Placeholder-id handling stays; the rule still reads the unresolved negative id it leaves
```

WriteBackMappingDefinition

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WriteBack\/WriteBackMappingDefinition\.cs\:1

Reuse

```text
The entity the collection reads; unchanged, no new mapped member
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:104

Extend

```text
Create keeps its order and status choice; only the call changes
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:139

Extend

```text
Update keeps its order and status choice; only the call changes
```

WriteBackMappingValidatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WriteBackMappingValidatorTest\.cs\:7

Replace

```text
Pure 19-case test of the only implementation; moved and renamed to follow the rule to its new owner
```

WriteBackMappingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WriteBack\/WriteBackMappingsTest\.cs\:1

CreateNew

```text
Destination of the moved cases; Models/WriteBack already holds the tests of its neighbours, none tests this rule
```

WriteBackMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackMembership\.cs\:43

Extend

```text
The ratchet list owns the staying-neighbour entries; one entry goes
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:432

Extend

```text
The catalogue owns one row per Models type; the new type needs its row
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WriteBackMappingValidator\.cs\:14

Changed

```text
Deleted
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:21

Changed

```text
New method WriteBackMappingRefusals
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:104

Changed

```text
Create asks the connection instead of the helper
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:139

Changed

```text
Update asks the connection instead of the helper
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionsController\.cs\:127

UnchangedCompatible

```text
POST validate never asked the rule and still does not
```

persistence

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:542

UnchangedCompatible

```text
Mapping entity, cascade and model unchanged: no mapped member, column or migration
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WriteBackMappingsHelper\.cs\:1

UnchangedCompatible

```text
Maps saved mappings for the API; does not call the rule
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WriteBackMappingValidatorTest\.cs\:7

Migrated

```text
Moved to Models/WriteBack/WriteBackMappingsTest.cs, same 19 cases against the new owner
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:197

UnchangedCompatible

```text
Controller-level update cases assert BadRequestObjectResult only; stay valid (constructor changes belong to slice 2)
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackMembership\.cs\:43

Changed

```text
Line for the deleted helper removed
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:432

Changed

```text
Row added for the new Models type; checked by KernelCatalogueArchUnitTest
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:45

UnchangedCompatible

```text
NewAdditionalFieldTargets and the controller still write the mapping entity; the helper was never on it
```

docs

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md\:153

UnchangedCompatible

```text
Not a target: the host edits ADR-291 rows 17 and 20, slice row 6, brief.md row near line 8567 and the race sentence at finalize
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WriteBack\/WriteBackMappings\.cs\:1

Changed

```text
New Models type; not mapped by EF, row added to the kernel catalogue
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WriteBack\/WriteBackMappingsTest\.cs\:1

Migrated

```text
Receives the moved validator cases
```

##### Agreement

HTTP 400 body of create and update\: JSON array of refusal strings\, exact texts\, exact order

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:104

Producer

UnchangedCompatible

```text
Same list from the new owner; oracle pins literals
```

HTTP 400 body of create and update\: JSON array of refusal strings\, exact texts\, exact order

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:139

Producer

UnchangedCompatible

```text
Same list from the new owner; oracle pins literals
```

HTTP 400 body of create and update\: JSON array of refusal strings\, exact texts\, exact order

Lighthouse\.Frontend\/src

Consumer

UnchangedCompatible

```text
Web settings screen shows the list as before; no frontend change (scope out)
```

HTTP 400 body of create and update\: JSON array of refusal strings\, exact texts\, exact order

Lighthouse\-Clients

Consumer

UnchangedCompatible

```text
CLI and MCP get byte-identical bodies; the API contract file is untouched
```

##### Not applicable

prefactoring

```text
Per file: WorkTrackingSystemConnection.cs, WorkTrackingSystemConnectionController.cs, WorkTrackingSystemConnectionsController.cs and WriteBackMappingValidatorTest.cs each hold one type, nothing moves. KernelCatalogue.cs and WriteBackMembership.cs hold several small types of one ratchet fixture; one type per file is declined there by repository precedent, and only a line is edited. WriteBackMappingValidator.cs holds two types and is deleted whole. New files hold one type each.
```

##### Boundaries

```text
WorkTrackingSystemConnectionsController.CreateNewWorkTrackingSystemConnectionAsync and WorkTrackingSystemConnectionController.UpdateWorkTrackingSystemConnectionAsync (controller actions, no host)
```

###### Driven ports

```text
None new: the rule reads only the submitted mapping list
```

```text
API -> Models.WorkTrackingSystemConnection -> Models.WriteBack.WriteBackMappings; the Models reach no module, EF or HTTP type
```

###### Failures

####### B1

```text
A submitted mapping list breaks the rule
```

Refusal

```text
400 with the ordered refusal list; nothing saved; licence check not reached
```

##### Observations

```text
The ordered refusal texts for a mapping list: per-mapping texts in list order (target, then date format), then one duplicate text per repeated (target, scope) group
```

IReadOnlyList\<string\>

```text
Which mapping caused a text beyond what the text names; a list with a stored duplicate versus a submitted one
```

```text
Status and body of create and update on a refusal
```

BadRequestObjectResult \(JSON array of strings\)

```text
Whether the list came from the connection or a helper
```

##### Equality

WriteBackMappings\.Refusals

```text
Two lists are equal when their ordered refusal text sequences are equal under ordinal comparison; the mapping objects and the connection are not compared
```

##### Constructors

WriteBackMappings

WriteBackMappings\(IReadOnlyList\<WriteBackMappingDefinition\> mappings\)\; IReadOnlyList\<string\> Refusals\(\)

WriteBackMappingRefusals

WorkTrackingSystemConnection\.WriteBackMappingRefusals\(\)\: IReadOnlyList\<string\>

##### Laws

###### L1

```text
Each of the five refusal kinds yields exactly its old text, and a valid set yields an empty list
```

Invariant

Domain

WriteBackMappings

###### Treatment

Finite

###### Cases

```text
unknown placeholder id with no field
```

```text
no target at all
```

```text
FormattedText forecast source with no DateFormat
```

```text
DateFormat .NET cannot render
```

```text
two new fields with one reference in one scope
```

```text
valid set
```

```text
Finite domain, enumerated cases through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WriteBack\/WriteBackMappingsTest\.cs

###### L2

```text
The connection and the collection agree: connection.WriteBackMappingRefusals() equals new WriteBackMappings(list).Refusals(), asking twice gives the same list and does not change the mapping list
```

Invariant

Domain

WorkTrackingSystemConnection

###### Treatment

Finite

###### Cases

```text
empty list
```

```text
one broken mapping
```

```text
broken and duplicate mixed
```

```text
Finite domain, enumerated cases through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

###### L4

```text
Create and update ask the connection before any licence check and save nothing on a refusal; both answer from the same list
```

Invariant

Application

WorkTrackingSystemConnectionsController\, WorkTrackingSystemConnectionController

###### Treatment

Finite

###### Cases

```text
create refusal then licence not asked
```

```text
update refusal then HasLicenseFor not asked
```

```text
create valid set saves
```

```text
update valid set saves
```

```text
Finite domain, enumerated cases through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

###### L7

```text
Duplicate rule rows: two mappings on the same field and scope are refused once; same field in another scope, or another field in the same scope, are not refused; two new fields with one reference in one scope are refused once
```

Invariant

Domain

WriteBackMappings

###### Treatment

Finite

###### Cases

```text
same field, same scope
```

```text
same field, other scope
```

```text
other field, same scope
```

```text
two new fields, same reference, same scope
```

```text
Finite domain, enumerated literal rows through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WriteBack\/WriteBackMappingsTest\.cs

##### Refuted

None.

##### Claims

###### C2

```text
The write-back rule has one owner, the connection, and both save paths ask it
```

```text
A second copy drifts, or the create path skips the rule (no test pins it today)
```

WorkTrackingSystemConnection

```text
any mapping list of a submitted connection
```

WorkTrackingSystemConnection\.WriteBackMappingRefusals

WorkTrackingSystemConnectionsController\, WorkTrackingSystemConnectionController

```text
400 body of create and update
```

```text
Public List and EF; validate endpoint; reflection
```

##### States

None.

##### Models

None.

##### Closure

```text
write-back rule refusals
```

Safety

Pass

DesignedNotBuilt

```text
The old helper type is removed, so no second owner remains; unchecked-by-type for list validity (see shared decision), checked by the oracle rows and the architecture tests.
```

###### Evidence

None.

```text
write-back rule refusals
```

Inhabitation

Pass

DesignedNotBuilt

```text
A valid mapping set exists and is built from a submitted DTO by CreateConnectionFromDto and the update merge; the oracle saves one.
```

###### Evidence

None.

```text
write-back rule refusals
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> controller action -> connection.WriteBackMappingRefusals -> WriteBackMappings.Refusals -> BadRequest body; sites API/WorkTrackingSystemConnectionsController.cs:104 and API/WorkTrackingSystemConnectionController.cs:139; no cycle.
```

###### Evidence

None.

##### Risks

###### Y5

Bypass

```text
Assumption: the messages move unchanged
```

```text
Each text byte for byte
```

```text
None
```

```text
Reworded or reordered refusal
```

```text
Text drift while moving; pinned as literals in the oracle and by the moved 19 cases
```

Crafter

##### Architectural tests

###### T1

```text
Every Models type is catalogued once with measured blockers; the new WriteBackMappings row is true and the Models reach no module; the staying-neighbour list names no deleted type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~WriteBackMembershipArchUnitTest'
```

###### T2

```text
The old helper type is gone and no file under API/Helpers names it (one owner of the rule)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ConnectionWriteBackRefusalsTest'
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicy\.cs

Create

```text
Scoped policy (IUnitReader): string? RefusalToDelete(int connectionId)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
AddScoped<ConnectionInUsePolicy>() beside ConnectionHealthCadence
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
Constructor takes the policy instead of IUnitReader; delete asks it then Conflict(text); shared file with slice 1, run in order
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicyTest\.cs

Create

```text
Typed unit test over an IUnitReader double: team-only, portfolio-only, none
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

```text
Constructor site (line 842) builds the policy over the existing units; the two delete-in-use tests also assert the 409 text
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs

Extend

```text
Constructor site (line 325) builds the policy over the existing units
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Add ConnectionInUsePolicy to Moves if TrackerIntegrationMembershipArchUnitTest reports it as an unlisted module type; leave untouched otherwise
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ConnectionInUseRefusalTest'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ConnectionInUsePolicyTest|FullyQualifiedName~WorkTrackingSystemConnectionControllerTest|FullyQualifiedName~WorkTrackingSystemConnectionControllerWriteBackTest|FullyQualifiedName~UnitReaderTest|FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest|FullyQualifiedName~TrackerIntegrationUnitTestPlacementTest|FullyQualifiedName~OrganisationSetupReadsUnitsThroughThePortsArchUnitTest'
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Through DeleteWorkTrackingSystemConnectionAsync (controller built by ActivatorUtilities over mocks, no host; the in-use policy type is found by name in the compiled assembly and registered, an IUnitReader double answers AnyOnConnection): delete an unknown id; delete a connection the double says units use; delete one it says none use. By name: ask for Modules.TrackerIntegration.Application.ConnectionInUsePolicy, call its public RefusalToDelete(int) with the double true and false, and list the delete controller constructor parameter types.
```

```text
Unknown id answers NotFound and the policy and the store are not asked; in use answers ConflictObjectResult whose value is exactly "Cannot delete this connection because it is currently used by one or more teams or portfolios." and Remove is never called; not in use answers Ok with Remove(id) and SaveChanges once; RefusalToDelete returns that text when units use the connection and null otherwise; the controller constructor takes the policy and no longer takes IUnitReader.
```

```text
Flip AnyOnConnection to none, change the text, ask the policy before Exists, or leave IUnitReader on the controller: the named row fails. RED today: the controller rows already hold; the rows that fail are the missing ConnectionInUsePolicy type and the controller constructor still taking IUnitReader.
```

##### Promises

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ConnectionInUsePolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthCadence\.cs\:12

CreateNew

```text
No candidate owns the delete rule: IUnitReader only answers usage, WorkTrackingSystemConnectionUsage counts for the list DTO (display, not the rule), ConnectionSaveService owns field-in-use; Domain may reach only the kernel, so Application; ConnectionHealthCadence is the precedent for Application using set-up Contracts
```

WorkTrackingSystemConnectionUsage

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsage\.cs\:8

Reuse

```text
Counts per connection for display; left alone, it is a different question than the delete rule
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:38

Reuse

```text
AnyOnConnection is the single read the rule needs (teams or portfolios); UnitReader.cs:28 unchanged and independent of the navigation removal in Story 6384 C3 because it filters on the id column
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:161

Extend

```text
Keeps 404, the status choice and Remove+SaveChanges in DeleteWorkTrackingSystemConnectionAsync; asks the policy for the 409 text
```

ConnectionInUsePolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicy\.cs\:1

CreateNew

```text
Same reasoning as the owner row above: no existing type decides the delete rule
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:52

Extend

```text
Owns the module registrations; one line beside ConnectionHealthCadence
```

ConnectionInUsePolicyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicyTest\.cs\:1

CreateNew

```text
No test covers the delete rule alone; mirrors the subject folder
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:842

Extend

```text
Owns the delete tests and the controller builder
```

WorkTrackingSystemConnectionControllerWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:325

Extend

```text
Owns its controller builder
```

TrackerIntegrationMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:26

Extend

```text
Owns the module type list (only if the membership test asks for the new type)
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:29

Changed

```text
IUnitReader parameter replaced by ConnectionInUsePolicy; delete body asks the policy
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:52

Changed

```text
One registration line
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:842

Migrated

```text
Constructor call takes the policy
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:325

Migrated

```text
Constructor call takes the policy
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:276

UnchangedCompatible

```text
ActivatorUtilities resolves the policy through AddTrackerIntegration in the harness (TestHelpers/UnitPorts.cs:104), so the real-store 409 test needs no edit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs\:677

UnchangedCompatible

```text
The plural controller constructor is not touched
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:26

Changed

```text
ConnectionInUsePolicy named on Moves if the membership test asks (measured by the test, not assumed)
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:167

UnchangedCompatible

```text
Other-context edge list stays empty because set-up Contracts are outside it (ConnectionHealthCadence precedent); the API is a legal caller of Application; confirmed by running the test
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs\:155

UnchangedCompatible

```text
Controller path stays in set-up membership list; the controller still lives there
```

architecture\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupReadsUnitsThroughThePortsArchUnitTest\.cs\:38

UnchangedCompatible

```text
The controller holds no repository; it now holds no IUnitReader either
```

test\-placement

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationUnitTestPlacementTest\.cs\:156

UnchangedCompatible

```text
New test sits in Modules/TrackerIntegration/Application mirroring its subject; list that records moved tests is only extended if the placement test reports the new file
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicy\.cs\:1

Changed

```text
New scoped Application type, registered in the module
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicyTest\.cs\:1

Changed

```text
New unit test beside the mirrored subject
```

##### Agreement

HTTP 409 body of delete\: the in\-use text as a string

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:168

Producer

UnchangedCompatible

```text
Same status and text, now produced by the policy
```

HTTP 409 body of delete\: the in\-use text as a string

Lighthouse\.Frontend\/src

Consumer

UnchangedCompatible

```text
Web UI shows the same text; no frontend change
```

HTTP 409 body of delete\: the in\-use text as a string

Lighthouse\-Clients

Consumer

UnchangedCompatible

```text
CLI and MCP get the same body
```

IUnitReader\.AnyOnConnection\(int\)\: true when a team or a portfolio is on the connection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:28

Producer

UnchangedCompatible

```text
Port and adapter untouched
```

IUnitReader\.AnyOnConnection\(int\)\: true when a team or a portfolio is on the connection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicy\.cs\:1

Consumer

Migrated

```text
The only consumer moves from the controller to the policy
```

##### Not applicable

prefactoring

```text
Per file: WorkTrackingSystemConnectionController.cs, TrackerIntegrationModule.cs, TrackerIntegrationMembership.cs, WorkTrackingSystemConnectionControllerTest.cs and WorkTrackingSystemConnectionControllerWriteBackTest.cs each hold one type, so nothing moves; ConnectionInUsePolicy.cs and ConnectionInUsePolicyTest.cs are new and hold one type each. Slice 1 already splits the two multi-type architecture files it touches.
```

##### Boundaries

```text
WorkTrackingSystemConnectionController.DeleteWorkTrackingSystemConnectionAsync (controller action, no host)
```

###### Driven ports

```text
IUnitReader.AnyOnConnection (OrganisationSetup.Contracts)
```

```text
API -> TrackerIntegration.Application.ConnectionInUsePolicy -> OrganisationSetup.Contracts.IUnitReader; Domain not involved
```

###### Failures

####### B2

```text
A team or portfolio uses the connection
```

Refusal

```text
409 with the in-use text; connection not removed
```

####### B3

```text
The connection does not exist
```

Refusal

```text
404; the policy is not asked
```

##### Observations

```text
The refusal text for deleting a connection, or null when it may be deleted
```

string\?

```text
Whether a team or a portfolio uses it; how many units use it
```

```text
Status and body of delete: 404, 409 with the text, or 200
```

NotFoundResult \| ConflictObjectResult \(string\) \| OkResult

```text
Whether the refusal came from the policy or the controller
```

##### Equality

ConnectionInUsePolicy\.RefusalToDelete

```text
Two answers are equal when both are null or both are the same text under ordinal comparison
```

##### Constructors

ConnectionInUsePolicy

ConnectionInUsePolicy\(IUnitReader units\)\; string\? RefusalToDelete\(int connectionId\)

##### Laws

###### L5

```text
RefusalToDelete(id) is the in-use text iff IUnitReader.AnyOnConnection(id) is true, else null; it calls AnyOnConnection exactly once
```

Invariant

Application

ConnectionInUsePolicy

###### Treatment

Finite

###### Cases

```text
team only
```

```text
portfolio only
```

```text
none
```

```text
Finite domain, enumerated cases through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicyTest\.cs

###### L6

```text
Delete order: unknown id gives 404 without asking the policy; in use gives 409 with the text and no Remove; not in use removes once and saves once
```

Invariant

Application

WorkTrackingSystemConnectionController

###### Treatment

Finite

###### Cases

```text
unknown id
```

```text
in use
```

```text
not in use
```

```text
Finite domain, enumerated cases through the public port
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

##### Refuted

None.

##### Claims

###### C3

```text
The rule that a connection a unit uses cannot be deleted has one owner, the policy, and delete asks it
```

```text
A second reading of unit usage drifts from the delete rule; a later rework moves usage and the refusal is lost
```

ConnectionInUsePolicy

```text
any int connection id that exists
```

ConnectionInUsePolicy\(IUnitReader\)

WorkTrackingSystemConnectionController\.DeleteWorkTrackingSystemConnectionAsync

```text
409 body of delete
```

```text
Another caller removing a connection through IConnectionStore without asking; the race window, unchanged
```

##### States

None.

##### Models

None.

##### Closure

```text
connection-in-use refusal
```

Safety

Pass

DesignedNotBuilt

```text
The controller no longer holds IUnitReader, so the policy is the only reader for the delete rule; the race window is the same check-then-act as today (see shared risk).
```

###### Evidence

None.

```text
connection-in-use refusal
```

Inhabitation

Pass

DesignedNotBuilt

```text
A connection no unit uses exists and is deleted by the oracle; one a unit uses is refused.
```

###### Evidence

None.

```text
connection-in-use refusal
```

PublicReachability

Pass

DesignedNotBuilt

```text
DELETE route -> DeleteWorkTrackingSystemConnectionAsync (API/WorkTrackingSystemConnectionController.cs:161) -> ConnectionInUsePolicy.RefusalToDelete (new, TrackerIntegration/Application) -> IUnitReader.AnyOnConnection (Contracts, UnitReader.cs:28); registered in TrackerIntegrationModule.cs; acyclic.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T3

```text
Tracker integration Application reaches set-up only through its Contracts and no other context; the policy is outside Domain; the API is a legal caller of Application
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest|FullyQualifiedName~OrganisationSetupReadsUnitsThroughThePortsArchUnitTest'
```

###### T4

```text
The delete controller constructor holds the policy and not IUnitReader (the delete rule has one owner)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter 'FullyQualifiedName~ConnectionInUseRefusalTest'
```

##### Contract tests

None.

## ADRs

None.
