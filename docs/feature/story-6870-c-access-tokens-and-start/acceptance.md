# Acceptance brief: story\-6870\-c\-access\-tokens\-and\-start

## Slices

### S1

##### Covers

P1

```text
Build the product and run the ownership rule on the compiled code against the list of writers outside a module without its two Access lines.
```

```text
The rule passes: only the new-Delivery line and the three unit-settings lines are listed, and no other ownership list has grown.
```

```text
Access writes embed session tokens and the everyone-signed-in setting from its own code; only the four writers kept on purpose are outside a module.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

None.

###### Obligations


##### Covers

P2

```text
Redeem a token that was redeemed, revoked or has expired, and one at and a second before the instant it expires.
```

```text
Each spent or expired token is refused; a live one is redeemed exactly once.
```

```text
A used, revoked or expired embed token signs nobody in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepositoryTest\.cs

A\_token\_is\_refused\_at\_the\_instant\_it\_expires\_and\_redeemed\_a\_second\_before

None.

###### Obligations

None.

##### Covers

P2

```text
Many callers redeem one viewer token at the same moment on PostgreSQL.
```

```text
Exactly one session is established and every other attempt is refused.
```

```text
Of several attempts only one succeeds.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/EmbedSessionSingleUseConcurrencyTests\.cs

Enter\_ManySimultaneousRedemptionsOfOneViewerToken\_ExactlyOneEstablishesASession

None.

###### Obligations

None.

##### Covers

P2

```text
Collect a sign-in outcome twice, after a refusal, and at the instant its window closes.
```

```text
Only the first collection succeeds, it stores the secret and the token lifetime together, and a closed window refuses.
```

```text
One sign-in yields at most one embed session, and only in time.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepositoryTest\.cs

A\_sign\_in\_outcome\_cannot\_be\_collected\_at\_or\_after\_the\_instant\_its\_window\_closes

None.

###### Obligations

None.

##### Covers

P2

```text
Clear spent tokens with redeemed, revoked, expired, waiting and collected-but-not-redeemed tokens stored.
```

```text
Exactly the redeemed, revoked and expired ones are removed.
```

```text
A sign-in in progress survives the clearing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Persistence\/EmbedSessionTokenRepositoryTest\.cs

Clearing\_spent\_tokens\_removes\_the\_redeemed\_revoked\_and\_expired\_ones\_and\_keeps\_the\_rest

None.

###### Obligations

None.

##### Covers

P2

```text
Start twice with no stored everyone-signed-in setting, with it stored on, and with it stored off.
```

```text
A missing setting is stored as off; a stored one is never changed; there is one setting.
```

```text
A start never opens the instance to everyone and never overwrites an admin's choice.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/EveryoneSignedInSeederTest\.cs

Two\_starts\_leave\_one\_setting\_and\_never\_change\_a\_stored\_one

None.

###### Obligations

None.

##### Covers

P3

```text
Read the start-up registrations of the seeders.
```

```text
They come in the written-out order, the everyone-signed-in seeder after the category list one and before the predefined fields one.
```

```text
Start-up runs in the same order as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartUpSeederOrderPinTest\.cs

Seeders\_AreHandedOutAtStartUpInTheOrderWrittenOutHere

None.

###### Obligations

None.

##### Covers

P1

```text
Check what the composition root registers and looks up.
```

```text
It names no Access type it may not; Access registers its own repository and seeder.
```

```text
The start-up code leaves Access to register its own parts.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest\.cs

TheCompositionRoot\_RegistersNoTypeOfTheFiveContexts\_ButTheirDomainEventHandlersAndWhatItLooksUpToSetTheHostUp

None.

###### Obligations


##### Covers

P1

```text
Check where every Access type lives and what Access reaches.
```

```text
Every type is in its layer and the outbound edges match the list in both directions.
```

```text
Access keeps its own code in its own folders.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
architecture-rules prints every rule as passed, including the rule that fails when code outside a table owner writes that table, so embed session tokens and the everyone-signed-in setting are written only by Access. Observed with: architecture-rules.
```

```text
The rules see only the write paths they name. A write through raw SQL, reflection or an unmatched path passes unseen. The command prints pass or fail, not which writes exist.
```

yes

no

None.

#### E2

##### Promises

P2

```text
An embed session token that was redeemed, revoked or has expired is refused, and of several attempts on one token only one succeeds. Observed with: backend-tests <embed-session fragment>.
```

```text
The printed results show only the cases the suite contains. Cases it does not contain, and attempts across a real backend restart, are not seen.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A start with no stored everyone-signed-in setting stores it as off, and a later start never changes a stored one. Observed with: backend-tests <everyone-signed-in fragment>.
```

```text
Only the starts the suite contains are seen. A store that already holds a value from before this change, and a real restart against stored data, are not seen.
```

yes

no

None.

#### E4

##### Promises

P3

```text
The seeders run at start-up in the recorded order. Observed with: backend-tests <seeder-order fragment> or architecture-rules, whichever prints the order.
```

```text
Only the order the printed result names is seen. A seeder that runs outside that record, or in another order under another configuration, is not seen.
```

yes

no

None.

#### E5

##### Promises

P3

```text
The database model is unchanged and no migration file was added or changed since the base revision. Observed with: ef-model-unchanged <base-revision>.
```

```text
The command compares the model and the migration file list only. It does not read stored data, so rows read back from an older database, or values rewritten in place under an unchanged model, are not seen.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
