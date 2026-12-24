# Story 6757: find API keys by key ID

ADO Story 6757. The request is in `handoff.json`; where it came from is left out there.

## DISCUSS (2026-12-23)

### Who and why

Two people gain from this. An administrator of an instance that is reachable from outside no longer has a sign-in path that
anyone can use to keep the server busy. A person who runs scripts, the CLI or an MCP server gets every call checked at once.

Today each request with a key runs one slow hash per stored key until one matches. A wrong key always runs all of them.

### Maintainer decisions

| # | Decision | Status |
|---|---|---|
| M1 | A new key looks like `lh_<id>_<secret>`. | Confirmed |
| M2 | An old key is switched to the fast check on its first successful use. | Confirmed |
| M3 | The list does not mark old keys and does not ask to regenerate them; only the documentation explains them. This replaces that sentence of the Story. | Confirmed |
| M4 | Old keys stay valid, without an end date. Slow checks of old-form keys are limited to a small number per minute; beyond that the answer is "too many attempts". New and switched keys are never affected. | Confirmed, after comparing the effort with an end date and with dropping all old keys |
| M5 | The start of a key is shown in its own Key column after Name. An old key shows a dash. | Confirmed |
| M6 | DISCUSS, DESIGN and DEVOPS run now; DELIVER does not start. The documents stay local. | Confirmed |

### What the user sees

The table keeps its style and only gains the column. This is the maintainer's choice M5, drawn against today's columns.

```
Name        Key             Description   Scopes            Created At   Last Used   Actions
CI          lh_ab12cd34…    Build jobs    Admin · Roadmap   20/12/2026   today       🗑
Old report  –               Monthly       Unrestricted      03/02/2026   01/12/2026  🗑
```

- Loading and failure: the column comes with the list, so it has no state of its own. A list that cannot be loaded shows
  today's message.
- The dialog that shows a new key once is unchanged; the key in it is only longer.
- A script that runs into the limit gets "too many attempts" (429) instead of "not signed in" (401).

### Scope

In: the form of new keys, finding a key by its ID, the switch of old keys, the limit on slow checks, the Key column, the docs.

Out: an end date for old keys, rotating a key in place, an expiry date for keys, a limit on wrong keys in the new form (each
costs one lookup and one fast hash).

### Slices

| Slice | What it delivers | Depends on |
|---|---|---|
| S1 | A new key has the new form, signs in through its ID, and is recognisable in the Key column | – |
| S2 | An existing key keeps working and is checked fast after its first use | S1 |
| S3 | Wrong old-form keys are limited to a few slow checks per minute; docs for all of it | S2 |

S1 is the walking skeleton: it goes from creating a key in the dialog to a signed-in call.

### Cases looked at

No model was run. The cases are few enough to list, and the one real race (two first uses at once) goes to DESIGN with its own promise.

| Key sent | Stored key | Answer | Slow hashes |
|---|---|---|---|
| New form, right | new | signed in | 0 |
| New form, unknown ID, wrong secret or broken | any | refused, one and the same answer | 0 |
| Old form, right | already switched | signed in | 0 |
| Old form, right | not switched, limit free | signed in, and switched | up to one per key not switched |
| Old form, right | not switched, limit used up | too many attempts; the same key works later | 0 |
| Old form, wrong | some not switched, limit free | refused | one per key not switched |
| Old form, wrong | some not switched, limit used up | too many attempts | 0 |
| Old form, wrong | all switched | refused | 0 |

### Questions for DESIGN

- How an old key that happens to start with `lh_` is told apart from a new one.
- What the limit is, whether it counts per instance or per address, and whether an administrator can set it.
- How long the ID is, and how much of it the list shows.
- What happens to new and switched keys when an instance goes back to an earlier version.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | None. No new action or page; who may list, create and delete keys stays as it is. The Key column shows a person only the start of their own keys, as the list does today. |
| Lighthouse-Clients CLI / MCP | No change needed. The key is an opaque value to them, and the list answer only gains a field. |
| Website marketing surface | N/A, it is a security improvement; the release notes are its place. |
| Context map | Context **Access** only. New glossary terms: key ID, key secret. No domain event, no new edge. UI surface: Access, API Keys, where it already is. |
| Improvement backlog | N/A, asked only for new Epics. |

## DESIGN (2026-12-23)

The records are in `handoff.json`, readable as `architecture.md`; the lasting decision is
`docs/product/architecture/ADR-017.md`. Nothing is built. No build and no test ran for this wave.

### Answers to the questions of DISCUSS

| Question | Answer |
|---|---|
| How is an old key that starts with `lh_` told apart? | By its length. An old key always has exactly 43 characters, a new one 63. A key is read by position and never split at `_`, because the secret may contain that character. |
| How long is the ID, how much is shown? | 16 characters (0-9, a-f), from 8 random bytes. The list shows `lh_` and the first 8 of them. |
| What is the limit, and who does it count? | 10 slow checks in 60 seconds, for all callers together, in each running server process. An administrator can change both numbers. |
| What happens when an instance goes back to an earlier version? | Every key keeps working, slowly as before. See below. |

### The key and what is stored

`lh_` + 16-character ID + `_` + 43-character secret (32 random bytes).

| Kind of key | Key ID (`PublicId`, new) | Fast hash (`KeyDigest`, new) | Slow hash and salt (as today) |
|---|---|---|---|
| New | set | set | set |
| Old, not used since the upgrade | empty | empty | set |
| Old, used once | empty | set | set |

The fast hash is SHA-256 over the whole key. That is enough because the secret is 32 random bytes, not a password somebody
chose. Both new columns may be empty and must be unique when set; one migration in S1 adds them and rewrites no row.
A new key still gets the slow hash, only so that an earlier version, after going back or beside this one during an update,
can sign it in. It costs one slow hash when the key is created and nothing afterwards.

### What one request costs

| Key sent | Database reads to find it | Slow hashes | Answer |
|---|---|---|---|
| In neither form | 0 | 0 | refused |
| New, right | 1 | 0 | signed in |
| New, unknown ID or wrong secret | 1 | 0 | refused, the same answer |
| Old, already switched | 1 | 0 | signed in |
| Old, wrong, every old key switched | 1 | 0 | refused; the limit is not touched |
| Old, needs the slow check, limit free | 1 | up to one per key not switched | signed in and switched, or refused |
| Old, needs the slow check, limit used up | 1 | 0 | too many attempts (429), with the seconds to wait |

### The switch, and two first uses at once

One query fetches the key with this fast hash together with every key that has none yet. With two queries another request
could switch the key in between, and a valid key would be refused. A key that passes the slow check gets its fast hash in the same
save that records the last use. Two first uses write the same value, so both sign in and no lock is needed.

### The limit

- It is asked only when a slow check is really needed. New keys and switched keys never meet it.
- It counts per server process because it protects that process. A limit per address would not stop someone with many
  addresses, and behind a proxy all callers can look like one.
- The setting is `RateLimits:Policies:SlowApiKeyChecks` (`PermitLimit`, `WindowSeconds`). A missing or impossible number means
  10 in 60, never "no limit". `RateLimits:Enabled=false` switches it off with the other limits.
- The key check itself writes the 429. The usual place for "not signed in" belongs to the browser sign-in and would answer 401.

### Good to know

- While someone floods an instance with wrong old-form keys, an old key that was not used since the upgrade can be told "too many
  attempts" for as long as the flood lasts. A new key helps at once.
- An instance with many old keys and busy scripts may see a few 429 answers in the first minutes after the upgrade. The
  number can be raised for that day.
- After going back to an earlier version and creating keys there, those keys count as old ones after the next upgrade.

### Shape

```
   Browser: API Keys page          Script, CLI, MCP client
              |                               |
              v                               v
   [ ApiKeyController ]         [ ApiKeyAuthenticationHandler * ]
              |                               |
              +---------------+---------------+
                              v
                   [ ApiKeyService * ] ----> [ SlowKeyCheckLimit + ]
                       |            |
                       v            v
             [ ApiKeyText + ]   [ ApiKey * ]
                       |
                       v
              [ IApiKeyRepository * ]
                       |
                       v
          [ ApiKeys table: 2 new columns * ]

   + new    * changed    no mark: code unchanged
```

No new external call, no domain event, no new edge on the context map. The context is Access; the glossary gains key ID, key
secret and slow key check in S3. Who may do what, the browser sign-in, embedded views and the clients stay as they are.

### Patterns weighed

| Pattern | Verdict | Why |
|---|---|---|
| Value object for the text of a key | Chosen | One type makes and reads both forms and never prints the secret |
| Behaviour on the entity | Chosen | The key holds its hashes, so it answers whether a text opens it. It lives outside the Access module and may not use a type of its domain, so the service hands it plain strings |
| Upgrade on first use | Chosen | The plain keys are not stored, so no migration could do it |
| Fast hash alone, without an ID | Rejected | Would work, but leaves nothing to name a key by in the list |
| Lock or compare-and-set for the switch | Rejected | Both requests write the same value |
| Rate limiter of the web pipeline | Rejected | It runs before the key is checked and cannot tell slow from fast |
| Rate limiter class of .NET | Rejected | It has its own clock, so a test could not move the window |
| Interface for the limit | Rejected | One implementation |
| Domain event for the switch | Rejected | Nobody listens |

### Loading and failure looks

The Key column comes with the list, so nothing changes to what DISCUSS drew.

### Tests that start a host in this area

Seconds per class from the last CI run.

| Class | Seconds | Plan |
|---|---|---|
| `McpInboundAuthIntegrationTest` | 4.26 | Its 8 rows move to the service port in S1; the class, its own host and its entries in two guard tests go |
| `ApiKeysWireContractTest` | 0.91 | Stays as a wire contract, gains the new field |
| `AccessTableStoresParityOnBothProvidersTests` | 23.87 | Stays: needs both databases, and its subject is permissions |
| `ViewerEmbedStorageGuaranteeTests` | 14.65 | Stays: about embedded views |
| `S6_RateLimitingTests` | 3.13 | Stays: the existing limits do not change |
| `Slice17ClientVotesWithAnApiKeyTest`, `Slice09ClientNeedWithAnApiKeyTest` | 3.18, 1.18 | Stay: about Refinement |
| `DeleteUnitRightsTests`, `TestHostsRunWithoutRateLimitingByDefaultTest` | 1.99, 0.59 | Stay: not the subject |

One small new wire contract, `ApiKeySignInWireContractTest`, covers what only a host can show: a new key signs in, a wrong one gets
401, and one over the limit gets 429 with the wait time. The browser test for keys treats a key as opaque text; run it at the end of S1.

### Model

`models/api-key-check.qnt` describes two valid requests with one old key, a wrong one and a request with a new key, in every order. Four rules
hold in all 7062 states: a valid key is never refused as unknown, a key that signed in is switched, the limit never touches
a new or switched key, and no more slow checks start than allowed. Breaking each rule on purpose was found each time. The model leaves out
time, several server processes, and a key deleted during the check. Commands and results: `models/receipts.txt`.

### Decisions that are the design's own

The maintainer decided the form, the switch, the limit as such, and the column. The numbers, the length of the ID and
keeping the slow hash were DESIGN's choice; the maintainer confirmed them on 2026-12-23 (see DEVOPS), and also that
`RateLimits:Enabled=false`, the existing switch for all limits, switches this one off.

## DEVOPS (2026-12-23)

Platform risk is low: no new service, secret, port, environment or CI job. Nothing is built or deployed by this wave.

### Maintainer decisions after DESIGN (2026-12-23)

| Topic | Decision |
|---|---|
| Limit | Confirmed: 10 slow checks in 60 seconds, for all callers together, per server process |
| Key ID | Confirmed: 16 characters, 8 of them shown |
| Slow hash for new keys | Kept, for compatibility with an earlier version. The maintainer is not sure it is needed |
| Usage-data event | None |
| Off switch | Confirmed: `RateLimits:Enabled=false` switches this limit off with all others; the docs say so |
| Rigor | `thorough` for S1 and S2, `standard` for S3 |

These settle every choice that DESIGN left for a look.

### Usage data

N/A, because the switch to the fast check happens by itself. An event would not show that anybody chose to use something.

### Rollout

- One migration in S1 adds two columns that may be empty, and their unique indexes, on SQLite and PostgreSQL. It rewrites no row, so it
  does not add noticeable time to a start. It is made with the `CreateMigration` script.
- The Helm chart already stops the old copy before it starts the new one (`Recreate`), so the two versions do not run side by
  side there. Where somebody does run them side by side, all keys work in both.
- No one has to do anything at the upgrade: keys, scripts, CLI and MCP set-ups stay as they are.

### Going back to an earlier version

Every key signs in on the earlier version, through the slow check. This Story adds no backup or restore step of its own; the
steps that the Kubernetes docs give for a release still apply. Keys created on the earlier version count as old keys after the next upgrade.

### Settings

| Setting | Default | Meaning |
|---|---|---|
| `RateLimits:Policies:SlowApiKeyChecks:PermitLimit` | 10 | Slow checks allowed in one window |
| `RateLimits:Policies:SlowApiKeyChecks:WindowSeconds` | 60 | Length of the window |

As environment variables: `RateLimits__Policies__SlowApiKeyChecks__PermitLimit` and `..._WindowSeconds`. The chart gets no new
value. With several copies of the server, each counts for itself, so three copies allow up to 30 slow checks a minute.
The window is fixed, so around the change from one window to the next up to 20 slow checks can start shortly after each
other. `RateLimits:Enabled=false` switches this limit off together with all others; the docs in S3 say so.

### What an administrator can see

The caller gets 429 with the time to wait. No new dashboard, alert or health check: a used-up limit is the protection
working, not an outage, and new and switched keys are not affected.

### Checks

The normal CI pipeline is enough: the fast tests, the contract test for 200, 401 and 429, and the migration on both
databases. At the end of S1 the browser test for API keys runs with sign-in switched on.
A change to `openapi/v1.json` is expected in S1, because the list answer gains a field; adding one is not a breaking change.

### Before DELIVER

Nothing is open. The sketch of the Key column was agreed in DISCUSS and the rigor is set above. DELIVER runs in the main
checkout, starting with S1.

## Where the MCP sign-in tests went

`McpInboundAuthIntegrationTest` starts a host for eight rows. Each is proven by a test without one, so S1 deletes the class,
`McpInboundAuthTestHost` and their entries in the two guard tests.

| Old row (`ApiKeyAuth_...`) | What it says | Proven by |
|---|---|---|
| `TwoCallersDistinctKeys_EachSeesOnlyOwnScopedData` | Two keys, two owners: each reaches only its own unit | `KeysAreFoundByTheirIdTest.Each_key_acts_for_its_own_owner_and_never_reaches_further_than_that_owner` (new) |
| `ForwardedCallerKey_ResolvesToCallerOwnerNotBakedKey` | The key that is sent decides who the caller is | The same new test: the same unit is reached with one key and not with the other |
| `KeyScopeNarrowerThanOwner_KeyRestrictsBeyondOwnerGrants` | A key limited to one unit does not reach another one its owner reads | `LimitedKeyUnderRuleAtThePortTest.A_Team_Admin_key_writes_the_Team_its_owner_administers_while_a_Viewer_key_there_only_reads` |
| `KeyClaimsScopeOwnerLacks_ExcessScopeDropped` | A limit on a unit the owner does not hold gives nothing | The same new test as in the first row: both keys name both units |
| `SystemAdminOwnerWithTeamScopedKey_KeyRestrictsBelowSystemWide` | A limited key of a System Admin reaches only its unit | `ApiKeysAtThePortTest.A_key_limited_to_a_viewer_of_one_unit_is_let_through_only_where_its_limit_reaches` (upper unit); `EmergencyAdminKeyLimitsTest.A_key_limited_to_one_unit_reads_and_changes_only_what_its_limit_names` (leaf unit, configured System Admin) |
| `KeyClaimsSystemScopeOwnerLacks_NoPrivilegeEscalation` | A key limited to System Admin gives nothing when its owner is none | `KeysAreFoundByTheirIdTest`, "A key limited to System Admin reaches nothing when its owner is no System Admin" (new) |
| `CallerWithoutScope_ForbiddenOnOutOfScopeResource` | Changing another unit is answered with 403 | `KeysAreFoundByTheirIdTest.Changing_a_unit_beyond_the_reach_of_a_key_is_answered_as_forbidden` (new); that the route asks for the right to change: `TeamControllerTest.UpdateTeamData_HasTeamWriteRbacGuardAttribute` |
| `SingleKeyDevPath_StillWorks` | A key without limits acts with its owner's rights | `KeysAreFoundByTheirIdTest`, "A key without limits reaches what its owner reaches and nothing else" (new) |

What only a request could show is proven apart from the rows: the header signs the caller in (`ApiKeySignInWireContractTest`), and
a unit the caller may not read is answered as not found
(`RbacGuardAttributeTest.OnAuthorizationAsync_TeamReadRequirementDenied_ReturnsNotFound`).

## S2: `ApiKeyServiceTest` changes together with the port

`ApiKeyServiceTest` was frozen after S1. Eleven of its cases use old keys and mock `GetAll()`, which S2 replaces with
`FindByDigestOrWithoutOneAsync`. So S2's crafter may change exactly the seven lines that set up that mock, in the same
step that adds the new port member, and nothing else in the file. The approvals of S1 and S2 are then renewed.

## S2: two tests that are not oracle files

- `ApiKeyOfAPersonWithoutAProfileTest` closes a gap that S1's mutation run found: a key whose owner has no profile any more.
- `ApiKeyAlreadySwitchedIsFoundFirstTest` closes a gap that S2's code review found: every fast hash is compared before the
  first slow check, in whatever order the database lists the keys.

These two stay outside the approved tests on purpose. The project's rule for them is in `CLAUDE.md`: "Tests of a mutation kill round
go into classes that are not declared oracle files." They add cases the approved tests do not have, and each was shown to fail when
the code is broken for its case. So they are admitted as they are and do not move into the approved tests.

## S3: three tests change together with the constructor of `ApiKeyService`

`ApiKeyService` takes the limit in its constructor. Three tests build the service directly and stop compiling: `ApiKeyServiceTest`
(frozen after S1), `ApiKeyOfAPersonWithoutAProfileTest` and `ApiKeyAlreadySwitchedIsFoundFirstTest`. So S3's crafter may change
exactly their `new ApiKeyService(...)` call, with the `using` it needs, and nothing else in them. The limit they pass has the built-in
numbers. The approvals of S1, S2 and S3 are then renewed.

What the design left open and S3 settles:

- `SlowKeyCheckLimit` has `bool TryTake(out TimeSpan wait)`; the wait is the time left of the window.
- A window opens with the first take after the last one has ended.
- A stored key that has an ID but no fast hash never gets a slow check, so it is no reason to take from the limit. The product cannot
  create such a key, so this has no test; the code reviewer checks it.

`ApiKeyService` now takes eight constructor parameters, one more than the parameter-count rule allows. S3 silences the rule there and
lists the file in `WorkItemRefreshShapeArchUnitTest`, as that rule's message provides for. Splitting the service into creating keys and
signing in with them would remove the exception; it is a structural change of its own and a question for the maintainer.
