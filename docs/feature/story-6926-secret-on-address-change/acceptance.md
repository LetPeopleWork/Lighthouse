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

### S2

##### Covers

P3

```text
Save another address on a connection with a stored sign-in; remove its address; and do it after the connection was switched to a token
```

```text
The address is stored as sent, the sign-in is gone and the client secret stays
```

```text
Moving a connection signs it out, whichever method it uses now
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_save\_that\_changes\_the\_address\_is\_stored\_and\_removes\_the\_sign\_in

```text
The sign-in is removed in a second save after the address; the row about a sign-in that cannot be removed refuses that
```

###### Obligations


##### Covers

P3

```text
Save a new name together with the same address written as a page of the site
```

```text
The sign-in stays valid
```

```text
An edit that keeps the address does not sign the connection out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_new\_name\_and\_the\_same\_address\_written\_as\_a\_page\_of\_the\_site\_keep\_the\_sign\_in

```text
A sign-in lost by an edit of additional fields; those saves keep the options and take the same path
```

###### Obligations




##### Covers

P3

```text
Save another address without the token that is needed, and save another address after someone else saved
```

```text
Nothing is stored and the sign-in stays valid
```

```text
A save that is not stored does not sign the connection out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_save\_that\_is\_not\_stored\_keeps\_the\_sign\_in

```text
A save that fails after the database committed it
```

###### Obligations


##### Covers

P3

```text
Save another address while the database refuses to remove the sign-in
```

```text
The former address stays stored
```

```text
The new address and the former sign-in are never stored together
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_new\_address\_is\_not\_stored\_when\_the\_sign\_in\_cannot\_be\_removed

```text
The sign-in is removed first in a save of its own; the row about a save that comes too late refuses that
```

###### Obligations


##### Covers

P3

```text
Start a token renewal, save another address while Atlassian has not answered, then let Atlassian answer
```

```text
No sign-in is stored after the renewal ended
```

```text
A renewal that was already running does not bring the sign-in back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_token\_renewal\_that\_ends\_after\_the\_address\_changed\_does\_not\_bring\_the\_sign\_in\_back

```text
The running renewal still answers its own caller, which reads the former address
```

###### Obligations



##### Covers

P3

```text
Check another address of a connection that signs in
```

```text
Refused with: The address changed. Sign in again. Nothing is asked of the new address
```

```text
The admin learns that signing in again is needed and the sign-in does not travel
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_check\_at\_a\_new\_address\_asks\_for\_a\_sign\_in

```text
Another status than 400 on the route; the wire contract of the first slice holds the status of a refused check
```

###### Obligations


##### Covers

P3

```text
After another address was saved, fetch work items and test the connection without signing in
```

```text
No request is sent, neither to the new address nor to the gateway in front of it; the fetch ends with an error
```

```text
Nothing is fetched from the new address until someone signs in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

Nothing\_is\_asked\_of\_a\_new\_address\_before\_someone\_signed\_in\_again

```text
The error of the fetch does not say that a sign-in is missing
```

###### Obligations


##### Covers

P3

```text
Test a connection as healthy, save another address, then read the connection list and the health
```

```text
The list asks for a sign-in; the health says: The authorisation for Payments is no longer valid. Reconnect it to restore access.
```

```text
The admin sees that the connection needs a sign-in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

A\_connection\_at\_a\_new\_address\_is\_listed\_and\_shown\_as\_needing\_a\_sign\_in

```text
The moment shown beside the health is that of the last test
```

###### Obligations

None.

##### Covers

P3

```text
Save another address, sign in again, then fetch work items and test the connection
```

```text
The new address is looked up, only the token of the new sign-in is sent, the health is healthy and the list asks for no sign-in
```

```text
After signing in again the connection works at its new address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

After\_signing\_in\_again\_the\_new\_address\_is\_fetched\_with\_the\_new\_sign\_in\_only

```text
Work items that Jira answers are read wrongly; the made-up Jira has none
```

###### Obligations


##### Covers

P3

```text
Read the health of an Azure DevOps and of a Jira connection nobody signed in to yet
```

```text
Both are shown as needing a sign-in
```

```text
A connection without a sign-in is never shown as unknown
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs

AConnectionThatSignsInAndHasNoSignInIsShownAsNeedingOne

```text
Another text than for a lost sign-in; the row about the list and the health holds the text
```

###### Obligations

None.

##### Covers

P3

```text
List an Azure DevOps and a Jira connection without a sign-in, and one that uses a token
```

```text
The first two ask for a sign-in, the third does not
```

```text
The settings page offers the sign-in where one is missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

TheConnectionListAsksForASignInWhereOneIsMissing

```text
The list route does not say that it looked the sign-in up; the row about the list and the health goes through that route
```

###### Obligations

None.

##### Covers

P3

```text
Read or save one connection that signs in, which does not look its sign-in up
```

```text
The answer does not claim that a sign-in is missing
```

```text
A connection that is signed in is not reported as signed out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

AnAnswerThatDidNotLookTheSignInUpDoesNotAskForOne

```text
The answer says nothing about the sign-in at all, which is what it does today
```

###### Obligations

None.

##### Covers

P3

```text
Test a Jira connection that signs in and look at what each request carries
```

```text
Every request to the gateway carries the authorization and the lookup of the site carries none
```

```text
The sign-in goes only to the gateway
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorAuthDelegationTest\.cs

ValidateConnection\_OAuth\_SendsTheAuthorizationWithEveryGatewayRequestAndNeverWithTheSiteLookup

```text
The site is looked up before the sign-in is read; the row about nothing being asked refuses that
```

###### Obligations

None.

##### Covers

P3

```text
Read every type of the product that reaches the sign-in store of Tracker integration
```

```text
Only Tracker integration reaches it; set-up asks through the published store of connections
```

```text
The sign-in is written in one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

TrackerIntegrationModuleBoundariesArchUnitTest

```text
Raw database access to the sign-in from set-up, which names no type of Tracker integration
```

###### Obligations


### S3

##### Covers

P4

```text
For Jira Cloud, Jira Data Center, a scoped Jira token, Azure DevOps, ServiceNow and a tracker with an invented name for its secret, a stored connection shows another address, first without and then with its secret typed
```

```text
The text names the secret as its sign-in method does, also the invented name. It cannot be saved until the secret is typed; then it can and the text is gone
```

```text
The admin reads which field to fill in, in the words of the page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

for \%s\, another address says \"\%s\" and cannot be saved until it is typed

```text
A method with two secrets names the second one first
```

###### Obligations



##### Covers

P4

```text
The address goes from the loaded one to another one, to the loaded one with a slash at the end, and back, with no secret typed
```

```text
Nothing is asked, the API Token is asked twice, nothing is asked again
```

```text
Typing the old address back makes the form as it was
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

asks for the secret while the address differs in any character\, and for nothing once the old address is back

```text
An address that differs only in spaces is treated as unchanged
```

###### Obligations




##### Covers

P5

```text
A connection that signs in with OAuth shows another address and then the old one
```

```text
The sign-out text shows only for the other address, no secret is asked and it can be saved each time
```

```text
The admin knows that a new sign-in follows
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

for a connection that signs in with OAuth\, another address says \"Saving signs this connection out\. Sign in again after saving\.\" and asks for no secret

```text
An OAuth method of another tracker is not recognised as one
```

###### Obligations


##### Covers

P4

```text
A connection being created gets its first address, and a connection of a tracker without an address is shown
```

```text
Neither is told that the address changed; the second can be saved without its secret
```

```text
Nothing is asked again where there was no earlier address
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

a connection being created has no earlier address\, so nothing is said to have changed\; a tracker without an address never asks for its secret again

```text
The page hands over a loaded address for a connection that is being created
```

###### Obligations

None.

##### Covers

P4

```text
On the page of a ServiceNow connection: open it, change the name, change the address, type the password, clear it, type the old address back
```

```text
The Password field starts empty; the text stands at that field and Save is disabled only while the address differs and no password is typed
```

```text
The admin types the password only when the address changed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

shows \"The address changed\. Enter the Password again\.\" at the Password field and keeps Save disabled only while the address differs and no password is typed

```text
The text also stands a second time somewhere else on the page
```

###### Obligations





##### Covers

P5

```text
On the page of an OAuth connection the address is changed and saved while the server would refuse a check of it
```

```text
The address can be typed, the sign-out text shows, no secret is asked, and the save goes out with the new address and the version of the loaded copy; Client ID and Client Secret stay locked
```

```text
The admin can move an OAuth connection and is told to sign in again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

of a connection that signs in with OAuth shows \"Saving signs this connection out\. Sign in again after saving\.\"\, asks for no secret and saves without a check first

```text
The sign-out text stands far away from the address field
```

###### Obligations


##### Covers

P4

P5

```text
A changed address with its password, and a new name of an OAuth connection, are saved while the tracker cannot be reached
```

```text
The failed check is shown and nothing is saved
```

```text
Only the save that signs out skips the check
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

\%s is still checked with the tracker\, and a failed check saves nothing

```text
A plain rename of a connection with a typed secret skips the check
```

###### Obligations

None.

##### Covers

P4

P5

```text
Someone else changes the address after the page was opened; the admin signs in again on the page, types that same new address and saves
```

```text
The page still compares with the address it first loaded, shows the sign-out text, and the save is refused as a conflict with the conflict text
```

```text
The change of the other person is not overwritten unseen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

after someone else changed the connection\, a save shows \"This connection was changed by someone else since you opened it\. Reload to get the latest values\, then re\-apply your change\.\"\, also when it was signed in again in between

```text
The conflict text shows but the form was emptied
```

###### Obligations

None.

##### Covers

P4

```text
A save with a new name, a new address and a typed password is refused with 400
```

```text
The words of the refusal, and its details, are shown and the three fields keep what was typed; any other failure is passed on and blames nobody
```

```text
The admin reads why it was refused and need not type everything again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

a refused save shows \"Enter the secret again to save this connection\.\" and keeps what was typed\; useConnectionSave\.test\.ts\: a save refused with \%i shows \"\%s\"\; a save that fails for another reason is passed on and blames nobody

```text
The refusal is shown without marking the field it is about
```

###### Obligations

None.

##### Covers

P6

```text
The page of a stored connection, once with further options and once without; and the form of a connection being created
```

```text
The link stands after the last field and right before Save and leads to the tab of this connection; while creating there is no link
```

```text
The admin finds the level defaults of this connection below all options
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.mappingLink\.test\.tsx

shows \"Mapping and level defaults\: Organization › Connection mapping ›\" \%s\, right before Save\, and opens the tab of this connection\; shows no way to the level defaults while the connection is being created

```text
An alert stands between the link and Save
```

###### Obligations

None.

##### Covers

P5

```text
In the create wizard: sign in with OAuth, go back, change the address, sign in again and finish
```

```text
One connection exists, it holds the new address and is signed in at the new address
```

```text
A finished new connection does not ask for another sign-in
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

an address changed after the sign\-in is stored before the next sign\-in starts\, so the finished connection stays signed in

```text
The draft is stored again although nothing changed
```

###### Obligations

None.

##### Covers

P4

```text
A changed address without the secret where the form offers Validate
```

```text
Validate is disabled like Save
```

```text
The connection page offers no Validate button, so only Save can be seen disabled there
```

##### Disposition

NotTested

```text
The connection page shows only Save, which checks first. The shared buttons take one answer for Save and Validate, and that answer is tested
```

none declared

##### Covers

P4

```text
Another way to sign in than the stored one is picked, the address stays, first without and then with its secret typed
```

```text
It cannot be saved until the secret is typed, and nothing says that the address changed
```

```text
The admin cannot save a sign-in method without its secret
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.test\.ts

another way to sign in at the same address needs its own secret

```text
The page hands over the picked method as the stored one
```

###### Obligations

None.

##### Covers

P4

```text
A changed address is saved with its password typed
```

```text
The save carries the new address, the password and the version of the copy first loaded
```

```text
The connection is stored with its new address
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

saves a changed address with its password and names the version that was first loaded

```text
A save that keeps the address leaves the version out
```

###### Obligations


##### Covers

P4

```text
The stored password can no longer be read, and the address is changed
```

```text
The text about the changed address replaces the one about the unreadable password
```

```text
The admin reads the reason that matters for this save
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

says \"The address changed\. Enter the Password again\.\" also at a stored password that can no longer be read

```text
The field is no longer marked as an error
```

###### Obligations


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

#### E10

##### Promises

P4

```text
On the connection page the secret field is empty and optional; after an address change Save and Validate stay disabled until the secret is typed, and the text names the field as the page shows it, for example: "The address changed. Enter the API Token again.", and for ServiceNow: "The address changed. Enter the Password again."
```

```text
No browser is available, so it does not show what a user sees on the rendered page: whether the text names the same label as the field beside it, whether the disabled controls look disabled, or connection types other than those the captured checks exercise.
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
API against own instance built from HEAD d67d35ade (own fresh sqlite, fake local trackers 127.0.0.1:5392 stored / 5393 new that log every request). Fresh connections ado.pat, jira.cloud, jira.datacenter, jira.scopedtoken, servicenow.basic: change address (5393, localhost, extra path, trailing slash) with secret absent or empty: PUT 400 secret-required-for-address-change, POST validate 400 secret_required 'The address changed. Enter the <API Token|Personal Access Token|Scoped Access Token|Password> again.', GET shows connection, secret row and token unchanged, zero requests at either server. Also refused with zero requests: two address options in either order on validate, address option key in other casing, naming another tracker (ADO, ServiceNow), switching method (cloud/datacenter), unknown or missing method. PUT with two address options old-first then new: 400; new-first then old: 200 but stored address stays old.
```

```text
API: switch jira.datacenter to jira.oauth with a new address removes the former Api Token row; switching back keeps the new address and no former token is stored; validate then sends an empty Bearer only. Edge: a whitespace-only secret of three spaces with a changed address is taken as a typed secret (PUT 200; the stored secret is replaced by the blanks, the former secret is never sent).
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E2

met

#### Observations

```text
API against own instance built from HEAD d67d35ade (own fresh sqlite, fake local trackers 127.0.0.1:5392 stored / 5393 new that log every request). Fresh connections ado.pat, jira.cloud, jira.datacenter, jira.scopedtoken, servicenow.basic: change address (5393, localhost, extra path, trailing slash) with secret absent or empty: PUT 400 secret-required-for-address-change, POST validate 400 secret_required 'The address changed. Enter the <API Token|Personal Access Token|Scoped Access Token|Password> again.', GET shows connection, secret row and token unchanged, zero requests at either server. Also refused with zero requests: two address options in either order on validate, address option key in other casing, naming another tracker (ADO, ServiceNow), switching method (cloud/datacenter), unknown or missing method. PUT with two address options old-first then new: 400; new-first then old: 200 but stored address stays old.
```

```text
OAuth, own fixture: jira.oauth and ado.oauth connections with a sign-in row inserted into my own db. Rename PUT 200 keeps the row. POST validate with new address: 400 sign_in_required 'The address changed. Sign in again.', zero requests, row kept. PUT new address: 200, sign-in row deleted, zero requests.
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E3

met

#### Observations

```text
API same address: rename PUT without the secret option answers 200, secret kept; validate with the secret field empty (the form the page sends) answers 200 valid and sends the stored secret to the stored address (jira cloud, datacenter). Validate that OMITS the secret option entirely at the same address answers 400 'Key Api Token not found' (ServiceNow: 500), no call made. With the new secret sent, changed address: PUT 200 for all five methods, stored address is new; jira cloud and datacenter validate 200 valid, new server receives only the typed secret. (ado, scopedtoken, servicenow validate answered failures caused by the minimal fake tracker.)
```

```text
Headless Chromium (Playwright) on the edit page of my instance, frontend built from HEAD. ado PAT, jira cloud, datacenter, scopedtoken, servicenow: secret field opens empty, not marked required; a name change keeps Save enabled with no hint; new address shows 'The address changed. Enter the <field label> again.' with label API Token / Personal Access Token / Scoped Access Token / Password and disables Save (the only save/validate button on the page); typing enables, clearing disables, old address back removes hint and enables. Three spaces also enable Save. Save with typed token sends validate; when validation fails the error text shows and the typed value stays.
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E4

met

#### Observations

```text
API same address: rename PUT without the secret option answers 200, secret kept; validate with the secret field empty (the form the page sends) answers 200 valid and sends the stored secret to the stored address (jira cloud, datacenter). Validate that OMITS the secret option entirely at the same address answers 400 'Key Api Token not found' (ServiceNow: 500), no call made. With the new secret sent, changed address: PUT 200 for all five methods, stored address is new; jira cloud and datacenter validate 200 valid, new server receives only the typed secret. (ado, scopedtoken, servicenow validate answered failures caused by the minimal fake tracker.)
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E5

met

#### Observations

```text
OAuth, own fixture: jira.oauth and ado.oauth connections with a sign-in row inserted into my own db. Rename PUT 200 keeps the row. POST validate with new address: 400 sign_in_required 'The address changed. Sign in again.', zero requests, row kept. PUT new address: 200, sign-in row deleted, zero requests.
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E6

met

#### Observations

```text
OAuth, own fixture: jira.oauth and ado.oauth connections with a sign-in row inserted into my own db. Rename PUT 200 keeps the row. POST validate with new address: 400 sign_in_required 'The address changed. Sign in again.', zero requests, row kept. PUT new address: 200, sign-in row deleted, zero requests.
```

```text
nwdes examine probe -- address-change-show: rename without secret 200; other address without secret 400, new address asked 0 times; with secret saved; signed-in OAuth connection saved with other address: list asks for sign-in, health AuthenticationFailed; validate of other address 400 'The address changed. Sign in again.'; before new sign-in reading boards 400, boards and test asked new address 0 times; after new sign-in test asked it once. VERDICT: OBSERVED.
```

### E8

met

#### Observations

```text
Chromium, licensed with the repo test licence: jira.oauth and ado.oauth edit pages show no hint on open or rename; a new address shows 'Saving signs this connection out. Sign in again after saving.', old address back removes it; Save sends PUT only (no validate) and the reload shows the new address. Without a premium licence these pages show only a Premium upsell and no address field.
```

### E9

met

#### Observations

```text
Chromium: edit page shows link 'Mapping and level defaults: Organization › Connection mapping ›' with href /settings/organization/connection-mapping?connection=35; clicking it opens the Connection mapping tab with the sub-tab ui-jdc (that connection) selected. A save after someone else saved: PUT 409 and alert 'This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.'
```

### E10

met

#### Observations

```text
Headless Chromium (Playwright) on the edit page of my instance, frontend built from HEAD. ado PAT, jira cloud, datacenter, scopedtoken, servicenow: secret field opens empty, not marked required; a name change keeps Save enabled with no hint; new address shows 'The address changed. Enter the <field label> again.' with label API Token / Personal Access Token / Scoped Access Token / Password and disables Save (the only save/validate button on the page); typing enables, clearing disables, old address back removes hint and enables. Three spaces also enable Save. Save with typed token sends validate; when validation fails the error text shows and the typed value stays.
```
