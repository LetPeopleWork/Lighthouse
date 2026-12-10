# Acceptance brief: story\-6787\-access\-aggregates

## Slices

### S1

##### Covers

P1

```text
Read the compiled production code and the list of Access Domain types.
```

```text
The role-in-scope type is in the Access Domain and on its list.
```

```text
The maintainer finds the rule of which role fits which scope in one small type.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

The\_rule\_of\_which\_role\_fits\_which\_scope\_has\_a\_home\_of\_its\_own\_in\_the\_Access\_Domain

```text
The type is there but answers wrongly; the literal rows per caller catch that.
```

###### Obligations


##### Covers

P1

```text
Read in the compiled code what the giver of member roles and group rules, and the giver of API keys, reach.
```

```text
Both reach the one type.
```

```text
The maintainer changes the rule once and every caller follows.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

Whoever\_gives\_out\_a\_role\_asks\_the\_one\_home

```text
A caller reaches the type but also keeps an own check that answers the same; the review of the edit sees that, and the literal rows catch a check that answers differently.
```

###### Obligations


##### Covers

P1

```text
Look for any way to build the type other than its questions.
```

```text
None: its constructors are private, it has no setters and no default value.
```

```text
Code holding a role with its scope can rely on the two fitting.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_role\_in\_a\_scope\_it\_does\_not\_fit\_cannot\_be\_built

```text
A question of the type hands one out for a pair that does not fit; the literal rows per caller catch that.
```

###### Obligations


##### Covers

P4

```text
As System Admin, ask for an API key with one entry, for every role including an unknown one, with and without a number, on the organisation, a Team, a Portfolio, all units and an unknown scope.
```

```text
Stored, as sent: System Admin on the organisation with and without number 5, Team Admin and Viewer on Team 5, Portfolio Admin and Viewer on Portfolio 5. Everything else, Viewer and Admin on all on all units among it, is 400 with the text 'API key scope entry is invalid.' and stores no key.
```

```text
No key on all units can be made, and a numbered System Admin key stays the dead key it is.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

An\_API\_key\_on\_this\_scope\_takes\_exactly\_these\_entries\_and\_stores\_them\_as\_sent

```text
A key written straight to the database on all units is still listed; reading ignores it, which other tests pin.
```

###### Obligations




##### Covers

P4

```text
As admin of Team 5 only, ask for a key with two entries: not theirs to give then one that does not fit, the same two in the other order, and one of theirs then one that does not fit.
```

```text
403 'Cannot issue API key with broader scope than your own permissions.', then 400 'API key scope entry is invalid.' twice; no key is stored.
```

```text
The caller is told about the first entry that stops the key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

The\_first\_API\_key\_entry\_that\_cannot\_be\_given\_decides\_the\_answer

```text
The order within one single entry that neither fits nor is theirs is right by the second row only.
```

###### Obligations


##### Covers

P4

```text
As admin of Team 5 only, ask for a System Admin key that carries number 5.
```

```text
403 'Cannot issue API key with broader scope than your own permissions.'
```

```text
A Team Admin cannot get a System Admin key by naming their own Team.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_Team\_Admin\_is\_not\_given\_a\_System\_Admin\_key\_by\_naming\_their\_own\_Team

```text
The other entries are asked the wrong right; the existing key controller tests pin each of those.
```

###### Obligations


##### Covers

P4

```text
Change a stored group rule on the organisation, a Team, a Portfolio and all units to every role including an unknown one.
```

```text
Organisation: System Admin. Team: Team Admin, Viewer. Portfolio: Portfolio Admin, Viewer. All units: Viewer, Admin on all. Any other role is refused as invalid scope for role with 'Role is invalid for the provided scope.' and the rule keeps its role.
```

```text
A System Admin cannot turn a rule into one that does not fit where it applies.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_group\_rule\_on\_this\_scope\_changes\_to\_exactly\_these\_roles

```text
The duplicate check is asked before the role check; no row changes a rule to both a duplicate and an unfit role, since no unfit rule is stored.
```

###### Obligations


##### Covers

P4

```text
Add a group rule for every role, scope and number that does not fit, unknown ones included.
```

```text
Each is refused as invalid scope for role with 'Role is invalid for the provided scope.'
```

```text
The System Admin reads why the rule was refused.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_group\_rule\_whose\_role\_does\_not\_fit\_is\_refused\_with\_the\_text\_for\_group\_rules

```text
A rule that fits is refused; the existing table over every role, scope and unit catches that.
```

###### Obligations


##### Covers

P4

```text
Make a new person a member of Team 5 and of Portfolio 5 with every role including an unknown one.
```

```text
Team: Team Admin and Viewer are stored on that Team, the rest is refused with 'Role is invalid for team scope.'. Portfolio: Portfolio Admin and Viewer are stored on that Portfolio, the rest, Admin on all included, is refused with 'Role is invalid for portfolio scope.'. A refusal stores nothing.
```

```text
Nobody becomes a member with a role that reaches beyond the unit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_member\_of\_a\_unit\_is\_made\_its\_admin\_or\_a\_Viewer\_of\_it\_and\_nothing\_else

```text
An earlier role of the same person is not replaced; existing tests pin the replacing.
```

###### Obligations



##### Covers

P4

```text
Make a person who is not stored a member with a role no member can hold.
```

```text
The refusal about the role, not the one about the person.
```

```text
The answer is the same as today, and nothing is read for it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

A\_role\_no\_member\_can\_hold\_is\_refused\_before\_the\_person\_is\_looked\_up

```text
The person is read first but the role is still refused first; the answer is the same.
```

###### Obligations



##### Covers

P1

```text
Read in the compiled code which types each Access layer holds, against the lists.
```

```text
The Access Domain holds exactly the listed types, today and after.
```

```text
The new type sits in the Access Domain and nothing else slips in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

EveryAccessType\_LivesInItsLayer\_AndNoneIsLeftInTheOldServicesNamespaces

```text
A listed type gives wrong answers; the literal rows per caller catch that.
```

###### Obligations


##### Covers

P1

```text
Read in the compiled code what the Access Domain types reach.
```

```text
Only Models and the base library, today and after.
```

```text
The rule can be tested alone, with no database.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

TheAccessDomain\_ReachesOnlyTheSharedKernelAndTheBaseLibrary

```text
A type used only in a catch clause or a named attribute argument is not seen.
```

###### Obligations


### S2

##### Covers

P2

P4

```text
A person is removed: the only stored System Admin, the same with two System Admin rows, one of two admins where either of them has two rows, and someone who is no System Admin.
```

```text
The only one is refused with the code LastSystemAdmin and the text Cannot remove the last System Admin., and the person and every row stay. In the other cases the person and all their rows go and the other admin keeps theirs.
```

```text
The last System Admin cannot be removed; everyone else can.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Removing\_a\_person

```text
Removing a person reads or writes in separate steps that only two requests at once could tell apart.
```

###### Obligations





##### Covers

P2

P4

```text
The System Admin role is taken from the same five people.
```

```text
The only one is refused with that code and text and keeps every row. A person with two rows loses both and keeps their Team role. Someone who is no System Admin changes nothing.
```

```text
A person listed twice as System Admin can be demoted instead of the page failing, and the last one cannot.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Taking\_System\_Admin\_from\_a\_person

```text
A person holding three rows keeps their Team role but loses a role this test never gives them, such as one on a Portfolio.
```

###### Obligations





##### Covers

P2

```text
The only stored System Admin, a System Admin through an SSO group, and a configured emergency admin each ask to remove the only stored System Admin.
```

```text
Each is answered 400 with Cannot remove the last System Admin., and the person and their rows stay.
```

```text
Whoever asks, the last stored System Admin stays.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Asking\_to\_remove\_the\_only\_stored\_System\_Admin

```text
The refusal is lifted for a person who is admin both through a group and through the configuration.
```

###### Obligations


##### Covers

P2

P4

```text
One of two stored System Admins asks to remove themselves.
```

```text
The answer is 204, the person is gone and the other is still System Admin.
```

```text
A System Admin can be removed while another remains.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Asking\_to\_remove\_one\_of\_two\_System\_Admins\_succeeds

```text
The answer is 204 for a person who no longer exists.
```

###### Obligations


##### Covers

P4

```text
A person is removed, or loses System Admin, while twenty others are System Admin in two rows each.
```

```text
Removing makes at most three reads and taking the role at most two, so nothing is read per row.
```

```text
Removing people stays quick on an instance with many System Admins.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Reading\_with\_many\_System\_Admins

```text
One read fetches every column of every System Admin row instead of the persons only.
```

###### Obligations


##### Covers

P2

P4

```text
Someone claims the first System Admin role while one is stored, while an emergency admin is configured, and while both hold.
```

```text
Refused with AlreadyBootstrapped and A System Admin already exists., and nobody gains a role.
```

```text
Nobody takes over an instance that already has a System Admin.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Claiming\_to\_be\_the\_first\_System\_Admin

```text
The claim is refused with the same text also when none exists; the next row catches that.
```

###### Obligations




##### Covers

P4

```text
Someone claims the first System Admin role on an instance with none stored and none configured. Existing test, unchanged.
```

```text
They become System Admin.
```

```text
The first person still sets the instance up.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Without\_an\_emergency\_admin\_the\_first\_signed\_in\_user\_still\_becomes\_System\_Admin

```text
The role is granted without the date it was given.
```

###### Obligations


##### Covers

P2

```text
A rule equal to a stored one on all units is added, with spaces around the group name.
```

```text
Refused with DuplicateGroupMapping and This group already has this role here.
```

```text
A group rule is not stored twice.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Adding\_a\_rule\_the\_group\_already\_has\_on\_all\_units\_is\_refused

```text
An equal rule on one Team is stored; the existing rule tests catch that.
```

###### Obligations


##### Covers

P2

```text
A rule on all units is changed to the role another rule of the group already has there.
```

```text
Refused with that code and text, and the rule keeps its role.
```

```text
Changing a rule cannot make two equal ones.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Changing\_a\_rule\_to\_a\_role\_the\_group\_already\_has\_on\_all\_units\_is\_refused

```text
The change onto an equal rule on one Team is stored; the existing rule tests catch that.
```

###### Obligations


##### Covers

P2

P4

```text
A rule stored twice is saved with its own role; a rule is changed to a role its group has on another Team, and to a role another group has here.
```

```text
Each is accepted and stored.
```

```text
A System Admin can still change a rule when nothing equal stands in the way.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Changing\_a\_Viewer\_rule\_beside\_another

```text
A rule on a Team is refused because of the Portfolio with the same number.
```

###### Obligations



##### Covers

P4

```text
The same role is added for one group on two Teams and on all units. Existing test, unchanged.
```

```text
All are stored and listed.
```

```text
A group can have the same role in several places.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/ViewerOnAllAtThePortTest\.cs

The\_rules\_list\_is\_ordered\_by\_group\_then\_scope\_then\_unit\_then\_role

```text
The same role on two Portfolios is refused.
```

###### Obligations


##### Covers

P4

```text
A user is removed on an instance with no System Admin stored. Existing test, unchanged.
```

```text
The removal succeeds.
```

```text
People can be removed before access is set up.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs

DeleteUserAsync\_WhenUserHasNoPermissions\_StillDeletesProfile

```text
The removal leaves another table naming the person.
```

###### Obligations


##### Covers

P2

```text
The compiled production code and the list of Access Domain types are read for the three rules.
```

```text
Each rule has its type in the Access Domain, the list names it and the service reaches it.
```

```text
None: where a rule lives is not seen by a user.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

The\_rule\_has\_a\_home\_of\_its\_own\_in\_the\_Access\_Domain\_and\_the\_service\_asks\_it

```text
The service reaches a rule and also keeps a check of its own beside it.
```

###### Obligations


##### Covers

P2

```text
The compiled Access Domain is compared with its list both ways. Existing test, unchanged.
```

```text
It holds exactly the listed types.
```

```text
None: which types the Domain holds is not seen by a user.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

EveryAccessType\_LivesInItsLayer\_AndNoneIsLeftInTheOldServicesNamespaces

```text
A listed type reaches the database; the other tests of that class catch that.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Adding or changing a Team member, Portfolio member, group rule or API key entry with a role that does not fit the scope is refused with the same status and text as today (400 'Role is invalid for team scope.', 400 'Role is invalid for the provided scope.'), and fitting roles are accepted, on every one of the four paths.
```

```text
The oracle may check one path or one scope; a user sees all four paths and every role/scope pair, so a path that kept a stale copy of the rule or changed a text would be unseen.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Viewer on all units is still refused for an API key entry and for a member, and an API key entry for System Admin with a unit number is still accepted and stored exactly as sent.
```

```text
These two kept oddities are easy to 'fix' by accident in a unification; an oracle on the common rule misses them, and the stored value as read back by a user is a separate observation.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Removing the last stored System Admin by removing the user is refused with 400 'Cannot remove the last System Admin.', same as removing the role already is, while the access page still shows 'Failed to remove user.'; removing a System Admin when another remains still works.
```

```text
The oracle may test the policy alone; a user sees the HTTP response and the access page text end to end, and the stored data after the refusal.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A person holding two System Admin rows can be demoted and gets a success answer, not a 500, and afterwards no System Admin rows remain for them as asked, while the last-System-Admin guard still holds for the final one.
```

```text
A unit-level policy test does not show the real request outcome or the resulting stored rows for a person with duplicate rows.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
The first-System-Admin claim rule and the duplicate group rule give the same outcomes and texts as before: the first claim succeeds only when allowed, a later claim is refused, and a duplicate group rule is refused with its existing text.
```

```text
The oracle sees the three policy types in isolation; the user sees the claim and group-creation responses, including exact texts, through the real routes.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
For a user and for an API key, giving or taking System Admin, setting the one role on a unit, and leaving a unit each leave the rows a user would expect (one role per unit, no duplicate rows, other units untouched), and an unnamed API key is refused.
```

```text
Tests of the two types alone do not show that the stored rows and API responses a user sees after those operations are unchanged.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
An API key with no rows still carries its owner's full access, and a limited key never ends up with no rows (leaving its last unit does not silently turn it into a full-access key).
```

```text
The dangerous edge, an emptied limited key becoming full access, is a security effect seen only by using the key after the change, not by the row logic alone.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
Apart from the two stated differences, routes, statuses, texts, tables and columns are the same as before: no schema change, no migration, and the existing RBAC tests are unmodified and still pass.
```

```text
The oracle covers selected cases; schema/migration absence and unmodified tests are repository facts that sampled behaviour cannot show, so completeness stays partly unobserved.
```

None.

None.

None.

#### E9

##### Promises

P4

```text
No rule or list is loosened: every request refused before is still refused, and no listing shows more rows or grants more access than before.
```

```text
Absence of loosening is a universal claim; finitely sampled refusals cannot show that no case now slips through, so counterexample hunting by the user is needed.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
Rows that already break a rule (e.g. a role not fitting its scope) still load, still appear in lists, grant nothing, and can still be removed.
```

```text
Existing bad data is not created by normal routes; an oracle needs seeded legacy rows, and a user only sees it in lists, access results and removal on a real database.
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
