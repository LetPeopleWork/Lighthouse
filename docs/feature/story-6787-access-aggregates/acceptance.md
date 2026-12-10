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


## Expectations

None.

## Charter

None.

## Examination

None.
