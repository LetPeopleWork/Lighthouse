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


### S3

##### Covers

P3

```text
Read the compiled production code for the home of what a person's rows allow and the home of what a key's rows allow.
```

```text
Both small types exist, are on the list of Access Domain types, and everyone who needs an answer reaches the right one.
```

```text
The maintainer changes such a rule in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

What\_the\_rows\_allow\_has\_a\_home\_in\_the\_Access\_Domain\_and\_whoever\_needs\_it\_asks\_there

```text
A caller reaches the type but keeps a second copy of the rule beside it; the behaviour rows hold what that copy may answer, and review reads the code.
```

###### Obligations


##### Covers

P3

P4

```text
A System Admin's key is issued with no limits, one limit, two limits, the System Admin limit, a limit that gives nothing there, and System Admin with a unit number; then each key asks what it reaches and whether it is limited.
```

```text
No limits: everything. Otherwise exactly the limits, always told as limited; a limit that gives nothing leaves a key that reaches nothing, never a full one.
```

```text
A key made for one Team never acts with its owner's full rights.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

A\_System\_Admins\_key\_reaches

```text
A limit that gives nothing is stored corrected to one that gives nothing either; the rows stored as sent are compared per entry in the first slice's check of what a key takes.
```

###### Obligations







##### Covers

P3

P4

```text
Someone asks for a key named with spaces only; someone who is not recognised asks for one without a name.
```

```text
Both get 400 API key name is required. and no key is stored.
```

```text
The person is told to name the key.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

A\_key\_without\_a\_name

```text
The key service itself starts refusing names too; no public route reaches it without the name check.
```

###### Obligations

None.

##### Covers

P3

P4

```text
Someone who is both Admin and Viewer of a Team or a Portfolio is made its Viewer, holding other rows as well, one of them a role that does not fit that unit.
```

```text
Only the Admin row goes; the Viewer row and every other row stay with the time they were given, also another person's.
```

```text
A person has the one role they were given and loses nothing else.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Being\_made\_a\_Viewer

```text
Two equal rows on one unit are cleaned up; the database does not let two such rows be stored, so only the type's own test can show it.
```

###### Obligations



##### Covers

P3

P4

```text
Someone who is both Admin and Viewer of a Team or a Portfolio leaves it.
```

```text
Both rows go; the same number on the other level, the other unit, the role that does not fit, System Admin and another person's rows stay.
```

```text
A person who leaves one unit keeps everything else.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Leaving

```text
Two equal rows on one unit are left half removed; the database does not let them be stored.
```

###### Obligations



##### Covers

P4

```text
A person who is not stored is taken off a Team or a Portfolio.
```

```text
The answer is success, as before.
```

```text
Nothing new is refused.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Someone\_nobody\_knows\_can\_be\_taken\_off\_a\_unit

```text
It costs an extra lookup that changes nothing; the row that counts reads fails for that.
```

###### Obligations

None.

##### Covers

P3

P4

```text
Someone who views a Team, someone who holds System Admin in two rows, and someone whose System Admin row carries a unit number are made System Admin.
```

```text
The first gets one row with the time now and keeps the other; the other two keep exactly the rows they had.
```

```text
Making someone System Admin again changes nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Being\_made\_System\_Admin

```text
The two System Admin rows are told apart nowhere, so writing one again with its old time would pass; no one can tell the difference.
```

###### Obligations



##### Covers

P4

```text
Someone with fifty rows is made System Admin, made Admin of a unit, and leaves a unit.
```

```text
Two reads for giving a role, one for leaving, as with a single row today.
```

```text
Changing a role stays as fast as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Someone\_with\_many\_rows\_is\_read\_no\_more\_often\_than\_with\_one

```text
One read takes everyone's rows and picks in memory; the number of reads is the same, so review reads the query.
```

###### Obligations

None.

##### Covers

P4

```text
Ask whether a key with many limits is limited.
```

```text
One read.
```

```text
Requests made with a key stay as fast as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

A\_key\_with\_many\_rows\_is\_read\_once\_to\_tell\_whether\_it\_is\_limited

```text
All of the key's rows are fetched in that one read instead of one; a key has few.
```

###### Obligations

None.

##### Covers

P4

```text
Ask whether a key with many limits acts as System Admin.
```

```text
The key's rows are read once.
```

```text
Requests made with a key stay as fast as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Asking\_what\_a\_key\_may\_read\_reads\_its\_many\_rows\_once

```text
Other tables are read more often; this slice changes only the reading of the key's rows.
```

###### Obligations

None.

##### Covers

P3

P4

```text
A unit is deleted that is the only limit of one key and one of two limits of another.
```

```text
The first key is deleted, the second keeps its other limit, and a key without limits is not touched.
```

```text
A key made for a deleted Team stops working instead of reaching everything.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs

RemoveUnitAssignmentsAsync\_DeletesAKeyLeftWithNoRow\_AndNarrowsAKeyThatStillNamesAnotherUnit

```text
Two deletions at once both leave the key; the neighbouring tests of that race fail for it.
```

###### Obligations


##### Covers

P4

```text
A limited key is asked for while its rows cannot be saved.
```

```text
The creation fails and neither key nor rows are stored.
```

```text
A failed creation leaves no key that reaches everything.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

A\_key\_for\_Team\_3\_whose\_permission\_rows\_cannot\_be\_saved\_is\_not\_created

```text
The error is worded differently; no one is promised its words.
```

###### Obligations


##### Covers

P4

```text
Someone without a role on a Team is made its Admin or Viewer.
```

```text
One row with that role is stored.
```

```text
The person gets the role.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs

SetTeamMemberRoleAsync\_WhenValidRoleAndNoExistingPermission\_AddsPermission

```text
Other rows change; the rows of this slice's own file fail for that.
```

###### Obligations


##### Covers

P4

```text
A Viewer of a Portfolio is made its Admin.
```

```text
The Admin row replaces the Viewer row, and another person's row stays.
```

```text
The person holds the new role only.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/RbacAdministrationServiceTest\.cs

SetPortfolioMemberRoleAsync\_WhenChangingViewerToPortfolioAdmin\_RemovesViewer

```text
The row's time is wrong; the clock's test of grants fails for that.
```

###### Obligations


##### Covers

P4

```text
System Admin is taken from someone who holds it in one or two rows while another person is System Admin.
```

```text
None of their System Admin rows is left and their Team role stays.
```

```text
The person is no System Admin any more and keeps their Team.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/SystemAdminAndGroupRulePoliciesTest\.cs

Taking\_System\_Admin\_from\_a\_person

```text
A System Admin row carrying a unit number is left behind; it grants nothing.
```

###### Obligations


##### Covers

P3

```text
Read what the listed Access Domain types reach.
```

```text
Only Models and the base library.
```

```text
The rules can be tested without a database.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

TheAccessDomain\_ReachesOnlyTheSharedKernelAndTheBaseLibrary

```text
A new Domain type is not on the list; the check that the list matches the compiled code fails for that.
```

###### Obligations


##### Covers

P3

```text
Compare the list of Access types with the compiled code.
```

```text
They are the same, so no new type is left unchecked.
```

```text
Every rule's type is held to the boundary.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

TheAccessTypesInTheCompiledCode\_AreExactlyTheTypesListed

```text
A type sits on the wrong layer's list; the layer rule fails for that.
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

#### E8

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-10T15:40:28Z
```

```text
No examiner probe shows a diff. The host read it: between origin/main and this commit no existing test changed, except seven new type names on an architecture membership list.
```

```text
git diff --diff-filter=MDR origin/main HEAD on the test project; ef-model-unchanged found no schema change; access-answers-compare found every answer identical.
```

#### E10

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-10T15:40:28Z
```

```text
No examiner probe can seed rows that break a rule. The oracles seed them, and the code that lists rows and that removes a person or a unit is not touched.
```

```text
Acceptance.AccessRules: a key limited to a role that gives nothing reaches nothing, a System Admin row with a unit number is kept and grants nothing, a group rule stored twice can be saved, rows that do not fit stay when a role changes.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe backend-tests Acceptance.AccessRules: 75/75 passed over a real database. Role/scope refusals listed per path: team member and portfolio member ('Role is invalid for team scope.' / '...portfolio scope.'), group rule refusals for every invalid role/scope pair incl. SystemAdmin+unit and Viewer on System/Team, API key entries stored as sent (SystemAdmin on System 5 stored; AllUnits and 99 cases), first refused key entry decides (403 before 400). RoleInScope home exists on Access Domain and both callers asked.
```

### E2

met

#### Observations

```text
Probe backend-tests Acceptance.AccessRules: 75/75 passed over a real database. Role/scope refusals listed per path: team member and portfolio member ('Role is invalid for team scope.' / '...portfolio scope.'), group rule refusals for every invalid role/scope pair incl. SystemAdmin+unit and Viewer on System/Team, API key entries stored as sent (SystemAdmin on System 5 stored; AllUnits and 99 cases), first refused key entry decides (403 before 400). RoleInScope home exists on Access Domain and both callers asked.
```

### E3

met

#### Observations

```text
Same run: removing the only System Admin refused with its text and nothing removed, also with two rows, self-removal, SSO-group admin and emergency admin cases; with a second admin removal succeeds (also when that admin has two rows); person with two System Admin rows demoted when another admin exists, refused when only one; first-admin claim refused once one stored or emergency admin configured; LastSystemAdminPolicy, BootstrapPolicy, GroupRuleUniquenessPolicy exist and service asks them. Group rule duplicate tests (equal, own role, other team) pass.
```

```text
Probe access-answers-compare d7f0a8188 HEAD: VERDICT IDENTICAL, all 10 Access/Licensing answers match base and candidate. Probe ef-model-unchanged: no model change since last migration, Sqlite and Postgres. Probe frontend-tests RbacSettings: 7 files, 40 tests passed incl. 'says when a user could not be removed'. Not observed: that existing RBAC tests are unmodified (repository fact, no diff admitted); no probe seeded legacy rule-breaking rows then listed and removed them (only indirect: a rule stored twice can be saved with its own role; key limited to a role giving nothing reaches nothing).
```

### E4

met

#### Observations

```text
Same run: removing the only System Admin refused with its text and nothing removed, also with two rows, self-removal, SSO-group admin and emergency admin cases; with a second admin removal succeeds (also when that admin has two rows); person with two System Admin rows demoted when another admin exists, refused when only one; first-admin claim refused once one stored or emergency admin configured; LastSystemAdminPolicy, BootstrapPolicy, GroupRuleUniquenessPolicy exist and service asks them. Group rule duplicate tests (equal, own role, other team) pass.
```

### E5

met

#### Observations

```text
Same run: removing the only System Admin refused with its text and nothing removed, also with two rows, self-removal, SSO-group admin and emergency admin cases; with a second admin removal succeeds (also when that admin has two rows); person with two System Admin rows demoted when another admin exists, refused when only one; first-admin claim refused once one stored or emergency admin configured; LastSystemAdminPolicy, BootstrapPolicy, GroupRuleUniquenessPolicy exist and service asks them. Group rule duplicate tests (equal, own role, other team) pass.
```

### E6

met

#### Observations

```text
Probes backend-tests Acceptance.AccessRules and RbacAdministration (75 + 186 passed): made System Admin gets one row and keeps roles; leave a Team/Portfolio drops both roles only; set unit role leaves one role; unnamed and spaces-only key refused and not stored; key with no limits reaches everything, one limit reaches that unit only, System Admin key limited with unit number reaches nothing; no scope rows means not restricted; RemoveUnitAssignments deletes a key left with no row and narrows a key with another unit, incl. concurrency retries. UserWithPermissions/ApiKeyWithPermissions home tests pass.
```

### E7

met

#### Observations

```text
Probes backend-tests Acceptance.AccessRules and RbacAdministration (75 + 186 passed): made System Admin gets one row and keeps roles; leave a Team/Portfolio drops both roles only; set unit role leaves one role; unnamed and spaces-only key refused and not stored; key with no limits reaches everything, one limit reaches that unit only, System Admin key limited with unit number reaches nothing; no scope rows means not restricted; RemoveUnitAssignments deletes a key left with no row and narrows a key with another unit, incl. concurrency retries. UserWithPermissions/ApiKeyWithPermissions home tests pass.
```

### E8

unmet

#### Observations

```text
Probe access-answers-compare d7f0a8188 HEAD: VERDICT IDENTICAL, all 10 Access/Licensing answers match base and candidate. Probe ef-model-unchanged: no model change since last migration, Sqlite and Postgres. Probe frontend-tests RbacSettings: 7 files, 40 tests passed incl. 'says when a user could not be removed'. Not observed: that existing RBAC tests are unmodified (repository fact, no diff admitted); no probe seeded legacy rule-breaking rows then listed and removed them (only indirect: a rule stored twice can be saved with its own role; key limited to a role giving nothing reaches nothing).
```

observation_gap

#### Waiver

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-10T15:40:28Z
```

```text
No examiner probe shows a diff. The host read it: between origin/main and this commit no existing test changed, except seven new type names on an architecture membership list.
```

```text
git diff --diff-filter=MDR origin/main HEAD on the test project; ef-model-unchanged found no schema change; access-answers-compare found every answer identical.
```

### E9

met

#### Observations

```text
Probe access-answers-compare d7f0a8188 HEAD: VERDICT IDENTICAL, all 10 Access/Licensing answers match base and candidate. Probe ef-model-unchanged: no model change since last migration, Sqlite and Postgres. Probe frontend-tests RbacSettings: 7 files, 40 tests passed incl. 'says when a user could not be removed'. Not observed: that existing RBAC tests are unmodified (repository fact, no diff admitted); no probe seeded legacy rule-breaking rows then listed and removed them (only indirect: a rule stored twice can be saved with its own role; key limited to a role giving nothing reaches nothing).
```

```text
Probe backend-tests Acceptance.AccessRules: 75/75 passed over a real database. Role/scope refusals listed per path: team member and portfolio member ('Role is invalid for team scope.' / '...portfolio scope.'), group rule refusals for every invalid role/scope pair incl. SystemAdmin+unit and Viewer on System/Team, API key entries stored as sent (SystemAdmin on System 5 stored; AllUnits and 99 cases), first refused key entry decides (403 before 400). RoleInScope home exists on Access Domain and both callers asked.
```

### E10

unmet

#### Observations

```text
Probe access-answers-compare d7f0a8188 HEAD: VERDICT IDENTICAL, all 10 Access/Licensing answers match base and candidate. Probe ef-model-unchanged: no model change since last migration, Sqlite and Postgres. Probe frontend-tests RbacSettings: 7 files, 40 tests passed incl. 'says when a user could not be removed'. Not observed: that existing RBAC tests are unmodified (repository fact, no diff admitted); no probe seeded legacy rule-breaking rows then listed and removed them (only indirect: a rule stored twice can be saved with its own role; key limited to a role giving nothing reaches nothing).
```

observation_gap

#### Waiver

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-10T15:40:28Z
```

```text
No examiner probe can seed rows that break a rule. The oracles seed them, and the code that lists rows and that removes a person or a unit is not touched.
```

```text
Acceptance.AccessRules: a key limited to a role that gives nothing reaches nothing, a System Admin row with a unit number is kept and grants nothing, a group rule stored twice can be saved, rows that do not fit stay when a role changes.
```
