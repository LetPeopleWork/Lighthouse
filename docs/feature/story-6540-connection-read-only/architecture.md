# Architecture brief: story\-6540\-connection\-read\-only

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

```text
RegisterPredefinedFields and AdditionalFieldsAsServed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
GET reads only; remove the write
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Create registers predefined fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

```text
Constructor overload taking the served fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
Commit registers predefined fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs

Extend

```text
Twin removed, entity method called
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Register the seeder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeeder\.cs

Create

```text
Start-time reconcile of stored connections
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemConnectionTest\.cs

Extend

```text
Entity unit and property tests moved down from host and controller rows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

```text
Four GET write rows move to the entity tests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05PredefinedFieldEnforcementTests\.cs

Extend

```text
Persisted-after-GET rows move down
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Extend

```text
New constructor parameter and the predefined commit rows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

Extend

```text
Construction site of ConnectionSaveService
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeederTest\.cs

Create

```text
Seeder unit tests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Ratchet: classes fully moved come off
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ConnectionReadIsReadOnlyTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkTrackingSystemConnectionTest|FullyQualifiedName~PredefinedAdditionalFieldsSeederTest|FullyQualifiedName~ConnectionSaveServiceTest|FullyQualifiedName~WorkTrackingSystemConnectionControllerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Slice05PredefinedField|FullyQualifiedName~ConnectionReadWireContractTest|FullyQualifiedName~ConnectionReadsWriteNothingArchitectureTest|FullyQualifiedName~TestHostUseGuardTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05PredefinedFieldSpecifications\.cs

None.

None.

#### Public oracle

```text
GET one Jira connection through WorkTrackingSystemConnectionController.GetWorkTrackingSystemConnection when its predefined Flagged row is stored with a stale Reference and the connector resolves another, with a strict store that fails on any call
```

```text
The served connection shows Flagged once, as predefined, with the stored id and the connector-resolved Reference; the store received no call and the stored entity Reference, row count and ConcurrencyToken equal their values before the read
```

```text
A GET that calls the store Update or SaveChanges, mutates the tracked row, adds a row, serves id 0 or two Flagged rows, or serves the stale Reference
```

##### Promises

P1

P2

#### Prefactoring

```text
L2 extract: move the body of the controller private EnsurePredefinedAdditionalFieldsRegistered unchanged into WorkTrackingSystemConnection.RegisterPredefinedFields (returns changed) and let the controller call it, as a separate commit before GET stops writing; no file touched holds several types (controller, creation controller, entity, save service, connector, DTO each hold one top-level type), so no file split applies; it makes the follow-up change (GET reads only, writes at create, save, start) a call-site change
```

```text
GET still writes exactly as before; same served fields; the four controller rows and the Slice05 host rows pass unmodified
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkTrackingSystemConnectionControllerTest|FullyQualifiedName~Slice05PredefinedField
```

#### Records

##### Decisions

```text
Paradigm object_oriented (repo evidence: entities with behaviour, ports-and-adapters). Owner of the predefined-field rule is the entity WorkTrackingSystemConnection (EXTEND): it already owns AdditionalFieldDefinitions, HoldsStoredField and DisplayNameOfField. It gets two methods sharing ONE dedup key (IsPredefined, DisplayName): RegisterPredefinedFields(wanted) returns whether it changed anything and adds a missing row or corrects a drifted Reference in place, never duplicating; AdditionalFieldsAsServed(wanted) returns a detached list of the stored fields with each predefined Reference replaced by the resolved one and mutates nothing. No decision about one connection data lives in a controller or application service.
```

```text
Read: GET one connection builds its DTO from AdditionalFieldsAsServed(connector.GetPredefinedAdditionalFields(connection)). It calls no IConnectionStore member and mutates no tracked entity, so no later SaveChanges in the request scope can persist anything. The served id of a predefined field is the stored id; the served Reference is the connector-resolved one, exactly as today.
```

```text
Write places, all calling the same entity method: (1) POST create, after the licence checks and before store.Add; (2) ConnectionSaveService.Commit, before connectionStore.Update, so the PUT that omits the predefined field keeps the same persisted row and a drifted Reference is corrected in place; (3) a new startup seeder PredefinedAdditionalFieldsSeeder (ISeeder, registered in OrganisationSetupModule next to LevelFreshnessSeeder, not in Program.cs) that reconciles every stored connection once per start, so legacy and restored rows have a row with a stable id before anyone reads them. The Jira sync path keeps its in-memory effect but calls the same entity method instead of its twin loop, so one dedup key exists. The demo data connection is Csv and has no predefined field, so DemoDataService is unchanged.
```

```text
"Refreshed" in this code means the Jira sync path resolving the real flagged field key (SetStoredFieldKeys, then the in-memory registration in CreateWorkItemsFromIssues). It does NOT persist: a driven connector adapter must not write OrganisationSetup data, the resolved key lives in an in-process static cache that a restart empties, and the persisted Reference is therefore only a cache. This is safe because every read serves the resolved Reference by projection and every save and every start reconciles the stored row to it. The persisted Reference may lag the resolved one between a sync and the next save or start; no consumer reads it directly except the list endpoint, which already served stored data before this change.
```

```text
Rejected alternative: project a missing row as a computed field with id 0. Ids matter: rules key on additionalField.{id}, defaults and write-back name fields by id and 0 means none, and a client round-trip of an id-0 predefined field would add a duplicate row on PUT. A missing row is therefore made unreachable in production (create, save, start all reconcile) rather than papered over at read time. Rejected alternative: persist at sync (the adapter writes OrganisationSetup rows and races with saves). Rejected alternative: keep the write in GET behind a flag (the story forbids it).
```

```text
Test seams that bypass the producers: host tests seed Jira connections straight through the repository with no predefined row and relied on the GET writing it. Those seeds are not production paths. The acceptance support that seeds connections (SeedConnection in Slice05PredefinedFieldSpecifications and the equivalent seeds named in impact) registers the predefined field the way create does, by calling the entity method. Assertions that read the PERSISTED row after a GET move to assert it after create or save, or at entity and seeder unit level. Visible production behaviour is unchanged; ConcurrencyToken no longer moves on the first GET (a write that GET used to do), which can only remove a spurious stale-token conflict.
```

```text
Ratchet: new architecture test ConnectionReadsWriteNothingArchitectureTest, read from compiled code with Mono.Cecil like ConnectionSaveArchitectureTest (async state machines and lambdas included): no [HttpGet] action of the API controllers, nor any method of the same controller reachable from it, may reference a member of IConnectionStore (Add, Update, Remove, ApplyConcurrencyTokenForEdit, SaveChanges). Baseline is an inline empty list; nothing may be added to it. The Delete and Put actions legitimately use the store and are not HttpGet.
```

```text
Verification claims and checkers: the stored-row state machine (create, save, sync, read) has no concurrency or fairness claim beyond existing EF optimistic concurrency, so Quint covers its safety invariants (at most one predefined row, stable id, read writes nothing, created implies a row) with quint run, with mutants killed for add-only reconcile and a writing read. TLA+/TLC and Agda are not needed: no temporal or fairness claim and no proof beyond the model. Liveness is not applicable: every operation is a synchronous request or a one-shot start step with no waiting state. Runtime behaviour is DESIGNED_NOT_BUILT until the crafter builds it.
```

```text
Type strength: C# with nullable annotations and TreatWarningsAsErrors; the invalid state (two predefined rows with one DisplayName, or a read that writes) is not excluded by the type system. Constructive exclusion is the single entity method keyed on (IsPredefined, DisplayName), the projection returning detached values, and the architecture rule for the read path. Bypass left open: any code that adds an AdditionalFieldDefinition with IsPredefined=true directly (the PUT payload path creates fields from DTOs, including a client-sent predefined one); the entity method dedups later, and UpdateAdditionalFieldDefinitions already never touches an existing predefined id. Property tests use NUnit with seeded System.Random generators (no PBT library in the test project) and shrink by dropping rows.
```

```text
Fast-lane plan: host-starting classes whose subject changes are Slice05PredefinedFieldTest (on HostUsersStillToMove, also holds the Enforcement rows) and the connection tests named in impact. Rows that move down: the four GET rows of WorkTrackingSystemConnectionControllerTest (missing row added, drifted reference in place, identical reference no write, user field with same name left alone) become unit tests of the entity RegisterPredefinedFields in WorkTrackingSystemConnectionTest; the persisted-after-GET rows of Slice05PredefinedFieldEnforcementTests (stale reference reconciled in place, repeated registration one row, id stable across omitting PUT) become unit tests of RegisterPredefinedFields plus a ConnectionSaveService commit test. Only rows that drive GET or PUT over the wire and need real storage stay host-level. The slice refactor removes from HostUsersStillToMove every class it fully moves.
```

```text
EXAMINE probe for the source-blind examiner: backend-tests ConnectionReadIsReadOnly, backend-tests PredefinedAdditionalFields and backend-tests Slice05PredefinedField (fast, deterministic), plus architecture-rules ConnectionReadsWriteNothing. No new examine command is needed; .nwave/examine.json already declares both commands.
```

##### Constraints

```text
Scope out: frontend, DTO shapes, routes and the Bug 6534 System Admin guard on GET are unchanged. The DTO gains only a constructor overload that takes the served field list; the JSON shape is identical. No schema change, no EF migration.
```

```text
Input bounds: no new input. The predefined list comes from the connector (Jira: exactly one, Flagged; Azure DevOps, Linear, Csv, ServiceNow: none). Connection ids are positive for stored rows and 0 only for an unsaved POST body. No bound on the number of connections the seeder visits; it reads them once per start and saves once, only when something changed.
```

```text
Behaviour-free: existing API, wire-contract and E2E tests stay green unmodified except tests that move with their code (listed in impact). Moves stay separate commits from edits. ARCHITECTURE.md is updated only if it names the GET auto-registration (the crafter checks). No ADR: no cross-context contract or edge changes (OrganisationSetup already depends on TrackerIntegration.Contracts, which holds IWorkTrackingConnectorFactory).
```

##### Reuse

WorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:7

Extend

```text
Already owns AdditionalFieldDefinitions, HoldsStoredField and DisplayNameOfField; the predefined-field get-or-create and the served projection are decisions about its own data, so they live here as RegisterPredefinedFields and AdditionalFieldsAsServed.
```

EnsurePredefinedAdditionalFieldsRegistered

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:48

Replace

```text
Controller private method decides a connection data rule and persists on GET; removed. The loop body moves unchanged into the entity (moved first as a behaviour-preserving prefactoring, then GET stops writing).
```

EnsurePredefinedAdditionalFieldsRegistered

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:248

Replace

```text
In-memory twin of the same rule with the same key; the call site at line 320 calls the entity method so one dedup key exists. GetPredefinedAdditionalFields and the static FieldNames cache stay in the connector.
```

GetPredefinedAdditionalFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IWorkTrackingConnector\.cs\:15

Reuse

```text
Port that names what each tracker contributes; the single source of the wanted list for read, create, save and start.
```

Commit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:51

Extend

```text
The one place a connection edit is committed; it gains IWorkTrackingConnectorFactory (already in TrackerIntegration.Contracts, which OrganisationSetup uses) and registers the predefined fields before connectionStore.Update.
```

CreateNewWorkTrackingSystemConnectionAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:94

Extend

```text
Create already holds IWorkTrackingConnectorFactory and the store; it registers the predefined fields on the new connection before store.Add.
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:20

Extend

```text
Gains a constructor overload taking the served additional field list so GET can serve resolved references without touching the entity; JSON shape unchanged.
```

LevelFreshnessSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/LevelFreshnessSeeder\.cs\:15

CreateNew

```text
No existing seeder reconciles connections. PredefinedAdditionalFieldsSeeder follows the LevelFreshnessSeeder shape (ISeeder in OrganisationSetup.Adapters.Startup, registered in OrganisationSetupModule line 64 area); CategoryListNormalisationSeeder is a data normaliser of another aggregate and cannot own this.
```

ConnectionSaveArchitectureTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs\:14

CreateNew

```text
Same Mono.Cecil technique (reads compiled code, sees async state machines) but a different law: HttpGet actions reach no IConnectionStore member. The existing rule forbids event publishing by the controller and cannot be extended without mixing two laws.
```

AddOrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:64

Extend

```text
Composition point where the sibling startup seeder is registered.
```

PredefinedAdditionalFieldsSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeeder\.cs\:1

CreateNew

```text
No existing seeder reconciles connections; shape follows LevelFreshnessSeeder.
```

WorkTrackingSystemConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemConnectionTest\.cs\:1

Extend

```text
Existing entity test fixture; receives the moved rows.
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:28

Extend

```text
Existing controller fixture; four write rows leave, read-only rows stay.
```

Slice05PredefinedFieldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05PredefinedFieldEnforcementTests\.cs\:34

Extend

```text
Host fixture whose persisted-after-GET rows move down.
```

ConnectionSaveServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:19

Extend

```text
Existing save-service fixture; gains the factory parameter and commit rows.
```

ConnectionSaveAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs\:1

Extend

```text
Constructs ConnectionSaveService; gains the factory parameter.
```

PredefinedAdditionalFieldsSeederTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeederTest\.cs\:1

CreateNew

```text
No seeder test exists; follows the pattern of the other startup seeder tests.
```

HostUsersStillToMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:35

Extend

```text
Ratchet list; moved classes come off.
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:39

Changed

```text
GET drops EnsurePredefinedAdditionalFieldsRegistered and builds the DTO from the served list; connectionStore stays injected for Delete.
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:120

Changed

```text
Create registers predefined fields before store.Add.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Changed

```text
Constructor gains IWorkTrackingConnectorFactory; Commit registers predefined fields. Every construction site changes: ConnectionSaveServiceTest, ConnectionSaveAtThePortTest and the DI registration (resolved by the container, unchanged).
```

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

Changed

```text
Two new public methods; no property, column or EF mapping changes, so no migration and ef-model-unchanged stays clean.
```

connector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:320

Changed

```text
Call site uses the entity method; the private twin is deleted. Sync-path in-memory effect identical (add missing, set Reference).
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:20

Changed

```text
Constructor overload added; existing constructors and JSON shape unchanged (ConnectionReadWireContractTest stays green).
```

module\-registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:64

Changed

```text
Registers the new seeder next to LevelFreshnessSeeder. Program.cs is untouched; seeders run from DatabaseConfigurator.SeedDatabase.
```

demo\-data

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:390

UnchangedCompatible

```text
The demo connection is Csv; Csv contributes no predefined field, so nothing is registered and nothing changes.
```

connector\-port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IWorkTrackingConnector\.cs\:15

UnchangedCompatible

```text
Port signature unchanged; Azure DevOps, Linear, Csv and ServiceNow implementations return none.
```

list\-endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:55

UnchangedCompatible

```text
GET all serves stored rows and never reconciled; unchanged. After startup reconcile its predefined row always exists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:542

Migrated

```text
The four GET rows that assert Update and SaveChanges on GET move to entity unit tests in Models/WorkTrackingSystemConnectionTest.cs; the helper JiraConnectionWithPredefinedFields stays for the new read-only rows.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05PredefinedFieldEnforcementTests\.cs\:34

Migrated

```text
Rows that read the persisted row after a GET move to entity and save-commit unit tests; remaining wire rows keep driving GET and PUT with the seed support registering the row.
```

test\-support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05PredefinedFieldSpecifications\.cs\:32

Changed

```text
SeedConnection registers the predefined field through the entity method, as create does; SeedJiraConnectionWithPredefinedField in the Enforcement file already seeds a row.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs\:1

UnchangedCompatible

```text
Mentions predefined fields; the crafter checks whether its Jira seed has no predefined row and reads one over GET. If so it registers the row like the Slice05 seed; otherwise unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/NamedDependencyLinkAcceptanceTest\.cs\:1

UnchangedCompatible

```text
Same check as the previous row.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionReadWireContractTest\.cs\:16

UnchangedCompatible

```text
Wire shape of the connection read is unchanged and the test must stay green unmodified.
```

host\-test\-ratchet

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:35

Changed

```text
Slice05PredefinedFieldTest and any class the slice fully moves come off the list in the same change.
```

startup\-seeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeeder\.cs\:1

Changed

```text
New file; runs from DatabaseConfigurator.SeedDatabase, no consumer besides the host.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemConnectionTest\.cs\:1

Changed

```text
Receives entity unit and property tests.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:19

Migrated

```text
Construction site gains the factory parameter.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs\:1

Migrated

```text
Construction site gains the factory parameter.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/PredefinedAdditionalFieldsSeederTest\.cs\:1

Changed

```text
New seeder tests.
```

##### Agreement

Served additional field row of a connection \(id\, displayName\, reference\, isPredefined\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:39

Producer

UnchangedCompatible

```text
GET serves the same rows with the stored id and the connector-resolved Reference, now by projection.
```

Served additional field row of a connection \(id\, displayName\, reference\, isPredefined\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:123

Producer

UnchangedCompatible

```text
POST response now carries the predefined row with its stored id, which a later GET used to add; the first GET after create is identical.
```

Served additional field row of a connection \(id\, displayName\, reference\, isPredefined\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:136

Producer

UnchangedCompatible

```text
PUT response is built from the saved entity, which holds the reconciled row.
```

Served additional field row of a connection \(id\, displayName\, reference\, isPredefined\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:55

Consumer

UnchangedCompatible

```text
List endpoint reads stored rows; the startup reconcile and the write places guarantee the row exists; the Reference may lag a sync, as before.
```

Predefined field dedup key \(IsPredefined\, DisplayName\) and in\-place Reference update

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

Producer

Migrated

```text
One owner of the key replaces the controller loop and the connector twin.
```

Predefined field dedup key \(IsPredefined\, DisplayName\) and in\-place Reference update

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:320

Consumer

Migrated

```text
Sync path calls the entity method.
```

Predefined field dedup key \(IsPredefined\, DisplayName\) and in\-place Reference update

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:51

Consumer

Migrated

```text
Commit calls the entity method.
```

Persisted predefined row id used by rules\, defaults and write\-back \(additionalField\.\{id\}\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:51

Consumer

UnchangedCompatible

```text
The reconcile updates the row in place and never deletes or recreates it, so referenced ids stay valid.
```

Frontend and Lighthouse\-Clients read of the connection DTO

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:20

Consumer

UnchangedCompatible

```text
JSON shape and values unchanged; the ConcurrencyToken no longer moves on a first read, which a PUT with the read token only benefits from.
```

##### Not applicable

contract_tests

```text
No wire or persisted shape changes, and producer and consumer ship in one deployable and one commit; the existing ConnectionReadWireContractTest keeps the shape and the slice oracle covers the behaviour. The Clients repo reads an unchanged DTO.
```

##### Boundaries

```text
GET api/latest/worktrackingsystemconnections/{id} (WorkTrackingSystemConnectionController.GetWorkTrackingSystemConnection), plus POST create, PUT save and the startup seed run
```

###### Driven ports

```text
IConnectionReader (read), IConnectionStore (create, save, start only), IWorkTrackingConnectorFactory and IWorkTrackingConnector.GetPredefinedAdditionalFields (the wanted list)
```

```text
API and OrganisationSetup.Application and OrganisationSetup.Adapters.Startup depend on the entity (Models) and on TrackerIntegration.Contracts; the connector adapter depends on the entity only; no adapter writes through IConnectionStore on a read path; the entity depends on nothing outward
```

###### Failures

####### B1

```text
Seeder cannot read or save one connection at start
```

Retry

```text
Warning in the log naming the connection id; the host starts; the next start or the next save repairs the row
```

####### B2

```text
GET for an unknown connection id or a tracker the factory does not know
```

Refusal

```text
Same NotFound or error response as before; nothing is stored
```

##### Observations

```text
The connection DTO served by GET: its additional field rows (id, displayName, reference, isPredefined)
```

List of AdditionalFieldDefinitionDto

```text
Whether the Reference came from the stored row or from the connector-resolved value, and whether a row was stored first; both give the same served value
```

```text
Stored state after a GET: rows of the connection and its ConcurrencyToken as read back through the repository
```

WorkTrackingSystemConnection snapshot

```text
Nothing about the served value; this observation exists to prove the read changed no stored byte
```

```text
Stored predefined rows after create, save or start
```

List of AdditionalFieldDefinition where IsPredefined

```text
The order of rows and the order of the operations that produced them
```

##### Equality

served connection additional fields

```text
Two served fields are equal when id, displayName, reference and isPredefined are equal; list order is the stored order. Reference equality is under the connector resolution in force at the read, not the stored Reference.
```

stored connection after a read

```text
Equal when every stored column, child row and the ConcurrencyToken are equal before and after the read.
```

##### Constructors

RegisterPredefinedFields

bool WorkTrackingSystemConnection\.RegisterPredefinedFields\(IEnumerable\<AdditionalFieldDefinition\> wanted\)

AdditionalFieldsAsServed

IReadOnlyList\<AdditionalFieldDefinition\> WorkTrackingSystemConnection\.AdditionalFieldsAsServed\(IEnumerable\<AdditionalFieldDefinition\> wanted\)

PredefinedAdditionalFieldsSeeder\.Seed

Task PredefinedAdditionalFieldsSeeder\.Seed\(\)

##### Laws

###### L1

```text
RegisterPredefinedFields is idempotent and never duplicates: for any stored fields and any wanted list, after one call a second call returns false and changes nothing, and at most one predefined row per DisplayName exists; a user field with the same DisplayName is left alone; an existing predefined row keeps its Id and has the wanted Reference.
```

Invariant

Domain

WorkTrackingSystemConnection

###### Treatment

Broad

###### Generator

```text
Connections with 0..6 stored fields (mixed predefined and user, same and different DisplayNames, any Reference text) and wanted lists of 0..3 fields with random References
```

at most 6 stored and 3 wanted\, 200 cases

fixed seed per run printed on failure\, System\.Random

###### Must include

```text
no predefined row
```

```text
predefined row with stale Reference
```

```text
user field sharing the predefined DisplayName
```

```text
already identical row
```

None.

```text
drop one stored field at a time then one wanted field until the failure no longer reproduces
```

```text
A reference model that rebuilds the expected list from the wanted fields keyed on (IsPredefined, DisplayName), compared to the actual stored list and the returned flag
```

```text
An add-only registration keyed on Reference, a delete-and-recreate registration, or one that returns true on a second call
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

###### L2

```text
AdditionalFieldsAsServed is pure: the entity is unchanged after the call, served ids equal stored ids for stored rows, every served predefined Reference equals the wanted one, and non-predefined fields are served as stored.
```

Invariant

Domain

WorkTrackingSystemConnection

###### Treatment

Broad

###### Generator

```text
Same connections and wanted lists as the registration law
```

at most 6 stored and 3 wanted\, 200 cases

fixed seed per run printed on failure

###### Must include

```text
stale Reference
```

```text
no predefined row
```

None.

```text
drop one field at a time
```

```text
Deep copy of the entity taken before the call compared field by field after it
```

```text
A projection that assigns the resolved Reference onto the tracked row, or one that invents a row with id 0
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

###### L3

```text
Serving equals registering: for any connection, the fields AdditionalFieldsAsServed returns equal the stored fields that RegisterPredefinedFields would leave on a copy, except that a missing predefined row is not served.
```

Refinement

Domain

WorkTrackingSystemConnection

###### Treatment

Finite

###### Cases

```text
stored row stale: served Reference resolved, id stored
```

```text
stored row identical: served equal to stored
```

```text
two reads in a row: equal lists
```

```text
user field same name: both served, user Reference untouched
```

```text
non-Jira tracker, empty wanted: stored fields served as stored
```

```text
Five singular states cover the branches; the broad domain is covered by the two entity properties above
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

###### L4

```text
A GET reaches no store member and persists nothing: with a strict store mock any call fails and the stored connection is identical before and after.
```

Invariant

Adapter

WorkTrackingSystemConnectionController

###### Treatment

Finite

###### Cases

```text
no predefined row
```

```text
stale Reference
```

```text
identical row
```

```text
non-Jira connection
```

```text
Finite stored states; the whole-scope guarantee for future actions is the architecture rule
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

###### L5

```text
Create, save and start each leave exactly one predefined row for a Jira connection with a stable id: a PUT that omits the field keeps the same persisted row and Id; a PUT after a sync corrects the Reference in place; the seeder on a legacy connection adds the row once and a second run changes nothing.
```

RoundTrip

Application

ConnectionSaveService

###### Treatment

Finite

###### Cases

```text
create then GET: one row, id from create
```

```text
PUT omitting the predefined field: same id, one row
```

```text
PUT after sync to resolved key: same id, resolved Reference
```

```text
legacy row-less connection: seeder adds one row; second run no write
```

```text
non-Jira connection: nothing added anywhere
```

```text
Singular operation sequences over a closed set of three write places
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

##### Refuted

None.

##### Claims

###### C1

```text
A read of one connection changes no stored byte and serves the same additional fields as before.
```

```text
A read that persists changes data without an actor, races with saves and can duplicate or churn predefined rows that rules and write-back reference by id.
```

WorkTrackingSystemConnectionController

```text
GET with a stored connection id of any tracker and any stored predefined state (missing, stale, identical)
```

AdditionalFieldsAsServed

Connection settings page\, Lighthouse\-Clients\, rules keyed on additionalField\.\{id\}

```text
GET response body and repository snapshot before and after
```

```text
A future controller or service that adds an IConnectionStore call to an HttpGet path; caught by the architecture rule. A missing predefined row served as absent: possible only for rows created outside create, save and start (test seeds, direct SQL).
```

###### C2

```text
Every Jira connection reachable in production has exactly one predefined row with a stable id before it is read.
```

```text
A row-less connection would serve no flagged field, hiding the blocked-item flag source.
```

WorkTrackingSystemConnection

```text
A new connection from POST, a PUT save, any stored connection at process start
```

RegisterPredefinedFields

GET\, list endpoint\, sync path

```text
Stored predefined rows after create, save and start
```

```text
Direct database writes, a restore while running, or a connection created by a future path that skips the entity method; the next save or start repairs it.
```

##### States

Admitted

```text
Jira connection with one predefined row, Reference equal or stale versus the resolved one
```

WorkTrackingSystemConnection

Admitted

```text
Non-Jira connection with no predefined row
```

WorkTrackingSystemConnection

Excluded

```text
Two predefined rows with the same DisplayName on one connection
```

WorkTrackingSystemConnection

Excluded

```text
A GET that changes any stored byte
```

WorkTrackingSystemConnectionController

Unknown

```text
Jira connection with no predefined row between a bypassing writer and the next save or start; served as no flagged field, never as id 0
```

WorkTrackingSystemConnection

##### Models

Quint

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

###### Properties

atMostOneRow

Invariant

```text
At most one predefined row is stored
```

WorkTrackingSystemConnection\.RegisterPredefinedFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

idStable

Invariant

```text
Only one row id is ever issued, so a save never churns the id
```

WorkTrackingSystemConnection\.RegisterPredefinedFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

noReadWrites

Invariant

```text
A read never writes stored state
```

WorkTrackingSystemConnectionController\.GetWorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:39

createdMeansRow

Invariant

```text
Once created or saved, exactly one row exists
```

WorkTrackingSystemConnectionsController\.CreateNewWorkTrackingSystemConnectionAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:94

servedHasRowId

Invariant

```text
A served predefined field carries an id that was issued by a stored row
```

WorkTrackingSystemConnection\.AdditionalFieldsAsServed

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

###### Atoms

State

rows

WorkTrackingSystemConnection\.AdditionalFieldDefinitions

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:21

None.

State

cache

JiraWorkTrackingConnector\.FieldNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:33

None.

Action

reconcile

WorkTrackingSystemConnection\.RegisterPredefinedFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:125

None.

Action

sync

JiraWorkTrackingConnector\.SetStoredFieldKeys

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:1758

None.

Action

readOne

WorkTrackingSystemConnectionController\.GetWorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:39

None.

###### Assumptions

```text
One Jira connection with one predefined name
```

```text
The cache resolves default first and the real key after the first sync
```

```text
Requests and the start step are serialised; concurrent saves are covered by existing EF optimistic concurrency
```

###### Mutants

######## N1

```text
reconcile adds a second row instead of updating in place (add-only keyed on Reference)
```

###### Kills

atMostOneRow

idStable

######## N2

```text
the read writes (flag set by readOne)
```

###### Kills

noReadWrites

##### Closure

```text
Read of one connection writes nothing
```

Safety

Pass

DesignedNotBuilt

```text
Quint invariants noReadWrites, atMostOneRow, idStable hold in quint run (2000 samples, 12 steps) and the two mutants are killed; the architecture rule makes the HttpGet path unable to reach IConnectionStore
```

###### Evidence

docs\/feature\/story\-6540\-connection\-read\-only\/model\/connection\_read\_only\.qnt

```text
Served predefined field of a connection
```

Inhabitation

Pass

DesignedNotBuilt

```text
Input POST body or stored connection -> RegisterPredefinedFields (create, Commit, PredefinedAdditionalFieldsSeeder.Seed) -> stored row with id -> AdditionalFieldsAsServed -> GET body; no cycle
```

###### Evidence

None.

```text
Served predefined field of a connection
```

PublicReachability

Pass

DesignedNotBuilt

```text
Public ports: GET api/latest/worktrackingsystemconnections/{id} for the read, POST and PUT of the same resource for the writes, process start for the seeder; entity methods are reached from each in the files named in impact
```

###### Evidence

None.

```text
Read and register operations
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: every operation is one synchronous request or one start step that returns; there is no waiting or retry state to make progress in, so no temporal or fairness claim exists
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption: the connector resolution is the same at read time as at the last save (negated: a sync resolved the real key after the last save)
```

```text
GET serves the resolved Reference with the stored id
```

```text
The stored Reference lags until the next save or start; the list endpoint shows the stored one as it always did
```

```text
A GET that writes the corrected Reference; a duplicate row; a changed id
```

```text
Persisted Reference is a cache that can lag; owner: the entity method on next save or start
```

WorkTrackingSystemConnection

###### Y2

Stressor

```text
Assumption: every connection comes through create, save or start (negated: a row-less Jira connection from a restore, direct SQL or a test seed)
```

```text
Nothing is written by the read
```

```text
Served with no flagged field until the next save or start repairs it
```

```text
A computed id-0 field; a write at read time
```

```text
A bypassing writer leaves a visible gap; owner: PredefinedAdditionalFieldsSeeder at the next start
```

PredefinedAdditionalFieldsSeeder

###### Y3

Stressor

```text
Assumption: the process lives long enough to hold its resolution cache (negated: restart between sync and read)
```

```text
GET shows the stable default Reference then, as it did before this change
```

```text
Reference flips between default and resolved with the cache, as before
```

```text
A persisted flip caused by a read
```

```text
Existing behaviour, unchanged; owner: JiraWorkTrackingConnector.FieldNames
```

JiraWorkTrackingConnector

###### Y4

SinglePointOfFailure

```text
The seeder runs once per start and a failure there must not stop the host
```

```text
The host starts and serves
```

```text
Rows stay missing until the next save or start; logged
```

```text
A failed seed that aborts start or half-writes a connection
```

```text
Seeder wraps each connection in its own try and one SaveChanges per connection; owner: PredefinedAdditionalFieldsSeeder
```

PredefinedAdditionalFieldsSeeder

###### Y5

Bypass

```text
PUT payload creating a predefined row through UpdateAdditionalFieldDefinitions (client sends IsPredefined true with id 0)
```

```text
One predefined row per name
```

```text
The entity method dedups on the same Commit before store.Update
```

```text
Two rows after the save
```

```text
Order matters: Commit registers after the controller merged fields; the entity key collapses a client-added predefined row only if it matches an existing one; owner: ConnectionSaveService
```

ConnectionSaveService

###### Y6

Stressor

```text
Second stressor set walked over the finished design: two admins read while a third saves, a restore at runtime, a Csv-to-Jira switch, a read racing the seeder at start
```

```text
Each read serves a consistent view
```

```text
A read at start may precede the seeder run; it serves the stored rows
```

```text
Any read-triggered write
```

```text
Walkthrough only, not executed: reads take no store path so none of them can interact with the writers; saves keep EF optimistic concurrency; owner: WorkTrackingSystemConnectionController
```

WorkTrackingSystemConnectionController

##### Architectural tests

###### T1

```text
No HttpGet action, nor any method of its controller reachable from it, references IConnectionStore.Add, Update, Remove, ApplyConcurrencyTokenForEdit or SaveChanges; inline empty baseline that may not grow
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionReadsWriteNothingArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ConnectionReadsWriteNothingArchitectureTest
```

##### Contract tests

None.

## ADRs

None.
