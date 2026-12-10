# Architecture brief: story\-6787\-access\-aggregates

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Layer Domain: each Access rule is one small type in Lighthouse.Backend.Modules.Access.Domain that holds no database and no other context; it reaches Models types and the base library only. It answers from values handed in: RoleInScope, LastSystemAdminPolicy, BootstrapPolicy, GroupRuleUniquenessPolicy, UserWithPermissions, ApiKeyWithPermissions.
```

#### D2

```text
Layer Application: RbacAdministrationService and ApiKeyService read the rows, ask the Domain type, then write; the only operations are read, ask, write. A refusal comes back before any write as the same RbacOperationResult, code and text as today. No type is registered in AccessModule and no interface is added: each is built with new by its caller.
```

#### D3

```text
Layer Adapter: the controllers keep their mapping of results to statuses. Only ApiKeyController changes, because it decides role and scope and the key name itself today. No EF mapping, navigation, migration, model snapshot or registration changes.
```

#### D4

```text
Carriers: a decision is an RbacOperationResult (Models.Authorization) from the policies, a RoleInScope or nothing from the role question, and a PermissionRowChange (rows to add, rows to remove) from UserWithPermissions. Effects stay on LighthouseAppContext in RbacAdministrationService and ApiKeyService. Errors are RbacOperationErrorCodes, with no new code. There is no per-process state.
```

#### D5

```text
Rejected: an EF collection on UserProfile or ApiKey (a key whose rows were not loaded would read as a full key), splitting RbacAdministrationService (its interface is pinned member by member), a System Administrators aggregate, a domain event, an interface per policy. Cost accepted: the caller must hand in the rows it read.
```

#### D6

```text
Checkers: no model for role in scope, the policies and the row changes: no shared state, protocol or crash window is claimed; every one is a finite table or a count, enumerated in full by NUnit. No model for two simultaneous removals: the maintainer decided to ignore that case, so no claim is made about it. Agda and TLA+ cover no claim here.
```

#### D7

```text
No property-based test: role in scope and the key entry are closed finite tables, enumerated exhaustively; the counts are covered at their boundary of 0, 1 and 2.
```

### Constraints

#### K1

```text
Existing RBAC tests stay unmodified in every slice. Every route, status, message, table and column stays, with two visible differences only: removing the user who is the last stored System Admin is refused with 400, and a person with two System Admin rows can be demoted.
```

#### K2

```text
Reading access (EffectiveAccess) and listing rows stay on the raw rows and are not edited. Rows that already break a rule still load, list, grant nothing and can be removed; RoleInScope is built only when something is written.
```

#### K3

```text
No rule or list is loosened. The one list that grows is AccessDomain in Architecture/AccessAndLicensingMembership.cs, by exactly the types the slice creates; it is compared with the compiled code both ways, so each slice edits it in its craft. No HostUsersStillToMove entry changes: no touched test starts a host.
```

#### K4

```text
IRbacAdministrationService and IApiKeyService keep every signature; ClaimsDrivenRbacAdministrationService, the only hand-written implementation of IRbacAdministrationService in the tests, and every Moq double follow nothing.
```

#### K5

```text
Unit numbers carry no bound: any int is accepted today for a Team, a Portfolio or a key entry, and no check that the unit exists is added.
```

#### K6

```text
Each slice's oracle is one new file that holds its own scenario on ServicePortHarness, names no type that does not exist yet (the missing type is found by name in the compiled code), and is never edited by a later slice. It declares no support file.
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
Producer and consumers of every touched port ship in one deployable and change in one commit; the answers that clients read keep their shape, status and text.
```

### Boundaries

```text
IRbacAdministrationService and the API key controller action CreateApiKey, built in process with no host
```

#### Driven ports

```text
LighthouseAppContext (UserPermissions, RbacGroupMappings, ApiKeyPermissions)
```

```text
IApiKeyPermissionStore and IApiKeyRepository
```

```text
API to Access Application to Access Domain to Models; the Domain reaches nothing else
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

None.

### States

Admitted

```text
A stored row that breaks a rule (for example a System Admin row with a unit number, or Admin on all on a Team): it loads, lists, grants nothing and can be removed.
```

None.

Unknown

```text
No System Admin left after two removals or demotions at the same moment: ignored on purpose, no token on the admins' rows.
```

maintainer

### Models

None.

### Closure

```text
The Access rule types
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: every rule is a synchronous answer from values handed in, so nothing has to happen eventually.
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
A caller writes a permission row without asking the rule type, as RbacAdministrationService can, since the rows stay plain entities
```

```text
Reading access ignores a row that breaks a rule
```

```text
A dead row that grants nothing
```

```text
A row that widens access
```

```text
The compiled-code check that only RbacAdministrationService reads the permission tables (AccessTablesSingleReaderArchUnitTest) and the port tables of S1
```

crafter

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs

Create

```text
The one home of which role fits which scope
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

```text
Asks RoleInScope at its three checks and at unit removal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs

Extend

```text
Asks RoleInScope; its own table goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
RoleInScope joins the Access Domain list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/RoleInScopeTest\.cs

Create

```text
The type alone: one table per caller, and the requirement to give each
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RoleInScopeHasOneHomeTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On an in-process database with no host: create an API key, set a Team and a Portfolio member's role, create and change a group rule, with every role, scope and number; and read the compiled production code.
```

```text
Exactly today's combinations are accepted, written out; each refusal has today's status, code and text and stores nothing; Viewer on all units is refused for a key, Admin on all is refused for a key and a member; the System Admin key with a number is stored with that number; a 403 on entry 1 wins over an invalid entry 2. RoleInScope exists on the Access Domain list and both callers reach it.
```

```text
The type is missing or a caller keeps its own table (how it fails today); or the table answers a key or a member from the group rule's column, or strips the number from a System Admin key.
```

##### Promises

P1

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
RoleInScope is a value object with a private constructor: a role together with the organisation, all units, or one unit named by a UnitId. Its one table: System Admin on the organisation; Viewer or Admin on all (UnitAdmin) on all units, answered by asking AppliesTo; on one unit Viewer or the admin role of that unit, which comes from its place (the leaf gives Team Admin, above it Portfolio Admin).
```

```text
RoleInScope has one question per caller, each true with a RoleInScope or false: for a member, a UnitId and a role, so all units cannot be asked; for a group rule, a PermissionRule over all three scopes; for an API key entry, a PermissionRule over the organisation or one unit only. It also answers which RbacGuardRequirement a caller must meet to give it, which replaces the key controller's table, and whether a scope is the organisation, which unit removal asks (RbacAdministrationService:855, same answer as today for every scope).
```

```text
The refusal texts stay with the callers, since each caller words its own: member, group rule and key entry. AuthorizationController keeps its two texts for an unknown role word (lines 199 and 278) and is not edited.
```

```text
An API key entry for System Admin with a unit number: the question for a key ignores the number, so the entry is accepted, and ApiKeyService stores the entry as sent. RoleInScope never rewrites the entry: taking the number away would turn that dead key into a System Admin key.
```

```text
The key controller keeps judging entry by entry: valid first, then may the caller give it. So 403 on entry 1 wins over 400 on entry 2.
```

##### Constraints

```text
No load changes: the role question is answered before any read, as today.
```

```text
The all-units trap is pinned by literal rows: for a key, Viewer on all units and Admin on all on all units, each with and without a number, are refused with the key text and no key is stored; for a member, Admin on all is refused on a Team and on a Portfolio, and the Viewer row that is stored names that unit. The member port has no scope parameter, so Viewer on all units cannot be sent to it.
```

##### Reuse

RoleInScope

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs\:1

CreateNew

```text
Four copies decide this today (RbacAdministrationService 725, 771, 1360 and ApiKeyController 91) and none can serve the others: each takes a different set of scopes.
```

AppliesTo

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/AppliesTo\.cs\:29

Reuse

```text
It already decides which roles a rule on all units may give; RoleInScope asks it.
```

StoredUnitKind

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StoredUnitKind\.cs\:15

Reuse

```text
It already turns a stored Team or Portfolio scope into a UnitId, which says whether it is the leaf.
```

RbacAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:723

Extend

```text
The member, group rule and unit removal checks ask RoleInScope instead of deciding.
```

ApiKeyController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs\:91

Extend

```text
Its private table goes; it asks RoleInScope and keeps order and texts.
```

RoleInScopeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/RoleInScopeTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

AccessDomain

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Extend

```text
It is the one list of Access Domain types, compared with the compiled code both ways.
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:725

Changed

```text
Lines 725, 771, 855, 1093, 1157 and 1360 ask RoleInScope; codes and texts stay.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs\:52

Changed

```text
MapScopeEntryToRequirement goes.
```

architecture list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Changed

```text
RoleInScope joins AccessDomain; without it the membership test names the new type.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AuthorizationController\.cs\:202

UnchangedCompatible

```text
Same codes and texts from the member calls.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/ViewerOnAllAtThePortTest\.cs\:253

UnchangedCompatible

```text
The group rule table over every role, scope and unit keeps its answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ApiKeyControllerTest\.cs\:143

UnchangedCompatible

```text
It builds the controller with the same two ports and pins the requirement per entry and the invalid pairs.
```

architecture rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:88

UnchangedCompatible

```text
The API may reach the Access Domain, so the key controller asking RoleInScope needs no list entry.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/RoleInScope\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/RoleInScopeTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes: routes, request and answer shapes, codes and texts stay.
```

prefactoring

```text
RbacAdministrationService.cs, ApiKeyController.cs and AccessAndLicensingMembership.cs each hold one top-level type, so nothing moves in any of them. RoleInScope.cs and RoleInScopeTest.cs are new with one type each.
```

##### Boundaries

```text
IRbacAdministrationService (member roles, group rules) and ApiKeyController.CreateApiKey over it, built in process with no host
```

###### Driven ports

```text
LighthouseAppContext
```

```text
IApiKeyRepository and IApiKeyPermissionStore
```

```text
API to Access Application to Access Domain to Models; the Domain reaches nothing else
```

###### Failures

####### B1

```text
The role does not fit the scope for this caller
```

Refusal

```text
400 with the caller's own text; nothing is stored
```

##### Observations

```text
Per caller, the accepted role, scope and number combinations, and the code and text of each refusal
```

RbacOperationResult or IActionResult with the stored row

```text
Which type decided; the compiled-code check sees that
```

##### Equality

The role question per caller

```text
Two answers are equal when they accept the same combinations and refuse the rest with the same status, code and text, and store the same row.
```

##### Constructors

RoleInScope

one question per caller\: member\(UnitId\, UserRole\)\, group rule\(PermissionRule\)\, API key entry\(PermissionRule\) \-\> bool\, out RoleInScope\?

##### Laws

###### L1

```text
For an API key entry exactly these are accepted: System Admin on the organisation with or without a number, Team Admin and Viewer on a Team with a number, Portfolio Admin and Viewer on a Portfolio with a number.
```

Invariant

Domain

RoleInScope

###### Treatment

Finite

###### Cases

```text
Every role including an undefined one, every scope, with and without a number; the accepted ones equal the written-out list
```

```text
Viewer on all units, no number: refused with API key scope entry is invalid.
```

```text
System Admin on the organisation with number 5: accepted and stored with number 5
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L2

```text
A group rule accepts System Admin on the organisation without a number, Viewer and Admin on all on all units without a number, Team Admin or Viewer on a Team and Portfolio Admin or Viewer on a Portfolio with a number, when created and when its role is changed.
```

Invariant

Domain

RoleInScope

###### Treatment

Finite

###### Cases

```text
Every role, scope and number when created; each refusal says Role is invalid for the provided scope.
```

```text
Changing a Team rule to Portfolio Admin is refused with the same text and the stored role stays
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L3

```text
A member of a unit holds Viewer or that unit's admin role and nothing else.
```

Invariant

Domain

RoleInScope

###### Treatment

Finite

###### Cases

```text
Team: Team Admin and Viewer accepted; System Admin, Portfolio Admin, Admin on all and an undefined role refused with Role is invalid for team scope.
```

```text
Portfolio: Portfolio Admin and Viewer accepted; System Admin, Team Admin, Admin on all and an undefined role refused with Role is invalid for portfolio scope.
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

##### Refuted

```text
One shared check of role against scope serves every caller.
```

```text
The callers take different scopes, so the question must name its caller.
```

```text
Viewer on all units is valid for a group rule and must be refused for an API key.
```

##### Claims

###### C1

```text
An API key entry or a member cannot hold a role on all units
```

```text
A key or a person would reach every Team and Portfolio
```

RoleInScope

```text
Role, scope and number from the request body
```

RoleInScope

ApiKeyController\.CreateApiKey and RbacAdministrationService

```text
400 with the caller's text and no stored row
```

```text
ApiKeyService called directly stores the entries it is handed; its only caller is the controller that asks first. A hand-written row grants nothing, because reading ignores it.
```

##### States

Excluded

```text
A RoleInScope whose role does not fit its scope.
```

None.

##### Models

None.

##### Closure

```text
RoleInScope
```

Safety

Pass

DesignedNotBuilt

```text
Private constructor; every combination of the closed enums is enumerated per caller with literal answers.
```

###### Evidence

None.

```text
RoleInScope
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each accepted combination builds one value, written out in the table.
```

###### Evidence

None.

```text
RoleInScope
```

PublicReachability

Pass

DesignedNotBuilt

```text
CreateApiKey, SetTeamMemberRoleAsync, SetPortfolioMemberRoleAsync, CreateGroupMappingAsync and UpdateGroupMappingRoleAsync all ask it.
```

###### Evidence

None.

##### Risks

###### Y2

Stressor

```text
A new role or scope is added to the enums
```

```text
Every caller refuses it until it is placed in the one table
```

```text
A refusal
```

```text
Accepted by default
```

```text
The exhaustive tables fail until the value is placed
```

crafter

##### Architectural tests

###### T1

```text
RoleInScope is on the Access Domain list and in the compiled Access Domain, and RbacAdministrationService and ApiKeyController both reach it. Today the type is missing, so this fails and names it. That neither caller answers differently from it is shown by the literal key and member rows, not by the compiled code.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RoleInScopeHasOneHomeTest"
```

###### T2

```text
The Access Domain holds exactly the listed types and reaches only Models and the base library.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/LastSystemAdminPolicy\.cs

Create

```text
The last one stays, counted by person
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/LastSystemAdminPolicyTest\.cs

Create

```text
The policy alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/BootstrapPolicy\.cs

Create

```text
When the first may be claimed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/BootstrapPolicyTest\.cs

Create

```text
The policy alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicy\.cs

Create

```text
A group rule only once
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicyTest\.cs

Create

```text
The policy alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

```text
Asks the three policies
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
The policies join the Access Domain list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SystemAdminAndGroupRulePoliciesTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On an in-process relational database with no host: remove a user through AuthorizationController.DeleteUser over the real service, remove the role, claim the first role, add and change a group rule; and read the compiled production code.
```

```text
Removing the only stored System Admin answers 400 Cannot remove the last System Admin. and the user and row stay, also when that person has two rows or asks for themselves; with a second admin it answers 204. A person with two System Admin rows is demoted to none when another admin exists and refused when not. The claim is refused with A System Admin already exists. while one is stored; a duplicate rule with This group already has this role here. The three policies exist and the service reaches them.
```

```text
Today removing the only admin succeeds, demoting a person with two rows throws, and the three types are missing. A policy that counts rows lets the last person with two rows go.
```

##### Promises

P2

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
LastSystemAdminPolicy is built from the user id of each stored System Admin row and answers one question, may this person stop being a System Admin: success when the person holds none of the rows or when another person holds one, else LastSystemAdmin with Cannot remove the last System Admin. It counts persons, so two rows of one person are one admin.
```

```text
The service port asks it, not the controller: RbacAdministrationService.RevokeSystemAdminAsync and DeleteUserAsync, the latter after the user is found and before any row is removed. AuthorizationController.DeleteUser already answers 404 for UserNotFound and 400 with the result's text for every other refusal (line 160), so the text reaches the client with no controller change and no new signature.
```

```text
The persons are read once: one query for the user ids of the System Admin rows, with the filter HasSystemAdminAsync uses. Removing the role still makes two reads; removing a user gains one read. Nothing is read per row.
```

```text
Removing the role removes every System Admin row of the person, where SingleOrDefault answered 500 on two. An emergency admin in the configuration does not lift the refusal, and neither does an SSO group that gives System Admin, as today.
```

```text
BootstrapPolicy is built from two facts, an emergency admin is configured and a System Admin is stored, and answers whether the first role is open to claim, and the claim's refusal AlreadyBootstrapped with A System Admin already exists. The claim, the summary, the System Admin or bootstrap check and the enforcement gate ask it. RbacAdministrationService still skips the stored read when an emergency admin is configured, since the answer is then closed either way.
```

```text
GroupRuleUniquenessPolicy is built from the rules the group already has (PermissionRule values read by group value) and answers for adding a rule and for changing a rule's role; a rule saved with its own role is fine, even with a twin. The refusal stays DuplicateGroupMapping with This group already has this role here. Group value required stays in RbacAdministrationService.
```

##### Constraints

```text
The order of answers stays: user not found before the last-System-Admin refusal when removing a user; mapping not found, then role in scope, then duplicate for a group rule.
```

```text
The loads of three write calls change, so the slice runs every class under API/Integration/FastWithManyFeatures and records the runs.
```

##### Reuse

LastSystemAdminPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/LastSystemAdminPolicy\.cs\:1

CreateNew

```text
The count sits inside one method of RbacAdministrationService (552), counts rows, and removing a user has no check at all; a rule over all users has no owner.
```

BootstrapPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/BootstrapPolicy\.cs\:1

CreateNew

```text
The rule is spread over two private methods of RbacAdministrationService (1414, 1420) that also read the database.
```

GroupRuleUniquenessPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicy\.cs\:1

CreateNew

```text
The rule is a query plus an own-role test in RbacAdministrationService (1164, 1377), so it cannot be tested without a database.
```

RbacOperationResult

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Authorization\/RbacOperationResult\.cs\:3

Reuse

```text
It already carries code and text; the policies return it.
```

RbacAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:538

Extend

```text
It reads, asks the policies and writes.
```

LastSystemAdminPolicyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/LastSystemAdminPolicyTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

BootstrapPolicyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/BootstrapPolicyTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

GroupRuleUniquenessPolicyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicyTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

AccessDomain

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Extend

```text
It is the one list of Access Domain types, compared with the compiled code both ways.
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:569

Changed

```text
DeleteUserAsync asks LastSystemAdminPolicy before removing anything; RevokeSystemAdminAsync, the claim and the group rule writes ask theirs.
```

architecture list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Changed

```text
The three policies join AccessDomain.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AuthorizationController\.cs\:149

UnchangedCompatible

```text
The only production caller of DeleteUserAsync; its last line already answers 400 with the text.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettings\.tsx\:235

UnchangedCompatible

```text
Any failure shows its fixed text; the maintainer keeps it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:1333

UnchangedCompatible

```text
DeleteUserAsync_ExistingUserWithMultiplePermissions stores System Admin rows for persons 42 and 43 and removes 42, so another person remains and it stays green.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:1408

UnchangedCompatible

```text
An unknown user is still not found, asked before the policy.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:1951

UnchangedCompatible

```text
The user holds no System Admin row, so the policy lets the removal through although no System Admin is stored.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:97

UnchangedCompatible

```text
The last-System-Admin refusal keeps its code; its sibling at 1927 keeps two persons.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AuthorizationControllerTest\.cs\:388

UnchangedCompatible

```text
The three DeleteUser tests mock the port and pin 204, 403 and 404, which stay.
```

test double

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ClaimsDrivenRbacAdministrationService\.cs\:142

UnchangedCompatible

```text
The interface does not change; it always answers success.
```

test helper

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ViewerEmbedTestHost\.cs\:423

UnchangedCompatible

```text
DeleteViewerAsync removes people who hold no System Admin row (S14_ViewerEmbedSubjectValidatorTests, RemovedPersonEmbedSkeletonTest).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs\:31

UnchangedCompatible

```text
It pins when the first claim is open; same answers.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/LastSystemAdminPolicy\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/LastSystemAdminPolicyTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/BootstrapPolicy\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/BootstrapPolicyTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicy\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/GroupRuleUniquenessPolicyTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

##### Agreement

DeleteUserAsync may refuse with LastSystemAdmin

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:569

Producer

Migrated

```text
Gains a refusal the result type and its code already carry.
```

DeleteUserAsync may refuse with LastSystemAdmin

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AuthorizationController\.cs\:149

Consumer

UnchangedCompatible

```text
Maps every refusal other than not found to 400 with the text.
```

DeleteUserAsync may refuse with LastSystemAdmin

Lighthouse\.Frontend\/src\/services\/Api\/RbacService\.ts\:237

Consumer

UnchangedCompatible

```text
A failed call rejects, and the page shows Failed to remove user.
```

DeleteUserAsync may refuse with LastSystemAdmin

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ViewerEmbedTestHost\.cs\:423

Consumer

UnchangedCompatible

```text
Removes viewers only.
```

##### Not applicable

prefactoring

```text
RbacAdministrationService.cs and AccessAndLicensingMembership.cs each hold one top-level type, so nothing moves in either. The six other files are new with one type each.
```

##### Boundaries

```text
IRbacAdministrationService (remove a user, remove or claim System Admin, group rules) and AuthorizationController.DeleteUser over it, built in process with no host
```

###### Driven ports

```text
LighthouseAppContext
```

```text
API to Access Application to Access Domain to Models; the Domain reaches nothing else
```

###### Failures

####### B2

```text
Removing or demoting the only person who is a stored System Admin
```

Refusal

```text
LastSystemAdmin, Cannot remove the last System Admin.; the user and every row stay
```

##### Observations

```text
The result of removing a user, removing the role, claiming the first role, and adding or changing a group rule, with the rows left stored
```

RbacOperationResult\, and IActionResult for removing a user

```text
Two requests at the same moment
```

##### Equality

The last\-System\-Admin answer

```text
Two sets of stored rows are equal when they name the same persons, however many rows each person has.
```

##### Constructors

LastSystemAdminPolicy

\(user id of each System Admin row\) \-\> removing\(user id\) \-\> RbacOperationResult

BootstrapPolicy

\(emergency admin configured\, System Admin stored\) \-\> open\?\, claim\(\) \-\> RbacOperationResult

GroupRuleUniquenessPolicy

\(rules the group has\) \-\> adding\(rule\)\, changing\(own rule\, role\) \-\> RbacOperationResult

##### Laws

###### L4

```text
A person may stop being a System Admin only if they are none or another person is one.
```

Invariant

Domain

LastSystemAdminPolicy

###### Treatment

Finite

###### Cases

```text
No admin stored: anyone may be removed
```

```text
One person with one row: refused
```

```text
One person with two rows: refused
```

```text
Two persons, one of them with two rows: either may be removed
```

```text
Someone who is no admin while one is stored: may be removed
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L5

```text
The first System Admin may be claimed only while none is stored and none is configured.
```

Invariant

Domain

BootstrapPolicy

###### Treatment

Finite

###### Cases

```text
Neither: open
```

```text
Stored: refused with A System Admin already exists.
```

```text
Configured: refused
```

```text
Both: refused
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L6

```text
A group has one role on one scope once; saving a rule with its own role is fine.
```

Invariant

Domain

GroupRuleUniquenessPolicy

###### Treatment

Finite

###### Cases

```text
Adding an equal rule: refused with This group already has this role here.
```

```text
Adding the same role on another unit: fine
```

```text
Changing to a role a sibling rule has here: refused
```

```text
Saving a twin with its own role: fine
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

##### Refuted

```text
More than one System Admin row means another admin remains.
```

```text
The carrier was a number of rows; the rule is about persons.
```

```text
One person with two rows, which the unique index admits because an empty scope counts as distinct: the count is 2 and demoting them leaves none.
```

##### Claims

###### C2

```text
One request cannot remove the last stored System Admin
```

```text
With none left and no emergency admin, anyone signed in can claim the role
```

LastSystemAdminPolicy

```text
The user id to demote or remove
```

LastSystemAdminPolicy

RbacAdministrationService\.RevokeSystemAdminAsync and DeleteUserAsync

```text
400 Cannot remove the last System Admin., and the user and the row are still stored
```

```text
Two requests at the same moment (ignored by the maintainer); a row deleted by hand in the database
```

##### States

Excluded

```text
One request leaves the instance with no stored System Admin where there was one.
```

None.

##### Models

None.

##### Closure

```text
The last System Admin, one request at a time
```

Safety

Pass

DesignedNotBuilt

```text
Both write paths that remove a System Admin row ask the policy before writing; unit removal refuses the organisation scope and there is no other writer.
```

###### Evidence

None.

```text
The last System Admin, one request at a time
```

Inhabitation

Pass

DesignedNotBuilt

```text
With a second person holding the role, removing or demoting the first succeeds.
```

###### Evidence

None.

```text
The last System Admin, one request at a time
```

PublicReachability

Pass

DesignedNotBuilt

```text
AuthorizationController.DeleteUser and RevokeSystemAdmin call the two port methods.
```

###### Evidence

None.

##### Risks

###### Y3

Stressor

```text
Two System Admins remove or demote each other at the same moment
```

```text
Every later request is judged by what is stored
```

```text
None is left, as today
```

```text
Claiming in text or tests that this case is guarded
```

```text
Not guarded; an emergency admin in the configuration recovers it
```

maintainer

###### Y4

Stressor

```text
The last stored System Admin has left the company and an SSO-group admin wants to remove them
```

```text
The refusal
```

```text
Make another person System Admin first, then remove
```

```text
An instance with none stored
```

```text
None
```

maintainer

##### Architectural tests

###### T3

```text
LastSystemAdminPolicy, BootstrapPolicy and GroupRuleUniquenessPolicy are on the Access Domain list and in the compiled Access Domain, and RbacAdministrationService reaches each. Today they are missing, so this fails and names them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SystemAdminAndGroupRulePoliciesTest"
```

###### T4

```text
The Access Domain holds exactly the listed types and reaches only Models and the base library.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/UserWithPermissions\.cs

Create

```text
What one user's rows allow
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyWithPermissions\.cs

Create

```text
What one key's rows allow
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/PermissionRowChange\.cs

Create

```text
The rows to add and to remove
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/UserWithPermissionsTest\.cs

Create

```text
The aggregate alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyWithPermissionsTest\.cs

Create

```text
The aggregate alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

```text
Asks both aggregates
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

```text
Builds a new key's rows through the aggregate
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs

Extend

```text
Asks the name rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
The three types join the Access Domain list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Only to take a stale EF edge off its list, if one disappears
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
R-A1 count and the two glossary rows
```

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md

Extend

```text
Access rows and the third scope
```

ARCHITECTURE\.md

Extend

```text
Access module entry, if it names the rules' home
```

docs\/settings\/rbac\.md

Extend

```text
One sentence: the last System Admin cannot be removed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PermissionRowsHaveOneHomeTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On an in-process relational database with no host: give, take, set and leave roles, create keys with none, one and two entries and with no name, ask what each key reaches, and delete a key's unit; and read the compiled production code.
```

```text
The stored rows are those written out per case; an unnamed key answers 400 API key name is required. and stores nothing; a key with no rows reaches what its owner reaches, a key with one row only that unit; when its only unit goes the key goes too, so no limited key is left with no rows. UserWithPermissions and ApiKeyWithPermissions exist and their callers reach them.
```

```text
The types are missing (how it fails today); or an entry is dropped when a key is issued, so a limited key is stored with no rows and reads as its owner.
```

##### Promises

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
UserWithPermissions is built from one user's id and all their stored rows, so it cannot exist without them; it is not an EF entity. It answers which rows come and go: give System Admin (one row added, none when held), take System Admin (every System Admin row), set the one role on a unit (the other role of that unit removed, the new one added when missing), leave a unit (both roles of that unit). Who may be demoted stays with LastSystemAdminPolicy, and which role fits with RoleInScope.
```

```text
PermissionRowChange is the answer: the UserPermission rows to add and to remove, either possibly empty. RbacAdministrationService reads the user's rows in one query, asks, and writes both lists; an empty change writes nothing new. The grant time is handed in.
```

```text
On a unit only the rows whose role fits that unit are touched, as today: a Portfolio Admin row on a Team stays where it is. Two equal rows on a unit are not cleaned up by setting that role again; leaving removes both.
```

```text
ApiKeyWithPermissions holds one key's rows and is the one place that says what they mean: no rows, the owner's full access; some rows, exactly those through EffectiveAccess.LimitedTo. Issuing one from the entries sent gives one row per entry, so a key asked for with entries can never come out with none. It also says whether a name will do, with API key name is required.
```

```text
Who asks it: ApiKeyController's first step asks the name rule; ApiKeyService builds the rows to store with it, inside the same transaction as today; RbacAdministrationService asks it when reading a key's limit (GetEffectiveAccessAsync and IsRestrictedApiKeyAsync). IApiKeyService keeps its signature and does not start refusing names.
```

```text
Removing a deleted unit's rows stays one set-based transaction that claims each key and deletes a key with its last row; it is not moved into the aggregate.
```

```text
The last slice closes the documents: the Access rows of ADR-291 and ADR-270 name the types and lose their target mark, ADR-291 gains all units as a third scope, the R-A1 count is corrected, and docs/settings/rbac.md says the last System Admin cannot be removed.
```

##### Constraints

```text
Reading a key's limit stays one query and gives the same access; asking whether a key is restricted stays one query. The write calls read the user's rows once where they read a part of them before, so the slice runs every class under API/Integration/FastWithManyFeatures and records the runs.
```

```text
Order of answers stays: the role check, then user not found, then the change. Removing a person from a unit still succeeds for an unknown user.
```

##### Reuse

UserWithPermissions

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/UserWithPermissions\.cs\:1

CreateNew

```text
Which rows come and go is written out in six methods of RbacAdministrationService next to the queries; UserProfile and UserPermission are plain EF rows and must stay so.
```

ApiKeyWithPermissions

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyWithPermissions\.cs\:1

CreateNew

```text
What no rows means is decided in RbacAdministrationService twice (617, 1210) and in ApiKeyService once (68); ApiKey is a plain EF row with no navigation.
```

PermissionRowChange

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/PermissionRowChange\.cs\:1

CreateNew

```text
The answer needs rows to add and rows to remove; no existing type carries both.
```

EffectiveAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/EffectiveAccess\.cs\:82

Reuse

```text
LimitedTo already narrows an owner's access to a key's rows; it is not edited.
```

RbacAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:501

Extend

```text
Its write methods ask UserWithPermissions and its key reading asks ApiKeyWithPermissions.
```

ApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:58

Extend

```text
Builds the rows of a new key through ApiKeyWithPermissions.
```

ApiKeyController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs\:33

Extend

```text
Asks the name rule.
```

UserWithPermissionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/UserWithPermissionsTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

ApiKeyWithPermissionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyWithPermissionsTest\.cs\:1

CreateNew

```text
No test of this rule without a database exists; it sits beside the tests of the other Access Domain types.
```

AccessDomain

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Extend

```text
It is the one list of Access Domain types, compared with the compiled code both ways.
```

EdgesOfTheApplicationBelowItOrIntoThePlatform

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:130

Extend

```text
The existing list of EF edges; a stale line may only be taken off.
```

Role in scope

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:948

Extend

```text
The glossary already holds both terms as targets.
```

RoleInScope

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md\:264

Extend

```text
The Access table already assigns each rule its home.
```

Access module rules

ARCHITECTURE\.md\:184

Extend

```text
The Access entry already exists.
```

Remove

docs\/settings\/rbac\.md\:206

Extend

```text
The paragraph on removing a user already exists.
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:723

Changed

```text
Grant, revoke, set and leave ask UserWithPermissions; lines 617 and 1205 ask ApiKeyWithPermissions.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:58

Changed

```text
The rows of a new key come from ApiKeyWithPermissions; transaction and retry stay.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs\:33

Changed

```text
The name check asks the rule; status and text stay.
```

architecture list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:14

Changed

```text
UserWithPermissions, ApiKeyWithPermissions and PermissionRowChange join AccessDomain.
```

architecture list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:130

UnchangedCompatible

```text
ApiKeyService and RbacAdministrationService keep every EF edge on the list; should one go, the list test names the stale entry and the slice removes it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs\:1

UnchangedCompatible

```text
Key and rows are still stored together or not at all.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs\:3592

UnchangedCompatible

```text
A key is still deleted with its last row when a unit goes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessTablesSingleReaderArchUnitTest\.cs\:1

UnchangedCompatible

```text
Only RbacAdministrationService still reads the permission tables; the aggregates are handed rows.
```

document

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md\:264

Changed

```text
RoleInScope has three scopes; rows 23 to 26, 28 and 29 name their types.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/UserWithPermissions\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/UserWithPermissionsTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyWithPermissions\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyWithPermissionsTest\.cs\:1

Changed

```text
New unit test; no host, no database.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/PermissionRowChange\.cs\:1

Changed

```text
New type in the Access Domain; only Access Application and the API use it.
```

document

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:948

Changed

```text
Says where the rule lives now.
```

document

ARCHITECTURE\.md\:184

Changed

```text
Says where the rule lives now.
```

document

docs\/settings\/rbac\.md\:206

Changed

```text
Gains one sentence: the last System Admin cannot be removed.
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes: both service interfaces, every route, request, answer and stored row keep their shape and meaning.
```

prefactoring

```text
RbacAdministrationService.cs, ApiKeyService.cs, ApiKeyController.cs and AccessAndLicensingMembership.cs each hold one top-level type, so nothing moves in any of them. AccessModuleBoundariesArchUnitTest.cs also holds its made-up offenders, which the rule reads by namespace beside it; a list line is all that may go. The new files hold one type each; the rest are documents.
```

##### Boundaries

```text
IRbacAdministrationService (roles, members, access questions) and ApiKeyController.CreateApiKey over IApiKeyService, built in process with no host
```

###### Driven ports

```text
LighthouseAppContext
```

```text
IApiKeyRepository and IApiKeyPermissionStore
```

```text
API to Access Application to Access Domain to Models; the Domain reaches nothing else
```

###### Failures

####### B3

```text
A new API key has no name or only spaces
```

Refusal

```text
400 API key name is required.; no key is stored
```

##### Observations

```text
The rows stored after giving, taking, setting and leaving, and what a key may reach
```

Stored UserPermission and ApiKeyPermission rows\, RbacOperationResult\, read and write answers

```text
Whether a row was left alone or written again with the same values, except by its id and grant time
```

##### Equality

A user\'s or a key\'s rows

```text
Equal when they hold the same role, scope and number combinations.
```

##### Constructors

UserWithPermissions

\(user id\, all the user\'s rows\) \-\> give System Admin\, take System Admin\, set role on a unit\, leave a unit \-\> PermissionRowChange

ApiKeyWithPermissions

from stored rows\, or issued from the entries sent \-\> limited\?\, access of\(owner\'s EffectiveAccess\)\, rows to store\; name rule\(name\) \-\> refusal text or none

##### Laws

###### L7

```text
A key with no rows reaches what its owner reaches; a key with rows reaches those and nothing else.
```

Invariant

Domain

ApiKeyWithPermissions

###### Treatment

Finite

###### Cases

```text
No rows, owner is System Admin: the key is System Admin
```

```text
One Viewer row on a Team, owner is System Admin: reads that Team only, writes nothing
```

```text
One row with a wrong role: reaches nothing, and is still limited
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L8

```text
A key issued with entries has one row per entry, so a limited key never ends with no rows.
```

Invariant

Domain

ApiKeyWithPermissions

###### Treatment

Finite

###### Cases

```text
No entries: no rows, a full key
```

```text
One and two entries: one and two rows, as sent
```

```text
The System Admin entry with a number: one row with that number
```

```text
At the port, deleting the only unit of a limited key deletes the key; deleting one of two leaves one row
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L9

```text
After setting a role on a unit the user holds that role there and not the other, and every other row is untouched.
```

Invariant

Domain

UserWithPermissions

###### Treatment

Finite

###### Cases

```text
From none, from the same role (nothing changes) and from the other role, on a Team and on a Portfolio
```

```text
A row on another unit of the same number and another level stays
```

```text
Leaving removes both roles of that unit only
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

###### L10

```text
Giving System Admin twice leaves one row; taking it leaves none.
```

Invariant

Domain

UserWithPermissions

###### Treatment

Finite

###### Cases

```text
Give from none: one row with the handed-in time
```

```text
Give when held: no change
```

```text
Take with one and with two rows: none left, unit rows stay
```

```text
The domain is a closed, small set of cases that a test enumerates in full.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
A limited key never turns into a full key
```

```text
A key for one Team would act with all its owner's rights
```

ApiKeyWithPermissions

```text
The entries sent when creating a key
```

ApiKeyWithPermissions

ApiKeyService\.CreateApiKeyAsync and RbacAdministrationService\.GetEffectiveAccessAsync

```text
The stored rows, and what the key may read and write
```

```text
Set-based removal with a unit, which keeps its own claim per key and deletes a key with its last row; rows deleted by hand in the database
```

##### States

Excluded

```text
A key asked for with entries and issued with no rows.
```

None.

##### Models

None.

##### Closure

```text
The rows of a user and of a key
```

Safety

Pass

DesignedNotBuilt

```text
Each change is an answer from all the rows handed in; the cases are enumerated alone and at the port.
```

###### Evidence

None.

```text
The rows of a user and of a key
```

Inhabitation

Pass

DesignedNotBuilt

```text
Every change is built from stored rows, including none.
```

###### Evidence

None.

```text
The rows of a user and of a key
```

PublicReachability

Pass

DesignedNotBuilt

```text
The role and member calls of IRbacAdministrationService, CreateApiKey, and every permission question asked with a key.
```

###### Evidence

None.

##### Risks

###### Y5

Stressor

```text
The caller hands in only a part of the rows
```

```text
A key is never read as full because its rows were not loaded
```

```text
A compile error: the rows are a required argument
```

```text
An optional or lazily loaded row list
```

```text
The query in the caller; the port checks read it through real rows
```

crafter

##### Architectural tests

###### T5

```text
UserWithPermissions and ApiKeyWithPermissions are on the Access Domain list and in the compiled Access Domain; RbacAdministrationService reaches both, and ApiKeyService and ApiKeyController reach ApiKeyWithPermissions. Today they are missing, so this fails and names them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PermissionRowsHaveOneHomeTest"
```

###### T6

```text
The Access Domain holds exactly the listed types and reaches only Models and the base library; the edges into EF Core only shrink.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture.Access"
```

##### Contract tests

None.

## ADRs

None.
