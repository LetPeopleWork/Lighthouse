# Acceptance brief: story\-6926\-secret\-on\-address\-change

## Slices

### S1

##### Covers

P1

```text
Save a connection with another address, without its address, as another tracker, or with only the client secret typed
```

```text
The save is refused, names no field in use, writes nothing, and the stored connection with its version is equal
```

```text
The connection stays as it was and its secret stays with its address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_save\_that\_changes\_the\_address\_without\_its\_secret\_is\_refused\_and\_stores\_nothing

```text
A refusal that does not say which secret is missing; the verdict table pins that
```

###### Obligations



##### Covers

P1

```text
Check a stored connection with another address, no address, another tracker, or the encrypted secret sent back, on Jira Cloud, Jira Data Center and ServiceNow; and check a Jira and an Azure DevOps connection that only signs in, at another address with a method the tracker does not have
```

```text
Refused with the agreed code and a text that names the missing secret as the page shows it, and the check never goes on to the tracker, which is also where a stored sign-in is read and renewed
```

```text
The admin reads: The address changed. Enter the API Token again. On Jira Data Center and Azure DevOps it says Personal Access Token, on ServiceNow Password; for a method the tracker does not have, the name in its first method that needs a secret
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_check\_at\_a\_changed\_address\_without\_the\_secret\_is\_refused\; A\_check\_at\_a\_changed\_address\_names\_the\_missing\_secret\_as\_the\_page\_shows\_it\; The\_sign\_in\_of\_a\_connection\_stays\_with\_its\_address\_when\_the\_check\_names\_a\_method\_the\_tracker\_does\_not\_have

```text
A route that does not go through this port; the wire row for the check pins the route
```

###### Obligations



##### Covers

P2

```text
Save another address with the secret typed, then check it without typing
```

```text
Both are stored, the client secret stays, and the new address receives only the typed secret
```

```text
An admin moves a connection by entering its secret once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_save\_that\_changes\_the\_address\_with\_its\_secret\_is\_stored\_and\_the\_new\_address\_receives\_only\_that\_secret

```text
Keeping a former secret of a method no longer in use; the switch-back row pins that
```

###### Obligations

None.

##### Covers

P2

```text
Rename a connection of each sign-in method, and one whose Jira address is stored as a page
```

```text
Saved without the secret, and the secret is kept
```

```text
A new name never asks for the token
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_new\_name\_is\_saved\_without\_the\_secret

```text
Losing the stored sign-in of an OAuth connection; the sign-out slice owns that
```

###### Obligations




##### Covers

P1

```text
Switch from a token to a sign-in, change the address in the same save or in a later one, then switch back to the token method and check
```

```text
Both saves are accepted, the former token is no longer stored and is never sent, in either order of saves
```

```text
A token left behind is not used at another address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_token\_left\_out\_while\_the\_address\_and\_the\_sign\_in\_method\_change\_is\_not\_there\_when\_the\_method\_is\_switched\_back

```text
Keeping the client secret, which is intended
```

###### Obligations


##### Covers

P1

```text
Commit two saves opened together without a version, the first with a new address and its secret
```

```text
The second is refused and the first address and secret stay together
```

```text
Two admins cannot mix one address with the other secret
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

Of\_two\_saves\_opened\_together\_without\_a\_version\_the\_later\_one\_is\_refused\_and\_the\_address\_keeps\_its\_own\_secret

```text
Any other way of raising the same conflict
```

###### Obligations


##### Covers

P1

P2

```text
Check another address with the secret typed, also as another tracker than the stored one while a sign-in is stored; check the stored address without typing; and check a connection being created
```

```text
Each is valid. At a changed address the tracker is handed a new connection: no id of the stored one and only what was typed. At the kept address it is handed the stored id and the stored secret
```

```text
A check at another address tests only what was typed, and checking an unchanged connection works as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_check\_at\_a\_changed\_address\_with\_the\_secret\_typed\_sends\_only\_that\_secret\_there\; A\_check\_that\_keeps\_the\_address\_uses\_the\_stored\_secret\; A\_connection\_being\_created\_is\_checked\_with\_what\_was\_typed

```text
Handing the typed secret of a new connection on unencrypted inside the process; the existing controller rows pin that
```

###### Obligations

None.

##### Covers

P2

```text
Check a stored connection whose secret can no longer be read, with its address kept
```

```text
Refused under its own code and exact text, naming the secret, and nothing is sent
```

```text
The admin learns which secret was lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressNeedsTheSecretTest\.cs

A\_stored\_secret\_that\_cannot\_be\_read\_any\_more\_is\_named\_and\_never\_sent\_when\_the\_address\_stays

```text
Naming only the first of several lost secrets, as today
```

###### Obligations

None.

##### Covers

P1

P2

```text
Compare address pairs, sign-in methods and ways to send the secret; name methods the tracker does not have, with every secret stored, with only a sign-in stored, and with every secret typed
```

```text
A changed address without its secret names that secret and with it is accepted, a sign-in method of the tracker asks for a sign-in, a method the tracker does not have always asks for the secret of its first method that needs one, a tracker with one method uses that one whatever was sent, and an equal address asks for nothing
```

```text
The secret is asked for exactly when the address differs
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionCredentialsTest\.cs

A\_secret\_is\_needed\_again\_only\_for\_another\_address\; Each\_sign\_in\_method\_needs\_its\_own\_secret\_again\_at\_another\_address\; Only\_a\_newly\_typed\_secret\_counts\_as\_entered\; A\_sign\_in\_method\_the\_tracker\_does\_not\_know\_is\_never\_enough\_at\_another\_address

```text
An interaction of one address form with one method outside the rows
```

###### Obligations







##### Covers

P1

```text
Save and check a changed address over HTTP without the secret, and save a connection that has an address with the options left out
```

```text
400 with the agreed code and text on both routes, no tracker asked, the stored address unchanged; options left out are refused with 400 and no code because an address is stored
```

```text
A client of any version shows: Enter the secret again to save this connection.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionAddressChangeWireContractTest\.cs

A\_save\_with\_a\_changed\_address\_and\_no\_secret\_is\_refused\; A\_check\_of\_a\_changed\_address\_and\_no\_secret\_is\_refused\; A\_save\_that\_leaves\_the\_options\_out\_is\_refused\_and\_keeps\_the\_address

```text
Any title on the save refusal, which no authority fixes
```

###### Obligations


##### Covers

P2

```text
Over HTTP rename a connection as read, and save twice from the same copy
```

```text
The rename is stored and answered without who uses it; the later save answers 409 and the first stays
```

```text
Ordinary edits work and nobody loses an edit silently
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionAddressChangeWireContractTest\.cs

A\_new\_name\_saved\_as\_read\_is\_accepted\_and\_the\_answer\_leaves\_out\_who\_uses\_the\_connection\; Of\_two\_saves\_made\_from\_the\_same\_copy\_the\_later\_one\_answers\_409\_and\_the\_first\_one\_stays

```text
A stale save that also changes the address answered 400 instead of 409
```

###### Obligations

None.

##### Covers

P1

```text
Read the sign-in methods, send back a body claiming another address option, and list a connection with a lost secret
```

```text
Each method flags its one address option, a body cannot claim it, and only the lost secret is marked unreadable while every secret is empty
```

```text
The page can tell which field is the address and which secret was lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

EachSignInMethodSaysWhichOfItsOptionsIsTheAddress\; ASavedConnectionCannotClaimWhichOptionIsTheAddress\; TheConnectionListSaysWhichStoredSecretCannotBeReadAndSendsNoSecret

```text
A flag kept in a second list beside the methods
```

###### Obligations

None.

##### Covers

P1

```text
Read the compiled dependencies of Tracker integration and of the connection save
```

```text
Only the two new published types are added and they are used from outside
```

```text
No user effect; it keeps one owner of the rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

the rules of this class\, with the published set measured in the context contracts map

```text
A new edge between types inside the module
```

###### Obligations


##### Covers

P1

```text
Read the connection list with a stored secret this instance can no longer read
```

```text
The list marks that secret as unreadable
```

```text
The admin sees in the list which secret was lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

GetWorkTrackingSystemConnections\_StoredSecretCannotBeRead\_MarksItUnreadable

```text
The list marking a readable secret too; the list payload row pins that
```

###### Obligations

None.

##### Covers

P2

```text
Save a connection that has no address with a new name and the options left out
```

```text
The name is stored once and the stored secret stays; plain options are not kept, as before
```

```text
A caller that never sent the options can still rename such a connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

A\_save\_that\_does\_not\_mention\_the\_options\_is\_accepted\_for\_a\_connection\_without\_an\_address\_and\_keeps\_its\_secret

```text
Losing a plain option the save leaves out, which is intended
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Saving or validating an existing connection with a changed address is refused by the backend when the request does not carry every secret of its sign-in method, and the refused save stores nothing.
```

```text
Does not show outbound calls to a real tracker; only the public API responses and stored values on a fresh database are captured.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A refused save or validation with a changed address makes no call with the stored secret to the new address.
```

```text
Does not show a call that the harness does not capture; absence of an outbound request is asserted only through the public responses.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
An edit that keeps the address, such as a new name, saves and validates without the secret being entered again.
```

```text
Does not show the same edit on an OAuth connection, which has its own sign-in rule under P3.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
With the secret sent along, a changed address saves and validates.
```

```text
Does not show the validation result against a real tracker at the new address; only the public response is captured.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Saving a changed address on an OAuth connection drops its stored sign-in, so nothing is fetched from the new address until someone signs in again.
```

```text
Does not show fetches from the new address after a later sign-in, or the sign-in flow itself.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
Validating a changed address on an OAuth connection asks for a new sign-in.
```

```text
Does not show the response wording a user sees or whether the new sign-in restores validation.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
After a change of address on the connection page, Save and Validate stay disabled until the token field is typed into, and the page shows the text: The address changed. Enter the token again.
```

```text
Does not show the page before the address is changed, nor whether the disabled controls look disabled; no browser is available.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
Changing the address of an OAuth connection on the connection page shows the text: Saving signs this connection out. Sign in again after saving.
```

```text
Does not show whether the text disappears after a save, or the same text on a non-OAuth connection.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
The connection page links to the connection's own tab, labelled as supplied in the promise: Mapping and level defaults: Organization › Connection mapping ›
```

```text
The promise text ends in a bare chevron, so the link's full target label is not fixed; the row covers only the visible label and not where the link leads.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
