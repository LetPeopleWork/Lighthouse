# Acceptance brief: story\-6757\-find\-api\-keys\-by\-id

## Slices

### S1

##### Covers

P1

```text
An old key is stored; a person creates a key. The salt of both is made unreadable, and the person signs in with the new key.
```

```text
The key is lh_, 16 lowercase hex characters, _, 43 characters. It signs in as its owner, no slow check runs on any stored key, the found one included, and one stored key is read.
```

```text
A new key works at once, however many keys are stored.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

A\_new\_key\_names\_its\_id\_and\_signs\_its\_owner\_in\_without\_a\_slow\_check

```text
Other stored keys are read without being tracked.
```

###### Obligations

None.

##### Covers

P1

```text
A thousand texts from a fixed seed: new keys, old keys, some starting with lh_ or holding _ anywhere, and damaged ones: one character removed or added, a character no key has, an uppercase or non-hex letter in the ID, another start than lh_, no second _; also no text at all.
```

```text
Each text is read as the kind it was built as: new, old, or no key.
```

```text
Every valid key keeps working, and a damaged one is never taken for a key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyTextTest\.cs

Every\_text\_is\_read\_as\_the\_kind\_of\_key\_it\_was\_built\_as

```text
A text with two or more damaged places is accepted.
```

###### Obligations





##### Covers

P1

```text
Two hundred keys are made and read back.
```

```text
Each has the new form, an ID and a secret of its own, and is read back with its ID and the SHA-256 of its whole text.
```

```text
No two keys can be confused, and a new key is always recognised.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyTextTest\.cs

A\_key\_that\_was\_just\_made\_is\_read\_back\_with\_its\_id\_and\_its\_fast\_hash

```text
The ID or secret comes from a weak random source that does not repeat within two hundred keys.
```

###### Obligations


##### Covers

P1

```text
A key is printed.
```

```text
Neither its secret nor its fast hash appears.
```

```text
A key never ends up readable in a log.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyTextTest\.cs

Printing\_a\_key\_shows\_neither\_its\_text\_nor\_its\_fast\_hash

```text
The printed text shows the ID.
```

###### Obligations

None.

##### Covers

P1

```text
An old and a new key are stored. Somebody signs in with both, with the new one with a wrong secret, with an unknown ID and with its last character missing, and with an unknown old key.
```

```text
The two right keys sign in, the others do not, and no log line of any part holds a key, its secret, its fast hash or its slow hash.
```

```text
Whoever reads the log cannot use a key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Signing\_in\_never\_writes\_a\_key\_or\_what\_is\_stored\_for\_it\_to\_the\_log

```text
A log line holds a short part of a key.
```

###### Obligations

None.

##### Covers

P1

```text
A key is created.
```

```text
The stored slow hash equals the slow hash of the whole key as earlier versions compute it.
```

```text
After going back to an earlier version, the key still signs in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

An\_earlier\_version\_can\_check\_a\_new\_key\_against\_what\_is\_stored

```text
An earlier version fails for another reason than the stored hash.
```

###### Obligations


##### Covers

P1

```text
A new key whose salt has become unreadable is stored beside an old key that starts with lh_; a person signs in with the old key.
```

```text
The old key signs in its owner, and the new key is left out of the slow check.
```

```text
An existing key keeps working and is not slowed down by new keys.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

An\_old\_key\_that\_starts\_like\_a\_new\_one\_signs\_in\_and\_new\_keys\_are\_left\_out\_of\_its\_slow\_check

```text
New keys are read from the database although they are not checked.
```

###### Obligations


##### Covers

P1

```text
A stored key has its ID but has lost its fast hash, and its salt is unreadable. Somebody sends that key, or a key in the old form.
```

```text
Both are refused, and no slow check runs.
```

```text
A key with an ID is opened by its fast hash only, and never costs a slow check.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

A\_key\_with\_an\_id\_but\_no\_fast\_hash\_is\_refused\_and\_never\_checked\_the\_slow\_way

```text
The refusal is logged or answered differently from other refusals.
```

###### Obligations

None.

##### Covers

P1

```text
Two keys are stored, and one is given the ID or the fast hash of the other.
```

```text
The database refuses it because of a unique index.
```

```text
A key always names exactly one key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Two\_stored\_keys\_never\_share\_what\_they\_are\_found\_by

```text
The migrated database lacks the index that the model declares; the check for pending model changes covers that.
```

###### Obligations



##### Covers

P1

```text
Two old keys without an ID and a fast hash are stored.
```

```text
Both are stored.
```

```text
Existing keys are not touched by the upgrade.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Any\_number\_of\_old\_keys\_is\_stored\_side\_by\_side

```text
The two empty values are stored in some other form than empty that still differs.
```

###### Obligations



##### Covers

P1

```text
Two people who each administer one unit each create a key limited to both units and use it.
```

```text
Each key reaches only the unit its own owner administers.
```

```text
A key acts for its owner and never reaches further.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Each\_key\_acts\_for\_its\_own\_owner\_and\_never\_reaches\_further\_than\_that\_owner

```text
A key may change something in a unit where it should only read.
```

###### Obligations

None.

##### Covers

P1

```text
A script sends a new key in the X-Api-Key header to a server that requires sign-in.
```

```text
200, with the keys of the owner.
```

```text
Scripts, the CLI and MCP clients sign in with the header.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

A\_new\_key\_in\_the\_header\_signs\_its\_owner\_in

```text
The key is found by looking through all keys; the scenarios without a server exclude that.
```

###### Obligations


##### Covers

P1

```text
The compiled code is searched for the type that knows the text of a key.
```

```text
It lives in the Domain layer of Access and reaches only the shared kernel and the base library.
```

```text
None directly; the form of a key is known in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

EveryAccessType\_LivesInItsLayer\_AndNoneIsLeftInTheOldServicesNamespaces

```text
A second type elsewhere repeats the form of a key.
```

###### Obligations


##### Covers

P2

```text
An old and a new key with unreadable salts are stored; someone sends the new key with an unknown ID, a secret wrong in its last character, one character missing or one too many.
```

```text
Every one gets the same empty refusal, no slow check runs on any stored key, the one with that ID included, and at most one stored key is read.
```

```text
Wrong keys cannot keep the server busy, and the answer does not tell what was wrong.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

A\_wrong\_key\_in\_the\_new\_form\_is\_refused\_without\_a\_slow\_check

```text
The log line, but not the answer, differs by cause.
```

###### Obligations

None.

##### Covers

P2

```text
A script sends a key with an unknown ID, a wrong secret and a broken form in the header.
```

```text
The same 401 with the same headers and the same body each time; only the Date header is left out of the comparison.
```

```text
A caller learns only that the key is not valid.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

Every\_wrong\_key\_in\_the\_header\_gets\_the\_same\_401

```text
The time to answer differs by cause.
```

###### Obligations


##### Covers

P3

```text
An old and a new key are listed for their owner.
```

```text
The new key answers lh_ and the first 8 characters of its ID, the old one nothing, and the secret appears nowhere.
```

```text
A person recognises a key without seeing its secret.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

The\_list\_shows\_how\_a\_new\_key\_starts\_and\_nothing\_for\_an\_old\_one

```text
The list answers part of the secret under another name.
```

###### Obligations

None.

##### Covers

P3

```text
A browser asks both versions of the list route after a key is created.
```

```text
keyStart is the first 11 characters of the created key.
```

```text
The page can show how the key starts.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeysWireContractTest\.cs

A\_key\_is\_created\_with\_201\_and\_its\_secret\_listed\_without\_one\_and\_deleted\_with\_204

```text
The list carries more fields than the page needs.
```

###### Obligations

None.

##### Covers

P3

```text
A browser asks for the list while a key without an ID is stored.
```

```text
keyStart is there and empty (null).
```

```text
The page can show a dash for an old key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeysWireContractTest\.cs

A\_listed\_key\_names\_its\_limits\_as\_scopes\_with\_role\_and\_scope\_type\_and\_never\_the\_creator

```text
The list carries more fields than the page needs.
```

###### Obligations

None.

##### Covers

P3

```text
A person opens the API Keys page with a new and an old key.
```

```text
The columns start with Name, Key, Description. The new key shows lh_ab12cd34 and an ellipsis, the old one only a dash.
```

```text
A person sees which key is which, and old keys are not marked further.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeysSettings\.keyColumn\.test\.tsx

shows how a new key starts in a Key column after Name\, and only a dash for an old key

```text
A hint about old keys appears outside the first three columns.
```

###### Obligations

None.

##### Covers

P3

```text
The API document is built from the code.
```

```text
It equals the committed document, which then names keyStart.
```

```text
Whoever reads the published API description finds keyStart.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Committed\_document\_equals\_the\_document\_the\_code\_builds

```text
keyStart is missing from both the code and the committed document; the wire contract of the list excludes that.
```

###### Obligations


##### Covers

P1

```text
The compiled port that reads stored keys is inspected.
```

```text
It offers named reads only and takes and returns no filter or query.
```

```text
None directly; signing in asks for one key by its ID.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_delivery\_snapshot\_and\_api\_key\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
A named read returns more keys than the one asked for.
```

###### Obligations


##### Covers

P2

```text
Someone sends a key with an unknown ID.
```

```text
One fast hash is still computed before the refusal.
```

```text
The time to refuse hardly tells whether an ID exists.
```

##### Disposition

NotTested

```text
The work done for a refusal shows only in its duration. The maintainer's rules exclude a stopwatch, and the design names no other place to observe it.
```

code review of ApiKeyService

##### Covers

P1

```text
A person who administers one unit creates a key limited to System Admin, and one without limits.
```

```text
The first reaches no unit, the second exactly the unit its owner administers.
```

```text
A key never gives more than its owner has.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

A\_key\_reaches\_only\_what\_its\_limits\_and\_its\_owner\_both\_allow

```text
The limited key is stored without its limit but refused for another reason.
```

###### Obligations

None.

##### Covers

P1

```text
With a key limited to one unit, a caller asks the guard of a changing route for that unit and for another one.
```

```text
The first is let through, the second is answered as forbidden.
```

```text
A script learns that its key lacks the right.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Changing\_a\_unit\_beyond\_the\_reach\_of\_a\_key\_is\_answered\_as\_forbidden

```text
A single route asks for a lesser right; the test of that route covers it.
```

###### Obligations

None.

### S2

##### Covers

P4

```text
Three old keys are stored: one nobody uses, one limited to a single unit, and one that starts exactly like a new key. The last two are used once. Then every salt is made unreadable, and both are used again.
```

```text
The second use answers the same key, owner and limits as the first. No slow check runs, and only the key itself and the one never used are read.
```

```text
An existing key keeps working, and from its second use on it is checked at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

An\_old\_key\_signs\_in\_the\_same\_way\_again\_without\_a\_slow\_check

```text
The slow check starts before the fast hash is compared, but only when the database happens to list the unused key first.
```

###### Obligations




##### Covers

P4

```text
An old key that starts exactly like a new one is used once.
```

```text
The SHA-256 of the whole key is stored. The slow hash, its salt, the empty key ID and the concurrency token stay as they were, and there is one write.
```

```text
After going back to an earlier version, a key that was already switched still signs in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

The\_first\_use\_only\_adds\_the\_fast\_hash\_so\_an\_earlier\_version\_can\_still\_check\_the\_key

```text
The first use changes the name, the description or the creation time of the key.
```

###### Obligations


##### Covers

P5

```text
Two requests send the same old key. The second one starts and finishes right after the first one has read the stored keys.
```

```text
Both are signed in as the owner, and the one stored key has its fast hash.
```

```text
Two scripts that use an old key at the same moment both get in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

Two\_first\_uses\_at\_the\_same\_moment\_are\_both\_signed\_in

```text
Only one of the two requests records the time of use.
```

###### Obligations



##### Covers

P4

```text
An unused old key is stored, and somebody sends another text in the old form.
```

```text
The one plain refusal, and the stored key is exactly as before.
```

```text
A wrong key never becomes a right one.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

A\_wrong\_key\_is\_refused\_and\_changes\_nothing\_that\_is\_stored

```text
The refusal is logged differently from other refusals.
```

###### Obligations



##### Covers

P4

```text
The only old key has been used once and its salt is made unreadable. Then somebody sends another text in the old form.
```

```text
The one plain refusal, and no slow check runs.
```

```text
Once every old key has been used, wrong keys no longer keep the server busy.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeysAreSwitchedOnFirstUseTest\.cs

A\_wrong\_key\_is\_refused\_without\_a\_slow\_check\_once\_every\_old\_key\_has\_been\_used

```text
All switched keys are still read from the database for a wrong key; the scenario with three keys counts the reads of a right one only.
```

###### Obligations



##### Covers

P4

```text
The compiled code is searched for what the parts of Access depend on.
```

```text
The Domain layer of Access reaches only the shared kernel and the base library.
```

```text
The check of a key stays in one place and is easy to change safely.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

TheAccessDomain\_ReachesOnlyTheSharedKernelAndTheBaseLibrary

```text
A rule about keys is written in the service instead of on the key.
```

###### Obligations


##### Covers

P4

```text
The port that reads stored keys is searched for general reads.
```

```text
It offers named reads only, with no filter and no query.
```

```text
A key is only looked up in the ways that were thought through.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_delivery\_snapshot\_and\_api\_key\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
A named read returns more keys than its name says.
```

###### Obligations


##### Covers

P4

```text
The tests are searched for those that start a server.
```

```text
None of the new ones does.
```

```text
The checks stay fast enough to run on every change.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

Every\_concrete\_class\_in\_the\_test\_assembly\_keeps\_every\_rule

```text
A new test is slow for another reason than starting a server.
```

###### Obligations


### S3

##### Covers

P6

```text
Takes and clock steps around the end of a window, broken settings, limits switched off, a raised limit
```

```text
Each window allows the configured number and no more; a missing or impossible number means ten a minute; the switch for all limits removes this one; a raised number applies without restart
```

```text
An administrator can set the limit and can never remove it by a typing error
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/SlowKeyCheckLimitTest\.cs

No\_window\_lets\_more\_slow\_checks\_start\_than\_configured\_and\_the\_next\_window\_lets\_them\_start\_again

```text
the count is not locked against requests arriving at the same instant
```

###### Obligations




##### Covers

P6

```text
A request beyond the limit reaches a real host, on a protected and on an open route
```

```text
429 with Retry-After on both, not 401 or 200
```

```text
A script can tell too many attempts from a wrong key and knows how long to wait
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

A\_request\_beyond\_the\_limit\_on\_slow\_checks\_gets\_429\_with\_the\_wait\_on\_every\_route

None.

###### Obligations


##### Covers

P6

```text
The key check answers too many attempts to the request handling
```

```text
429 with the wait in whole seconds rounded up, the request ends, the key is checked once, and a warning without the key is logged
```

```text
The wait a script reads is never too short and the log never holds a key
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandlerTest\.cs

A\_request\_with\_too\_many\_attempts\_is\_told\_to\_wait\_whole\_seconds\_and\_goes\_no\_further

None.

###### Obligations


##### Covers

P8

```text
A reader opens the documentation
```

```text
It describes the form of a key, the Key column, what happens to existing keys, the limit and that switching rate limits off removes it
```

```text
An administrator can understand keys, the switch and the limit
```

##### Disposition

NotTested

```text
prose; verified by EXAMINE, not pinned by a test
```

EXAMINE

##### Covers

P6

```text
More wrong or unused old-form keys arrive within a minute than the limit allows
```

```text
The requests beyond the limit are told there were too many attempts, with the time left of the minute, and no slow check runs; several old keys tried by one request count once
```

```text
A flood of wrong keys no longer keeps the server busy
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyChecksAreLimitedTest\.cs

Beyond\_the\_limit\_an\_old\_form\_key\_is\_told\_how\_long\_to\_wait\_and\_costs\_no\_slow\_check

None.

###### Obligations

None.

##### Covers

P6

```text
An old key that was told to wait is sent again after the announced wait
```

```text
It signs in
```

```text
A script that waits as told works again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyChecksAreLimitedTest\.cs

An\_old\_key\_that\_was\_told\_to\_wait\_signs\_in\_once\_the\_wait\_is\_over

None.

###### Obligations

None.

##### Covers

P7

```text
A new key, a used old key and a wrong new-form key are sent while the limit is used up
```

```text
The new and the used key sign in; the wrong new-form key is simply refused
```

```text
A flood never locks out keys that need no slow check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyChecksAreLimitedTest\.cs

New\_keys\_and\_used\_old\_keys\_are\_never\_touched\_by\_a\_used\_up\_limit

None.

###### Obligations





##### Covers

P7

```text
Wrong old-form keys are sent while every old key has been used
```

```text
Each is simply refused and none of them uses up the limit
```

```text
Once all old keys are switched nobody meets the limit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyChecksAreLimitedTest\.cs

Wrong\_old\_form\_keys\_do\_not\_count\_while\_every\_old\_key\_has\_been\_used

None.

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
A key created after the change is shown in the form lh_<id>_<secret>, and a request that sends exactly that value is signed in as the person who created it, not as anyone else.
```

```text
One new key signing in does not show that two keys of different owners never sign in as each other, that the value copied from the screen works unchanged, or what happens after the key is deleted.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Signing in with a new-form key takes about the same short time when many API keys are stored as when only one is stored, including for the key created last.
```

```text
A user can only time requests; the number of lookups and hashes is not observable, and a small stored set does not show the behavior at large counts. Internal cost belongs to candidate review.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
A request with a new-form key that has an unknown ID, a wrong secret for a real ID, or a broken form is refused, and the status, body and headers of the answer are the same for all three, so the caller cannot tell which was wrong.
```

```text
Comparing answer content does not show whether response time still differs between an unknown ID and a known ID with a wrong secret. Broken forms are unlimited, so only the sampled ones (missing part, extra separator, empty, wrong characters) are judged.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Those refusals stay quick however many API keys are stored, and many of them in a row neither slow down nor use up the limit on slow checks.
```

```text
Timing from outside cannot prove that no slow hash ran; it only shows no visible delay at the stored counts that were tried.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
The API key list shows a Key column directly after Name; for each new key it shows the same beginning as the key that was shown at creation, followed by ... (for example lh_ab12cd34...).
```

```text
Seeing the column for one new key does not show that rows never display another key start, how the column looks on a narrow screen, or what it shows while the list loads or fails to load.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
A key in the old form shows a dash in the Key column, and after the creation dialog is closed the secret is not shown anywhere again, neither in the list nor after a reload.
```

```text
Looking at the screen does not show whether the secret is still sent in a response that the page does not display, or appears in logs. The list after an old key has been used for the first time needs a separate look.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A key issued before the change still signs in its owner after the upgrade, with no action by the user, on the first use and on every later use.
```

```text
One old key on one upgraded store does not show that every old key survives, on each supported database, or across a restart between the first and a later use.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
After the first successful use of an old key, later requests with it are answered about as fast as with a new key and keep working when the limit on slow checks is used up; a failed attempt does not give it this status.
```

```text
The one lookup and one fast hash are not observable; timing and behavior under the used-up limit are only indirect signs. A small set of stored keys can hide a remaining slow scan.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
When two requests send a not yet used old key at the same moment, both are signed in with no error, and the next use is signed in and quick.
```

```text
Two requests sent together from outside may not truly overlap inside the product, so a passing run does not rule out a rare race; more than two simultaneous first uses are not promised or judged.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
While an old key not yet used after the upgrade exists, old-form keys that need the slow check beyond the allowed number within a minute are answered with too many attempts, quickly, instead of an ordinary refusal or a sign-in.
```

```text
The promise names no number and does not say whether the limit is per caller or for the whole server, or when it opens again; one burst from one caller does not settle these. That no slow hash is spent can only be inferred from quick answers.
```

None.

yes

None.

#### E11

##### Promises

P7

```text
While the limit on slow checks is used up, a valid new-form key and an old key already used after the upgrade are both signed in as usual.
```

```text
Checking one key of each kind right after a burst does not show they stay unaffected during a sustained flood, or that signing in other ways is unaffected.
```

None.

yes

None.

#### E12

##### Promises

P8

```text
The user documentation describes the form of a key, the Key column with the dash for old keys, that existing keys keep working and what happens on their first use, and the limit with the too many attempts answer; it agrees with what the product does.
```

```text
Finding the four topics in the text does not show that a reader can locate the page, that every other page mentioning API keys was updated, or that the statements match behavior under all conditions.
```

None.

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
PROBE sign-in (api-keys-show sign-in), real server. Alex and Sam each created a key; value shown at creation: 'lh_1d52c71f...' (63 chars; parts lh, ID 16 chars, secret 43) and 'lh_16da94b1...' (63 chars). Sending exactly that value and listing own keys: with Alex's key -> list: 'Alex older key', 'Alex new key'; with Sam's key -> 'Sam older key', 'Sam new key'. Key column field keyStart: Alex older key = None; Alex new key = 'lh_1d52c71f'. Secret of Alex's key appears in list answer: False. Wrong keys in new form: unknown ID -> status 401, body empty, headers content-length 0, connection close, server Kestrel (Date header excluded). Wrong secret for real ID: exactly same answer. Sam's secret with Alex's ID: same. Secret missing: same. Extra separator: same. Wrong characters: same. Last character missing: same. Delete Sam's new key: status 204; with deleted key -> 401; with Alex's key -> 200.
```

### E2

not_examined

#### Observations

```text
PROBE speed (api-keys-show speed), real server, middle of 30 requests in ms measured from outside. 2 stored keys: sign-in new key 5.2; refused unknown ID 2.1; refused wrong secret real ID 2.2; statuses of 60 refusals [401]. About 500 stored keys, key created first: sign-in new key 14.9; refused unknown ID 2.9; refused wrong secret 3.4; statuses [401]. About 500 stored keys, key created last: sign-in new key 4.7; refused unknown ID 4.2; refused wrong secret 2.4; statuses [401]. 200 wrong new keys in a row while an unused older key exists: statuses [401], middle 1.4, slowest 3.1. Unused older key right after them: status 200 (429 would mean limit used up).
```

```text
unobservable: only one 30-request middle per case; first-created key with 500 stored keys read 14.9 ms against 5.2 ms with 2 keys and 4.7 ms for the last-created key; cannot tell a stored-count effect from warm-up; internal lookup and hash counts not visible
```

#### Waiver

None.

### E3

met

#### Observations

```text
PROBE sign-in (api-keys-show sign-in), real server. Alex and Sam each created a key; value shown at creation: 'lh_1d52c71f...' (63 chars; parts lh, ID 16 chars, secret 43) and 'lh_16da94b1...' (63 chars). Sending exactly that value and listing own keys: with Alex's key -> list: 'Alex older key', 'Alex new key'; with Sam's key -> 'Sam older key', 'Sam new key'. Key column field keyStart: Alex older key = None; Alex new key = 'lh_1d52c71f'. Secret of Alex's key appears in list answer: False. Wrong keys in new form: unknown ID -> status 401, body empty, headers content-length 0, connection close, server Kestrel (Date header excluded). Wrong secret for real ID: exactly same answer. Sam's secret with Alex's ID: same. Secret missing: same. Extra separator: same. Wrong characters: same. Last character missing: same. Delete Sam's new key: status 204; with deleted key -> 401; with Alex's key -> 200.
```

### E4

met

#### Observations

```text
PROBE speed (api-keys-show speed), real server, middle of 30 requests in ms measured from outside. 2 stored keys: sign-in new key 5.2; refused unknown ID 2.1; refused wrong secret real ID 2.2; statuses of 60 refusals [401]. About 500 stored keys, key created first: sign-in new key 14.9; refused unknown ID 2.9; refused wrong secret 3.4; statuses [401]. About 500 stored keys, key created last: sign-in new key 4.7; refused unknown ID 4.2; refused wrong secret 2.4; statuses [401]. 200 wrong new keys in a row while an unused older key exists: statuses [401], middle 1.4, slowest 3.1. Unused older key right after them: status 200 (429 would mean limit used up).
```

### E5

not_examined

#### Observations

```text
PROBE sign-in (api-keys-show sign-in), real server. Alex and Sam each created a key; value shown at creation: 'lh_1d52c71f...' (63 chars; parts lh, ID 16 chars, secret 43) and 'lh_16da94b1...' (63 chars). Sending exactly that value and listing own keys: with Alex's key -> list: 'Alex older key', 'Alex new key'; with Sam's key -> 'Sam older key', 'Sam new key'. Key column field keyStart: Alex older key = None; Alex new key = 'lh_1d52c71f'. Secret of Alex's key appears in list answer: False. Wrong keys in new form: unknown ID -> status 401, body empty, headers content-length 0, connection close, server Kestrel (Date header excluded). Wrong secret for real ID: exactly same answer. Sam's secret with Alex's ID: same. Secret missing: same. Extra separator: same. Wrong characters: same. Last character missing: same. Delete Sam's new key: status 204; with deleted key -> 401; with Alex's key -> 200.
```

```text
unobservable: data column value lh_1d52c71f read for the new key, dash for old; column position after Name, narrow-screen look, loading and failure looks not captured; frontend test name only, not a rendered observation
```

#### Waiver

None.

### E6

not_examined

#### Observations

```text
PROBE sign-in (api-keys-show sign-in), real server. Alex and Sam each created a key; value shown at creation: 'lh_1d52c71f...' (63 chars; parts lh, ID 16 chars, secret 43) and 'lh_16da94b1...' (63 chars). Sending exactly that value and listing own keys: with Alex's key -> list: 'Alex older key', 'Alex new key'; with Sam's key -> 'Sam older key', 'Sam new key'. Key column field keyStart: Alex older key = None; Alex new key = 'lh_1d52c71f'. Secret of Alex's key appears in list answer: False. Wrong keys in new form: unknown ID -> status 401, body empty, headers content-length 0, connection close, server Kestrel (Date header excluded). Wrong secret for real ID: exactly same answer. Sam's secret with Alex's ID: same. Secret missing: same. Extra separator: same. Wrong characters: same. Last character missing: same. Delete Sam's new key: status 204; with deleted key -> 401; with Alex's key -> 200.
```

```text
unobservable: list answer holds no secret and old key keyStart is None; the rendered dash, the view after a reload, and whether the secret is sent elsewhere were not captured
```

#### Waiver

None.

### E7

met

#### Observations

```text
PROBE upgrade (api-keys-show upgrade), real server. Older key stored by earlier version, first use after update: list of keys returned with older keys 1..k (list shown as 'older key 1, older key 2, older key 3, older k...'); times first 168 ms, second 16 ms, third 7 ms. Key column keyStart for older keys 1-6 = None (dash). Middle of 30 requests: used older key 7.1 ms, new key 7.6 ms. After server restart: used older key status 200, 20 ms. Two requests at same moment with unused older keys 2,3,4: statuses [200,200] each; next use status 200 (6, 4, 3 ms). Databases covered: not stated by output.
```

### E8

not_examined

#### Observations

```text
PROBE upgrade (api-keys-show upgrade), real server. Older key stored by earlier version, first use after update: list of keys returned with older keys 1..k (list shown as 'older key 1, older key 2, older key 3, older k...'); times first 168 ms, second 16 ms, third 7 ms. Key column keyStart for older keys 1-6 = None (dash). Middle of 30 requests: used older key 7.1 ms, new key 7.6 ms. After server restart: used older key status 200, 20 ms. Two requests at same moment with unused older keys 2,3,4: statuses [200,200] each; next use status 200 (6, 4, 3 ms). Databases covered: not stated by output.
```

```text
PROBE speed (api-keys-show speed), real server, middle of 30 requests in ms measured from outside. 2 stored keys: sign-in new key 5.2; refused unknown ID 2.1; refused wrong secret real ID 2.2; statuses of 60 refusals [401]. About 500 stored keys, key created first: sign-in new key 14.9; refused unknown ID 2.9; refused wrong secret 3.4; statuses [401]. About 500 stored keys, key created last: sign-in new key 4.7; refused unknown ID 4.2; refused wrong secret 2.4; statuses [401]. 200 wrong new keys in a row while an unused older key exists: statuses [401], middle 1.4, slowest 3.1. Unused older key right after them: status 200 (429 would mean limit used up).
```

```text
unobservable: after first use the old key matched a new key in timing (7.1 vs 7.6 ms) and survived restart; behaviour of a used old key under a used-up limit and a failed first attempt not captured (limit probe timed out, O4)
```

#### Waiver

None.

### E9

met

#### Observations

```text
PROBE upgrade (api-keys-show upgrade), real server. Older key stored by earlier version, first use after update: list of keys returned with older keys 1..k (list shown as 'older key 1, older key 2, older key 3, older k...'); times first 168 ms, second 16 ms, third 7 ms. Key column keyStart for older keys 1-6 = None (dash). Middle of 30 requests: used older key 7.1 ms, new key 7.6 ms. After server restart: used older key status 200, 20 ms. Two requests at same moment with unused older keys 2,3,4: statuses [200,200] each; next use status 200 (6, 4, 3 ms). Databases covered: not stated by output.
```

### E10

not_examined

#### Observations

```text
PROBE limit (api-keys-show limit) produced no observation: refused by probe with ProbeTimedOut: 'api-keys-show did not exit within 60 seconds', command ended. Remedy named by host: a suite in .nwave/examine.json, or a raised timeout committed and prompt rebuilt. No suite is listed in this workspace; no retry made (identical call would time out the same way).
```

```text
unobservable: limit probe ended by ProbeTimedOut at 60 s; no burst of old-form slow checks observed
```

#### Waiver

None.

### E11

not_examined

#### Observations

```text
PROBE speed (api-keys-show speed), real server, middle of 30 requests in ms measured from outside. 2 stored keys: sign-in new key 5.2; refused unknown ID 2.1; refused wrong secret real ID 2.2; statuses of 60 refusals [401]. About 500 stored keys, key created first: sign-in new key 14.9; refused unknown ID 2.9; refused wrong secret 3.4; statuses [401]. About 500 stored keys, key created last: sign-in new key 4.7; refused unknown ID 4.2; refused wrong secret 2.4; statuses [401]. 200 wrong new keys in a row while an unused older key exists: statuses [401], middle 1.4, slowest 3.1. Unused older key right after them: status 200 (429 would mean limit used up).
```

```text
PROBE limit (api-keys-show limit) produced no observation: refused by probe with ProbeTimedOut: 'api-keys-show did not exit within 60 seconds', command ended. Remedy named by host: a suite in .nwave/examine.json, or a raised timeout committed and prompt rebuilt. No suite is listed in this workspace; no retry made (identical call would time out the same way).
```

```text
unobservable: limit never reached in the captures; O2 used only new-form wrong keys; O4 produced nothing
```

#### Waiver

None.

### E12

not_examined

#### Observations

```text
READ docs/settings/apikeys.md (public user page, nwdes examine read). Says: key form lh_<id>_<secret>; ID 16 chars, shown as lh_ plus first 8 chars of ID followed by an ellipsis in Key column; old-form key shows a dash; plaintext shown once only, no reveal; older keys keep working, no end date, first sign-in stores a fast check by itself, Key column keeps a dash; limit 10 requests per 60 s causing slow check, counted across all callers per server; beyond limit answered 429 Too Many Requests with Retry-After, says nothing about right or wrong key; heading 'Too Many Attempts'; lh_ form never meets limit; older key that signed in since update never meets limit. Does not use the words 'too many attempts' as answer text. Consistent with O1 (keyStart, dash, lh_ form, refusals), O2 (lh_ form not limited), O3 (dash after first use, restart). Limit statements not checked: O4 timed out.
```

```text
PROBE sign-in (api-keys-show sign-in), real server. Alex and Sam each created a key; value shown at creation: 'lh_1d52c71f...' (63 chars; parts lh, ID 16 chars, secret 43) and 'lh_16da94b1...' (63 chars). Sending exactly that value and listing own keys: with Alex's key -> list: 'Alex older key', 'Alex new key'; with Sam's key -> 'Sam older key', 'Sam new key'. Key column field keyStart: Alex older key = None; Alex new key = 'lh_1d52c71f'. Secret of Alex's key appears in list answer: False. Wrong keys in new form: unknown ID -> status 401, body empty, headers content-length 0, connection close, server Kestrel (Date header excluded). Wrong secret for real ID: exactly same answer. Sam's secret with Alex's ID: same. Secret missing: same. Extra separator: same. Wrong characters: same. Last character missing: same. Delete Sam's new key: status 204; with deleted key -> 401; with Alex's key -> 200.
```

```text
PROBE upgrade (api-keys-show upgrade), real server. Older key stored by earlier version, first use after update: list of keys returned with older keys 1..k (list shown as 'older key 1, older key 2, older key 3, older k...'); times first 168 ms, second 16 ms, third 7 ms. Key column keyStart for older keys 1-6 = None (dash). Middle of 30 requests: used older key 7.1 ms, new key 7.6 ms. After server restart: used older key status 200, 20 ms. Two requests at same moment with unused older keys 2,3,4: statuses [200,200] each; next use status 200 (6, 4, 3 ms). Databases covered: not stated by output.
```

```text
unobservable: form, Key column dash, and first-use text agree with O1 and O3; the limit text (429, Retry-After, 10 per 60 s, per server) was not checked against any product observation (O4 timed out)
```

#### Waiver

None.
