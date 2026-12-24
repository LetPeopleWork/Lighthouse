# Architecture brief: story\-6757\-find\-api\-keys\-by\-id

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Form of a new key: "lh_", an ID of 16 lowercase hexadecimal characters (8 random bytes), "_", and a secret of 43 characters from A-Z a-z 0-9 - _ (32 random bytes): 63 characters in all. It is read by position and length, never by splitting, because the secret may contain "_". An old key is exactly 43 characters from the same alphabet, so an old key that starts with "lh_" is still told apart by its length. Any other text is refused with no hash and no query. The Access domain type ApiKeyText alone makes and reads both forms, and never prints its text.
```

#### D2

```text
ApiKeys gains two nullable text columns, each with a unique index: PublicId (the key ID; empty for an old key) and KeyDigest (Base64 of SHA-256 over the whole key as sent; empty until an old key is switched). An empty KeyDigest is the one sign that a key still needs the slow check. PublicId is named so because "KeyId" in logs and claims already means the row number.
```

#### D3

```text
A new key also stores KeyHash and Salt exactly as today. The current version never reads them for that key; they let an earlier version, in a rollback or beside this one during a rolling upgrade, sign the key in.
```

#### D4

```text
ApiKey owns its checks and its switch: is it opened by this digest (compared in constant time), is it opened by the slow check, protect a new key, check it fast from now on. ApiKeyService only reads the text, asks the repository, asks the limit and saves. ApiKey stays in Lighthouse.Backend.Models.Auth, outside Access, and no type there may reach the Access domain. So ApiKey names no Access type: ProtectWith and the checks take plain strings (key ID, digest, key text), which ApiKeyService reads from ApiKeyText and passes on.
```

#### D5

```text
All API key signing in goes through IApiKeyService.ValidateApiKeyWithOwnerAsync. Answers are signed in, refused, or too many attempts with a wait time. The ordinary refusal is one answer and one log line for every cause.
```

#### D6

```text
Logs and errors never contain a presented key, a part of it, its digest or its hash. Only the row number of a key that was found is logged, as today.
```

#### D7

```text
Checked by: Quint with the TLC and Apalache backends for the claims about requests at the same time and the limit; generated tests for reading a key; the database for uniqueness. No Agda: no claim needs a proof over types. No liveness claim: a request takes a fixed number of steps and never waits for another one.
```

### Constraints

#### K2

```text
The migration only adds: two nullable columns and their indexes, made with Create-Migration.ps1 for SQLite and Postgres. No row is rewritten.
```

#### K3

```text
Names of new types, members, routes, fields and tests never contain Team or Portfolio, and nothing behaves differently per level.
```

#### K4

```text
New backend scenarios start at the application-service port without a host. Only what the sign-in pipeline does is pinned on a wire contract.
```

#### K5

```text
New tests must be able to fail. That no slow hash ran is observed by storing a key without a digest whose salt cannot be read: any slow check over it throws.
```

#### K6

```text
The list does not mark old keys and does not ask to regenerate them; only the documentation explains them. This replaces that sentence of the Story.
```

#### K7

```text
Old keys stay valid without an end date; slow checks of old-form keys are limited to a small number per minute.
```

#### K8

```text
The start of a key is shown in its own Key column after Name; an old key shows a dash.
```

#### K9

```text
McpInboundAuthIntegrationTest starts a host only for key checks. In S1 its rows move to the port and it goes, together with its host McpInboundAuthTestHost, its line on HostUsersStillToMove and its entry in SharedHostsDrainTheUpdateQueueGuardTest.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
IApiKeyService (create, list, validate), reached by ApiKeyController and ApiKeyAuthenticationHandler
```

#### Driven ports

```text
IApiKeyRepository
```

```text
IApiKeyPermissionStore
```

```text
IUserProfileReader
```

```text
Http adapters -> Access.Application -> Access.Domain and the shared ApiKey; the persistence adapter implements IApiKeyRepository. Access.Domain reaches only the shared kernel and the base library.
```

#### Failures

None.

### Observations

```text
The answer to a request with a key: signed in as an owner, refused, or too many attempts
```

ApiKeyValidationResult

```text
An unknown ID, a wrong secret and a broken form
```

```text
The keys of an owner as listed, with the start of each new key
```

ApiKeyInfo

```text
A switched old key from one not switched yet
```

### Equality

sign\-in answer

```text
Two keys are equal when every presented text gets the same answer with the same owner and limits; how the key is stored does not count.
```

### Constructors

None.

### Laws

None.

### Refuted

```text
Looking for the digest first and listing the keys without a digest afterwards finds every valid key
```

```text
Between the two reads another request can switch the key, so it is in neither answer
```

```text
First and second request miss the digest; the first finishes and stores it; the second lists the keys without a digest, finds none and is refused
```

```text
The rate limiter in front of sign-in can hold this limit
```

```text
It runs before the key is checked and cannot tell a slow check from a fast one
```

```text
The limit is used up by wrong keys; a valid switched key arrives and is refused
```

### Claims

None.

### States

Admitted

```text
New key: PublicId, KeyDigest, KeyHash and Salt are set
```

ApiKey

Admitted

```text
Old key not switched: only KeyHash and Salt are set
```

ApiKey

Admitted

```text
Switched old key: KeyDigest, KeyHash and Salt are set, PublicId is empty
```

ApiKey

Excluded

```text
A key ID without a digest: only the constructor path of a new key sets the ID, and it sets both
```

ApiKey

### Models

Quint

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/api\-key\-check\.qnt

##### Properties

validKeyIsNeverRefused

Invariant

```text
A valid key is never answered as an unknown one, whatever runs beside it
```

ApiKeyService\.ValidateApiKeyWithOwnerAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

signedInMeansSwitched

Invariant

```text
Once an old key signed in, it is checked fast from then on
```

ApiKey\.CheckFastFromNowOn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

limitNeverTouchesFastKeys

Invariant

```text
A new key, or an old key switched before the request came, never meets the limit
```

ApiKeyService\.ValidateApiKeyWithOwnerAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

slowChecksStayWithinTheLimit

Invariant

```text
No more slow checks start in a window than the limit allows
```

SlowKeyCheckLimit\.TryTake

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

##### Atoms

State

switched

ApiKey\.KeyDigest

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs\:3

```text
A stored digest
```

State

taken

SlowKeyCheckLimit\.TryTake

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

```text
Slow checks taken in this window
```

Action

lookUp

IApiKeyRepository\.FindByDigestOrWithoutOneAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:5

```text
One query
```

Action

takeFromLimit

SlowKeyCheckLimit\.TryTake

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

```text
One step under a lock
```

Action

finishSlowCheck

ApiKeyService\.ValidateApiKeyWithOwnerAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

```text
The slow hashes and the one save after them
```

##### Assumptions

```text
One database query sees one state of the table
```

```text
One old key, one new key, two valid requests with the old key and one wrong one
```

##### Mutants

###### N1

```text
The digest lookup and the list of keys without a digest are two reads
```

###### Kills

validKeyIsNeverRefused

###### N2

```text
The save after a slow check leaves the digest out
```

###### Kills

signedInMeansSwitched

###### N3

```text
The limit is asked before the key is looked up
```

###### Kills

limitNeverTouchesFastKeys

###### N4

```text
The limit lets one more through
```

###### Kills

slowChecksStayWithinTheLimit

### Closure

```text
Checking keys at the same time
```

Safety

Pass

DesignedNotBuilt

```text
All four invariants hold in every reachable state of the model; one broken variant per invariant is found.
```

##### Evidence

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/receipts\.txt

```text
Two first uses side by side
```

Inhabitation

Pass

DesignedNotBuilt

```text
The model reaches a state in which both requests that saw the unswitched key are signed in.
```

##### Evidence

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/receipts\.txt

```text
Sign-in with a key
```

PublicReachability

Pass

DesignedNotBuilt

```text
X-Api-Key header -> SmartAuthSchemeSelector -> ApiKeyAuthenticationHandler:25 -> ApiKeyService:209 -> IApiKeyRepository; a key comes from POST api/latest/apikeys -> ApiKeyService:51. Only the two new repository reads and the limit are not built yet.
```

##### Evidence

None.

```text
Sign-in with a key
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: a check is a fixed number of steps in one request, with no retry, queue or wait on another request.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
The instance goes back to an earlier version, or both versions run side by side
```

```text
New, old and switched keys sign in
```

```text
The earlier version runs its slow checks again
```

```text
A key that is lost or refused after the return
```

```text
KeyHash and Salt of every key
```

ApiKey

#### Y2

Stressor

```text
Someone floods an instance with wrong old-form keys while an old key is unused since the upgrade
```

```text
New and switched keys sign in; the work stays bounded
```

```text
The unused old key gets "too many attempts" until the flood stops or a slot is free; its owner can create a new key
```

```text
Unbounded slow hashes
```

```text
The limit per server process
```

Access

#### Y3

Stressor

```text
A key is deleted, or one of its limiting rows is removed with its unit, while it is being checked
```

```text
No access for the deleted key
```

```text
That one request fails with a server error, as today
```

```text
Signing in a deleted key
```

```text
The concurrency check of the save
```

ApiKeyService

#### Y4

Stressor

```text
An administrator runs an own settings file without the new entry, or with a number that is not positive
```

```text
Slow checks stay limited
```

```text
The built-in 10 per 60 seconds applies
```

```text
A limit that is silently off
```

```text
Default in RateLimitingConfiguration
```

RateLimitingConfiguration

#### Y5

Bypass

```text
RateLimits:Enabled is false
```

```text
Every key keeps working
```

```text
Slow checks are not limited, like every other limit
```

```text
A limit that ignores the switch
```

```text
The administrator chose it
```

Administrator

#### Y6

Bypass

```text
Someone who can write to the database stores a digest
```

```text
Nothing new: that person could always store a hash
```

```text
None
```

```text
None
```

```text
Database access rights
```

Administrator

#### Y7

SinglePointOfFailure

```text
The database cannot be reached
```

```text
No key signs in
```

```text
A server error, as today
```

```text
Signing in without a stored key
```

```text
None
```

Platform

### Architectural tests

#### T1

```text
Access keeps its layers: the text of a key in Domain, the limit in Application, and Domain reaches only the kernel and the base library
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~AccessModuleBoundariesArchUnitTest
```

#### T2

```text
The API key repository port offers named reads only, no filter and no query
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest
```

#### T3

```text
No new test starts a host without a reason
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TestHostUseGuardTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyText\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKeyInfo\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
With the generated migration AddApiKeyPublicIdAndDigest beside it
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
With the generated migration AddApiKeyPublicIdAndDigest beside it
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated
```

Lighthouse\.Frontend\/src\/models\/ApiKey\/ApiKey\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~KeysAreFoundByTheirIdTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~ApiKey&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~NoPendingModelChangesTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OpenApiExactDocumentTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OpenApiCommittedDocumentTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/ApiKeys
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyTextTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeysWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.keyColumn\.test\.tsx

None.

None.

#### Public oracle

```text
With an old key stored whose salt cannot be read, create a key through IApiKeyService, sign in with it, then with an unknown ID, a wrong secret, and broken forms; list the keys.
```

```text
The created key matches lh_, 16 lowercase hex characters, "_", 43 characters, and signs in as its owner. Every wrong text gets the same refusal. No slow check runs. The list answers "lh_" and the first 8 characters of the ID for the new key and nothing for the old one.
```

```text
Looking through every stored key throws on the unreadable salt; a list that takes the start from the secret, or shows one for the old key, differs.
```

##### Promises

P1

P2

P3

#### Prefactoring

```text
ApiKeyService.cs: split-now, move making the hash and comparing it (HashKey, GenerateSalt, the comparison in FindMatchingKey) onto ApiKey, and remove ValidateApiKeyAsync, which nothing but five tests in ApiKeyServiceTest calls; the acceptance designer points those at ValidateApiKeyWithOwnerAsync first, so ApiKeyServiceTest is no oracle for this move. This makes the second kind of check one more method on the owner of the hash. Per file: ApiKey.cs, ApiKeyInfo.cs, IApiKeyService.cs, IApiKeyRepository.cs, ApiKeyRepository.cs and LighthouseAppContext.cs hold one type, nothing moves. The migration snapshots and openapi/v1.json are generated. ApiKey.ts holds the wire shapes of one resource and gains one line; splitting it would touch every importer for no gain. ApiKeysSettings.tsx also holds the create dialog, which this slice does not touch; nothing moves.
```

```text
Which keys sign in and as whom, what is stored and what is logged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/ApiKeysAtThePortTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeysAtThePortTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeyServiceCreatesAllOrNothingTest
```

#### Records

##### Decisions

```text
S1 signs new-form keys in through IApiKeyRepository.FindByPublicIdAsync and one digest comparison. The slow loop stays for old keys but no longer looks at keys that have a digest. An unknown ID still computes its one SHA-256.
```

```text
ApiKeyInfo gains keyStart, nullable text: "lh_" and the first 8 characters of the ID, null for an old key, computed when listed and not stored. The page adds the ellipsis, shows a dash for null, and puts the column Key after Name. The column has no loading or failure look of its own, because it comes with the list.
```

##### Constraints

None.

##### Reuse

ApiKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs\:3

Extend

```text
It holds the hash and the salt, so it owns every check over them
```

ApiKeyInfo

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKeyInfo\.cs\:3

Extend

```text
It is the list answer
```

IApiKeyRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:5

Extend

```text
The one owner of reads of ApiKeys; it gains one named read
```

ApiKeysSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx\:399

Extend

```text
The table keeps its style and gains one cell per row
```

ApiKeyText

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyText\.cs\:1

CreateNew

```text
No type owns the form of a key today: GenerateSecureKey in ApiKeyService only makes the old form, and nothing reads one
```

RedeemAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/EmbedSessionTokenService\.cs\:93

Reuse

```text
Its idea is reused: find by ID, compare one SHA-256 in constant time. Its code is not shared: another separator, another lifetime, single use. Sharing two lines of base library calls would tie two tokens that change for different reasons
```

ApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:14

Extend

```text
It already creates, lists and checks keys
```

IApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyService\.cs\:7

Extend

```text
The port stays; its member without a caller goes
```

ApiKeyRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs\:7

Extend

```text
The adapter of the port
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:168

Extend

```text
It holds the mapping of ApiKeys
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1
```

ApiKeyInfo

Lighthouse\.Backend\/openapi\/v1\.json\:12864

Extend

```text
The committed API document
```

IApiKeyInfo

Lighthouse\.Frontend\/src\/models\/ApiKey\/ApiKey\.ts\:15

Extend

```text
The list answer as the page reads it
```

##### Impact

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs\:41

UnchangedCompatible

```text
Same call and same answer
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeeder\.cs\:15

UnchangedCompatible

```text
It reads and writes owner fields only
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs\:700

UnchangedCompatible

```text
It touches only the concurrency token and deletes whole keys
```

schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:168

Changed

```text
Two columns, two unique indexes
```

wire document

Lighthouse\.Backend\/openapi\/v1\.json\:12864

Changed

```text
keyStart is added; nothing is removed
```

dead member

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyService\.cs\:48

Changed

```text
ValidateApiKeyAsync has no caller outside tests and is removed first
```

host test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/McpInboundAuthIntegrationTest\.cs\:9

Migrated

```text
Its eight rows move to the port; its host and its line on HostUsersStillToMove go
```

host test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeysWireContractTest\.cs\:17

Changed

```text
It pins the name keyStart on the wire
```

frontend fixture

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.test\.tsx\:1

Changed

```text
Keys in fixtures gain keyStart
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Two nullable columns and two unique indexes
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Changed

```text
Two nullable columns and two unique indexes
```

new type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyText\.cs\:1

Changed

```text
New; its name joins the list of Access domain types
```

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs\:3

Changed

```text
Two nullable properties and the checks
```

wire type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKeyInfo\.cs\:3

Changed

```text
keyStart
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:14

Changed

```text
Make, list and check new-form keys
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:5

Changed

```text
FindByPublicIdAsync is added; mocks need no change until they use it
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs\:7

Changed

```text
One read
```

wire type

Lighthouse\.Frontend\/src\/models\/ApiKey\/ApiKey\.ts\:15

Changed

```text
keyStart, nullable
```

page

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.tsx\:399

Changed

```text
The Key column
```

browser test comment

Lighthouse\.EndToEndTests\/tests\/models\/settings\/ApiKeys\/ApiKeysSettingsPage\.ts\:129

Changed

```text
The comment on createAndRevealKey names ApiKeyService.HashKey, which moves onto ApiKey, and says only a slow hash is stored. The acceptance designer corrects the comment; what the page object does stays the same
```

##### Agreement

API key list answer \(ApiKeyInfo\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs\:89

Producer

Migrated

```text
Adds one nullable field
```

API key list answer \(ApiKeyInfo\)

Lighthouse\.Frontend\/src\/models\/ApiKey\/ApiKey\.ts\:15

Consumer

Migrated

```text
Reads the field; null shows a dash
```

Stored API key row\, read by this and by an earlier version

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:64

Producer

UnchangedCompatible

```text
A new key still fills KeyHash and Salt as before
```

Stored API key row\, read by this and by an earlier version

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

Consumer

UnchangedCompatible

```text
The loop of an earlier version finds the new key by its slow hash over the whole text
```

##### Not applicable

None.

##### Boundaries

```text
IApiKeyService, reached by ApiKeyController (create, list) and ApiKeyAuthenticationHandler (check)
```

###### Driven ports

```text
IApiKeyRepository
```

```text
Http adapters -> Application -> Domain and ApiKey
```

###### Failures

####### B1

```text
Unknown ID, wrong secret or a text in neither form
```

Refusal

```text
The one refusal, 401 on a route that needs sign-in
```

##### Observations

None.

##### Equality

None.

##### Constructors

ApiKeyText\.Make

\(\) \-\> ApiKeyText with an ID

ApiKeyText\.Read

\(string\? presented\) \-\> ApiKeyText or nothing

ApiKey\.ProtectWith

\(string publicId\, string digest\, string keyText\) \-\> void\; no Access type

##### Laws

###### L1

```text
Reading a key that was just made gives back its ID and digest; every 43-character base64url text, also one that starts with "lh_", reads as an old key; every other text reads as no key
```

RoundTrip

Domain

ApiKeyText

###### Treatment

Broad

###### Generator

```text
Made keys; old keys from 32 random bytes, some rewritten to start with lh_ and to hold _ at any place; and made keys with one character removed, added or changed to one outside its alphabet
```

1000 texts of at most 80 characters

Fixed seed\, printed on failure

###### Must include

```text
an old key that starts with lh_
```

```text
a secret that contains _
```

```text
an uppercase letter in the ID
```

1

```text
None: no property library in the test project; each text differs from a valid one in one place, so a failing text is already minimal
```

```text
The expected kind follows from how the text was built
```

```text
Reading by splitting on _, or by the lh_ prefix alone
```

###### Evidence

None.

###### L2

```text
Every key has a different ID and a different digest, and any number of old keys may have neither
```

Invariant

Infrastructure

LighthouseAppContext

###### Treatment

Finite

###### Cases

```text
two keys with one ID: the second save fails
```

```text
two old keys without ID and digest: both are stored
```

```text
The unique indexes decide it; two rows per case show it on SQLite
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
A key with an ID always has the digest it is compared with
```

```text
A new key that can never sign in, or one that falls back to the slow check
```

ApiKey

```text
Three plain strings: the key ID, the digest and the key text. ApiKeyService reads all three from one ApiKeyText; ApiKey does not know that type
```

ApiKey\.ProtectWith

ApiKeyService\.ValidateApiKeyWithOwnerAsync

```text
The created key signs in
```

```text
The setters EF Core needs stay public, and ProtectWith cannot tell where its strings come from, so this is one construction path and not a compiler guarantee; a row with an ID and no digest is refused
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

###### T4

```text
An earlier version signs in every key this version stores
```

Stored API key row\, read by this and by an earlier version

ApiKeyService\.CreateApiKeyAsync

The check of an earlier version\: PBKDF2\-SHA256\, 100000 rounds\, over the whole text

```text
The stored KeyHash equals the slow hash of the created text, computed in the test
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~KeysAreFoundByTheirIdTest
```

###### T5

```text
The committed API document names keyStart
```

API key list answer \(ApiKeyInfo\)

ApiKeyController

openapi\/v1\.json

```text
The served document equals the committed one
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OpenApiExactDocumentTest
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OldKeysAreSwitchedOnFirstUseTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Acceptance.ApiKeys
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeyServiceTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeyScenario\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/AnotherRequestInBetween\.cs

None.

None.

#### Public oracle

```text
Store an old key as an earlier version did, also one that starts with "lh_". Sign in twice through IApiKeyService, making the salt unreadable between the two. In a second scenario let two requests both look the key up before either saves.
```

```text
Every request signs in with the same owner and limits. The second sign-in runs no slow check. The two requests side by side are both signed in and one digest is stored. KeyHash, Salt and the empty key ID stay as they were.
```

```text
Without the stored digest the second sign-in throws on the unreadable salt. With two separate reads the later request is refused.
```

##### Promises

P4

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
One query, IApiKeyRepository.FindByDigestOrWithoutOneAsync, returns the key with this digest and every key without a digest. One query sees one state of the table, so a key that is being switched is always in the answer. A key with the digest signs in at once; otherwise the slow check runs over the rest.
```

```text
A matching slow check stores the digest in the same save as the last use and the owner link. Two first uses write the same digest, and a plain save does not change the concurrency token, so both saves succeed and the last one wins, as two parallel uses of one key do today. No lock, no retry, no second write.
```

##### Constraints

None.

##### Reuse

IApiKeyRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:5

Extend

```text
One more named read
```

ApiKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs\:3

Extend

```text
The switch is a change of the key itself
```

ApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

Extend

```text
The loop over every stored key in FindMatchingKey becomes the digest first, then only keys without one
```

ApiKeyRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs\:7

Extend

```text
The adapter of the port
```

##### Impact

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs\:41

UnchangedCompatible

```text
Same call and same answer
```

stored rows

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Auth\/ApiKey\.cs\:13

UnchangedCompatible

```text
A switch only adds the digest; an earlier version ignores it
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:209

Changed

```text
The check of old-form keys and the switch
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:5

Changed

```text
FindByDigestOrWithoutOneAsync is added
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyRepository\.cs\:7

Changed

```text
One read
```

##### Agreement

Stored API key row\, read by this and by an earlier version

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:225

Producer

UnchangedCompatible

```text
A switch leaves KeyHash and Salt as they are
```

Stored API key row\, read by this and by an earlier version

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:274

Consumer

UnchangedCompatible

```text
An earlier version keeps checking a switched key with its slow hash
```

##### Not applicable

prefactoring

```text
ApiKey.cs, ApiKeyService.cs, IApiKeyRepository.cs and ApiKeyRepository.cs hold one type each, and S1 already moved the checks onto the key; nothing is left to move.
```

##### Boundaries

```text
IApiKeyService, reached by ApiKeyAuthenticationHandler
```

###### Driven ports

```text
IApiKeyRepository
```

```text
Http adapters -> Application -> Domain and ApiKey
```

###### Failures

####### B2

```text
An old-form key that matches no stored key
```

Refusal

```text
The same refusal as for any wrong key; nothing is stored
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L3

```text
After its first successful use an old key gives the same answer as before, from its digest alone, whatever else is requested at the same time
```

Refinement

Application

ApiKeyService

###### Treatment

Finite

###### Cases

```text
two uses after each other
```

```text
two first uses that both look the key up before either saves
```

```text
an old key that starts with lh_
```

```text
a wrong old-form key before and after the switch
```

```text
The model covers every order of these steps; the cases run its two interesting ones on the real database
```

###### Evidence

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/receipts\.txt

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

None.

##### Contract tests

###### T6

```text
An earlier version signs in a switched key
```

Stored API key row\, read by this and by an earlier version

ApiKeyService\.ValidateApiKeyWithOwnerAsync

The check of an earlier version\: PBKDF2\-SHA256 with the stored salt

```text
KeyHash and Salt are the same before and after the switch
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OldKeysAreSwitchedOnFirstUseTest
```

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/SlowKeyCheckLimit\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/FixedWindowPolicyConfiguration\.cs

Create

```text
Moved out of RateLimitingConfiguration.cs unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyValidationResult\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/RateLimitingConfiguration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json

Extend

None.

docs\/settings\/apikeys\.md

Extend

None.

docs\/security\.md

Extend

None.

docs\/aiintegration\.md

Extend

None.

docs\/Installation\/configuration\.md

Extend

None.

docs\/compliance\/cra\-self\-assessment\.md

Extend

None.

ARCHITECTURE\.md

Extend

None.

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyChecksAreLimitedTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~SlowKeyChecksAreLimitedTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~SlowKeyCheckLimitTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeyAuthenticationHandlerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeySignInWireContractTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyCheckScenario\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/SlowKeyCheckLimitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandlerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

None.

None.

#### Public oracle

```text
Store an unused old key, a switched old key and a new key. Send wrong old-form keys through IApiKeyService until the limit is reached, make the salt of the unused key unreadable, then send one more wrong old-form key, the new key, the switched key and the unused key. Restore the salt, move the clock past the window and send the unused key again. Once on a host: the request beyond the limit.
```

```text
Requests within the limit are refused. The one beyond it and the unused key answer too many attempts with a wait of at most the window, and no slow check runs. The new and the switched key sign in. After the window the unused key signs in. On the host the answer is 429 with Retry-After. The documentation describes the form, the Key column, old keys and the limit.
```

```text
A limit asked before the lookup refuses the new or the switched key; a missing limit throws on the unreadable salt; a limit left to the challenge answers 401 on the host.
```

##### Promises

P6

P7

P8

#### Prefactoring

```text
RateLimitingConfiguration.cs: split-now, FixedWindowPolicyConfiguration moves to Configuration/FixedWindowPolicyConfiguration.cs unchanged, which makes room for the built-in numbers of the new policy beside the policy names. Per file: ApiKeyService.cs, ApiKeyValidationResult.cs, ApiKeyAuthenticationHandler.cs and AccessModule.cs hold one type, nothing moves. appsettings.json and the documents hold no types.
```

```text
Every existing policy reads its numbers as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S6\_RateLimitingTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~S6_RateLimitingTests
```

#### Records

##### Decisions

```text
The limit is 10 slow checks in 60 seconds, counted per server process and for all callers together. A slow check is one request, whatever the number of keys it tries. It is taken only when at least one key has no digest and the digest was not found, so new keys, switched keys and instances without unswitched keys never meet it. Per process, because it protects the processor of that process; per address would not bound an attacker with many addresses and would treat callers behind a proxy as one anyway.
```

```text
SlowKeyCheckLimit is one singleton in Access.Application: a fixed window with a count and a start time under a lock, on TimeProvider. The rate limiter of the base library is not used because it runs on its own clock, so a test could not move the window. The one of the web pipeline cannot be used because it runs before the key is looked up.
```

```text
The numbers come from RateLimits:Policies:SlowApiKeyChecks (PermitLimit 10, WindowSeconds 60), read at each check. A missing entry or a number that is not positive means the built-in numbers, never no limit. RateLimits:Enabled false switches this limit off with all others. The documentation of the setting says in as many words that RateLimits:Enabled false also removes this limit.
```

```text
ApiKeyValidationResult.TooManyAttempts(wait) is the third answer; only this factory sets RetryAfter. ApiKeyAuthenticationHandler also implements IAuthenticationRequestHandler: when the key check answers too many attempts, it writes 429 with Retry-After in whole seconds, rounded up, and ends the request; otherwise the request goes on. The check runs once per request, because the handler keeps its answer. A challenge cannot carry the 429: the combined scheme sends challenges to the cookie scheme, which answers 401 or a redirect. Routes open to everyone therefore also answer 429 to such a request.
```

##### Constraints

None.

##### Reuse

RateLimitingConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/RateLimitingConfiguration\.cs\:3

Extend

```text
The settings section, its switch and the shape of a policy are the ones administrators know
```

ApiKeyAuthenticationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs\:9

Extend

```text
It already turns the answer of the key check into an HTTP answer; no middleware and no change in Program.cs
```

ApiKeyValidationResult

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyValidationResult\.cs\:3

Extend

```text
It is the answer both sides already share
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:9

Extend

```text
It registers the services of Access
```

SlowKeyCheckLimit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/SlowKeyCheckLimit\.cs\:1

CreateNew

```text
The named policies in Program.cs are per address, run before sign-in and use a clock tests cannot move; none can see that a check is slow
```

FixedWindowPolicyConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/FixedWindowPolicyConfiguration\.cs\:1

CreateNew

```text
Not new code: the class moves out of RateLimitingConfiguration.cs unchanged
```

ApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

Extend

```text
Only it knows that a slow check is needed
```

RateLimits

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json\:64

Extend

```text
The section administrators know
```

API Keys

docs\/settings\/apikeys\.md\:55

Extend

```text
The form of a key, the Key column, what happens to existing keys, the limit and how a script should wait
```

PBKDF2\-SHA256

docs\/security\.md\:43

Extend

```text
How keys are hashed now, and why a fast hash is enough
```

API key

docs\/aiintegration\.md\:290

Extend

```text
429 in the troubleshooting table
```

appsettings\.json

docs\/Installation\/configuration\.md\:17

Extend

```text
The setting of the limit
```

API keys

docs\/compliance\/cra\-self\-assessment\.md\:33

Extend

```text
The hash of API keys
```

ApiKeyWithPermissions

ARCHITECTURE\.md\:186

Extend

```text
The text of a key and the limit in the description of Access
```

Access

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:963

Extend

```text
Glossary: key ID, key secret, slow key check
```

##### Impact

pipeline

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:784

UnchangedCompatible

```text
Registering the handler already makes the pipeline ask it on each request; for a request without the header it answers at once
```

settings

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json\:64

Changed

```text
One new entry
```

host test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S6\_RateLimitingTests\.cs\:15

UnchangedCompatible

```text
The named policies do not change
```

service construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests\.cs\:435

UnchangedCompatible

```text
It takes the service from the container, which registers the limit
```

type moved

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/RateLimitingConfiguration\.cs\:33

Changed

```text
FixedWindowPolicyConfiguration gets its own file, same namespace
```

new type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/SlowKeyCheckLimit\.cs\:1

Changed

```text
New; its name joins the list of Access application types
```

type moved

Lighthouse\.Backend\/Lighthouse\.Backend\/Configuration\/FixedWindowPolicyConfiguration\.cs\:1

Changed

```text
Same class, same namespace
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:270

Changed

```text
Asks the limit before the slow check
```

answer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyValidationResult\.cs\:3

Changed

```text
The third answer
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs\:9

Changed

```text
Writes the 429
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:9

Changed

```text
The limit as a singleton
```

documentation

docs\/settings\/apikeys\.md\:55

Changed

```text
The form of a key, the Key column, what happens to existing keys, the limit and how a script should wait
```

documentation

docs\/security\.md\:43

Changed

```text
How keys are hashed now, and why a fast hash is enough
```

documentation

docs\/aiintegration\.md\:290

Changed

```text
429 in the troubleshooting table
```

documentation

docs\/compliance\/cra\-self\-assessment\.md\:33

Changed

```text
The hash of API keys
```

documentation

ARCHITECTURE\.md\:186

Changed

```text
The text of a key and the limit in the description of Access
```

documentation

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:963

Changed

```text
Glossary: key ID, key secret, slow key check
```

documentation

docs\/Installation\/configuration\.md\:17

Changed

```text
The two settings of the limit, and that RateLimits:Enabled false switches this limit off together with all others
```

##### Agreement

Too many attempts on the wire

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs\:25

Producer

Migrated

```text
429 with Retry-After, the same as other limits answer
```

Too many attempts on the wire

docs\/aiintegration\.md\:290

Consumer

Migrated

```text
Scripts and clients read any non-success status today; the troubleshooting table names the new one
```

##### Not applicable

None.

##### Boundaries

```text
IApiKeyService, reached by ApiKeyAuthenticationHandler, which writes the 429
```

###### Driven ports

```text
IApiKeyRepository
```

```text
Http adapters -> Application -> Domain; the limit lives in Application and reads the settings section
```

###### Failures

####### B3

```text
A slow check is needed and the window is used up
```

Retry

```text
429 with Retry-After; the log warns without the key
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
In each window at most the configured number of takes succeeds, and the first take after the window succeeds again
```

Invariant

Application

SlowKeyCheckLimit

###### Treatment

Broad

###### Generator

```text
Sequences of takes and clock steps from 0 to twice the window, with limits from 1 to 20
```

200 sequences of at most 60 steps

Fixed seed\, printed on failure

###### Must include

```text
a step to one tick before the end of the window
```

```text
a step exactly to its end
```

60

```text
None: no property library in the test project; the failing sequence is cut to the shortest failing prefix
```

```text
Count the successful takes between two window starts from the recorded sequence
```

```text
A window that never resets, a count off by one, or a window that slides with every take
```

###### Evidence

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/receipts\.txt

###### L5

```text
A new key or a switched key gets the same answer whether or not the limit is used up
```

Invariant

Application

ApiKeyService

###### Treatment

Finite

###### Cases

```text
new key, limit used up
```

```text
switched key, limit used up
```

```text
wrong new-form key, limit used up: refused, not too many attempts
```

```text
wrong old-form key, every old key switched: refused
```

```text
Four kinds of request; the model covers their orders
```

###### Evidence

docs\/feature\/story\-6757\-find\-api\-keys\-by\-id\/models\/receipts\.txt

##### Refuted

None.

##### Claims

###### C2

```text
A slow check runs only after a take from the limit succeeded
```

```text
Anyone can keep the processor busy without signing in
```

SlowKeyCheckLimit

```text
An old-form text whose digest is unknown while a key without a digest is stored
```

SlowKeyCheckLimit\.TryTake

ApiKeyService\.ValidateApiKeyWithOwnerAsync

```text
429 with Retry-After, and no slow hash
```

```text
RateLimits:Enabled false; the number of processes multiplies the limit
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

###### T7

```text
The third answer leaves the sign-in pipeline as 429 with Retry-After, on a protected and on an open route, and not as 401
```

Too many attempts on the wire

ApiKeyAuthenticationHandler

Any HTTP client with an API key

```text
Status and header of the request beyond the limit on a real host with sign-in on
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApiKeySignInWireContractTest
```

## ADRs

- 017 An API key carries a public ID and is checked with one fast hash — Accepted
