# Acceptance brief: bug\-6955\-limited\-key\-lists\-and\-deletes

## Slices

### S1

##### Covers

P1

```text
A script signed in with a key limited to viewing one Team and changing one Portfolio asks for the key list; the owner also has an equal key, a narrower key, a key without limits, one on another Team, one with more access, one with System Admin and one with several limits of which one reaches further
```

```text
The list holds the key itself, the equal key and the narrower key, and no other
```

```text
A limited key shows only the keys it could have created itself
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A script with a key limited to viewing one Team and changing one Portfolio lists that key itself\, an equal key and a narrower key\, and lists no key without limits\, on another Team\, with more access\, with System Admin\, or with several limits of which one reaches further

```text
A list entry disclosed more about a key than it should, or a key on a level above the Portfolios was judged wrongly
```

###### Obligations

None.

##### Covers

P1

```text
A script signed in with that limited key deletes the narrower key, the equal key and then its own key
```

```text
Each delete succeeds, and none of the deleted keys signs in any more
```

```text
A script can still end the keys that are within its own rights
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A script with a key limited to viewing one Team and changing one Portfolio deletes a narrower key\, an equal key and then its own key\, and none of them signs in any more

```text
A limited key were refused deleting a key within its rights whose limits are of a kind not set up here, such as Admin of one Team
```

###### Obligations

None.

##### Covers

P1

```text
A script signed in with that limited key deletes, one after the other, a key without limits, one on another Team, one with more access, one with System Admin and one with several limits of which one reaches further, and also an id that no key has
```

```text
Each delete gets the same answer as the id that no key has, and every key keeps its limits and still signs in
```

```text
A limited key cannot end or detect a key with more rights than its own
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A script with a key limited to viewing one Team and changing one Portfolio that deletes a key without limits\, on another Team\, with more access\, with System Admin\, or with several limits of which one reaches further gets the same answer as for a key that does not exist\, and that key stays\, keeps its limits and still signs in

```text
The refusal differed from the answer for a missing key only in its duration or in the server log
```

###### Obligations

None.

##### Covers

P1

```text
A script signed in with a key limited to System Admin lists the keys, deletes a key without limits and then deletes every key that has limits
```

```text
Every key with limits is listed and deleted; the key without limits is not listed, is answered as a missing key and still signs in
```

```text
Even a System Admin key with limits cannot reach a key without limits
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A script with a key limited to System Admin lists and deletes every key that has limits\, but a key without limits is not listed\, answers as a key that does not exist when deleted\, and still signs in

```text
A System Admin key were refused a key with a kind of limit not set up here
```

###### Obligations

None.

##### Covers

P1

```text
While RBAC is off, a script signed in with a key limited to viewing one Team lists the keys, deletes a key without limits and then deletes every key that has limits
```

```text
Every key with limits is listed and deleted; the key without limits is not listed, is answered as a missing key and still signs in
```

```text
With RBAC off a limited key handles the keys it could create, and no key without limits
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

While RBAC is off\, a script with a key limited to viewing one Team lists and deletes every key that has limits\, but a key without limits is not listed\, answers as a key that does not exist when deleted\, and still signs in

```text
Switching RBAC on or off while the server runs left an earlier decision in place
```

###### Obligations

None.

##### Covers

P2

```text
A person signed in themselves, whose stored role now only allows viewing one Team, lists the keys and deletes each key they own, with and without limits
```

```text
Every key is listed and deleted, also those with more rights than the person has now
```

```text
A person can always see and end their own keys
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A person signed in themselves\, who may now only view one Team\, still lists and deletes every key they own\, with and without limits\, also those with more rights than they have

```text
The own sign-in also listed keys of another person, which an existing test of the key list excludes
```

###### Obligations

None.

##### Covers

P2

```text
A script signed in with a key without limits, whose owner may now only view one Team, lists the keys and deletes each key of the owner, its own key last
```

```text
Every key is listed and deleted, also those with more rights than the owner has now
```

```text
A key without limits still manages every key of its owner
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

A script with a key without limits\, whose owner may now only view one Team\, still lists and deletes every key of that owner\, with and without limits\, also those with more rights than the owner has

```text
The key without limits also listed keys of another person, which an existing test of the key list excludes
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
When a script signed in with a limited key asks for the key list, it gets the owner's keys that this key could itself have created (itself and equal or narrower ones), and no others: no key without limits, and no key with any scope that reaches another unit, gives more access, or is System Admin when this key is not.
```

```text
Sees only the scope combinations the scenarios set up: not every mix of scope types, levels and multi-scope keys, nor keys whose owner gained or lost rights after the key was created, nor the case with RBAC off; nor what else a list entry discloses.
```

yes

None.

None.

#### E2

##### Promises

P1

```text
A script signed in with a limited key can delete an owner's key that it could itself have created. Deleting any other key of the owner gets the same answer as deleting a key that does not exist, and that key stays and keeps working.
```

```text
Does not see timing or other side channels, every way of reaching a key besides list and delete, or whether the refusal holds for scope combinations the scenarios do not set up.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
A person signed in themselves, and a script signed in with a key without limits, still see every key of that owner in the list, with and without limits, and can delete any of them.
```

```text
Does not see the Settings screen in a real browser or the CLI and MCP clients, sign-in through a real identity provider, or the case with authentication or RBAC off.
```

yes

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
Probe backend-tests LimitedKeyHandlesKeysTest (7/7 passed), list: a script with a key limited to viewing one Team and changing one Portfolio lists that key itself, an equal key and a narrower key, and lists no key without limits, on another Team, with more access, with System Admin, or with several limits of which one reaches further. A System-Admin-limited key, and with RBAC off a Team-view-limited key, list every limited key but not the key without limits.
```

### E2

met

#### Observations

```text
Same probe, delete: the Team-view/Portfolio-change key deletes a narrower key, an equal key and then its own key, and none signs in any more. Deleting a key without limits, on another Team, with more access, with System Admin, or with one further-reaching limit among several gets the same answer as a key that does not exist; that key stays, keeps its limits and still signs in. System-Admin-limited key, and RBAC-off Team-view key: limited keys deleted, key without limits answers as nonexistent and still signs in.
```

### E3

met

#### Observations

```text
Same probe, unlimited callers: a person signed in themselves who may now only view one Team, and a script with a key without limits whose owner may now only view one Team, still list and delete every key of the owner, with and without limits, also those with more rights than the owner has.
```
