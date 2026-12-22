# Architecture brief: story\-6926\-secret\-on\-address\-change

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The stored connection is the authority. A proposed connection keeps the address only when it names the same tracker and its single address option, normalized the same way on both sides, is ordinally equal. A missing, renamed, repeated-and-different or whitespace-different address counts as changed.
```

#### D2

```text
Address option per tracker: Jira 'Jira Url' (normalized by JiraSiteAddress), Azure DevOps 'Azure DevOps Url', ServiceNow 'Instance Url'; none for Linear and CSV, so they never ask. AuthenticationMethodOption gains IsAddress, the one place that names it for backend and page. On AuthenticationMethodOptionDto it has a private init, like HighestFillablePlace on the connection DTO: every answer carries it, a request may leave it out and cannot claim it.
```

#### D3

```text
What must be entered again on a changed address, by the sign-in method being saved. Jira Cloud, Data Center and scoped token: Api Token. Azure DevOps token: Personal Access Token. ServiceNow basic, also when the method key is blank: Password. Unknown or blank method elsewhere: every stored secret that is sent to the tracker. Jira and Azure DevOps OAuth: the sign-in itself, no typed secret.
```

#### D4

```text
The OAuth client secret is not asked for on an address change: it is only ever sent to the fixed identity host, and the approved sketch says there is no secret to type for an OAuth connection. It stays stored.
```

#### D5

```text
CredentialReentry is a closed result in Modules/TrackerIntegration/Contracts, like LevelReach: AddressKept, EnteredAgain, SecretMissing(option keys), SignInNeeded. It lives in Contracts, not Domain, because Organisation set-up and the API read it.
```

#### D6

```text
IConnectionCredentials (Contracts) is implemented in Adapters/Connectors/ConnectionCredentials, because it needs JiraSiteAddress and the key ring. It judges a stored connection against a proposed one, fills stored secrets only for AddressKept, encrypts what was typed for a connection being created as validate does today, and names stored secrets that cannot be read. No Application type gains an edge into adapters or the platform.
```

#### D7

```text
A secret counts as sent when its value is not empty and is not the stored encrypted value. So the save port can judge from the connection as opened and as committed, and no caller has to declare anything.
```

#### D8

```text
Save: ConnectionSaveService.Commit judges before any other check or write; ConnectionSaveHandle keeps the tracker, method and option values as they were at Open, copied, because the controller edits the opened connection. The refusal travels in ConnectionSaveOutcome beside FieldsInUse, and Refused is true for either. The services that save Additional Fields and write-back mappings commit with untouched options, so they always get AddressKept and keep their own mapping of the outcome. The stale-copy 409 of the route stays first.
```

#### D9

```text
Commit always compares and sets on a version: the caller's token, else the version read at Open. Two saves without a token can then not combine the new address of one with the old-address secret of the other.
```

#### D10

```text
An accepted address change removes every stored secret that is sent to the tracker and was not entered in the same save, also of a method the connection no longer uses. Otherwise switching back later would send it to the new address.
```

#### D11

```text
Validate: new IConnectionValidationService in Modules/TrackerIntegration/Application with IConnectionReader, IConnectionCredentials and the existing IConnectionCheck, which already asks the connector of the connection's tracker. It judges, then fills, then checks readability, then calls the check. The controller maps the DTO and keeps the licence checks, which make no call; it also keeps ICryptoService for the secret state on the list and IWorkTrackingConnectorFactory for the predefined fields of a new connection.
```

#### D12

```text
Save refusal: 400 problem details with code secret-required-for-address-change and detail 'Enter the secret again to save this connection.' Validate refusal: 400 ConnectionValidationResult with code secret_required, message 'The address changed. Enter the {display name of the option} again.' and the first missing option as fieldName; the display name is the one that option has in the sign-in method being checked, and for an unknown method key in the tracker's first method that needs a secret. For OAuth code sign_in_required, message 'The address changed. Sign in again.' An old client gets the same bodies.
```

#### D13

```text
Sign-out deletes the OAuthCredential row; it does not blank it. A renewal that is already running then finds no row to update and stores nothing; a blanked row would be written back as valid. IConnectionStore gains a staged SignOut(connectionId) that runs in the same SaveChanges as the address.
```

#### D14

```text
OAuthService and ConnectionHealthService get no new collaborator, so splitting those services first is not needed.
```

#### D15

```text
Checker: Quint for the save, validate, renewal and sign-in state model, with an inductive check in Apalache for all numbers of steps within the counters. No TLA+ (no liveness claim) and no Agda (finite carriers). Address equality and per-method secrets are finite tables, covered by native tests.
```

#### D16

```text
Nothing in this Story emits a usage-data event.
```

#### D17

```text
API document: the one change is the added read-only member isAddress on the sign-in option. No existing member becomes optional or nullable and no response code is documented today, so no API-Breaking-Change trailer is needed; if the contract check says otherwise, stop and return to DESIGN.
```

#### D18

```text
Options on WorkTrackingSystemConnectionDto stays optional, without JsonRequired, so a create, or a save of a connection that has no address, may leave it out as today. A save that leaves it out is refused with 400 and no code when the stored connection has an address: read as an empty list, it would drop that address and sign an OAuth connection out. The route refuses it after the stale-copy 409 and before it changes anything. The document lists options as required, as before.
```

#### D19

```text
Who else sends the stored secret: boards and previews, refreshes, write-back, forecast publishing, the health check, and the check before an Additional Fields save. All read address and secret from the stored connection or from CopyWithAdditionalFields, which copies both, so they need no judgement. Azure DevOps and Jira sign-in and renewal send the client secret only to the fixed identity host; the tenant changes only its path. No other option decides a host, and nothing imports or copies a stored connection. A new sender that takes an address from a request must go through IConnectionCredentials.
```

#### D20

```text
Host-starting tests of this subject. Move down and take off HostUsersStillToMove in S1: ConnectionValidationUnreadableSecretTests, ConnectionSecretStatePayloadTests, and WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest (both rows to IConnectionSaveService on SQLite, the 409 to the wire contract). Stay, subject unchanged and cheap: ServiceNowConnectionAcceptanceTest, OAuthControllerIntegrationTest, OAuthCallbackCsrfIntegrationTest, OAuthProviderAbstractionIntegrationTest, WorkTrackingSystemConnectionRepositoryTest. The TaskManager health scenarios always store a sign-in row, so the new state gets its rows in ConnectionHealthServiceTest.
```

#### D21

```text
Architecture lists: no action is added, so TheMeasuredNumberOfGuardedActions stays as the write-back Story leaves it. Lines are added only for the new types in ContextContractsMembership, TrackerIntegrationMembership and the published list; three lines leave HostUsersStillToMove.
```

### Constraints

#### K1

```text
A name, field or write-back edit that keeps the address saves and validates without the secret.
```

#### K2

```text
No tracker error text is added or removed, no host allowlist, no database migration.
```

#### K3

```text
A refusal stores nothing and makes no call to any address.
```

#### K4

```text
Page copy, exact: 'The address changed. Enter the {display name of the option} again.', for example 'Enter the API Token again.', 'Enter the Personal Access Token again.' or 'Enter the Password again.'; 'Saving signs this connection out. Sign in again after saving.'; 'Mapping and level defaults: Organization › Connection mapping ›'.
```

#### K5

```text
Page tests, unit tests and port tests start no host. New host use is only the wire contract under Tests/Contracts/Connections.
```

#### K6

```text
Lists of allowed architecture edges only shrink; only the published ports list grows, by IConnectionCredentials and CredentialReentry.
```

#### K7

```text
A page call typed undefined or a promise is awaited or ended with ?.catch. No frontend production file passes 1000 lines; the largest target, CreateConnectionWizard.tsx, is at about 720. JiraWorkTrackingConnector.cs is far larger and has no limit; its change stays a few lines.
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
IConnectionSaveService and IConnectionValidationService, reached by PUT worktrackingsystemconnections/{id} and POST worktrackingsystemconnections/validate; the connection page
```

#### Driven ports

```text
IConnectionStore
```

```text
IConnectionCredentials
```

```text
IConnectionCheck
```

```text
API to Application; Organisation set-up to Tracker integration Contracts; Tracker integration adapters implement the Contracts
```

#### Failures

##### B1

```text
changed address, a secret of the method not sent
```

Refusal

```text
400 with the code and text; stored address, secret and version unchanged; no request to the new address
```

##### B2

```text
another save committed after this one was opened
```

Refusal

```text
409; nothing stored
```

##### B3

```text
OAuth connection without a stored sign-in is fetched or validated
```

Refusal

```text
sign-in needed; no request to the tracker address
```

### Observations

```text
Outcome of a save or validate
```

stored\, valid\, refused with code and fields

```text
which of two equal secrets was typed
```

```text
Stored connection after the call
```

address\, set of stored secret keys\, sign\-in present\, version

```text
two encryptions of one secret
```

```text
Requests received at the former and the new address
```

list of \(address\, credential\)

```text
requests to the fixed identity host
```

### Equality

address

```text
Same tracker and ordinal equality of the address option after JiraSiteAddress for Jira, as typed for the others
```

refused save

```text
Stored address, decrypted secrets, sign-in row and version all equal before and after
```

### Constructors

CredentialReentry

Judge\(stored connection\, proposed connection\) \-\> AddressKept \| EnteredAgain \| SecretMissing\(keys\) \| SignInNeeded

ReadyToValidate

IConnectionCredentials\.Fill\(stored\, proposed\) \-\> connection with stored secrets\, only for AddressKept

### Laws

#### L1

```text
For every tracker, method, stored and proposed address and set of typed secrets: a changed address without every address-bound secret is refused, and every other proposal is accepted or, for OAuth, asks for a sign-in
```

Invariant

Domain

CredentialReentry

##### Treatment

Broad

###### Generator

```text
tracker and method from the schema, address pair built as same, same after normalization, or different; subset of secrets typed
```

up to 200 cases

NUnit seed printed on failure and replayable

###### Must include

```text
trailing slash and browser path on a Jira Cloud address
```

```text
missing address option
```

```text
two address options, one different
```

```text
other tracker named
```

```text
blank method key
```

one call per case

```text
smallest failing row of the built table is printed; no library shrinking
```

```text
expected answer is fixed when the pair is built, not computed from the addresses
```

```text
compare without normalizing the stored side, or read the tracker from the proposal
```

##### Evidence

None.

#### L2

```text
A stored credential is only sent to the address it was entered for, across saves, validates, method switches, renewals and sign-ins
```

Invariant

Application

ConnectionSaveService

##### Treatment

Finite

###### Cases

```text
token stored, address changed while switching to OAuth, switched back to the token method: no token is stored
```

```text
two saves opened together, one changes address and token, one only the token: the second is refused
```

```text
renewal running while the address changes: no sign-in is stored afterwards
```

```text
the model covers all orders; these are the shortest traces of its mutants, run on the save port over SQLite
```

##### Evidence

None.

#### L3

```text
Saving a proposal equal to the stored connection with empty secrets changes no secret and no sign-in
```

Algebraic

Application

ConnectionSaveService

##### Treatment

Finite

###### Cases

```text
each token method
```

```text
each OAuth method
```

```text
Jira address stored before normalization existed
```

```text
closed set of methods
```

##### Evidence

None.

### Refuted

```text
Checking the secret on the saving request alone is enough
```

```text
secrets of the method not in use stay stored
```

```text
token for a; save b with OAuth; save b with the token method and empty token; fetch sends the token of a to b
```

```text
A save without a version may skip the version check
```

```text
only changed columns are written
```

```text
open two saves at a; commit b with its token; commit the other with a token typed for a; fetch sends it to b
```

```text
Blanking the sign-in row signs the connection out
```

```text
a running renewal writes the row it read
```

```text
renewal starts at a; save b blanks the row; renewal stores a valid sign-in; fetch sends it to b
```

### Claims

#### C1

```text
No save stores a changed address beside a secret entered for the former one
```

```text
the tracker secret reaches another host
```

ConnectionSaveService

```text
a connection as opened and as edited
```

ConnectionSaveService\.Commit

IConnectionStore

```text
PUT answer, stored connection, requests at both addresses
```

```text
IConnectionStore used directly: demo data and seeders create or default connections and never change an address; writing the database outside Lighthouse
```

#### C2

```text
Validate never pairs a stored secret with an address other than the stored one
```

```text
one validate call leaks the secret
```

ConnectionValidationService

```text
proposed connection with an id
```

IConnectionCredentials\.Fill

IWorkTrackingConnector

```text
validate answer and requests at the new address
```

```text
none in the API; other callers validate only stored connections
```

### States

Admitted

```text
OAuth connection without a stored sign-in: address stored, nothing fetched, shown as needing a sign-in
```

None.

Admitted

```text
Connection with a typed secret whose unused method has no stored secret: switching to it asks for the secret as a new one
```

None.

Excluded

```text
Stored address with a secret or sign-in entered for another address
```

None.

Unknown

```text
Secrets that were stored beside a changed address before this Story
```

System Admin

### Models

Quint

docs\/feature\/story\-6926\-secret\-on\-address\-change\/models\/secret\_on\_address\_change\.qnt

##### Properties

SecretStaysOnItsHost

Invariant

```text
Every credential sent went to the address it was entered for
```

SecretStaysOnItsHost

docs\/feature\/story\-6926\-secret\-on\-address\-change\/models\/secret\_on\_address\_change\.qnt

StoredCredentialsFitTheAddress

Invariant

```text
A stored token or sign-in was entered for the stored address
```

StoredCredentialsFitTheAddress

docs\/feature\/story\-6926\-secret\-on\-address\-change\/models\/secret\_on\_address\_change\.qnt

NoSaveMovesTheAddressWithoutItsToken

Invariant

```text
No admitted save changes the address of a token method without the token
```

NoSaveMovesTheAddressWithoutItsToken

docs\/feature\/story\-6926\-secret\-on\-address\-change\/models\/secret\_on\_address\_change\.qnt

Holds

Invariant

```text
Inductive: true at the start and kept by every step
```

Holds

docs\/feature\/story\-6926\-secret\-on\-address\-change\/models\/secret\_on\_address\_change\.qnt

##### Atoms

State

url

WorkTrackingSystemConnection\.Options address value

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

None.

State

secretFor

address the stored secret option was entered for \(derived\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

None.

State

grantFor\, grantRow

OAuthCredential row and its id

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs

None.

State

version

WorkTrackingSystemConnection\.ConcurrencyToken

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

None.

Action

open

ConnectionSaveService\.Open and the judgement

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

None.

Action

commit

ConnectionSaveService\.Commit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

```text
one SaveChanges: address, secrets, sign-in row, version
```

Action

validate

POST validate

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

None.

Action

beginRenewal\, endRenewal

OAuthService\.PerformRefreshAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs

```text
read and write are separate transactions
```

Action

signIn

OAuthService\.CompleteAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs

None.

##### Assumptions

```text
Two addresses, one token secret and one sign-in; up to five versions and four sign-in rows.
```

```text
One fetch reads the address and the credential together.
```

```text
The OAuth client secret is outside the model; it goes to the fixed identity host.
```

```text
Address equality is given; normalization is tested natively.
```

##### Mutants

###### N1

```text
Accept any address change: breaks NoSaveMovesTheAddressWithoutItsToken
```

###### Kills

None.

###### N2

```text
Validate fills the stored token for any address: breaks SecretStaysOnItsHost
```

###### Kills

None.

###### N3

```text
Keep the unsent token on an address change: breaks StoredCredentialsFitTheAddress
```

###### Kills

None.

###### N4

```text
Keep the sign-in on an address change: breaks StoredCredentialsFitTheAddress
```

###### Kills

None.

###### N5

```text
Blank the sign-in row instead of deleting it: breaks StoredCredentialsFitTheAddress
```

###### Kills

None.

###### N6

```text
Commit over a newer version: breaks StoredCredentialsFitTheAddress
```

###### Kills

None.

### Closure

```text
stored credential stays with its address
```

Safety

Pass

DesignedNotBuilt

```text
inductive check of Holds; each guard removed gives a counterexample
```

##### Evidence

None.

```text
a changed address with its secret is stored and fetched
```

Inhabitation

Pass

DesignedNotBuilt

```text
the model reaches the new address with a token typed for it and with a new sign-in
```

##### Evidence

None.

```text
save and validate refusals
```

PublicReachability

Pass

DesignedNotBuilt

```text
PUT and validate routes call the two ports; the answer bodies are fixed
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
A sign-in started before the address change completes after it
```

```text
one sign-in for the connection
```

```text
it counts as a new sign-in
```

```text
the deleted sign-in coming back
```

```text
the person who signs in decides it
```

System Admin

#### Y2

Stressor

```text
An update run that read the former address is still running after a new sign-in
```

```text
no credential of the former address reaches the new one
```

```text
the run may use the new sign-in against the former address until it ends
```

```text
the reverse
```

```text
ends with the run; the former address was trusted by the admin
```

System Admin

#### Y3

Bypass

```text
The unchanged address later resolves to another machine, or the tracker answers with a redirect or a next-page link
```

```text
the address the admin entered
```

```text
the credential is sent to that name; the platform HTTP client drops the Authorization header on a redirect, and ServiceNow paging follows only its own host
```

```text
Lighthouse following a different stored address
```

```text
the Azure DevOps client library follows what its organisation names; that organisation already holds the token; host allowlist is out of scope
```

System Admin

#### Y4

Bypass

```text
A database restore or a direct database edit. The restore route takes a backup whose address was edited outside Lighthouse, and this instance can still read the secret in it
```

```text
nothing in this Story judges a restored database
```

```text
a restored connection works as it is in the backup
```

```text
a connection route that writes only the address
```

```text
a System Admin can move the address without the secret through backup and restore; the maintainer decides whether that is closed later
```

Maintainer

#### Y5

Stressor

```text
An address that differs only in form, such as a slash or upper case
```

```text
nothing is sent
```

```text
the secret is asked once more
```

```text
a silent accept of a different host
```

```text
one extra entry
```

System Admin

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CredentialReentry\.cs

Create

```text
closed verdict and rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCredentials\.cs

Create

```text
judge, fill, name unreadable secrets
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionCredentials\.cs

Create

```text
schema, normalization and key ring behind the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs

Create

```text
driving port of validate
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs

Create

```text
validate order
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Extend

```text
IsAddress; which secrets go to the tracker
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethod\.cs

Create

```text
split from the schema file
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodOption\.cs

Create

```text
split from the schema file
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodOptionDto\.cs

Create

```text
split from the method DTO file; carries isAddress
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
registrations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
judge first, remove unsent secrets, always compare the version
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveHandle\.cs

Extend

```text
keeps tracker, method and option values as opened
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
maps the refusal to 400
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
validate goes through the port; the secret fill, the unreadable check and the connector call leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodDto\.cs

Extend

```text
the option DTO moves out
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
regenerated
```

Scripts\/examine\/address\-change\-show\.cs

Create

```text
public command
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
builds the command
```

\.nwave\/examine\.json

Extend

```text
lists the command
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveOutcome\.cs

Extend

```text
carries the refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

```text
options must be sent
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~SecretOnAddressChange|FullyQualifiedName~ConnectionAddressChangeWireContractTest|FullyQualifiedName~ConnectionCredentialsTest|FullyQualifiedName~ConnectionSave|FullyQualifiedName~WorkTrackingSystemConnection|FullyQualifiedName~Architecture.TrackerIntegration|FullyQualifiedName~TestHostUseGuardTest"
bash Scripts/examine/build-examine-commands
bash Scripts/examine/bin/address-change-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionAddressChangeWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionCredentialsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationPublishesItsContractsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionValidationUnreadableSecretTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionSecretStatePayloadTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

None.

None.

#### Public oracle

```text
Through IConnectionSaveService and IConnectionValidationService, and over PUT and validate: change the address without and with the secret; keep the address and change the name; name another tracker; drop the address option; switch the method with the address, then back; commit two saves opened together without a version. address-change-show does the same over HTTP against two local web servers that record what they receive
```

```text
Without the secret: 400 with the fixed code and text, where a check names the missing secret by its display name, stored connection equal, no request at the new address. With it: stored and valid, and the new address receives only the newly typed secret. Same address: stored and valid without the secret. After a method switch with a new address no former secret is stored. The second of two overlapping saves is refused
```

```text
The new address receives any request in a refused call, or ever the former secret; a rename asks for the secret; a refused save changes the address, a secret or the version
```

##### Promises

P1

P2

#### Prefactoring

```text
One refactor commit before the behaviour change. WorkTrackingSystemConnectionsController.cs: not split (one type); move fill, encrypt, unreadable check and connector call of ValidateConnection into ConnectionValidationService (L3). AuthenticationMethodSchema.cs: split-now, AuthenticationMethod to AuthenticationMethod.cs and AuthenticationMethodOption to AuthenticationMethodOption.cs. AuthenticationMethodDto.cs: split-now, AuthenticationMethodOptionDto to AuthenticationMethodOptionDto.cs. ConnectionSaveService.cs, ConnectionSaveHandle.cs, ConnectionSaveOutcome.cs, WorkTrackingSystemConnectionDto.cs, WorkTrackingSystemConnectionController.cs, TrackerIntegrationModule.cs: not-applicable, one type each. openapi/v1.json: generated by the backend build. build-examine-commands and examine.json: not-applicable, one script and one list. The new files: not-applicable, new
```

```text
Every validate answer, its order and the calls to the connector stay the same
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest|FullyQualifiedName~ConnectionValidationUnreadableSecretTests"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ValidateConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:135

Replace

```text
fills for any address; becomes the Fill of the port
```

AuthenticationMethodSchema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs\:36

Extend

```text
already the one list of methods and secrets
```

JiraSiteAddress

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraSiteAddress\.cs\:13

Reuse

```text
the normalization already applied on save
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
every connection save already commits here
```

FieldsThatCannotBeRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Encryption\/ConnectionSecrets\.cs\:16

Reuse

```text
the unreadable check
```

ClassifyAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:163

Reuse

```text
left alone: it checks a stored connection and records a verdict, it never sees a proposed address
```

LevelReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs\:10

Reuse

```text
pattern for a closed published rule
```

CredentialReentry

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CredentialReentry\.cs\:1

CreateNew

```text
no type decides whether a stored secret may be used for a proposed address
```

ConnectionValidationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs\:1

CreateNew

```text
validate has no application service; the controller holds the steps
```

IConnectionCredentials

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCredentials\.cs\:1

CreateNew

```text
judge, fill, name unreadable secrets
```

ConnectionCredentials

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionCredentials\.cs\:1

CreateNew

```text
schema, normalization and key ring behind the port
```

IConnectionValidationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs\:1

CreateNew

```text
driving port of validate
```

AuthenticationMethod

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethod\.cs\:1

CreateNew

```text
split from the schema file
```

AuthenticationMethodOption

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodOption\.cs\:1

CreateNew

```text
split from the schema file
```

AuthenticationMethodOptionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodOptionDto\.cs\:1

CreateNew

```text
split from the method DTO file; carries isAddress
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:21

Extend

```text
registrations
```

ConnectionSaveHandle

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveHandle\.cs\:7

Extend

```text
already holds what the connection was when opened
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:27

Extend

```text
maps the refusal to 400
```

AuthenticationMethodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodDto\.cs\:6

Extend

```text
the option DTO moves out
```

openapi

Lighthouse\.Backend\/openapi\/v1\.json\:2

Extend

```text
regenerated
```

address\-change\-show

Scripts\/examine\/address\-change\-show\.cs\:1

CreateNew

```text
public command
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1114

Extend

```text
builds the command
```

commands

\.nwave\/examine\.json\:2

Extend

```text
lists the command
```

ConnectionSaveOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveOutcome\.cs\:5

Extend

```text
already the answer of a refused save
```

IConnectionCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCheck\.cs\:6

Reuse

```text
asks the connector of the tracker whether a connection works
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:103

Extend

```text
options stay optional; it says whether the body left them out
```

##### Impact

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Changed

```text
new 400 on PUT
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:1

Changed

```text
new 400 on validate
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodDto\.cs\:1

Changed

```text
additive isAddress
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:1

UnchangedCompatible

```text
does not touch options; already compares the version it read
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

UnchangedCompatible

```text
creates CSV connections, no address
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

UnchangedCompatible

```text
validates stored connections only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs\:1

Migrated

```text
validate rows move to the port; constructor changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WriteBackLicenseGateTest\.cs\:1

Migrated

```text
controller constructor
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs\:1

Migrated

```text
controller constructor
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Migrated

```text
service constructor; a save without a token now compares the version
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionValidationUnreadableSecretTests\.cs\:1

Migrated

```text
its four rows move to ConnectionValidationService with a real key ring; the class and its line in the host list go
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionSecretStatePayloadTests\.cs\:1

Migrated

```text
secret state and blank values move to WorkTrackingSystemConnectionDtoTest once per rule, not per route version; the 403 and the ignored usedBy become rows of the connection wire contracts; the class and its line go
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OAuthControllerIntegrationTest\.cs\:1

UnchangedCompatible

```text
sign-in routes are not touched
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CredentialReentry\.cs\:1

Changed

```text
closed verdict and rule
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCredentials\.cs\:1

Changed

```text
judge, fill, name unreadable secrets
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionCredentials\.cs\:1

Changed

```text
schema, normalization and key ring behind the port
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs\:1

Changed

```text
driving port of validate
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs\:1

Changed

```text
validate order
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs\:1

Changed

```text
IsAddress; which secrets go to the tracker
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethod\.cs\:1

Changed

```text
split from the schema file
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodOption\.cs\:1

Changed

```text
split from the schema file
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodOptionDto\.cs\:1

Changed

```text
split from the method DTO file; carries isAddress
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:1

Changed

```text
registrations
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Changed

```text
judge first, remove unsent secrets, always compare the version
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveHandle\.cs\:7

Changed

```text
keeps tracker, method and option values as opened
```

contract

Lighthouse\.Backend\/openapi\/v1\.json\:1

Changed

```text
regenerated
```

script

Scripts\/examine\/address\-change\-show\.cs\:1

Changed

```text
public command
```

script

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
builds the command
```

script

\.nwave\/examine\.json\:1

Changed

```text
lists the command
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveOutcome\.cs\:5

Changed

```text
carries the refusal
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:103

Changed

```text
tells options left out from an empty list; a save without options is 400 only when the stored connection has an address
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IConnectionSaveService\.cs\:3

UnchangedCompatible

```text
Open and Commit keep their signatures
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsAdministrationService\.cs\:56

UnchangedCompatible

```text
commits with untouched options and a token; the write-back service of the previous Story does the same
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs\:1

Migrated

```text
registers the tracker ports by hand; a line for IConnectionCredentials
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs\:94

Migrated

```text
registers the save by hand; a line for IConnectionCredentials
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest\.cs\:1

Migrated

```text
both rows move to the save port, the 409 to the wire contract; the class and its line go
```

##### Agreement

400 on a changed address without the secret

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Producer

Migrated

```text
problem details with a code, like the other refusals
```

400 on a changed address without the secret

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:1

Consumer

Migrated

```text
shows the detail in its alert
```

400 on a changed address without the secret

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:1

Consumer

UnchangedCompatible

```text
Lighthouse clients of any version get a normal 400 with a text
```

isAddress on a sign\-in option

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodDto\.cs\:1

Producer

Migrated

```text
additive
```

isAddress on a sign\-in option

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:1

Consumer

Migrated

```text
the page finds the address field by it
```

##### Not applicable

None.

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
Tracker integration keeps its listed edges; only the two new published types are added; connections are saved only through the save service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Architecture.TrackerIntegration|FullyQualifiedName~ConnectionSaveArchitectureTest"
```

##### Contract tests

###### T2

```text
Old clients get the 400 with code and text on both routes
```

PUT connection and POST validate

WorkTrackingSystemConnectionController and WorkTrackingSystemConnectionsController

Lighthouse clients and the connection page

```text
status, code, detail or message, fieldName
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionAddressChangeWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionAddressChangeWireContractTest
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
an accepted address change signs the connection out, whatever its method
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs

Extend

```text
SignOut(connectionId), staged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs

Extend

```text
removes the row in the same save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs

Extend

```text
Remove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs

Extend

```text
Remove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs

Extend

```text
an OAuth connection without a sign-in is shown as needing one; no new collaborator
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs

Extend

```text
reads the sign-in before the site lookup, so a signed-out connection sends nothing
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

```text
requiresReconnect on the list also when an OAuth connection has no sign-in
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
tells the list DTO that the sign-in was looked up and is absent
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
OAuth part of the command; its source file is created in the first slice
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~SecretOnAddressChange|FullyQualifiedName~JiraWorkTrackingConnectorAuthDelegationTest|FullyQualifiedName~ConnectionHealthServiceTest|FullyQualifiedName~ConnectionStoreTest|FullyQualifiedName~OAuthService|FullyQualifiedName~OAuthRefresh|FullyQualifiedName~WorkTrackingSystemConnection"
bash Scripts/examine/build-examine-commands
bash Scripts/examine/bin/address-change-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorAuthDelegationTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStoreTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionAddressChangeWireContractTest\.cs

None.

None.

#### Public oracle

```text
Store an OAuth connection with a sign-in. Save a new name; save a new address; validate a new address; let a token renewal that started before the save end after it; fetch and test the connection; sign in again. address-change-show runs the save, validate and fetch over HTTP
```

```text
A new name keeps the sign-in. A new address is stored and the sign-in is gone in the same save, also after the renewal ends; the connection is listed and shown as needing a sign-in; fetch and test send no request to the new address; validate answers 400 'The address changed. Sign in again.' After a new sign-in it fetches again
```

```text
A sign-in row exists after the address change, or the new address receives any request before the new sign-in, or health still shows healthy
```

##### Promises

P3

#### Prefactoring

```text
One refactor commit before the behaviour change. JiraWorkTrackingConnector.cs: not split (one top-level type); extract reading the authorization value from SetAuthorizationHeader (L2). ConnectionSaveService.cs, IConnectionStore.cs, ConnectionStore.cs, IOAuthCredentialStore.cs, OAuthCredentialStore.cs, ConnectionHealthService.cs, WorkTrackingSystemConnectionDto.cs, WorkTrackingSystemConnectionsController.cs: not-applicable, one type each. address-change-show.cs: not-applicable, one script
```

```text
Every Jira request carries the same authorization and address
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorAuthDelegationTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~JiraWorkTrackingConnectorAuthDelegationTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:9

Extend

```text
the published write port of connections, same database context as the sign-in row
```

IOAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs\:5

Extend

```text
owns the row; has no Remove yet
```

DisconnectAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:150

Reuse

```text
left alone: it saves by itself, so it cannot share the unit of work
```

Describe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:232

Extend

```text
already words a lost sign-in
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
an accepted address change signs the connection out, whatever its method
```

ConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:7

Extend

```text
removes the row in the same save
```

OAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs\:7

Extend

```text
Remove
```

JiraWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:21

Extend

```text
reads the sign-in before the site lookup, so a signed-out connection sends nothing
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:13

Extend

```text
requiresReconnect on the list also when an OAuth connection has no sign-in
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:24

Extend

```text
tells the list DTO that the sign-in was looked up and is absent
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1114

Extend

```text
OAuth part of the command; its source file is created in the first slice
```

##### Impact

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:1

UnchangedCompatible

```text
a renewal of a deleted row updates nothing; SaveWithRetry drops the entry
```

data

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

UnchangedCompatible

```text
no schema change
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:1

Changed

```text
requiresReconnect is true in one more case
```

page

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx\:1

UnchangedCompatible

```text
shows its reconnect banner for that flag
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs\:1

UnchangedCompatible

```text
its row without a credential uses no OAuth method
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Changed

```text
an accepted address change signs the connection out, whatever its method
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:1

Changed

```text
SignOut(connectionId), staged
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

Changed

```text
removes the row in the same save
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs\:1

Changed

```text
Remove
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs\:1

Changed

```text
Remove
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

Changed

```text
an OAuth connection without a sign-in is shown as needing one; no new collaborator
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:1

Changed

```text
reads the sign-in before the site lookup, so a signed-out connection sends nothing
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:1

Changed

```text
tells the list DTO that the sign-in was looked up and is absent
```

script

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
OAuth part of the command; its source file is created in the first slice
```

##### Agreement

requiresReconnect on the connection list

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:1

Producer

UnchangedCompatible

```text
same field, same meaning
```

requiresReconnect on the connection list

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx\:1

Consumer

UnchangedCompatible

```text
banner with sign-in
```

##### Not applicable

contract_tests

```text
No route or field shape changes; the validate answer for OAuth is a row of the S1 wire contract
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

###### T3

```text
The sign-in row is written only by Tracker integration; set-up reaches it only through IConnectionStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Lighthouse.Backend.Tests.Architecture
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

Extend

```text
pure rule: address differs from the loaded one, which secrets are missing, hint or sign-out note, buttons enabled
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Extend

```text
keeps the loaded address; gates Save and Validate
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Extend

```text
hint on the secret field; the address of an OAuth connection becomes editable, its other fields stay read only
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts

Extend

```text
sends the token of the loaded copy; saves an OAuth address change without validating first; shows a 400 in the alert
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

```text
isAddress on the sign-in option
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

```text
saves a stored draft again before its sign-in
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test ModifyConnectionSettings connectionFormRules useConnectionSave EditConnection CreateConnectionWizard
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.mappingLink\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

None.

None.

#### Public oracle

```text
On the connection page of a stored connection with a typed secret, once for each name that secret has: open it; change the name; change the address; type the secret; clear it; type the old address back; save after someone else saved. On an OAuth connection: change the address and save. Let a save answer 400. Follow the mapping link. In the create wizard: sign in with OAuth, go back, change the address, sign in again and finish
```

```text
The secret field starts empty and optional. Only after the address differs: 'The address changed. Enter the {display name of the option} again.', with the same name as the label of the field, for example API Token, Personal Access Token or Password, and Save and Validate disabled until the secret is typed. The old address typed back removes the hint and enables them. The save carries the concurrency token of the loaded copy, and a 409 shows the conflict text. OAuth shows 'Saving signs this connection out. Sign in again after saving.', asks no secret and saves without a validate. A 400 shows its text in the alert and keeps what was typed. The link reads 'Mapping and level defaults: Organization › Connection mapping ›' and opens the tab of this connection. The wizard stores the changed address before the second sign-in starts
```

```text
A rename asks for the secret, the text names the field by another word than its label, a changed address can be saved without the secret, the hint stays after typing the address back, an OAuth address change is blocked by the refused validate, a save leaves the concurrency token out, or the wizard changes the address after its sign-in
```

##### Promises

P4

P5

P6

#### Prefactoring

```text
One refactor commit before the behaviour change. ModifyConnectionSettings.tsx: not split (one component with its props); move inputsValid into connectionFormRules.ts (L2). connectionFormRules.ts: not-applicable, one rules module. ConnectionAuthSection.tsx, useConnectionSave.ts, CreateConnectionWizard.tsx: not-applicable, one unit each. WorkTrackingSystemConnection.ts: not-applicable, one model module
```

```text
Save and Validate are enabled in the same cases
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test ModifyConnectionSettings
```

#### Records

##### Decisions

```text
The page compares the address as typed, without normalizing. It can ask once more than the backend, never less.
```

```text
The edit page has only Save, which validates first; Validate exists where the shared form shows it. Both use the same rule. No new request is made, so the loading and failure looks stay as they are.
```

```text
The save sends the concurrency token of the copy the form was filled from. The loaded address and that token are taken together at the first load and are not replaced when the connection is read again after a sign-in. If someone else changed the address meanwhile, the save is a conflict and not a request for the secret. After the write-back Story the page and its save hook hold no Additional Fields or write-back input beyond what the validate still sends.
```

```text
The create wizard keeps a stored draft of an OAuth connection. Going back and changing its address must store the draft before the sign-in starts, not after it, or finishing the wizard would sign the new connection out: ensureDraftConnectionId saves an existing draft again before it returns its id.
```

```text
The name in the text after an address change is the display name of the sign-in option the page already holds: the first secret of the selected method that is not typed yet. An unknown method key uses the tracker's first method that needs a secret, as the page selects it today. One rule in connectionFormRules gives this name to the field label and to the text; there is no second list of names.
```

##### Constraints

None.

##### Reuse

CONNECTION\_COPY

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:12

Extend

```text
owns the copy and field rules of this form
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:59

Extend

```text
the form; its mapping link and that link's test are already shipped and only kept
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:55

Extend

```text
shows only the conflict today and sends no token
```

ConnectionAuthSection

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx\:25

Extend

```text
hint on the secret field; the address of an OAuth connection becomes editable, its other fields stay read only
```

IAuthenticationMethodOption

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:23

Extend

```text
isAddress on the sign-in option
```

ensureDraftConnectionId

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:337

Extend

```text
the one place that stores the draft
```

##### Impact

page

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:1

UnchangedCompatible

```text
after a save it opens the list, where the reconnect banner stands
```

page

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:337

Changed

```text
a stored draft is saved again before its sign-in; a new connection has no loaded address, so nothing is asked again
```

page

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx\:1

Changed

```text
hint and editable OAuth address
```

page

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:1

Changed

```text
pure rule: address differs from the loaded one, which secrets are missing, hint or sign-out note, buttons enabled
```

page

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:1

Changed

```text
keeps the loaded address; gates Save and Validate
```

page

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:55

Changed

```text
sends the token of the loaded copy; saves an OAuth address change without validating first; shows a 400 in the alert
```

model

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:1

Changed

```text
isAddress on the sign-in option
```

##### Agreement

isAddress on a sign\-in option

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:1

Consumer

Migrated

```text
replaces a list of names on the page
```

isAddress on a sign\-in option

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/AuthenticationMethodDto\.cs\:1

Producer

UnchangedCompatible

```text
delivered by the first slice
```

##### Not applicable

architectural_tests

```text
No module edge or new file layer on the page
```

contract_tests

```text
The page and the backend ship together; the wire contract of the first slice pins the bodies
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

###### L4

```text
Buttons and hint depend only on (loaded address, shown address, typed secrets, method): typing the loaded address back gives the starting state
```

Algebraic

Application

connectionFormRules

###### Treatment

Finite

###### Cases

```text
same address, no secret
```

```text
changed, no secret
```

```text
changed, secret typed
```

```text
changed and back, no secret
```

```text
OAuth changed
```

```text
five shapes, asserted on the function without a render
```

###### Evidence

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

None.

##### Contract tests

None.

## ADRs

None.
