# Feature Delta: story-6967-connections-on-graphql

**ADO**: Story #6967 *Tracker connections move to GraphQL*, under Epic #6959. Planned together with #6966 (Organisation set-up,
`docs/feature/story-6966-organisation-set-up-on-graphql/feature-delta.md`), because the two share a border.

**Read first**: ADR-301 (rules for every module) and `docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md` (G1 to G10).

**Order**: this Story, then the git connector of Epic #6427 (Story #6980), then #6966.

## Wave: DISCUSS / Request (verbatim)

Maintainer, 2026-12-30:

> The next epic I'd like to tackle is 6427, however, I think it makes sense to start with story 6967 so we are moved to grapqhl and then do the
> new tracker with this? in our goal to move the stuff stpe by step. thoughts?

> would it make sense to tackle both 6967 and 6966?

> yes, then let's do discuss, design, and devops for both of them now. the git library trial we can do later, so no worries about this yet.

Story #6967:

> Connections to the work tracking systems. Sign-in and OAuth callbacks stay plain HTTP. Also: connection health, the board wizards, additional
> fields and write-back mappings. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and
> REST service go away. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves
> the controllers and DTOs first. Its REST endpoints are marked deprecated.

## Wave: DISCUSS / What the code shows (2026-12-30)

- **19 REST endpoints in seven controllers.** Six of them wait for a tracker or a sign-in provider: check a connection, save additional fields, list
  boards, read a board, test the health, the OAuth callback.
- **Two modules own this.** Tracker integration owns connections, credentials, sign-in and health. Organisation set-up owns the connection save,
  additional fields, write-back mappings, defaults and usage. ADR-270 says so on purpose.
- **The app sends less than REST accepts.** Creating and editing a connection sends its name, tracker, sign-in method and options. Additional fields,
  mappings and defaults are saved on their own. So most refusals of the REST save cannot happen in the app.
- **A right that belongs to no unit has no form in GraphQL yet.** Nearly everything here needs System Admin. The foundation asked the first such
  module to add it.
- **Deleting a connection in use fails without a word.** `WorkTrackingSystemService.deleteWorkTrackingSystemConnection` does not wait for the answer
  and reports success. The dialog has a text for the refusal that can never show.
- **Both connection forms hide a failed load.** When the list of trackers cannot be read, the error only goes to the console. A connection that is
  not found opens the edit page as if a new one were created.
- **Boards of a CSV connection** answer with a server error, because the controller lists the four trackers that have boards.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| K1 | Nothing changes for the user, except K2 and K3 | Confirmed (G5 of the Epic) |
| K2 | **The refusal to delete a connection in use is shown**, in the first slice. No separate bug fix on REST | Confirmed (maintainer, 2026-12-30) |
| K3 | **Screens that move show a could-not-load message with Retry** where they hide a failed load today | Confirmed (maintainer, 2026-12-30) |
| K4 | The mapping of item types to levels and the level defaults belong to #6966. Additional fields and write-back mappings belong here | Confirmed (maintainer, 2026-12-30, with the joint plan) |
| K5 | Starting and ending the sign-in at a tracker move to GraphQL. The callback stays plain HTTP, because the provider's redirect goes there | Confirmed (maintainer, 2026-12-30). The Story says "Sign-in and OAuth callbacks stay plain HTTP"; it is read as signing in to Lighthouse, and the callbacks |
| K6 | One nwdes feature with five slices. Each can be released | Confirmed (maintainer, 2026-12-30) |

## Wave: DISCUSS / Promises

| # | Promise |
|---|---|
| P1 | A System Admin sees the same connections as before, with who uses them, their sign-in state and unreadable secrets |
| P2 | Someone without the right gets "not allowed", whether or not the connection exists. A System Admin gets "not found" for a number that does not exist |
| P3 | A secret is never in an answer. An answer about a connection says only that one is stored, or that it cannot be read |
| P4 | Deleting a connection that a unit uses is refused, the dialog says why, and the connection stays |
| P5 | A connection can be created, checked and edited for every tracker, with the tracker's own words when the check fails |
| P6 | A new address asks for the secrets again and signs out, as today |
| P7 | An edit made on an outdated connection is refused and nothing of the other person's is lost. This holds for the connection, its additional fields and its write-back mappings |
| P8 | Additional fields and write-back mappings keep their rules: Premium, a field in use cannot be removed, a field the tracker does not know is named |
| P9 | The board picker offers the same boards and fills in the same settings. A tracker's refusal keeps its reason |
| P10 | The admin of a unit sees the connections to choose from, without options, sign-in or usage |
| P11 | Signing in at a tracker, signing out, and the health of the connections work as before |
| P12 | Both connection forms say when they could not load, and Retry asks again. A connection that does not exist is named as such |
| P13 | A check, a board list or a health test may take as long as the time limit of the connection allows, as today |
| P14 | The REST addresses answer as before and are marked deprecated |

**Exploration judgment:** skipped. The new behaviours are P4 and P12, both with one known outcome. Order and races (P7) are settled and tested on REST.

## Wave: DISCUSS / Not in this Story

Item types per level and level defaults (#6966); unit settings and creating units (#6966); the git connector (#6980); a hidden tracker
(`Preview__KanbanAsCode`, #6980); more methods to sign in; removing REST (#7007).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. System Admin for everything, any scoped admin for the connections to choose from (P10), as today. New is the way a schema field says so (D1) |
| Lighthouse-Clients CLI / MCP | N/A, because the clients are being retired and the REST addresses they use stay |
| Website marketing surface | N/A, because users see no change worth telling |
| Context map (ADR-270) | Tracker integration and Organisation set-up. No new concept, term, event or edge |
| UI surface (ADR-271) | N/A, because no screen moves |
| Improvement backlog | Checked 2026-12-30, from the ADO descriptions. Before: none. #6977 (one architecture rule per module) and #6808 (events instead of direct calls) are open and unrelated |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-30)

| # | Decision | Why |
|---|---|---|
| D1 | **A field can ask for a right that belongs to no unit**: `[NeedsRight(RbacGuardRequirement.SystemAdmin)]` in Access's `Contracts`. The existing check asks `CanSatisfyRequirementAsync`, as the REST guard does. The schema does not build when the attribute names a right that needs a unit | ADR-301 rule 5. One rule for both APIs. #6966 needs it too |
| D2 | **`Connection` belongs to Tracker integration.** Organisation set-up adds what it owns by name (`usedBy`, `additionalFields`, `writeBackMappings`), through `IConnectionKey` in Tracker integration's `Contracts`. A payload of Organisation set-up that returns a connection holds only its key, a type in those `Contracts`; Tracker integration answers the rest | Same way as Forecasting adds to `FlowItem`. Each module answers what it owns |
| D3 | **The connections to choose from are a type of their own**, `ConnectionChoice`, without options, sign-in and usage. Tracker integration owns it; Organisation set-up adds the fields, the defaults and which defaults the tracker supports, as it does for `Connection` | A scoped admin cannot ask for a field that does not exist. One type with guards per field could forget one |
| D4 | **Create and edit take only what the app sends**: name, tracker (create only), sign-in method, options, and the version (edit only, required) | It removes ten refusals. Options are required, so "left out" cannot be asked. The form keeps the newest version it was given, by `createConnection` and by every `editConnection` |
| D4a | **`ConnectionToCheck` takes** the id of a stored connection (optional), tracker, sign-in method and options. With an id, the server finds the stored connection itself: it fills in the kept secrets, answers `secret_required` or `sign_in_required` after a new address, and checks the **stored** additional fields too | The check of today does the same, but the app sends the additional fields it has loaded. They are the stored ones, because this form cannot edit them |
| D5 | **The orchestration leaves the controllers first**, behaviour-free: `ConnectionChanges` (create, edit) next to the connection save in Organisation set-up; `ConnectionList`, `ConnectionRemoval` and `ConnectionBoards` in Tracker integration. REST and GraphQL use them | ADR-301. The cleaning of a Jira address exists twice today and goes behind Tracker integration's port |
| D6 | **A connection has boards when its connector offers them** (`IBoardInformationProvider`), asked through the connector factory instead of a list of four trackers. One without them answers the refusal `NO_BOARDS` | ADR-285. The git connector then needs no entry here |
| D7 | Refusals the app can run into are reasons in the answer: `IN_USE`, `CHANGED_MEANWHILE`, `SECRET_NEEDED`, `NOT_PREMIUM`, `NOT_ACCEPTED`, `FIELD_IN_USE`, `NO_BOARDS`. Those with a composed sentence carry it as `message` | ADR-301 rule 7. The sentences name fields and units, so the server keeps writing them |
| D8 | **The verdict of a tracker keeps its code as text**, with message and technical details | An open set of about 60 codes that every connector extends |
| D9 | Checking a connection and testing its health are mutations | The first sends secrets, the second stores its verdict. A change is never compressed |
| D10 | **A field that waits for a tracker is marked `[AsksTheTracker]`, and a request with such a field has no time limit of its own**, as over REST. The connection's own limit and the caller leaving still end it. Every other request keeps the library's limit | The time limit of a connection is a setting of the user (P13), so any fixed number could cut what REST completes. The mark is read from the fields asked for, as `[SafeToCompress]` is |
| D11 | A write-back mapping names the **level** it applies to as a number, not `Team` or `Portfolio` | ADR-301 rule 3. The stored value has two forms, so a level above the second is refused as an invalid request |
| D12 | A new additional field has no id in the input. The negative numbers of REST are not carried over | They linked a mapping to a field created in the same save. The app saves the two apart |
| D13 | `connections`, `connectionChoices`, `trackers` and `connectionHealth` are marked safe to compress; options of a connection are **not** | An option holds text an admin typed beside the note that a secret is stored. Leaving it out costs little |
| D14 | The health list in the task popover stays silent when it fails | A deliberate choice in the code, with its reason. K3 is about screens that hide a failure by mistake |
| D15 | **The view model `WorkTrackingSystemConnection` stays** until #6966 B, and the new reads map to it | The unit settings use it in about 20 files. Changing them twice gains nothing |

### Schema (shape, not every field)

```graphql
type Query {
  connections: [Connection!]!                     # System Admin
  connection(id: Int!): Connection                # System Admin
  connectionChoices: [ConnectionChoice!]!         # any scoped admin
  trackers: [TrackerTemplate!]!                   # any signed-in user: sign-in methods, options, highest level
  connectionHealth: [ConnectionHealth!]!          # System Admin
}
type Connection {
  id: Int!  name: String!  tracker: Tracker!  version: UUID!
  highestPlace: Int  signIn: ConnectionSignIn!    # method, granted rights, needs reconnect, needs consent
  options: [ConnectionOption!]!                   # a secret has no value, only its state
  boards: BoardsPayload!  board(id: String!): BoardPayload!
  usedBy: ConnectionUsage!                        # this and the rest added by Organisation set-up
  additionalFields: [AdditionalField!]!  writeBackMappings: [WriteBackMapping!]!
  defaults: ConnectionDefaults!  supportedDefaults: [ConnectionDefault!]!
}
type ConnectionChoice {
  id: Int!  name: String!  tracker: Tracker!  highestPlace: Int
  additionalFields: [AdditionalField!]!  defaults: ConnectionDefaults!  supportedDefaults: [ConnectionDefault!]!   # added by Organisation set-up
}
type Mutation {
  checkConnection(connection: ConnectionToCheck!): ConnectionVerdict!
  createConnection(connection: NewConnection!): ConnectionPayload!
  editConnection(id: Int!, edit: ConnectionEdit!): ConnectionPayload!
  deleteConnection(id: Int!): DeleteConnectionPayload!
  saveAdditionalFields(connectionId: Int!, edit: AdditionalFieldsEdit!): AdditionalFieldsPayload!
  saveWriteBackMappings(connectionId: Int!, level: Int!, edit: WriteBackMappingsEdit!): WriteBackMappingsPayload!
  startTrackerSignIn(connectionId: Int!): TrackerSignInPayload!     # the address to open, or NOT_PREMIUM
  endTrackerSignIn(connectionId: Int!): EndTrackerSignInPayload!    # or NOT_PREMIUM, as today
  testConnection(id: Int!): ConnectionHealth!
}
```

`AdditionalFieldsEdit` holds the version, the fields and `startUpdates`: whether the units that use the connection are refreshed after the save, as today.

A connection that does not exist is the error `not-found`; a missing right is `not-allowed` and comes first (ADR-301 rule 6).

### Who reads which connections

| Reader | Query | Why |
|---|---|---|
| Settings › Connections, and the tab with the mappings | `connections` | System Admin only |
| Edit a connection | `connection(id)` | It reads the whole list today and searches it |
| Create a unit, on every level | `connections` | System Admin only; the board picker needs the sign-in method |
| Overview | `connections` | It shows a missing sign-in. "Not allowed" is its own state there and stays one |
| Settings tab of a unit | `connectionChoices` | The admin of a unit reads it (P10) |

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| `IConnectionReader`, `IConnectionStore`, `IConnectionCredentials`, `IOAuthCredentialReader`, `IConnectionValidationService` | REUSE | They hold the rules |
| `IConnectionSaveService`, `IAdditionalFieldsAdministration`, `IWriteBackMappingsAdministration`, `IWorkTrackingSystemConnectionUsage` | REUSE | They answer with named outcomes already |
| `IConnectionHealthQuery`, `IConnectionHealthCheck`, `IOAuthSignIn`, `IStoredOAuthGrant`, `ConnectionInUsePolicy` | REUSE | Ready as they are |
| Code in the connection and wizard controllers and in their DTOs | EXTEND (move, D5) | Logic in HTTP code |
| `UnitAccessCheck` | EXTEND (D1) | The same place decides which check a field gets |
| `[ChecksAccessItself]`, `[SafeToCompress]`, `[ReplacedByGraphQl]`, `askGraphQl`, `ServicePortHarness`, the payload shape | REUSE | From #6960 and later |
| `ConnectionList`, `ConnectionRemoval`, `ConnectionBoards`, `ConnectionChanges`, `NeedsRight`, `AsksTheTracker`, `IConnectionKey` | CREATE_NEW | Nothing answers these outside HTTP |
| `WorkTrackingSystemService.ts`, `WizardService.ts`, `OAuthService.ts`, `ConnectionHealthService.ts` | REPLACE | By the module's narrow port and the generated types |

## Wave: DESIGN / Boundaries

```text
   Settings › Connections · connection forms · board picker · unit settings · task popover
                                   │
                     src/modules/connections (reads, changes, one public entry)
                                   │  /api/graphql                         /api/oauth/callback (stays HTTP)
              ┌────────────────────┴───────────────────┐                             │
   TrackerIntegration/Adapters/GraphQl    OrganisationSetup/Adapters/GraphQl         │
   connections · trackers · boards ·      usedBy · additionalFields ·                │
   delete · sign-in · health              writeBackMappings · create · edit          │
              │                                        │                             │
   TrackerIntegration/Application ◄── Contracts ── OrganisationSetup/Application     │
   ConnectionList · ConnectionRemoval ·            ConnectionChanges ·               │
   ConnectionBoards · validation · OAuth ◄─────────── ConnectionSaveService ─────────┘
              │
        connectors ──► Jira · Azure DevOps · Linear · ServiceNow · CSV
```

- **Contexts:** no new edge. Tracker integration reaches Organisation set-up only through its `Contracts` (`IUnitReader`, for "in use"), as today.
- **External calls:** none new. The same trackers are asked for the same things.
- **Kernel classes:** `WorkTrackingSystemConnection`, `ConnectionValidationResult` and the health DTO are still held by REST and move with #6978.
- **ADR:** ADR-301 rule 5 gets the right without a unit (D1), and a rule on time limits (D10). No new ADR.

## Wave: DESIGN / Looks

| View | Data on its way | Could not be loaded |
|---|---|---|
| Connections in Settings | As today: spinner | As today, **new: Retry** |
| **Create a connection** | As today | **New (K3)**, sketch A |
| **Edit a connection** | As today | A failed read of the connection: as today, "Could not load this connection." with "Try again". **New (K3):** the same for a failed list of trackers, sketch A; not found: sketch B |
| Delete dialog | **New:** the button is busy until the answer is there | **New (K2)**, sketch C |
| Additional fields, write-back mappings | As today | As today: message and Retry |
| **Board picker** | As today | The message as today, **new: Retry** |
| Task popover, health | As today | As today: silent (D14) |

```text
 A  Create a connection                       B  The connection does not exist
┌───────────────────────────────────────┐    ┌───────────────────────────────────────┐
│ ⚠ The connection form couldn't be     │    │ ⚠ This connection no longer exists.   │
│   loaded.                             │    │                                       │
│                             [ Retry ] │    │              [ Back to Connections ]  │
└───────────────────────────────────────┘    └───────────────────────────────────────┘

 C  Delete a connection that is in use
┌───────────────────────────────────────────────┐
│ Delete "Jira Cloud"?                          │
│ ⚠ <the sentence the server already sends>     │
│                        [ Cancel ]  [ Delete ] │
└───────────────────────────────────────────────┘
```

A and B reuse `CouldNotLoad`, the look of the additional fields. The edit page keeps the look and the words it has. C is the existing dialog with the error text it already has. "Connection" stands for the
organisation's own word for a work tracking system, as in these screens today.

## Wave: DESIGN / Slices

Every slice starts with behaviour-free commits that move the logic it needs (D5).

| Slice | Delivers | Promises | Rigor (accepted 2026-12-30) |
|---|---|---|---|
| **S1** (skeleton) | The list of connections in Settings, and deleting one with its refusal. Brings `NeedsRight` (D1), the type `Connection` and the frontend module | P1, P2, P3, P4 | `thorough` |
| **S2** | Creating, checking and editing a connection, with both failure looks. Brings the mark for tracker questions (D10) | P5, P6, P7, P12, P13 | `thorough` |
| **S3** | Additional fields and write-back mappings | P7, P8 | `standard` |
| **S4** | The board picker, and the connections that unit settings and the overview choose from | P9, P10 | `standard` |
| **S5** | Signing in at a tracker, and connection health. The old frontend services go; REST is marked deprecated | P11, P14 | `standard` |

Between S2 and S5 the create form asks for the sign-in over REST. The item type step of the form stays on REST until #6966 A.

### Where every REST address goes

`C` is `worktrackingsystemconnections`.

| REST | GraphQL | Slice |
|---|---|---|
| `GET C`, `GET C/{id}` | `connections`, `connection` | S1 |
| `DELETE C/{id}` | `deleteConnection` | S1 |
| `GET C/supported` | `trackers` | S2 |
| `POST C/validate` | `checkConnection` | S2 |
| `POST C` | `createConnection` | S2 |
| `PUT C/{id}` | `editConnection`; its other parts through the saves of S3 and the level defaults of #6966 A | S2 |
| `GET`, `PUT C/{id}/additional-fields` | `connection.additionalFields`, `saveAdditionalFields` | S3 |
| `GET C/{id}/write-back-mappings`, `PUT …/{appliesTo}` | `connection.writeBackMappings`, `saveWriteBackMappings` | S3 |
| `GET wizards/{id}/boards`, `GET …/{boardId}` | `connection.boards`, `connection.board` | S4 |
| `GET C/summary` | `connectionChoices` | S4 |
| `POST oauth/{providerKey}/connect`, `…/disconnect` | `startTrackerSignIn`, `endTrackerSignIn` | S5 |
| `GET connectionhealth`, `POST connectionhealth/{id}/test` | `connectionHealth`, `testConnection` | S5 |
| `GET oauth/callback` | none: stays plain HTTP (K5), not deprecated | |

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, no web host. One row per promise.
- **Rights (P2, D1):** every new entry refuses a scoped admin and a reader before it looks for the connection; `connectionChoices` lets a scoped admin
  in. A test builds a schema with `NeedsRight(TeamRead)` and expects the named failure.
- **Secrets (P3):** a stored secret is a known text; no answer of S1 to S5, no error and no log line of a failed check holds it.
- **In use (P4):** at the port and in the frontend. The frontend test goes through the real module port, not a mock of it: a mock is what hid the bug.
- **Draft in the create form:** the form saves its draft again before a sign-in. It has to keep the version that `createConnection` answered, or D4 refuses the
  second save. One test for exactly this.
- **Time limit (P13, D10):** the test sets a very short limit. A marked field that answers later still answers; an unmarked one is ended. A second test names a
  field that reaches a connector and has no mark.
- **Check of a stored connection (D4a):** one row each for a kept secret, a new address, and a stored additional field the tracker no longer knows.
- **Boards (D6):** one row per tracker: it has boards or answers `NO_BOARDS`.
- **Same answers (P1):** GraphQL compared with REST on the demo data, with written-out figures, because both ask the same class.
- **No query per row:** the number of database commands is the same for 3 and for 30 connections (`usedBy` and the added fields load for all at once).
- **Formal model:** not used. No new state or concurrency; the version check is the existing one. The maintainer may ask for one.
- **E2E:** no page object waits for these addresses. `OAuthConnection.spec.ts` and the set-up helpers call REST directly and keep doing so. S2 and S5 run
  the connection and OAuth specs, because they change controls of the set-up.

### Slow tests in the area (CI run 52761667074, 2026-12-30)

"Host" means: on the list of tests that still start a web host. Connection tests with a host that are not listed take under 3 s each.

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| S2 | `OrderedParentSources.ConnectionParentSourcesScenarios` (host) | 6 | 13.3 s | Its subject is a default saved with the connection. Service port, on `ConnectionChanges` |
| S2 | `ConfigureOncePerConnection.Slice06DefaultChangeUpdatesTheFollowersScenarios` (host) | 2 | 7.1 s | Service port, together with the row above |
| S2 | `ServiceNowConnectionAcceptanceTest` (host) | 6 | under 3 s | Service port, on the check |
| S3 | `Acceptance.FieldsOnMapping.AdditionalFieldsEditTest`, `Acceptance.WriteBackOnMapping.WriteBackMappingsEditTest` | 43 | 7.5 s | At the service port already. Drop rows the new oracles repeat |
| S5 | `TaskManager.Slice05AnyBrokenCredentialSaysSoTest` | 17 | 5.6 s | Read first: starts a host or not? Then service port |
| #6966 | The other `ConfigureOncePerConnection` classes (host) | | about 28 s for the five above 3 s | Their subject is a unit that follows a default: #6966 |
| stay | The wire contracts of connections, fields and mappings | | | Contracts of REST; they go with it (#7007) |
| S2 | `CreateConnectionWizard.test.tsx` | 43 | 8.6 s | Rules onto the form's functions; keep one test per step |
| S3 | `ConnectionWriteBack.test.tsx` | 28 | 5.8 s | Rules onto the mapping functions |

## Wave: DESIGN / For the git connector (#6980)

What it finds after this Story:

- One new value of the enum `Tracker` and one entry in the tracker factory. `trackers` leaves it out while `Preview__KanbanAsCode` is off, and
  `createConnection` refuses it. #6980 builds both.
- Its workflow files are boards (D6): it implements `IBoardInformationProvider` and needs no other backend entry for the picker. The noun
  "Workflow" is a text of the frontend's picker entry.
- Its design lists the frontend tables that need an entry. S2 and S4 move those files, so #6980 checks the names before its DELIVER.

## Wave: DESIGN / Risks

1. **The library's time limit is read from its documentation, 30 seconds, and not measured** (D10). S2 first shows that it can be lifted for one request. If it cannot,
   our endpoint sets the limit itself, because it already owns the call and its cancellation.
2. **One save, two modules.** Create and edit live in Organisation set-up, the type `Connection` in Tracker integration. The architecture tests of both modules run in S1 and S2.
3. **Unit settings read connections in many files.** S4 changes the read, not the view model (D15). It runs the full frontend tests before its review.
4. **A script that edits a connection with everything in one call** has no single GraphQL counterpart. That is intended; the migration notes of #7007 name the three saves.

## Wave: DEVOPS (2026-12-30)

- **Platform risk:** none new. Same process, port and database; no migration, no new secret, no new pipeline stage. A request that asks a tracker (D10) can
  stay open longer than GraphQL allows today, and no longer than over REST.
- **Secrets in logs:** the server logs the name of an operation, never its variables. S2 pins that, because it is the first Story that sends secrets over GraphQL.
- **Rollback:** the previous release. REST stays, so an old browser tab keeps working during an update.
- **OpenAPI contract (ADR-297):** the addresses above become deprecated in `openapi/v1.json`; that is no breaking change.
- **Proxies:** a customer's reverse proxy may end a request after 60 seconds. That is so for REST today and does not change.
- **Usage data:** N/A for new events, because users get nothing new to use. `WorkTrackingSystemConnected` comes from the browser after a connection was
  created; S2 keeps it, with a test.

## Wave: DESIGN / Review (2026-12-30)

Independent review by `nw-solution-architect-reviewer` (sonnet), read-only. Round 1: rejected together with #6966, for the time limit, the input of the check and the
missing list of who reads which connections. Round 2: **approved**.

## Wave: DELIVER / What the code said (2026-12-30)

Found while the design was recorded in nwdes. No decision changed.

- **Order:** the slices run one after the other, S1 to S5. S3 and S4 need the tracker mark of S2, and S4 the type of an additional field from S3.
- **Time limit (D10):** the library has one limit for the whole schema and no setting per request. Tried in a scratch project with the version we use: a request step of our own, placed
  first in `GraphQlApi.cs`, ends an unmarked request and lets a marked one answer. It also ends when the caller leaves.
- **Time limit in the tests (S2):** no setting for the limit is added. Our own request step measures the 30 seconds with the registered `TimeProvider`, and the
  tests advance that clock. The library's own limit is set so long that it never ends a request first.
- **`NOT_ACCEPTED` (S2):** nobody found a case that reaches it, so it has no test. The crafter leaves it out unless the code shows a case.
- **Sketch B (S2):** the way back is the "Back to ..." link that the page already has, with the configured word, not a new button.
- **`[AsksTheTracker]` (S2)** is tested on changes only. The first marked read comes with S4.
- **While a save is on its way (S2, host decision in AFK mode, for the maintainer to look at):** Back, Next, Cancel, Create and the choice of a tracker are disabled in the wizard. While a
  check is on its way, Back and Cancel stay usable, because a tracker can take minutes. A change of the form drops the verdict of a check, never the answer of a save.
- **Left as it is (S2):** in the edit form, Save stays busy after a change until the check that is on its way answers. The cause is the shared `ActionButton`.
- **Level of a mapping (S3, 2026-12-31):** it is the number `LevelId` gives a level, 1 for the leaf level and 2 for the one above. 0 and 3 are invalid requests. The recorded facts said
  "0 and 1", which are the values of the stored enum; those stay inside. Write-back on higher levels is Epic #6349, as decided on 2026-12-11.
- **The list also asks who uses a connection (S3)**, because the mapping tab offers to update those units after a save.
- **Names of the defaults (S4):** `ConnectionDefaults` holds `parentSourcesForLeafUnits`, `parentSourcesForUpperUnits`, `dependencyFieldForUpperUnits`,
  `sizeEstimateFieldForUpperUnits`, `featureOwnerFieldForUpperUnits`, `estimationForLeafUnits` and `estimationForUpperUnits`. The enum `ConnectionDefault` has the same
  seven names. A parent source has `kind` and `additionalFieldId`; an estimation has `additionalFieldId`, `unit`, `useNonNumericEstimation` and `estimationCategoryValues`.
- **Refusal of a board question (S4):** `code`, `message`, `technicalDetails` and `field`, as the verdict of a tracker has them; `NO_BOARDS` is one of the codes.
- **Retry in the board picker (S4, host decision in AFK mode after K3):** it is also offered when the settings of one board could not be read, and reads that board again.
- **New edges:** Tracker integration reaches Access and Licensing for the first time, their `Contracts` only: `[NeedsRight]` in S1, Premium in S5. The context map allows it. The architecture
  test, ADR-270 and `ARCHITECTURE.md` get a line. The sentence "no new edge" above is wrong in that point.
- **Mapping tab:** it reads fields and mappings from the shared list of connections, so it stays on REST until S3. Until then a change drops both caches.
- **Health addresses:** they have no v1 route and are not in `openapi/v1.json`, so their deprecation is marked in the code only.
- **Words:** new messages say "Retry", as in the accepted sketches. Messages that exist keep their words, and the delete dialog keeps its title (K1).
- **`Slice05AnyBrokenCredentialSaysSoTest` starts a web host.** It moves to the service port in S5.
- **Followers of a default stay out of `usedBy` here.** Only the level defaults show them, so they come with #6966. S1 answers how many leaf units and upper units use a connection.
- **The sign-in has no field `state`.** REST has no such value; "needs reconnect" and "needs consent" say all that a page shows.
- **Where the sign-in hook and the health types live (S5, 2026-12-31):** `useOAuthSignIn` stays in `src/hooks` and the health types are in `src/models/WorkTracking`, not in
  `modules/connections` as the recorded targets say. `ConnectionsSection`, `OAuthAuthForm` and the banners are components, and `layerBoundaries.enforcement.test.ts` lets components
  import from modules in nine listed places only. The operations themselves are in `modules/connections/sign-in` and `modules/connections/health`.
- **`testConnection` is a field class of its own (S5)**, because one class cannot extend both the queries and the changes. The schema shows the existing enum `ConnectionHealthState`.
- **Two more frontend files belong to S1:** `ApiServiceContext.tsx` and `MockApiServiceProvider`, because the new port is handed to the pages there, as `ReportsApi` is.

### How the slices are checked (2026-12-30)

- **Maintainer:** the full suite runs once per slice; small fixes after it get the tests they affect plus both builds. Mutation testing runs per changed module, 80 % each, with a second look at
  survivors. Both rules are in the project files.
- **Host:** the implementer may add tests outside the declared files when a defect would otherwise go unseen, and may refactor what the slice touches inside its commit.
- **S1, accepted:** when a delete is refused after its dialog was cancelled, nobody is told; the connection stays in the list.

### Where the rows of two deleted host tests are proven now (2026-12-31)

The whole-candidate review asked for this map. No row was lost.

| Old row | Proven now |
|---|---|
| **`ServiceNowConnectionAcceptanceTest`** (6): can be chosen in the wizard; the entry carries the fields of the form | `CreatingCheckingAndEditingConnectionsOverGraphQlTest.Someone_who_is_no_admin_reads_for_every_tracker_how_to_sign_in_and_what_to_enter`: names ServiceNow with its three options and compares the list with the REST answer |
| Check of an instance that is not there | `ServiceNowConnectionCheckAtThePortTest.A_check_says_that_the_instance_cannot_be_reached`; the status REST gives it: `WorkTrackingSystemConnectionsControllerTest.ValidateConnection_DetailedValidationFailure_ReturnsBadRequestWithMessage` |
| The password is never handed back | `A_created_connection_is_stored_with_its_secret_sealed_...`, row `SERVICE_NOW`; the read in `ConnectionListAndDeletionOverGraphQlTest` (`Password=<stored>`); over REST `WorkTrackingSystemConnectionDtoTest` |
| The board list and one board are refused with a reason | `ServiceNowConnectionCheckAtThePortTest.Its_boards_or_one_of_them_are_refused_...`, two rows |
| **`Slice05AnyBrokenCredentialSaysSoTest`** (17): a rejected refresh; a refresh that works replaces the failure | `ConnectionHealthAtThePortTest.A_refresh_that_works_replaces_the_failure_before_it`, which checks both states; a test the tracker rejects: `A_probe_the_tracker_refuses_is_recorded_as_a_credential_problem` in the same class |
| A failure without a reason reads unreachable; a second failure says its own reason | `BrokenCredentialsAtThePortTest.A_connection_that_fails_twice_...`, which checks both states |
| A stopped refresh says nothing | `TeamUpdaterTest.TriggerUpdate_Cancelled_TellsConnectionHealthNothing` |
| An unreadable secret is not offered to the tracker; the field to enter again is named | `BrokenCredentialsAtThePortTest.A_secret_that_cannot_be_read_...` |
| A test with a broken grant; a rejected refresh outranks a valid grant | `BrokenCredentialsAtThePortTest`, one row each |
| Nothing observed is not healthy; every connection is listed; a lost and an intact grant | `TrackerSignInAndConnectionHealthOverGraphQlTest.The_health_of_every_connection_is_what_REST_answers_...` |
| A test asks once and is recorded; the other connections stay as they were | `TrackerSignInAndConnectionHealthOverGraphQlTest.Testing_a_connection_answers_the_new_verdict_...` |
| A missing connection; someone who is no admin | `ConnectionHealthControllerTest`, and `Only_a_System_Admin_gets_in_...` and `A_connection_that_does_not_exist_is_not_found` over GraphQL |

### First EXAMINE (2026-12-31): rejected

11 of 18 expectations are met, 6 were not fully seen (`observation_gap`) and one is a violation:

- **E8:** a check of Azure DevOps that fails for a reason the connector does not know answers only "Connection validation failed due to an unexpected error." The connector drops the reason; Jira and Linear pass it on. It was like this before this Story, and it breaks P5, so it is fixed here, with a test that is red first.
- **Not fully seen:** who uses a connection, in the app (E1); create and check on the form for every tracker (E7); the sign-out of a signed-in connection by a new address (E9); a chosen board taken over into the settings (E13); the tracker of a choice in the settings of a unit (E14); a comparison of REST with the old version (E18). The examine command shows what it can of these in the second round.

**What followed (2026-12-31):**

- **E8 is fixed** (e7c5194d0): the check passes on the reason. For the examined case it is "Basic authentication requires a secure connection to the server.": the client library sends no token over plain http.
- **The maintainer accepts two gaps**, recorded as waivers: the sign-out of a connection signed in at a real tracker (E9) and the comparison of REST with the old version (E18). No other gap is accepted.
- **E14 was worded wrongly by the host:** it said the settings of a unit show the tracker of a connection. They always listed the name only, and P10 does not ask for the tracker. The examiner classed it `expectation_defect`; E19 replaces it.
- **Seen on the way, older than this Story, not changed:** REST answers 500 when asked for the boards of a CSV connection (GraphQL answers `NO_BOARDS`).

### Second EXAMINE (2026-12-31): rejected, without a defect to fix in the code

E7, E8 and E13 are met now. E9 is unmet only in the part the maintainer accepted. Open:

- **E1, classed as a violation:** for the same stored secret REST says `Envelope` and GraphQL says `STORED`. That is on purpose: P3 lets an answer say only that a secret is stored or cannot be read, and `Envelope` names how it is encrypted. "The same options as REST" in E1 is wider than the promise.
- **E18, a second gap:** the REST address for connection health is not in the published API description, neither before this Story nor now, because it has no `v1` address. So its deprecated mark cannot be seen there, although the code sets it.
- **E19:** nobody had seen the admin of a unit choose and save a connection. The `rights` topic shows it now: chosen, saved, still there after a reload, and stored.
- The admin of a unit does not get the board picker; only a System Admin does, as before.

**Maintainer decision (2026-12-31): push without another round.** The three open points (E1, E18, E19) are accepted as they are. The last recorded examination stays rejected; no further one was run.

**Mutation after the slice runs:** the only production code changed since then is the last catch of `ValidateConnection` in the Azure DevOps connector. It was mutated by hand (the reason left out: its test fails), not with Stryker.

### Real trackers (maintainer, 2026-12-30)

- **The existing Playwright specs that use a live tracker are the proof for real trackers**, not the OAuth one: `ado`, `jira`, `linear`, `servicenow`, and `csv` with them. The page objects
  change first where words change.
- **When:** before the push of S2 (create and check) and of S4 (choose a board), and on the finished candidate before EXAMINE. Not more often: CI uses the same Linear key.
- **What they do not show:** editing a connection, a refused address, an unknown additional field, a slow tracker. Tests with a stand-in tracker cover those. The sign-in at a real tracker is a
  gap that EXAMINE names.
- **A rule about Playwright in EXAMINE is coming to `CLAUDE.md` from another session.** Read it on `origin/main` before each push and before EXAMINE; it wins over this block.

## Before DELIVER

Accepted by the maintainer on 2026-12-30: the design, the sketches A to C and the rigor per slice. DELIVER starts in AFK mode.
