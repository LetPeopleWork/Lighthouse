# Acceptance brief: story\-6380\-a\-no\-s107\-access\-and\-connections

## Slices

### S1

##### Covers

P4

P5

```text
The forecast run plan and the factory for tracker sign-in are taken off the list of files that silence the rule about too many constructor parameters, then the production files are read.
```

```text
Before the change the test fails and names exactly these two files. After it, the test passes, and the existing forecast and sign-in tests pass unmodified.
```

```text
Every tracker sign-in works as before, the same data gives the same forecast dates and probabilities, and neither class silences the rule any more.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
The rule is silenced another way than a disabling line in the source, or parameters are bundled into one object; review checks both. A changed forecast or sign-in does not fail this test; the existing tests run unmodified by the second command show that.
```

###### Obligations


### S2

##### Covers

P1

P5

```text
The class that manages and checks API keys is taken off the list of files that silence the rule about too many constructor parameters, then the production files are read.
```

```text
Before the change the test fails and names exactly this one file. After it, the test passes, and the existing tests of creating, listing, deleting and using keys pass with unchanged assertions.
```

```text
Creating, listing, deleting and using an API key works as before, a key limited to some units never gets more than its limit, and no class behind it silences the rule any more.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
The rule is silenced another way than a disabling line in the source, parameters are bundled into one object, or the file loses the line without a split between managing and checking keys; review checks these. A changed key behaviour, including a limited key stored without its permission rows, does not fail this test; the existing key tests run by the second command show that.
```

###### Obligations


##### Covers

P1

```text
A key is stored that names its owner only by the number of their profile, with no owner subject and no creator name. The owner asks for their keys and then deletes this one.
```

```text
The owner's list holds exactly this key, the delete succeeds, and no key is stored afterwards. This holds before and after the change.
```

```text
The owner still sees such a key in their list and can end it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysFindTheirOwnerByProfileTest\.cs

A\_key\_that\_names\_its\_owner\_only\_by\_their\_profile\_is\_listed\_for\_them\_and\_can\_be\_deleted\_by\_them

```text
Such a key no longer signs in as its owner, or it also shows in another person's list; the existing tests of the key check and of keys belonging to one person cover those.
```

###### Obligations

None.

### S3

##### Covers

P5

```text
The connection health file is taken off the list of files that silence the parameter-count rule
```

```text
Before the split the list check fails and names exactly that file; after it, it passes
```

```text
No part of connection health has too many constructor inputs silenced
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
parameters are bundled into one object to get under the limit
```

###### Obligations


##### Covers

P2

```text
One pass over two connections where the tracker throws for the first
```

```text
The second reads healthy, the first keeps unknown, one warning names the first
```

```text
A broken tracker answer does not stop the other connections being checked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

A\_tracker\_that\_throws\_for\_one\_connection\_leaves\_the\_next\_one\_checked

None.

###### Obligations


##### Covers

P2

```text
One pass over two connections where taking the first one's turn fails
```

```text
The second reads healthy, the first keeps unknown, one warning names the first
```

```text
A failure before the tracker is asked does not stop the other connections
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

A\_claim\_that\_fails\_for\_one\_connection\_leaves\_the\_next\_one\_checked

None.

###### Obligations


##### Covers

P2

```text
One pass over two connections where the first answer cannot be saved
```

```text
The second reads healthy, the first keeps unknown, one warning names the first
```

```text
A failed save for one connection does not stop the others
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

An\_answer\_that\_cannot\_be\_stored\_for\_one\_connection\_leaves\_the\_next\_one\_checked

None.

###### Obligations


##### Covers

P2

```text
A pass that starts while the application is stopping
```

```text
No tracker is asked, no warning is written, both read unknown
```

```text
A clean restart leaves no warning about a healthy connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

A\_pass\_started\_while\_the\_application\_stops\_asks\_nothing\_and\_reports\_nothing

```text
only one of the two shutdown guards is removed; a stop arriving in the middle of a check is not observed
```

###### Obligations


### S4

##### Covers

P5

```text
The file of the OAuth sign-in is taken off the list of files that silence the rule about too many constructor parameters; the check then reads every production file.
```

```text
No production file beyond the listed ones silences the rule, and every listed file still does. Before the split the check fails and names exactly the file of the OAuth sign-in.
```

```text
The OAuth sign-in is split by job, and nobody can silence the rule again unseen.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

TheFilesSilencingTheParameterCountRule\_AreTheListedOnesAndNoWorkItemsFile

```text
The parameters are bundled into one object instead of split. The design forbids it and the review of the split checks it.
```

###### Obligations


##### Covers

P3

```text
The token of a connection has expired. Two requests in one scope, each with a sign-in object of its own, ask for a token; the provider holds the first renewal open until the second request has asked.
```

```text
The provider was asked for a new token once, and both requests carry that token.
```

```text
A refresh with many requests at once does not sign the connection out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/OneRenewalForCallersAtTheSameTimeTest\.cs

Two\_requests\_that\_need\_a\_new\_token\_at\_the\_same\_time\_share\_one\_renewal

```text
Two requests in different scopes each renew. That is so today and this Story does not change it.
```

###### Obligations


##### Covers

P3

```text
Nobody configured how long a request waits for a running renewal. A second request asks for a token while the provider holds the first renewal open; then the provider finishes it.
```

```text
The second request waits instead of being refused, and carries the renewed token.
```

```text
A refresh goes on after a short wait instead of failing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/OneRenewalForCallersAtTheSameTimeTest\.cs

A\_request\_waits\_for\_a\_running\_renewal\_when\_nobody\_configured\_how\_long

```text
The default wait is shorter than today but not zero. The exact length would need a real wait to observe.
```

###### Obligations


##### Covers

P3

```text
An administrator disconnects a connection that was never signed in.
```

```text
The usual answer without content comes back, and no sign-in is stored.
```

```text
Disconnecting ends without an error.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/RenewingAndEndingASignInTest\.cs

Disconnecting\_a\_connection\_that\_was\_never\_signed\_in\_ends\_without\_an\_error

None.

###### Obligations

None.

##### Covers

P3

```text
A renewal is stopped while the provider still works on it, and another request asks for a token afterwards.
```

```text
The stop comes back as a stop, the stored sign-in stays valid, and the next request renews the token and carries it.
```

```text
Nobody has to sign in again because a refresh was stopped.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/RenewingAndEndingASignInTest\.cs

A\_renewal\_that\_is\_stopped\_keeps\_the\_sign\_in\_and\_the\_next\_request\_renews\_it

None.

###### Obligations

None.

##### Covers

P3

```text
The token of a connection that names its directory has expired, and a request asks for a token.
```

```text
The provider is asked once, for the directory of the connection.
```

```text
The token of an Azure DevOps connection is renewed in the customer's own directory.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/RenewingAndEndingASignInTest\.cs

A\_renewal\_asks\_the\_directory\_the\_connection\_belongs\_to

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Creating, listing and deleting an API key gives the same answers and the same refusals as in the build before.
```

```text
It sees only the requests and callers that are tried; it does not show that a created key then works or stays within its limit.
```

yes

None.

None.

#### E2

##### Promises

P1

```text
A request made with an API key is answered or refused as in the build before, and a key limited to some units never gets more than its limit.
```

```text
It sees only the keys, units and requests that are tried; an untried address could answer a limited key differently.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
The health of a connection is shown and checked on request with the same answers as in the build before.
```

```text
It sees only the health states that the tried connections produce; it says nothing about the refresh that runs without a request, or about live trackers.
```

yes

None.

None.

#### E4

##### Promises

P2

```text
The health of connections is kept fresh as in the build before, and one connection that fails does not stop the others from being checked.
```

```text
It sees only the failures that can be caused in a test setup; other kinds of tracker failure and long running periods are not seen.
```

yes

None.

None.

#### E5

##### Promises

P3

```text
Signing a connection in with OAuth, disconnecting it and using its token works as in the build before.
```

```text
It sees the behaviour against a stand-in provider only; a real OAuth provider and its own errors are not seen.
```

yes

None.

None.

#### E6

##### Promises

P3

```text
Several callers inside one request or one refresh that need a new token at the same time cause one renewal, as in the build before.
```

```text
It sees only the overlaps that are tried; it says nothing about callers in separate requests or refreshes, and one passing run cannot exclude a rare timing fault.
```

yes

None.

None.

#### E7

##### Promises

P4

```text
Every way a connection can sign in to its tracker still works as in the build before.
```

```text
Without live trackers it cannot see that a real tracker accepts the sign-in; it sees only what the tests exercise for each way.
```

yes

None.

None.

#### E8

##### Promises

P4

```text
A forecast for the same data gives the same dates and probabilities as in the build before.
```

```text
It sees only the data sets and forecast requests that are compared.
```

yes

None.

None.

#### E9

##### Promises

P5

```text
None of the five types of this part, and no class that takes over their work, silences the rule about too many constructor parameters, and that rule passes.
```

```text
A user cannot see this in the running product; public runs of structure rules may not name every class that took over work, so candidate review must check it.
```

yes

None.

None.

#### E10

##### Promises

P5

```text
No parameters were bundled into an object to satisfy the rule about too many constructor parameters.
```

```text
No public observation can show this; the candidate review judges it from the code.
```

no

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
probe api-keys-show sign-in (candidate): two people create keys (lh_, ID 16, secret 43); each key lists only its owner's keys; secret never in the list; keyStart shown for new keys, None for older; unknown ID, wrong secret, another's secret, missing/extra/wrong characters all give the same empty 401; delete 204, deleted key 401, other key 200. Earlier blocker (O1, missing licence fixture) is resolved. No run of the build before.
```

```text
probe backend-tests ApiKey 239/239 passed (candidate): created/listed/deleted 201 and 204; blank name BadRequest; unmappable scope BadRequest and nothing created; delete unknown or another's key NotFound/false; a key limited to viewer of one unit reads it, does not write it or read another; limited key cannot create a broader or unlimited key; scoped team delete 403; 429 beyond the limit on every route.
```

```text
probe access-answers-compare ccdb8e9de: VERDICT IDENTICAL, all 10 Access/Licensing answers match between ccdb8e9de and 2b5940cac; API keys compared by 1 answer (the list) only; no create, delete or key-authenticated request.
```

### E2

met

#### Observations

```text
probe api-keys-show sign-in (candidate): two people create keys (lh_, ID 16, secret 43); each key lists only its owner's keys; secret never in the list; keyStart shown for new keys, None for older; unknown ID, wrong secret, another's secret, missing/extra/wrong characters all give the same empty 401; delete 204, deleted key 401, other key 200. Earlier blocker (O1, missing licence fixture) is resolved. No run of the build before.
```

```text
probe api-keys-show limit (candidate): wrong older-form keys get 401 until 10 slow checks in 60 s, then 429 Retry-After 60; new keys and a used older key still 200; after the wait the unused older key signs in 200; matches docs/settings/apikeys.md.
```

```text
probe backend-tests ApiKey 239/239 passed (candidate): created/listed/deleted 201 and 204; blank name BadRequest; unmappable scope BadRequest and nothing created; delete unknown or another's key NotFound/false; a key limited to viewer of one unit reads it, does not write it or read another; limited key cannot create a broader or unlimited key; scoped team delete 403; 429 beyond the limit on every route.
```

### E3

met

#### Observations

```text
probe backend-tests ConnectionHealthAtThePort 18/18 and ConnectionHealthQuery 4/4 passed (candidate): connections are Unknown until recorded, never-signed-in Jira and ADO show needs sign-in, a test on request answers a verdict also with no URL, refused and unreachable trackers are recorded as such, stale answers asked again and recent ones left alone. No health answer is compared with the build before; refresh-answers-compare ccdb8e9de is IDENTICAL 403/403 but lists no health answer; ConnectionsWireContract matched no test.
```

```text
probe address-change-show (candidate only, stand-in tracker and provider): new name without secret 200; other address without secret 400 secret-required-for-address-change, stored address unchanged, new address asked 0 times; signed-in OAuth connection: test asked the stored address once, saving another address 200, list asks for sign-in and health shows AuthenticationFailed, nothing asked until a new sign-in, after which the test asked the new address once.
```

### E4

met

#### Observations

```text
probe backend-tests OneConnectionThatFails 4/4 passed: a claim that fails, a tracker that throws, an answer that cannot be stored each leave the next connection checked; a pass started while stopping asks nothing. ConnectionHealth run 54/54 passed, incl. A_connection_a_refresh_keeps_fresh_is_never_probed, An_instance_left_running_checks_a_connection_nobody_clicked, Two_replicas_that_both_find_a_connection_stale_ask_it_once.
```

### E5

met

#### Observations

```text
probe address-change-show (candidate only, stand-in tracker and provider): new name without secret 200; other address without secret 400 secret-required-for-address-change, stored address unchanged, new address asked 0 times; signed-in OAuth connection: test asked the stored address once, saving another address 200, list asks for sign-in and health shows AuthenticationFailed, nothing asked until a new sign-in, after which the test asked the new address once.
```

```text
probe backend-tests OAuth: 221/221 passed, incl. Disconnecting_ends_the_sign_in_of_the_connection_that_was_named, Disconnecting_a_connection_that_was_never_signed_in_ends_without_an_error, A_code_the_provider_refuses_sends_the_popup_to_the_error_page_with_the_reason, OAuthBearer SetsBearerHeaderFromEnsureFreshTokenAsync, A_renewal_asks_the_directory_the_connection_belongs_to. Candidate only, no run of the build before.
```

### E6

met

#### Observations

```text
probe backend-tests OneRenewalForCallers 2/2 passed (Two_requests_that_need_a_new_token_at_the_same_time_share_one_renewal; A_request_waits_for_a_running_renewal_when_nobody_configured_how_long); OAuth run also passed EnsureFreshTokenAsync_NConcurrentCallers_RefreshInvokedExactlyOnce and ConcurrentCallers_DoubleCheckUnderLockSkipsRedundantRefresh.
```

### E7

met

#### Observations

```text
probe backend-tests WorkTrackingAuthStrategy 23/23 and ServiceNowBasicAuthStrategy 7/7 passed (candidate): ADO PAT, Jira cloud, data center, scoped token, Linear API key, ServiceNow basic, none and OAuth each select and set their Authorization header (none sets no header); unreadable stored secrets send no credential. backend-tests Github 5/5 are test-selection checks only, no GitHub sign-in way appears. No real tracker contacted, no run of the build before.
```

### E8

met

#### Observations

```text
probe forecast-answers-compare ccdb8e9de: VERDICT IDENTICAL, all 147 forecast answers over 10 scenarios match (backtest, manual when/how-many, filtered, features, deliveries, reality check, item creation); backend-tests NumbersStayTheSame 2/2 passed.
```

### E9

met

#### Observations

```text
probe architecture-rules WorkItemRefreshShape 9/9 passed incl. EveryApplicationClass_TakesAtMostSixConstructorParameters and TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile. The listed-file rows that the ApiKey, ConnectionHealth, OAuth and WorkTrackingAuthStrategy runs print name only ApiKeyRepository.cs, IApiKeyRepository.cs and ConnectionHealthVerdictRepository.cs: ApiKeyService.cs, ConnectionHealthService.cs, OAuthService.cs and the sign-in factory are not listed.
```

### E10

unmet

#### Observations

```text
No public command or response can show whether parameters were bundled into an object; only reading the code can.
```

observation_gap

#### Waiver

None.
