# Acceptance brief: story\-6967\-connections\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin sees every connection with the same name, tracker, options and additional settings as the REST answer shows, and with the units that use it, its sign-in state and any unreadable secret, in the app and over GraphQL.
```

```text
Demo and made-up connections hold few combinations; a signed-in state and a real tracker's data are not reachable, and a comparison with the old version shows only through the REST answers.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
A person without the right asks over GraphQL to read or change a connection and gets 'not allowed', with the same answer for a number that exists and one that does not, and nothing changes.
```

```text
Needs a signed-in person without the right; only the operations that are tried are covered, and differences in response time are not seen.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
A System Admin who asks for a connection number that does not exist gets 'not found' for reads and for changes.
```

```text
Only the operations that are tried are covered.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
After a connection is saved with a made-up secret, no answer about it, over GraphQL or REST, in success or in refusal, and no page in the app, contains that secret; each says only that a secret is stored.
```

```text
Only the answers that are captured are searched; logs, stored data and operations that are not tried are not seen.
```

yes

None.

None.

#### E5

##### Promises

P3

```text
A stored secret that can no longer be read is shown as 'cannot be read', in the app and over GraphQL, without any part of the secret or of its stored form.
```

```text
Needs a fixture instance whose stored secrets cannot be read; other causes of an unreadable secret are not seen.
```

yes

None.

None.

#### E6

##### Promises

P4

```text
Deleting a connection that a unit uses is refused, the dialog says why in words the user can act on, and the connection and the unit's use of it are still there after a reload.
```

```text
One unit and one tracker are tried; a unit that starts to use the connection while the dialog is open is not seen. A connection that no unit uses must still delete.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
For every tracker the app offers, a System Admin can create a connection, check it and edit it; the saved values are there after a reload and a CSV connection passes its check.
```

```text
No real tracker is reached, so a successful check of a real tracker and every authentication method against it are not seen.
```

yes

None.

None.

#### E8

##### Promises

P5

```text
A check that fails, for example against a refused address, shows the tracker's own reason on the form and over GraphQL, not a general error, and does not save the connection.
```

```text
Only failures that can be produced without a real tracker are seen; refusal texts that a real tracker sends for bad credentials are not.
```

yes

None.

None.

#### E9

##### Promises

P6

```text
Changing the address of a saved connection makes the app ask for the secrets again, the old secret is not reused for the new address, and a signed-in connection is no longer signed in.
```

```text
The sign-out needs a signed-in connection, which cannot be made without a real tracker.
```

yes

None.

None.

#### E10

##### Promises

P7

```text
When two people edit the same connection, its additional fields or its write-back mappings, the second save made on the outdated copy is refused with a reason, and the first person's changes are all still there.
```

```text
Saves are tried one after the other; two saves that arrive at exactly the same moment are not seen. Additional fields and mappings need Premium.
```

yes

None.

None.

#### E11

##### Promises

P8

```text
Without Premium, what additional fields and write-back mappings do is limited as before; with Premium, removing a field that is in use is refused and the field stays.
```

```text
Only the licence states and the uses of a field that are set up are seen.
```

yes

None.

None.

#### E12

##### Promises

P8

```text
Saving an additional field that the tracker does not know is refused or reported with the name of that field.
```

```text
Without a real tracker this is seen only where a tracker stand-in or a CSV connection can say a field is unknown.
```

yes

None.

None.

#### E13

##### Promises

P9

```text
The board picker offers the same boards as the REST answer and a chosen board fills in the same settings; when the tracker refuses, the picker shows that reason.
```

```text
No real tracker is reached: a filled board list and its settings can be seen only where a connection or a stand-in supplies boards; otherwise only the refusal is seen.
```

yes

None.

None.

#### E14

##### Promises

P10

```text
The admin of a unit can choose a connection in the unit's settings and sees it by name and tracker, and gets no options, sign-in state or usage for it, in the app or over GraphQL.
```

```text
Needs a signed-in unit admin who is not a System Admin; only the fields that are asked for are tried.
```

yes

None.

None.

#### E15

##### Promises

P11

```text
Starting a sign-in leads to the tracker's sign-in address with a return to the plain HTTP callback, signing out leaves the connection signed out, and the health of each connection shows and can be checked as before.
```

```text
No tracker completes a sign-in, so the callback after consent, a real signed-in state and token renewal are not seen.
```

yes

None.

None.

#### E16

##### Promises

P12

```text
When the data of either connection form cannot be loaded, the form says so and offers Retry, which loads the form once the data is available again; an unknown connection number is named as not found, not shown as an empty form.
```

```text
Only the load failures that can be produced in the browser are seen; a partial failure of one of several reads may not be tried.
```

yes

None.

None.

#### E17

##### Promises

P13

```text
A connection check, a board list and a health test against an address that answers slowly, inside the connection's own time limit, finish with the tracker's result and are not cut off earlier by the app.
```

```text
Only one slow stand-in and one time limit are tried; proxies in front of a real installation are not seen.
```

yes

None.

None.

#### E18

##### Promises

P14

```text
The REST addresses for connections, their fields, mappings, boards, sign-in and health answer with the same shape, status and refusals as before and are marked deprecated in the published API description; a CSV connection can still be created through them.
```

```text
No capture of the old version exists to compare byte by byte, and only the addresses that are called are seen.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
