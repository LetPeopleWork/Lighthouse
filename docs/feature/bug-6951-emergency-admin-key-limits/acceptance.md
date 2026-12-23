# Acceptance brief: bug\-6951\-emergency\-admin\-key\-limits

## Slices

### S1

##### Covers

P1

```text
An Emergency Admin with no stored role creates a key limited to Viewer or to Admin of one Team or one Portfolio, and a request with the key asks to read and change two Teams and two Portfolios
```

```text
Viewer reads only the named unit, Admin reads and changes only the named unit, and every other read or change is refused
```

```text
The key works on the unit it was limited to and nowhere else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_limited\_to\_one\_unit\_reads\_and\_changes\_only\_what\_its\_limit\_names

```text
The limits are ignored only on answers these requests do not ask for, such as the lists of units or managing access, which the next rows observe
```

###### Obligations

None.

##### Covers

P1

```text
A key of the Emergency Admin limited to Viewer of one Team and Admin of one Portfolio asks which of two Teams and two Portfolios it may read, and which Portfolios it may change
```

```text
Only the named Team and the named Portfolio are listed, and only the named Portfolio may be changed
```

```text
Lists read with the key show only the units it was limited to
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_of\_an\_Emergency\_Admin\_limited\_to\_one\_Team\_and\_one\_Portfolio\_lists\_only\_that\_Team\_and\_that\_Portfolio

```text
A key with several limits lists its units in another order when more than one unit of a kind is named, which no promise fixes
```

###### Obligations

None.

##### Covers

P1

```text
A key of the Emergency Admin limited to Admin of one Team asks to manage members, manage access, create or delete Teams and Portfolios, change system settings, change work tracking connections and replace the license, each with the right the product demands for that action
```

```text
It manages the members of the named Team and every other administrative right is refused
```

```text
The key cannot administer the instance or any other unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_of\_an\_Emergency\_Admin\_limited\_to\_Admin\_of\_one\_Team\_manages\_the\_members\_of\_that\_Team\_and\_is\_refused\_managing\_access\_managing\_other\_members\_creating\_or\_deleting\_a\_Team\_or\_Portfolio\_changing\_system\_settings\_or\_work\_tracking\_connections\_and\_replacing\_the\_license

```text
A refusal is right but carries another wording, which this service answer does not show
```

###### Obligations

None.

##### Covers

P1

```text
A key of the Emergency Admin limited to Admin of one Team asks for a new key with System Admin rights
```

```text
The request is refused and the stored keys are the same as before
```

```text
A limited key cannot be used to get a stronger key
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_of\_an\_Emergency\_Admin\_limited\_to\_Admin\_of\_one\_Team\_is\_refused\_creating\_a\_System\_Admin\_key\_and\_no\_key\_is\_stored

```text
A refusal is given with another message, which the tests of key creation for every other owner already fix
```

###### Obligations

None.

##### Covers

P2

```text
The Emergency Admin with no stored role creates a key limited to Viewer of one Team, then signs in themselves and asks for every right on units and for administering
```

```text
Every right is given
```

```text
The Emergency Admin can still do everything with their own sign-in, also when they own a limited key
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

An\_Emergency\_Admin\_signed\_in\_themselves\_with\_no\_stored\_role\_who\_owns\_a\_limited\_key\_reads\_and\_changes\_every\_unit\_manages\_access\_and\_creates\_and\_deletes\_Teams\_and\_Portfolios

```text
The emergency role is stored as a System Admin role at sign-in instead of being read from the configuration
```

###### Obligations

None.

##### Covers

P2

```text
The Emergency Admin with no stored role creates a key without limits, and a request with it asks for every right on units and for administering
```

```text
Every right is given
```

```text
A key without limits still does everything its owner may do
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_without\_limits\_of\_an\_Emergency\_Admin\_with\_no\_stored\_role\_reads\_and\_changes\_every\_unit\_manages\_access\_and\_creates\_and\_deletes\_Teams\_and\_Portfolios

```text
The key keeps its rights after its owner is taken off the configured list, which this case does not try
```

###### Obligations

None.

##### Covers

P2

```text
The Emergency Admin with no stored role creates a key limited to System Admin, and a request with it asks for every right on units and for administering
```

```text
Every right is given
```

```text
A key limited to System Admin still has full rights
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

A\_key\_limited\_to\_System\_Admin\_of\_an\_Emergency\_Admin\_with\_no\_stored\_role\_reads\_and\_changes\_every\_unit\_manages\_access\_and\_creates\_and\_deletes\_Teams\_and\_Portfolios

```text
The key keeps its rights after its owner is taken off the configured list, which this case does not try
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
An Emergency Admin's API key limited to one team or one portfolio can use that unit at the access the limit names: a read limit lets it read that unit but not change it, and a write limit lets it read and change that unit.
```

```text
It does not show every operation a unit offers, the key's behaviour for levels above Portfolio or for keys with several limits, or what the key list and dialogs display.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
The same limited key gets nothing from any other team or portfolio: requests to read or change one are refused, and lists show only what its limits cover.
```

```text
A refusal or a filtered list in the exercised places does not show that every other list, search or cross-unit view hides the data too, nor what the refusal message says.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
A key limited to teams or portfolios cannot do what only a System Admin can do, such as manage who has access, change system settings or connections, create teams or portfolios, replace the license, or create a key with more rights than its own, even though its owner is an Emergency Admin.
```

```text
Only the System Admin actions actually exercised are shown to be refused; it does not show that no other system-wide action stays open, and it does not cover listing or deleting the owner's keys.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
The Emergency Admin, signed in as themselves, keeps full System Admin rights, also when no System Admin role is stored for them and when they own limited keys.
```

```text
It does not show a real identity-provider sign-in or the screens the person sees, only the rights the application grants that signed-in person.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
An Emergency Admin's key without limits, and their key with a System limit, keep full System Admin rights, also when no System Admin role is stored for them.
```

```text
The promise does not say whether a System limit with read access only still grants full rights; a check of a write System limit alone leaves that case unseen.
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
Probe backend-tests EmergencyAdminKeyLimitsTest, 10 of 10 passed. Passed scenarios for a key of an Emergency Admin: limited to viewing one Team reads that Team and is refused changing it, reading another Team and reading a Portfolio; limited to Admin of one Team reads and changes that Team and is refused reading or changing another Team or a Portfolio; limited to viewing one Portfolio reads it and is refused changing it, reading another Portfolio and reading a Team; limited to Admin of one Portfolio reads and changes it and is refused reading or changing another Portfolio or a Team.
```

### E2

met

#### Observations

```text
Probe backend-tests EmergencyAdminKeyLimitsTest, 10 of 10 passed. Passed scenarios for a key of an Emergency Admin: limited to viewing one Team reads that Team and is refused changing it, reading another Team and reading a Portfolio; limited to Admin of one Team reads and changes that Team and is refused reading or changing another Team or a Portfolio; limited to viewing one Portfolio reads it and is refused changing it, reading another Portfolio and reading a Team; limited to Admin of one Portfolio reads and changes it and is refused reading or changing another Portfolio or a Team.
```

```text
Same probe, passed: A key of an Emergency Admin limited to one Team and one Portfolio lists only that Team and that Portfolio.
```

### E3

unmet

#### Observations

```text
Same probe, passed: a key limited to Admin of one Team manages the members of that Team and is refused managing access, managing other members, and creating or deleting a Team or Portfolio; the same kind of key is refused creating a System Admin key and no key is stored.
```

```text
Second probe backend-tests ApiKey, 196 of 196 passed, output filtered for licence, setting, connection, system admin and emergency names: no scenario shows a limited key being refused changing system settings, changing work tracking connections, or replacing the license.
```

observation_gap

#### Waiver

None.

### E4

met

#### Observations

```text
Same probe, passed: the Emergency Admin signed in themselves, with no stored role and owning a limited key, reads and changes every unit, manages access, and creates and deletes Teams and Portfolios.
```

### E5

met

#### Observations

```text
Same probe, passed: a key without limits, and a key limited to System Admin, of an Emergency Admin with no stored role each read and change every unit, manage access, and create and delete Teams and Portfolios. No read-only System limit was exercised.
```
